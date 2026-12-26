using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
namespace Singularity;

// The computer of a guest. It keeps the same world as the host: own orders work at once, and when the host has put them after somebody else's the world is counted again.
public sealed class Guest:Party {
    public const double Hope=600; // seconds of trying to come back: the host may need them to start the game again
    const int Reaching=6_000;
    public override bool Leads=>false;public override string Way=>where.Text;
    readonly string version;readonly Invite where;string password="";Link link;Hello hello;int id=-1,number;double again=-1,lost;bool calling;
    readonly ConcurrentQueue<(Link Link,Hello Hello,string Why)> reached=new();
    // The world after the last month, everything that has happened since then and orders that the host has not repeated yet.
    byte[] ground;readonly List<Message> log=new();readonly Queue<Act> pending=new();bool stale;
    public int Slips {get;private set;} // how many times the world had to be sent again
    public string Title=>Room?.Title??hello?.Title??"";
    public Guest(Person me,string version,Invite where):base(me){this.version=version;this.where=where;Call();}

    // Every address of the invitation is tried at once: at home the short way answers, from afar the long one.
    void Call(){calling=true;_=Task.Run(async()=>reached.Enqueue(await Reach()));}
    async Task<(Link,Hello,string)> Reach(){
        var at=where.At;if(where.Name!="")try{at=await Dns.GetHostAddressesAsync(where.Name);}catch(Exception e) when(e is SocketException or ArgumentException){return (null,null,"Такого адреса нет. Проверьте, нет ли в нём ошибки.");}
        var tries=at.Distinct().Select(Knock).ToList();string why="";
        while(tries.Count>0){
            var first=await Task.WhenAny(tries);tries.Remove(first);var (l,h,no)=await first;
            if(h!=null){foreach(var t in tries)_=t.ContinueWith(x=>x.Result.Link?.Dispose());return (l,h,"");}
            if(no!="")why=no;
        }
        return (null,null,why);
    }
    async Task<(Link Link,Hello Hello,string Why)> Knock(IPAddress to){
        var tcp=new TcpClient(to.AddressFamily);
        try{
            using var time=new CancellationTokenSource(Reaching);await tcp.ConnectAsync(to,where.Port,time.Token);
            var l=new Link(tcp,Wire.Large);l.Send(new Knock(Wire.Protocol,Wire.Rules,version,where.Room));
            for(int i=0;i<Reaching/20;i++){
                bool open=l.Open;
                while(l.Inbox.TryDequeue(out var m)){if(m is Hello h)return (l,h,"");if(m is Refused r){l.Dispose();return (null,null,r.Why);}}
                if(!open)break;await Task.Delay(20);
            }
            l.Dispose();
        }catch(Exception e) when(e is SocketException or OperationCanceledException or IOException or InvalidOperationException or ObjectDisposedException){tcp.Dispose();}
        return (null,null,"");
    }
    void Login()=>link.Send(new Login(Me.Nick,Me.Studio,Me.Home,Me.KeyFor(hello.Tag),password==""?"":Person.Proof(password,hello.Salt)));
    public void Unlock(string word){if(Stand!=Stand.Locked||string.IsNullOrEmpty(word))return;password=word;Stand=Stand.Calling;Trouble="";said=true;Login();}
    // The host greets a second time when the password was wrong.
    void Greet(Hello h){
        hello=h;if(!h.Locked||!said&&(password!=""||!asked)){asked=true;Login();return;}
        Trouble=said?"Пароль не подходит":"";password="";said=false;Stand=Stand.Locked;
    }
    bool said,asked; // a password was given, the host was asked without one: those who already play come in at once
    void Shut(string why){Stand=Stand.Closed;Trouble=why;link?.Close();link=null;Tell(Sign.Closed,-1,why);}

    public override void Poll(double delta){
        if(Stand==Stand.Closed)return;
        while(reached.TryDequeue(out var r)){
            calling=false;if(Stand==Stand.Closed){r.Link?.Dispose();return;}
            if(r.Hello!=null){link=r.Link;said=asked=false;Greet(r.Hello);}
            else if(r.Why!="")Shut(r.Why);
            else if(Stand==Stand.Returning&&lost<Hope)again=2;
            else Shut(Stand==Stand.Returning?"Вернуться в партию не получилось: компьютер хозяина не отвечает.":"Компьютер хозяина не отвечает.");
        }
        while(link!=null&&link.Inbox.TryDequeue(out var m))Take(m);
        if(Stand==Stand.Closed)return;
        if(link is {Open:false}){
            link=null;pending.Clear();
            if(Stand is Stand.Table or Stand.Playing or Stand.Returning){if(Stand!=Stand.Returning){lost=0;Stand=Stand.Returning;Tell(Sign.Left,id);}again=1;}
            else Shut("Связь с хозяином оборвалась.");
        }
        if(Stand==Stand.Returning){lost+=delta;if(link==null&&!calling&&again>0&&(again-=delta)<=0)Call();}
        if(Stand==Stand.Playing&&World is {Over:false}){
            if(Halted>=0){Rest=Math.Max(0,Rest-delta);if(!Waiting&&Halted<Budget.Length)Budget[Halted]=Rest;}
            else if(Room.Rules.Seconds>0)Left=Math.Max(0,Left-delta);
        }
    }
    void Take(Message m){
        switch(m){
            case Hello h:if(id>=0&&Stand!=Stand.Returning){hello=h;Login();}else Greet(h);break; // the next match of the same people has another tag
            case Welcome w:id=w.Chair;break;
            case Seen s:
                Room=s.Room;Mine=Place(id);
                if(!Room.Playing){if(Stand==Stand.Playing||World!=null){World=null;pending.Clear();log.Clear();Tell(Sign.Changed);}Stand=Stand.Table;}
                break;
            case Whole w:Receive(w);break;
            case Done or Gone or Given:if(World!=null&&Stand==Stand.Playing)Happen(m);break;
            case Tick t:if(World!=null&&Stand==Stand.Playing)Turn(t);break;
            case Clock c:
                int was=Halted;Left=c.Left;Halted=c.Halted;Waiting=c.Waiting;Rest=c.Rest;Ready=c.Ready;Budget=c.Budget;
                if(was<0&&Halted>=0)Tell(Sign.Halted,Room.Chairs[Halted].Id);else if(was>=0&&Halted<0)Tell(Sign.Resumed);break;
            case Said s:Hear(s);break;
            case Refused r:Shut(r.Why);break;
            case Bye b:Shut(b.Why);break;
        }
    }
    void Receive(Whole w){
        ground=Wire.Expand(w.World);log.Clear();stale=false;var fresh=World.Read(ground);bool began=Stand==Stand.Table;
        if(World==null||World.Match.Tag!=fresh.Match.Tag||World.Studios.Count>fresh.Studios.Count)World=fresh;else World.Become(fresh);
        World.Seat=Mine=w.Seat;Stand=Stand.Playing;foreach(var a in pending)Orders.Run(World,Mine,a.Order);
        Keep(ground);Tell(began?Sign.Began:Sign.Back,id);
    }
    // Something from the host. An order of mine comes back: it already works here. A foreign one while mine are on their way: the sequence may be another one there, so later the world is counted again.
    void Happen(Message m){
        log.Add(m);
        if(m is Done d&&d.Seat==Mine&&pending.TryPeek(out var mine)&&mine.Number==d.Number){pending.Dequeue();if(pending.Count==0&&stale)Recount(true);return;}
        Apply(World,m);if(pending.Count>0)stale=true;if(m is Gone or Given)Tell(Sign.Given);
    }
    void Recount(bool all){
        World.Become(World.Read(ground));foreach(var m in log)Apply(World,m);if(all)foreach(var a in pending)Orders.Run(World,Mine,a.Order);
        stale=false;Tell(Sign.Changed);
    }
    void Turn(Tick t){
        if(stale||pending.Count>0)Recount(false);
        World.Step();ground=World.Bytes();log.Clear();
        // A little difference in the last digits is put right once a year, a real one at once.
        if(World.Month!=t.Month||!World.Alike(World.Pulse(),t.Pulse)||World.Month%12==0&&World.Print(ground)!=t.Print){Slips++;link?.Send(new Lost(World.Month));}
        if(World.Over)pending.Clear(); // too late, the host takes no more orders
        foreach(var a in pending)Orders.Run(World,Mine,a.Order);
        Keep(ground);Tell(Sign.Month);if(World.Over)Tell(Sign.Over);
    }

    public override bool Do(Order order){
        if(Stand!=Stand.Playing||World.Over||!Orders.Run(World,Mine,order))return false;
        var a=new Act(++number,order);pending.Enqueue(a);link?.Send(a);return true;
    }
    public override void Wish(string studio,string home,int team,bool ready){if(Stand==Stand.Table)link?.Send(new Wish(studio,home,team,ready));}
    public override void SetReady(bool on){if(Stand!=Stand.Playing||Mine>=Ready.Length)return;Ready[Mine]=on;link?.Send(new Ready(on,World.Month));}
    public override void Halt(bool on){if(Stand==Stand.Playing)link?.Send(new Halt(on));}
    public override void Say(string text,int to=Everybody)=>link?.Send(new Say(text,to));
    public override void Dispose(){
        if(link is {Open:true} l){l.End(new Bye(""));l.Sent.Wait(500);l.Close();}
        link=null;Stand=Stand.Closed;base.Dispose();
    }
}
