using System.Net;
using System.Net.Sockets;
using System.Text.Json;
namespace Singularity;

// Rooms of the same network find each other without any codes: a guest calls everybody, the hosts answer.
public sealed record Nearby(string Title,string Host,int Players,int Seats,bool Locked,int Month,int Port,int Room,string Rules,string Tag){
    [System.Text.Json.Serialization.JsonIgnore] public IPAddress Address {get;init;}
    [System.Text.Json.Serialization.JsonIgnore] public long Heard {get;init;}
}
// The side of the host.
public sealed class Beacon:IDisposable {
    readonly UdpClient udp;readonly CancellationTokenSource stop=new();
    public volatile Nearby Card; // nothing while the room does not want to be seen
    public bool Works=>udp!=null;
    public Beacon(int port=Wire.Call){
        try{
            udp=new(AddressFamily.InterNetwork);udp.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);udp.Client.Bind(new IPEndPoint(IPAddress.Any,port));
            _=Task.Run(Answer);
        }catch(SocketException){udp?.Dispose();udp=null;}
    }
    async Task Answer(){
        while(!stop.IsCancellationRequested)try{
            var got=await udp.ReceiveAsync(stop.Token);if(Card is not {} card||!got.Buffer.AsSpan().SequenceEqual(Scout.Question))continue;
            await udp.SendAsync(JsonSerializer.SerializeToUtf8Bytes(card),got.RemoteEndPoint,stop.Token);
        }catch(SocketException){}catch(Exception){return;}
    }
    public void Dispose(){stop.Cancel();udp?.Dispose();}
}
// The side of a guest.
public sealed class Scout:IDisposable {
    public static readonly byte[] Question=System.Text.Encoding.ASCII.GetBytes("Singularity? "+Wire.Protocol);
    const int Memory=5_000;
    readonly UdpClient udp;readonly CancellationTokenSource stop=new();readonly Dictionary<string,Nearby> found=new();readonly int port;
    public Scout(int port=Wire.Call){
        this.port=port;
        try{udp=new(AddressFamily.InterNetwork){EnableBroadcast=true};udp.Client.Bind(new IPEndPoint(IPAddress.Any,0));_=Task.Run(Ask);_=Task.Run(Listen);}catch(SocketException){udp?.Dispose();udp=null;}
    }
    // Rooms that have answered lately. The same room can answer by several ways, one is enough.
    public Nearby[] Rooms {get{lock(found)return found.Values.Where(r=>Environment.TickCount64-r.Heard<Memory).GroupBy(r=>r.Tag).Select(g=>g.OrderBy(r=>IPAddress.IsLoopback(r.Address)?0:1).First()).OrderBy(r=>r.Title,StringComparer.Ordinal).ToArray();}}
    static IEnumerable<IPAddress> Everybody(){
        yield return IPAddress.Loopback;yield return IPAddress.Broadcast;
        foreach(var o in Addresses.Mine())if(o.Mask!=null){var a=o.Address.GetAddressBytes();var m=o.Mask.GetAddressBytes();yield return new(a.Select((b,i)=>(byte)(b|~m[i])).ToArray());}
    }
    async Task Ask(){
        while(!stop.IsCancellationRequested)try{
            foreach(var to in Everybody().Distinct())try{await udp.SendAsync(Question,new IPEndPoint(to,port),stop.Token);}catch(SocketException){}
            await Task.Delay(1500,stop.Token);
        }catch(Exception){return;}
    }
    async Task Listen(){
        while(!stop.IsCancellationRequested)try{
            var got=await udp.ReceiveAsync(stop.Token);if(got.Buffer.Length>2000||JsonSerializer.Deserialize<Nearby>(got.Buffer) is not {Tag:{Length:>0}} room)continue;
            room=room with{Address=got.RemoteEndPoint.Address,Heard=Environment.TickCount64,Title=Wire.Clean(room.Title,40),Host=Wire.Clean(room.Host,20)};
            lock(found){if(found.Count<200||found.ContainsKey(room.Tag+room.Address))found[room.Tag+room.Address]=room;}
        }catch(SocketException){}catch(JsonException){}catch(Exception){return;}
    }
    public void Dispose(){stop.Cancel();udp?.Dispose();}
}
