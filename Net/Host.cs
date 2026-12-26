using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
namespace Singularity;

// The computer where a match lives. It opens the door, puts the orders of everybody into one sequence and turns the months.
public sealed class Host:Party {
    // The shortest month when everybody is ready, how long a match waits for somebody who has lost the connection, how long a stranger may stand at the door and how long at a locked one.
    public const double Shortest=3,Patience=180,Knocking=15,Typing=180,Remembering=60;
    const int Strangers=16,Flood=600;
    sealed class Visitor(Link link){
        public readonly Link Link=link;public readonly string Salt=Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        public int Id=-1,Tries,Orders,Lines;public string Print="";public double Age;public bool Known;
    }
    public override bool Leads=>true;
    readonly TcpListener door;readonly Beacon beacon=new();readonly CancellationTokenSource stop=new();
    readonly ConcurrentQueue<TcpClient> callers=new();readonly List<Visitor> visitors=new();readonly HashSet<string> barred=new();
    readonly string version;string password="",tag;int ids;double spent,beat;bool visible=true;
    public int Port {get;}
    public int Key {get;}=RandomNumberGenerator.GetInt32(1,1<<20); // the number of the room in the invitation
    public string Password {get=>password;set{password=value??"";Show(Room with{Locked=password!=""});}}
    public bool Visible {get=>visible;set{visible=value;Announce();}} // in the own network

    // A new match.
    public Host(Person me,string version,string title,Charter rules,int port=Wire.Door):base(me){
        this.version=version;door=Open(port);Port=((System.Net.IPEndPoint)door.LocalEndpoint).Port;tag=Fresh();
        Room=new(Name(title),rules,[new(++ids,Me.Nick,"","CA")]);Mine=0;Room=Room with{Chairs=[Room.Chairs[0] with{Studio=Studio(me.Studio,Me.Nick,-1),Home=Home(me.Home),Ready=true}]};
        Stand=Stand.Table;Announce();_=Task.Run(Accept);
    }
    // A saved match goes on: the studios are given, their people come back to them.
    public Host(Person me,string version,World saved,int port=Wire.Door):base(me){
        this.version=version;door=Open(port);Port=((System.Net.IPEndPoint)door.LocalEndpoint).Port;World=saved;var m=saved.Match;tag=m.Tag;Mine=saved.Seat;if(m.Room>0)Key=m.Room;else m.Room=Key;
        if(m.Keys.Length!=m.Players)m.Keys=Enumerable.Repeat("",m.Players).ToArray();if(m.Nicks.Length!=m.Players)m.Nicks=Enumerable.Repeat("Игрок",m.Players).ToArray();
        Apply(saved,new Given(Mine,Me.Nick,Person.Print(Me.KeyFor(tag))));
        Room=new(m.Title,m.Charter,saved.Players.Select((s,i)=>new Chair(++ids,m.Nicks[i],s.Name,s.Sites.FirstOrDefault()?.State??"CA",m.Teams[i],1,i==Mine,i==Mine)).ToArray(),Mine,false,true);
        Stand=Stand.Table;Announce();_=Task.Run(Accept);
    }
    static string Fresh()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
    static string Name(string title)=>Wire.Clean(title,TitleLimit) is {Length:>0} t?t:"Партия";
    static string Home(string code)=>States.All.Any(s=>s.Code==code)?code:"CA";
    // Another copy of the game may already listen on this port.
    static TcpListener Open(int port){
        for(int i=0;;i++){
            var d=TcpListener.Create(i<10?Math.Clamp(port+i,1,65535):0);
            try{d.Start(16);return d;}catch(SocketException) when(i<10){d.Dispose();}
        }
    }
    async Task Accept(){
        while(!stop.IsCancellationRequested)try{callers.Enqueue(await door.AcceptTcpClientAsync(stop.Token));}catch(SocketException){try{await Task.Delay(200,stop.Token);}catch(OperationCanceledException){return;}}catch(Exception){return;}
    }

    // The table.
    void Send(Message m){byte[] b=null;foreach(var v in visitors)if(v.Id>=0)v.Link.Send(b??=Wire.Pack(m));}
    void Show(Room room){Room=room;Send(new Seen(room));Announce();}
    void Announce(){
        int here=Room.Chairs.Count(c=>c.Here);
        beacon.Card=visible?new(Room.Title,Room.Chairs[Room.Host].Nick,here,Room.Fixed||Room.Playing?Room.Chairs.Length:Room.Rules.Seats,password!="",Stand==Stand.Playing?World.Month:-1,Port,Key,Wire.Rules,tag):null;
    }
    void Seat(int i,Func<Chair,Chair> change)=>Show(Room with{Chairs=Room.Chairs.Select((c,k)=>k==i?change(c):c).ToArray()});
    // Two studios or two people with one name would only confuse everybody.
    string Studio(string wanted,string nick,int self){
        bool Taken(string n)=>World.NameBlock(n)!=""||Room!=null&&Room.Chairs.Where((c,i)=>i!=self).Any(c=>c.Studio.Equals(n,StringComparison.OrdinalIgnoreCase));
        string name=Wire.Clean(wanted,World.NameLimit);if(name!=""&&name!=World.NoName&&!Taken(name))return name;
        string plain=Wire.Clean("Студия "+nick,World.NameLimit-2);name=plain;for(int i=2;Taken(name)&&i<9;i++)name=plain+" "+i;return name;
    }
    string Nick(string wanted,int self){
        string plain=Wire.Clean(wanted,NickLimit);if(plain=="")plain="Игрок";string name=plain;
        for(int i=2;Room.Chairs.Where((c,k)=>k!=self).Any(c=>c.Nick.Equals(name,StringComparison.OrdinalIgnoreCase));i++)name=Wire.Clean(plain,NickLimit-2)+" "+i;
        return name;
    }
    public void SetTitle(string title)=>Show(Room with{Title=Name(title)});
    // New rules have to be accepted again.
    public bool SetRules(Charter c){
        if(Stand!=Stand.Table||Room.Fixed||c==null||c.Block()!=""||c.Seats<Room.Chairs.Length)return false;
        Show(Room with{Rules=c,Chairs=Room.Chairs.Select((x,i)=>x with{Ready=i==Room.Host}).ToArray()});Tell(Sign.Rules);return true;
    }
    public void SetTeam(int seat,int team){if(Stand==Stand.Table&&!Room.Fixed)Seat(seat,c=>c with{Team=Math.Clamp(team,0,1)});}
    public void SetOdds(int seat,double odds){if(Stand==Stand.Table&&!Room.Fixed)Seat(seat,c=>c with{Odds=odds});}
    // The host may show somebody the door or give the studio of somebody who has left to a new player.
    public void Kick(int seat){
        if(seat==Room.Host||visitors.Find(v=>v.Id==Room.Chairs[seat].Id) is not {} v)return;
        barred.Add(v.Print);v.Link.End(new Bye("Хозяин убрал вас из партии."));Drop(v,true);
    }
    public void Free(int seat){if(!Room.Chairs[seat].Here&&seat!=Room.Host)Seat(seat,c=>c with{Free=!c.Free});}

    Entry[] Entries()=>Room.Chairs.Select(c=>new Entry(c.Studio,c.Home,c.Team,c.Odds)).ToArray();
    public string BeginBlock()=>Stand!=Stand.Table?"Партия уже идёт":Room.Fixed?"":World.GatherBlock(Room.Rules,Entries()) is {Length:>0} bad?bad:Room.Chairs.Any(c=>!c.Ready)?"Ждём, пока все нажмут «Готов»":"";
    public bool Begin(int seed=0){
        if(BeginBlock()!="")return false;
        if(!Room.Fixed){
            World=World.Gather(seed>0?seed:RandomNumberGenerator.GetInt32(1,1_000_000),Room.Rules,Entries());var m=World.Match;m.Tag=tag;m.Room=Key;m.Title=Room.Title;m.Nicks=Room.Chairs.Select(c=>c.Nick).ToArray();
            m.Keys=Room.Chairs.Select((c,i)=>i==Room.Host?Person.Print(Me.KeyFor(tag)):visitors.Find(v=>v.Id==c.Id)?.Print??"").ToArray();
        }
        World.Seat=Mine;for(int i=0;i<Room.Chairs.Length;i++)World.Leave(World.Studios[i],!Room.Chairs[i].Here);
        int n=Room.Chairs.Length;Ready=new bool[n];Budget=Enumerable.Repeat((double)Room.Rules.Pause,n).ToArray();spent=0;
        // Time to look around: for the first model or for remembering where the match has stopped.
        Left=Room.Rules.Seconds==0?0:Math.Max(Room.Rules.Seconds,World.Month==0?Room.Rules.Prepare:Remembering);Halted=-1;Waiting=false;
        Stand=Stand.Playing;Show(Room with{Playing=true});var bytes=World.Bytes();var packed=Wire.Squeeze(bytes);
        foreach(var v in visitors)if(v.Id>=0)v.Link.Send(new Whole(packed,Place(v.Id)));
        Beat();Keep(bytes);Tell(Sign.Began);return true;
    }
    // The same people sit down to a new match.
    public void Again(){
        if(Stand!=Stand.Playing)return;
        tag=Fresh();World=null;Halted=-1;int host=Room.Chairs[Room.Host].Id;var stay=Room.Chairs.Where(c=>c.Here).Select(c=>c with{Ready=c.Id==host,Free=false}).ToArray();
        Stand=Stand.Table;Mine=Array.FindIndex(stay,c=>c.Id==host);Show(new(Room.Title,Room.Rules,stay,Mine,password!=""));
        foreach(var v in visitors)if(v.Id>=0)v.Link.Send(new Hello(Room.Title,tag,v.Salt,false));
        Tell(Sign.Changed);
    }

    public override void Poll(double delta){
        delta=Math.Min(delta,1);
        while(callers.TryDequeue(out var tcp))try{
            var v=new Visitor(new(tcp,Wire.Stranger));if(visitors.Count(x=>x.Id<0)>=Strangers)v.Link.End(new Refused("Слишком много желающих, попробуйте чуть позже"));else visitors.Add(v);
        }catch(Exception e) when(e is SocketException or InvalidOperationException or IOException){tcp.Dispose();}
        foreach(var v in visitors.ToArray()){
            while(visitors.Contains(v)&&v.Link.Inbox.TryDequeue(out var m))Take(v,m);
            if(!visitors.Contains(v))continue;
            if(!v.Link.Open)Drop(v,false);
            else if(v.Id<0&&(v.Age+=delta)>(v.Known&&password!=""?Typing:Knocking)){v.Link.End(new Refused("Вход занял слишком много времени"));visitors.Remove(v);}
        }
        if((beat+=delta)>=2){
            beat=0;bool moved=false;var chairs=Room.Chairs.ToArray();
            foreach(var v in visitors){v.Orders=v.Lines=0;int i=v.Id<0?-1:Place(v.Id);if(i>=0&&Math.Abs(chairs[i].Ping-v.Link.Delay)>Math.Max(8,chairs[i].Ping/5)){chairs[i]=chairs[i] with{Ping=v.Link.Delay};moved=true;}}
            if(moved)Show(Room with{Chairs=chairs});
        }
        if(Stand==Stand.Playing&&!World.Over)Run(delta);
    }
    void Take(Visitor v,Message m){
        if(v.Id<0){
            switch(m){
                case Knock k when !v.Known:
                    string theirs=Wire.Clean(k.Version,20);
                    if(k.Protocol!=Wire.Protocol||k.Rules!=Wire.Rules)Away(v,theirs==version?"У вас разные сборки игры. Возьмите у хозяина тот же файл игры.":$"У вас разные версии игры: у хозяина {version}, у вас {theirs}. Нужны одинаковые.");
                    else if(k.Room>=0&&k.Room!=Key)Away(v,"Это приглашение от другой партии. Попросите у хозяина новое.");
                    else{v.Known=true;v.Link.Send(new Hello(Room.Title,tag,v.Salt,password!=""));}
                    break;
                case Login l when v.Known:Enter(v,l);break;
                case Bye:v.Link.Close();visitors.Remove(v);break;
                default:Away(v,"Непонятный ответ");break;
            }
            return;
        }
        int seat=Place(v.Id);if(seat<0)return;
        switch(m){
            case Login l:v.Print=Person.Print(l.Key);break; // the next match has another tag
            case Wish w when Stand==Stand.Table:
                Seat(seat,c=>Room.Fixed?c with{Ready=w.Ready}:c with{Studio=Studio(w.Studio,c.Nick,seat),Home=Home(w.Home),Team=Math.Clamp(w.Team,0,1),Ready=w.Ready});break;
            case Say s when ++v.Lines<=8:Pass(seat,s.Text,s.To);break;
            case Act a when Stand==Stand.Playing:
                if(++v.Orders>Flood){v.Link.End(new Bye("Слишком много приказов сразу."));Drop(v,true);}
                else if(!World.Over)Change(new Done(seat,a.Number,a.Order));
                break;
            case Ready r when Stand==Stand.Playing&&r.Month==World.Month:Ready[seat]=r.On;Beat();break;
            case Halt h when Stand==Stand.Playing:Hold(seat,h.On);break;
            case Lost when Stand==Stand.Playing:v.Orders+=Flood/10;v.Link.Send(new Whole(Wire.Squeeze(World.Bytes()),seat));break;
            case Bye:v.Link.Close();Drop(v,true);break;
        }
    }
    void Away(Visitor v,string why){v.Link.End(new Refused(why));visitors.Remove(v);}
    void Enter(Visitor v,Login l){
        // Those who already play in this match need no password: a guest first asks without one.
        string print=Person.Print(l.Key);bool plays=World!=null&&World.Match.Keys.Contains(print);
        if(password!=""&&!plays&&!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Person.Proof(password,v.Salt)),Encoding.UTF8.GetBytes(l.Proof??""))){
            if(++v.Tries<=5)v.Link.Send(new Hello(Room.Title,tag,v.Salt,true));else Away(v,"Пароль не подходит");return;
        }
        if(barred.Contains(print)){Away(v,"Хозяин закрыл вам вход в эту партию.");return;}
        if(World==null){
            foreach(var old in visitors.Where(o=>o!=v&&o.Id>=0&&o.Print==print).ToArray()){old.Link.End(new Refused("Вы вошли в эту партию ещё раз."));Drop(old,true);}
            if(Room.Chairs.Length>=Room.Rules.Seats){Away(v,"Все места уже заняты.");return;}
            string nick=Nick(l.Nick,-1);int team=Room.Chairs.Count(c=>c.Team==0)>Room.Chairs.Count(c=>c.Team==1)?1:0;
            var chair=new Chair(++ids,nick,Studio(l.Studio,nick,-1),Home(l.Home),team);
            Sit(v,chair.Id,print);Show(Room with{Chairs=[..Room.Chairs,chair]});Tell(Sign.Came,chair.Id,nick);return;
        }
        int seat=Array.IndexOf(World.Match.Keys,print);if(seat<0)seat=Array.FindIndex(Room.Chairs,c=>!c.Here&&(c.Free||!Room.Playing));
        if(seat<0||seat==Room.Host){Away(v,Room.Playing?"Партия уже идёт. Хозяин может отдать вам место игрока, который вышел.":"Все места уже заняты.");return;}
        // The same person again: the old line is dead, only nobody has noticed it yet.
        foreach(var old in visitors.Where(o=>o.Id==Room.Chairs[seat].Id).ToArray()){old.Link.End(new Refused("Вы вошли в эту партию ещё раз."));visitors.Remove(old);}
        string name=Nick(l.Nick,seat);if(World.Match.Keys[seat]!=print||World.Match.Nicks[seat]!=name)Change(new Given(seat,name,print));
        if(Room.Playing&&World.Studios[seat].Away)Change(new Gone(seat,false));
        Sit(v,Room.Chairs[seat].Id,print);Seat(seat,c=>c with{Nick=name,Here=true,Free=false});
        if(Room.Playing){v.Link.Send(new Whole(Wire.Squeeze(World.Bytes()),seat));if(Waiting)Wait();else Beat();}
        Tell(Sign.Back,v.Id,name);
    }
    static void Sit(Visitor v,int chair,string print){v.Id=chair;v.Print=print;v.Link.Limit=Wire.Small;v.Link.Send(new Welcome(chair));}
    // Somebody is gone. Those who say goodbye are not waited for.
    void Drop(Visitor v,bool polite){
        visitors.Remove(v);if(v.Id<0)return;int seat=Place(v.Id);if(seat<0)return;var c=Room.Chairs[seat];
        if(Stand==Stand.Table&&!Room.Fixed)Show(Room with{Chairs=Room.Chairs.Where((_,i)=>i!=seat).ToArray()});
        else{
            Seat(seat,x=>x with{Here=false,Ready=false,Ping=0});
            if(Stand==Stand.Playing&&!World.Over&&!World.Studios[seat].Closed){
                if(Room.Rules.Absent==Absent.Wait&&!polite){Rest=Patience;Wait();}
                else{Change(new Gone(seat,true));if(Halted==seat)Go();}
            }
        }
        Tell(Sign.Left,c.Id,c.Nick);
    }
    void Pass(int seat,string text,int to){
        text=Wire.Clean(text,TextLimit);if(text=="")return;var from=Room.Chairs[seat];var line=new Said(from.Id,to,from.Nick,text);
        bool Reads(int i)=>i==seat||to==Everybody||(to==Team?Mates(seat,i):Room.Chairs[i].Id==to);
        foreach(var v in visitors)if(v.Id>=0&&Reads(Place(v.Id)))v.Link.Send(line);
        if(Reads(Mine))Hear(line);
    }

    // The match.
    bool Change(Message m){bool done=Apply(World,m);if(Room.Playing)Send(m);if(m is Gone or Given)Tell(Sign.Given);return done;}
    void Beat()=>Send(new Clock(Left,Halted,Waiting,Rest,Ready,Budget));
    void Run(double delta){
        if(Halted>=0){
            Rest-=delta;if(!Waiting)Budget[Halted]=Math.Max(0,Rest);if(Rest>0)return;
            if(Waiting)Give();else Go();return;
        }
        spent+=delta;if(Room.Rules.Seconds>0)Left=Math.Max(0,Left-delta);
        if(Room.Rules.Seconds>0&&Left<=0||spent>=Shortest&&!Enumerable.Range(0,Room.Chairs.Length).Any(Busy))Turn();
    }
    void Turn(){
        World.Step();var bytes=World.Bytes();Send(new Tick(World.Month,World.Print(bytes),World.Pulse()));
        Array.Clear(Ready);Left=Room.Rules.Seconds;spent=0;Beat();Announce();Keep(bytes);
        Tell(Sign.Month);if(World.Over)Tell(Sign.Over);
    }
    void Hold(int seat,bool on){
        if(on){if(Halted>=0||Budget[seat]<1||World.Over)return;Halted=seat;Waiting=false;Rest=Budget[seat];Beat();Tell(Sign.Halted,Room.Chairs[seat].Id);}
        else if(Halted>=0&&(Halted==seat||seat==Room.Host)){if(Waiting)Give();else Go();}
    }
    // Those who have lost the connection and whose studios nobody runs yet.
    int[] Missing()=>Enumerable.Range(0,Room.Chairs.Length).Where(i=>!Room.Chairs[i].Here&&!World.Studios[i].Away&&!World.Studios[i].Closed).ToArray();
    void Wait(){if(Missing() is not {Length:>0} who){Go();return;}bool fresh=!Waiting;Halted=who[0];Waiting=true;Beat();if(fresh)Tell(Sign.Halted,Room.Chairs[Halted].Id);}
    void Give(){foreach(int i in Missing())Change(new Gone(i,true));Go();}
    void Go(){Halted=-1;Waiting=false;Rest=0;Beat();Tell(Sign.Resumed);}

    public override bool Do(Order order)=>Stand==Stand.Playing&&!World.Over&&Known(order)&&Change(new Done(Mine,0,order));
    static bool Known(Order o)=>o!=null&&Orders.Known(o.Do);
    public override void Wish(string studio,string home,int team,bool ready){if(Stand==Stand.Table&&!Room.Fixed)Seat(Mine,c=>c with{Studio=Studio(studio,c.Nick,Mine),Home=Home(home),Team=Math.Clamp(team,0,1)});}
    public override void SetReady(bool on){if(Stand!=Stand.Playing)return;Ready[Mine]=on;Beat();}
    public override void Halt(bool on){if(Stand==Stand.Playing)Hold(Mine,on);}
    public override void Say(string text,int to=Everybody)=>Pass(Mine,text,to);
    // Ends the match for everybody. The copies stay.
    public override void Dispose(){
        if(Stand==Stand.Closed)return;
        Stand=Stand.Closed;stop.Cancel();door.Stop();beacon.Dispose();
        foreach(var v in visitors)v.Link.End(v.Id<0?new Refused("Хозяин закрыл партию."):new Bye("Хозяин закрыл партию."));
        try{Task.WaitAll(visitors.Select(v=>v.Link.Sent).ToArray(),700);}catch(AggregateException){}
        while(callers.TryDequeue(out var c))c.Dispose();visitors.Clear();base.Dispose();
    }
}
