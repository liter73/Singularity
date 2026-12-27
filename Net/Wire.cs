using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
namespace Singularity;

// Everything that two computers of a match say to each other. On the wire a message is JSON with its length in front.
[JsonPolymorphic(TypeDiscriminatorPropertyName="is")]
[JsonDerivedType(typeof(Knock),"knock"),JsonDerivedType(typeof(Hello),"hello"),JsonDerivedType(typeof(Login),"login"),JsonDerivedType(typeof(Refused),"refused"),JsonDerivedType(typeof(Welcome),"welcome")]
[JsonDerivedType(typeof(Seen),"seen"),JsonDerivedType(typeof(Wish),"wish"),JsonDerivedType(typeof(Say),"say"),JsonDerivedType(typeof(Said),"said")]
[JsonDerivedType(typeof(Whole),"whole"),JsonDerivedType(typeof(Act),"act"),JsonDerivedType(typeof(Done),"done"),JsonDerivedType(typeof(Gone),"gone"),JsonDerivedType(typeof(Given),"given"),JsonDerivedType(typeof(Tick),"tick"),JsonDerivedType(typeof(Lost),"lost")]
[JsonDerivedType(typeof(Ready),"ready"),JsonDerivedType(typeof(Halt),"halt"),JsonDerivedType(typeof(Clock),"clock"),JsonDerivedType(typeof(Ping),"ping"),JsonDerivedType(typeof(Pong),"pong"),JsonDerivedType(typeof(Bye),"bye")]
public abstract record Message;
// At the door: the guest says which game it runs, the host answers which match this is, and then the guest says who it is.
public sealed record Knock(int Protocol,string Rules,string Version,int Room):Message;
public sealed record Hello(string Title,string Tag,string Salt,bool Locked):Message;
public sealed record Login(string Nick,string Studio,string Home,string Key,string Proof):Message;
public sealed record Refused(string Why):Message;
public sealed record Welcome(int Chair):Message;
// At the table.
public sealed record Seen(Room Room):Message;
public sealed record Wish(string Studio,string Home,int Team,bool Ready):Message;
public sealed record Say(string Text,int To):Message;
public sealed record Said(int From,int To,string Nick,string Text):Message; // From and To are chairs, below nothing it is everybody or the own team
// In the match. Done, Gone and Given change the world and come to everybody in the same order.
public sealed record Whole(byte[] World,int Seat):Message;
public sealed record Act(int Number,Order Order):Message;
public sealed record Done(int Seat,int Number,Order Order):Message;
public sealed record Gone(int Seat,bool Away):Message;
public sealed record Given(int Seat,string Nick,string Key):Message;
public sealed record Tick(int Month,string Print,double[] Pulse):Message;
public sealed record Lost(int Month):Message;
public sealed record Ready(bool On,int Month):Message;
public sealed record Halt(bool On):Message;
public sealed record Clock(double Left,int Halted,bool Waiting,double Rest,bool[] Ready,double[] Budget):Message;
public sealed record Ping(long At):Message;
public sealed record Pong(long At):Message;
public sealed record Bye(string Why):Message;

public static class Wire {
    public const int Protocol=1;
    public const int Door=47019,Call=47018; // the port of a match and the port where rooms of the same network answer
    // A guest says little, a host sends whole worlds.
    public const int Stranger=4<<10,Small=256<<10,Large=32<<20,World=96<<20;
    static readonly JsonSerializerOptions options=new(){NumberHandling=JsonNumberHandling.AllowNamedFloatingPointLiterals};
    // Two computers count the same only with the same rules, so the library with the rules has to be the same one.
    public static readonly string Rules=typeof(World).Module.ModuleVersionId.ToString("N")[..12];
    public static byte[] Pack(Message m){
        var body=JsonSerializer.SerializeToUtf8Bytes(m,options);var all=new byte[body.Length+4];
        BinaryPrimitives.WriteInt32LittleEndian(all,body.Length);body.CopyTo(all,4);return all;
    }
    public static Message Unpack(byte[] body)=>JsonSerializer.Deserialize<Message>(body,options)??throw new InvalidDataException("empty");
    public static byte[] Squeeze(byte[] bytes){using var to=new MemoryStream();using(var pack=new BrotliStream(to,CompressionLevel.Fastest))pack.Write(bytes);return to.ToArray();}
    public static byte[] Expand(byte[] bytes){
        using var from=new BrotliStream(new MemoryStream(bytes),CompressionMode.Decompress);using var to=new MemoryStream();var part=new byte[81920];
        for(int n;(n=from.Read(part))>0;){if(to.Length+n>World)throw new InvalidDataException("too large");to.Write(part,0,n);}
        return to.ToArray();
    }
    public static string Clean(string s,int most){var t=new string((s??"").Where(c=>!char.IsControl(c)&&!char.IsSurrogate(c)).ToArray()).Trim();return t.Length>most?t[..most].Trim():t;}
}

// A line to one computer. It reads, writes and keeps itself alive in the background, the game takes what has come once a frame.
public sealed class Link:IDisposable {
    const int Silence=12_000,Beat=2_000;
    readonly TcpClient tcp;readonly NetworkStream stream;readonly CancellationTokenSource stop=new();int closed;long heard;
    readonly Channel<byte[]> outbox=Channel.CreateBounded<byte[]>(new BoundedChannelOptions(4000){SingleReader=true});
    public readonly ConcurrentQueue<Message> Inbox=new();
    public volatile int Limit;
    public volatile int Delay; // milliseconds there and back
    public string Why {get;private set;}="";
    public bool Open=>closed==0;
    readonly TaskCompletionSource sent=new();
    public Task Sent=>sent.Task; // the last word is on its way
    public Link(TcpClient tcp,int limit){
        this.tcp=tcp;Limit=limit;tcp.NoDelay=true;stream=tcp.GetStream();heard=Environment.TickCount64;
        _=Task.Run(Listen);_=Task.Run(Speak);_=Task.Run(Beats);
    }
    public void Send(Message m)=>Send(Wire.Pack(m));
    public void Send(byte[] ready){if(Open&&!outbox.Writer.TryWrite(ready))Close("Компьютер не успевает принимать партию");}
    // The last word: it arrives before the line goes dead.
    public void End(Message m){if(!Open)return;outbox.Writer.TryWrite(Wire.Pack(m));outbox.Writer.TryComplete();}
    public void Close(string why=""){
        if(Interlocked.Exchange(ref closed,1)!=0)return;
        Why=why;outbox.Writer.TryComplete();stop.Cancel();tcp.Dispose();sent.TrySetResult();
    }
    public void Dispose()=>Close();
    async Task Fill(byte[] to){
        for(int at=0;at<to.Length;){int n=await stream.ReadAsync(to.AsMemory(at),stop.Token);if(n==0)throw new EndOfStreamException();at+=n;Volatile.Write(ref heard,Environment.TickCount64);}
    }
    async Task Listen(){
        var head=new byte[4];
        try{
            while(true){
                await Fill(head);int size=BinaryPrimitives.ReadInt32LittleEndian(head);if(size<=0||size>Limit)throw new InvalidDataException("size");
                var body=new byte[size];await Fill(body);
                switch(Wire.Unpack(body)){
                    case Ping p:Send(new Pong(p.At));break;
                    case Pong p:Delay=(int)Math.Clamp(Environment.TickCount64-p.At,0,9999);break;
                    case var m:if(Inbox.Count>(Limit==Wire.Large?200_000:5_000))throw new InvalidDataException("flood");Inbox.Enqueue(m);break;
                }
            }
        }catch(Exception e){Close(e is JsonException or InvalidDataException or NotSupportedException?"Непонятный ответ":"Связь оборвалась");}
    }
    async Task Speak(){
        try{
            await foreach(var b in outbox.Reader.ReadAllAsync(stop.Token))await stream.WriteAsync(b,stop.Token);
            tcp.Client.Shutdown(SocketShutdown.Send);sent.TrySetResult();await Task.Delay(Beat,stop.Token);Close();
        }catch(Exception){Close("Связь оборвалась");}
    }
    async Task Beats(){
        try{while(true){await Task.Delay(Beat,stop.Token);if(Environment.TickCount64-Volatile.Read(ref heard)>Silence)Close("Связь оборвалась");else outbox.Writer.TryWrite(Wire.Pack(new Ping(Environment.TickCount64)));}}catch(OperationCanceledException){}
    }
}
