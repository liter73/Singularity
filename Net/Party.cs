using System.Security.Cryptography;
using System.Text;
namespace Singularity;

// Somebody at the table. In a match the place of a chair is also the place of its studio in the world.
public sealed record Chair(int Id,string Nick,string Studio,string Home="CA",int Team=0,double Odds=1,bool Ready=false,bool Here=true,int Ping=0,bool Free=false);
// What everybody sees before a match and during it. A room is Fixed when it goes on with a saved match: its studios are already there.
public sealed record Room(string Title,Charter Rules,Chair[] Chairs,int Host=0,bool Locked=false,bool Fixed=false,bool Playing=false);
// Who sits at this computer. The secret stays here, a match knows only its print.
public sealed record Person(string Nick,string Studio,string Home,string Secret){
    public string KeyFor(string tag)=>Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret),Encoding.UTF8.GetBytes(tag)));
    public static string Print(string key)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key??"")),0,16);
    public static string Proof(string password,string salt)=>Convert.ToHexString(HMACSHA256.HashData(SHA256.HashData(Encoding.UTF8.GetBytes(password)),Encoding.UTF8.GetBytes(salt)));
}
// How things stand with this computer: it looks for the host, it has to say the password, it sits at the table, it plays, it is trying to come back or everything is over.
public enum Stand{Calling,Locked,Table,Playing,Returning,Closed}
// What has just happened. The screens turn it into short lines and sounds.
public enum Sign{Came,Left,Back,Given,Began,Month,Halted,Resumed,Told,Rules,Changed,Over,Closed}
public sealed record Happening(Sign Sign,int Chair=-1,string Text="");

// A match as one computer sees it. The host and the guests have the same buttons, the difference is who decides.
public abstract class Party:IDisposable {
    public const int NickLimit=16,TextLimit=200,TitleLimit=30;
    public const int Everybody=-1,Team=-2; // to whom a line of the talk goes
    public Stand Stand {get;protected set;}=Stand.Calling;
    public string Trouble {get;protected set;}="";
    public Room Room {get;protected set;}
    public int Mine {get;protected set;}=-1;
    public World World {get;protected set;}
    public abstract bool Leads {get;}
    public Person Me {get;}
    public string Folder; // where copies of the match are kept
    protected Party(Person me)=>Me=me with{Nick=Wire.Clean(me.Nick,NickLimit) is {Length:>0} nick?nick:"Игрок"};

    // The common clock of a match. While somebody has stopped it or everybody waits for somebody, Halted is the seat.
    public double Left {get;protected set;}
    public int Halted {get;protected set;}=-1;
    public bool Waiting {get;protected set;}
    public double Rest {get;protected set;}
    public bool[] Ready {get;protected set;}=[];
    public double[] Budget {get;protected set;}=[];
    public bool Busy(int seat)=>seat<Room.Chairs.Length&&Room.Chairs[seat].Here&&!World.Studios[seat].Closed&&!Ready[seat];

    public readonly List<Said> Talk=new();
    readonly Queue<Happening> signs=new();
    protected void Tell(Sign sign,int chair=-1,string text="")=>signs.Enqueue(new(sign,chair,text));
    public bool Next(out Happening h)=>signs.TryDequeue(out h);
    protected void Hear(Said s){Talk.Add(s);if(Talk.Count>500)Talk.RemoveAt(0);Tell(Sign.Told,s.From,s.Text);}
    public int Place(int chair)=>Array.FindIndex(Room.Chairs,c=>c.Id==chair);
    protected bool Mates(int a,int b)=>World!=null?World.Mates(World.Studios[a],World.Studios[b]):Room.Rules.Goal==Goal.Together||Room.Rules.Goal==Goal.Teams&&Room.Chairs[a].Team==Room.Chairs[b].Team;

    public abstract void Poll(double delta); // once a frame
    public abstract bool Do(Order order); // an order of my studio, false if it does nothing
    public abstract void Wish(string studio,string home,int team,bool ready); // my place at the table
    public abstract void SetReady(bool on);
    public abstract void Halt(bool on);
    public abstract void Say(string text,int to=Everybody);
    public virtual void Dispose(){try{saving.Wait(3000);}catch(AggregateException){}}

    // Everything that changes the world between two months, the same on every computer.
    protected static bool Apply(World w,Message m)=>m switch{
        Done d=>Orders.Run(w,d.Seat,d.Order),
        Gone g=>g.Seat>=0&&g.Seat<w.Match.Players&&w.Leave(w.Studios[g.Seat],g.Away),
        Given v=>Reseat(w.Match,v),
        _=>false};
    static bool Reseat(Match m,Given v){if(v.Seat<0||v.Seat>=m.Keys.Length)return false;m.Keys=m.Keys.Select((k,i)=>i==v.Seat?v.Key:k).ToArray();m.Nicks=m.Nicks.Select((n,i)=>i==v.Seat?v.Nick:n).ToArray();return true;}

    public virtual string Way=>""; // to the host, when he is somebody else
    // Every player keeps a copy after every month, so the match survives even its host.
    Task saving=Task.CompletedTask;
    public byte[] Copy {get;private set;} // the world at the beginning of this month
    protected void Keep(byte[] world){
        Copy=world;if(Folder==null||World==null)return;
        var head=Archive.HeadOf(World,Mine,Way);string folder=Folder;saving=saving.ContinueWith(_=>Archive.Save(folder,head,world),TaskScheduler.Default);
    }
}
