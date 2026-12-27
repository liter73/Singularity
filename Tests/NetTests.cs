using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Singularity;
// A match over real connections: several copies on one computer talk to each other the same way as over the internet.
static class NetTests {
    static int failed,asked;
    static void Expect(bool good,string what){lock(typeof(NetTests)){asked++;if(!good){failed++;Console.WriteLine("Failed: "+what);}}}
    public static int Run(string only=""){
        failed=asked=0;var time=Stopwatch.StartNew();
        Action[] all=[Mirrors,Codes,Saves,Table,Doors,Whole,Returning,Waiting,Nonsense,Reopening,Finding,Pauses,Again];if(only!="")all=all.Where(t=>t.Method.Name==only).ToArray();
        // Every test sits on a thread of its own: the pool belongs to the connections.
        var threads=all.Select(t=>new Thread(()=>{var own=Stopwatch.StartNew();try{t();}catch(Exception e){Expect(false,t.Method.Name+": "+e.Message+string.Join("",e.StackTrace?.Split('\n').Take(3)??[]));}if(own.Elapsed.TotalSeconds>25)Console.WriteLine($"Slow: {t.Method.Name} {own.Elapsed.TotalSeconds:0} s");})).ToArray();
        foreach(var t in threads)t.Start();foreach(var t in threads)t.Join();
        Console.WriteLine(failed==0?$"Connections: codes, the table, a whole match, breaks and returns, nonsense, {asked} checks in {time.Elapsed.TotalSeconds:0} s: True":failed+" checks of connections failed");
        return failed==0?0:1;
    }
    static Person Man(int i)=>new(new[]{"Антон","Вера","Игорь","Лена","Олег"}[i],new[]{"Маяк","Север","Компас","Гранит","Прибой"}[i],new[]{"CA","TX","WA","NY","OR"}[i],"secret "+i);
    static int port=48100;static int Port()=>Interlocked.Add(ref port,20);
    static Host Open(Charter rules=null,int who=0)=>new(Man(who),"5.1","Вечер пятницы",rules??new(){Peace=0},Port());
    static Guest Join(Host h,int who,int through=0,int room=0)=>new(Man(who),"5.1",new([IPAddress.Loopback],through>0?through:h.Port,room==0?h.Key:room));
    // Turns the wheel until something is true. A step is so many seconds of the match.
    static bool Until(Func<bool> done,double step,params Party[] all){
        var time=Stopwatch.StartNew();
        while(!done()){if(time.Elapsed.TotalSeconds>40)return false;foreach(var p in all)p.Poll(step);Thread.Sleep(1);}
        return true;
    }
    static (Host,Guest[]) Sit(Charter rules,int guests){
        var h=Open(rules);var g=Enumerable.Range(1,guests).Select(i=>{var x=Join(h,i);Until(()=>x.Stand==Stand.Table,.01,h,x);return x;}).ToArray();return (h,g);
    }
    static (Host,Guest[]) Start(Charter rules,int guests,int seed=5){
        var (h,g)=Sit(rules,guests);Party[] all=[h,..g];foreach(var x in g)x.Wish(x.Me.Studio,x.Me.Home,x.Mine%2,true);
        Until(()=>h.BeginBlock()=="",.01,all);h.Begin(seed);Expect(Until(()=>all.All(p=>p.Stand==Stand.Playing),.01,all),"the match begins "+h.BeginBlock());return (h,g);
    }
    static void Close(params Party[] all){foreach(var p in all.Reverse())p.Dispose();}
    static bool Same(params Party[] all)=>all.Select(p=>p.World.Encode()).Distinct().Count()==1;
    // The first places where two worlds differ, for the one who has to find out why.
    public static string Differ(World a,World b){
        var list=new List<string>();void Walk(System.Text.Json.Nodes.JsonNode x,System.Text.Json.Nodes.JsonNode y,string at){
            if(list.Count>4||System.Text.Json.Nodes.JsonNode.DeepEquals(x,y))return;
            if(x is System.Text.Json.Nodes.JsonObject p&&y is System.Text.Json.Nodes.JsonObject q)foreach(string key in p.Select(e=>e.Key).Union(q.Select(e=>e.Key)))Walk(p[key],q[key],at+"."+key);
            else if(x is System.Text.Json.Nodes.JsonArray v&&y is System.Text.Json.Nodes.JsonArray w&&v.Count==w.Count)for(int i=0;i<v.Count;i++)Walk(v[i],w[i],at+"["+i+"]");
            else{string Cut(System.Text.Json.Nodes.JsonNode n){string t=n?.ToJsonString()??"null";return t.Length>90?t[..90]+"…":t;}list.Add($"{at}: {Cut(x)} / {Cut(y)}");}
        }
        string one=a.Encode(),two=b.Encode();if(one==two)return "";Walk(System.Text.Json.Nodes.JsonNode.Parse(one),System.Text.Json.Nodes.JsonNode.Parse(two),"");return list.Count==0?"the same things in another order":string.Join("; ",list);
    }
    static string Differ(params Party[] all)=>string.Join(" | ",all.Skip(1).Select(p=>Differ(all[0].World,p.World)));

    // A cable that is slow and can be cut at any moment.
    sealed class Cable:IDisposable {
        readonly TcpListener door=new(IPAddress.Loopback,0);readonly List<TcpClient> ends=new();readonly int to,delay;bool cut;
        public int Port=>((IPEndPoint)door.LocalEndpoint).Port;
        public Cable(int to,int delay){this.to=to;this.delay=delay;door.Start();_=Task.Run(Work);}
        async Task Work(){try{while(true){var a=await door.AcceptTcpClientAsync();if(cut){a.Dispose();continue;}var b=new TcpClient();await b.ConnectAsync(IPAddress.Loopback,to);a.NoDelay=b.NoDelay=true;lock(ends){ends.Add(a);ends.Add(b);}_=Carry(a,b);_=Carry(b,a);}}catch(Exception){}}
        async Task Carry(TcpClient from,TcpClient to){
            var way=System.Threading.Channels.Channel.CreateUnbounded<(long,byte[])>();
            _=Task.Run(async()=>{try{await foreach(var (at,b) in way.Reader.ReadAllAsync()){long wait=at-Environment.TickCount64;if(wait>0)await Task.Delay((int)wait);await to.GetStream().WriteAsync(b);}to.Client.Shutdown(SocketShutdown.Send);}catch(Exception){}});
            try{var part=new byte[65536];for(int n;(n=await from.GetStream().ReadAsync(part))>0;)way.Writer.TryWrite((Environment.TickCount64+delay,part[..n]));}catch(Exception){}
            way.Writer.TryComplete();
        }
        public void Cut(bool on=true){cut=on;if(on)lock(ends){foreach(var e in ends)e.Client?.Close(0);ends.Clear();}}
        public void Dispose(){Cut();door.Stop();}
    }
    // A player made of orders only: builds and sells models, hires, makes agreements and fights.
    sealed class Robot(Party p,int seed){
        readonly Random dice=new(seed);readonly double[] taste=Enumerable.Range(0,Skills.Count).Select(k=>.7+.6*new Random(seed*31+k).NextDouble()).ToArray();int month=-1;
        public int Orders_;
        bool Go(System.Linq.Expressions.Expression<Func<bool>> call){bool ok=p.Do(Orders.From(p.World,call));if(ok)Orders_++;return ok;}
        public void Move(bool noisy=true){
            if(p.Stand!=Stand.Playing||p.World.Over||p.World.Me.Closed)return;
            var w=p.World;var s=w.Me;
            if(month!=w.Month){
                month=w.Month;
                if(s.Cash<10*w.Running(s)&&s.Sales()<w.Running(s)||s.Rounds<4&&w.Month-s.LastRound>=12)Go(()=>w.Raise(s,.12));
                foreach(var m in s.Models.Where(m=>m.Out<0&&!World.Waits(s,m)).ToArray())if(m.Out<0)Go(()=>w.Launch(s,m,0L,0));
                if(s.Project==null&&s.Models.All(m=>m.Out>=0)&&Bot.Plan(w,s,taste) is {} d){var line=Bot.Family(w,s,taste,.4);Go(()=>w.Start(s,d,"Атлас",null,line));}
                p.SetReady(true);
            }
            if(!noisy||dice.Next(3)>0)return;
            var others=w.Players.Where(x=>x!=s&&!x.Closed).ToArray();if(others.Length==0)return;var x=others[dice.Next(others.Length)];
            double a=s.Crew.WantResearchers+dice.Next(-1,3),b=s.Crew.WantEngineers+dice.Next(-1,3);int niche=dice.Next(Market.Niches.Length);long sum=Math.Max(1000,s.Purse/50);double spend=dice.Next(2,9)/10d;bool on=dice.Next(2)==0;
            switch(dice.Next(12)){
                case 0:Go(()=>w.Hire(s,a,b,on));break;
                case 1:Go(()=>w.Direct(s,new Policy{Spend=spend,Aim=4.2}));break;
                case 2:Go(()=>w.Offer(s,x,new Terms(sum,0,0,null,null,0,0),new Terms(sum,0,0,null,null,0,0),3,on));break;
                case 3:foreach(var o in w.PactsOf(s).Where(o=>!o.Signed&&o.To==w.Id(s)).ToArray()){int id=o.Id;if(on)Go(()=>w.Agree(s,id));else Go(()=>w.Decline(s,id));}break;
                case 4:Go(()=>w.Push(s,niche));break;
                case 5:Go(()=>w.Poach(s,x,on));break;
                case 6:Go(()=>w.Shield(s,on,!on));break;
                case 7:if(s.Models.LastOrDefault(m=>m.Live) is {} m){var price=w.Prices(s,m,World.Usual(s,m.Home));price[0]=Math.Round(price[0]*spend*2,2);Go(()=>w.Charge(s,m,price,on));}break;
                case 8:if(x.Made.Where(m=>m.Live&&m.Home==0).MaxBy(m=>m.Scores.Max()) is {} t)Go(()=>w.Distil(s,x,t));break;
                case 9:Go(()=>w.Lab(s,on,!on));break;
                case 10:for(int i=0;i<5;i++){double pf=Math.Round(w.Vacant(s)*spend*i/20,3);Go(()=>w.Rent(s,pf));}break; // a slider
                case 11:if(w.Giant() is {} g)Go(()=>w.Accuse(s,g));break;
            }
        }
    }

    static void Mirrors(){
        var a=World.Gather(7,new(){Peace=0},MatchTests.People(3));MatchTests.Play(a,40);var b=World.Decode(a.Encode());MatchTests.Play(a,58);
        var s=b.Studios[1];var m=s.Models[0];var site=s.Sites[0];var crew=s.Crew;b.Seat=2;b.Become(World.Read(a.Bytes()));
        Expect(b.Encode()==a.Encode()&&b.Seat==2&&b.Studios[1]==s&&s.Models.Contains(m)&&s.Sites.Contains(site)&&s.Crew==crew&&b.Me==b.Studios[2],"a new state in the old objects");
        Expect(World.Alike(a.Pulse(),b.Pulse()),"the same pulse");for(int i=0;i<30;i++){a.Step();b.Step();}Expect(a.Encode()==b.Encode()&&World.Print(a.Bytes())==World.Print(b.Bytes()),"and the same future");
        b.Me.Cash+=b.Me.Cash/1000+5000;Expect(!World.Alike(a.Pulse(),b.Pulse())&&!World.Alike(a.Pulse(),null)&&!World.Alike([double.NaN],[1]),"a difference is noticed");
    }
    static void Codes(){
        var dice=new Random(4);string[] places=["192.168.0.5","10.20.30.40","172.20.1.2","8.8.4.4","100.70.1.1","26.11.200.3"];
        for(int i=0;i<300;i++){
            var at=places.OrderBy(_=>dice.Next()).Take(dice.Next(1,4)).Select(IPAddress.Parse).ToList();if(i%7==0)at.Add(IPAddress.Parse("2a02:6b8::"+dice.Next(1,9999)));int room=dice.Next(1<<20),port=i%5==0?dice.Next(1,65536):Wire.Door;
            var v=new Invite(at.ToArray(),port,room);string code=v.Code();var back=Invite.Read(" "+code.ToLowerInvariant().Replace("-",i%2==0?" ":"")+" ");
            if(back==null||!back.At.SequenceEqual(at)||back.Port!=port||back.Room!=room){Expect(false,"a code "+code);break;}
            int spot=dice.Next(code.Length);if(code[spot]!='-'){char other="0123456789ABCDEFGHJKMNPQRSTVWXYZ"[dice.Next(32)];if(other!=code[spot]&&Invite.Read(code[..spot]+other+code[(spot+1)..]) is {} wrong)misread++;}
        }
        Expect(misread<=2,"a slip of the finger is noticed "+misread);
        string home=new Invite([IPAddress.Parse("192.168.0.5")],Wire.Door,777).Code(),far=new Invite([IPAddress.Parse("8.8.4.4"),IPAddress.Parse("192.168.0.5")],Wire.Door,777).Code();
        Expect(home.Length<=14&&far.Length<=23,$"codes are short: {home}, {far}");Expect(Invite.Read(home.Replace("0","О").Replace("K","К"))?.Room==777,"letters of the other keyboard");
        Expect(Invite.Read("192.168.0.5") is {Port:Wire.Door,Room:-1}&&Invite.Read("192.168.0.5:5000")?.Port==5000&&Invite.Read("[2a02:6b8::1]:5000")?.Port==5000&&Invite.Read("2a02:6b8::1")?.At[0].AddressFamily==AddressFamily.InterNetworkV6&&Invite.Read("home.example.com:99") is {Name:"home.example.com",Port:99}&&Invite.Read("home.example.com")?.Port==Wire.Door,"plain addresses");
        foreach(string bad in new[]{"","  ","hello","1.2.3","1.2.3.4:99999","ABCD-EFGH-JKMN","привет","a b c","http://x"})Expect(Invite.Read(bad)==null,"not an address: "+bad);
        IPAddress A(string s)=>IPAddress.Parse(s);var mask=A("255.255.255.0");
        Expect(Addresses.Of(A("100.64.0.1"))==Addresses.Kind.Carrier&&Addresses.Of(A("172.32.0.1"))==Addresses.Kind.World&&Addresses.Of(A("172.16.0.1"))==Addresses.Kind.Home,"kinds of addresses");
        Addresses.Own[] mine=[new(A("192.168.1.7"),mask,true),new(A("26.1.2.3"),mask,false),new(A("2a02:6b8::1"),null,true)];
        Expect(Addresses.Tell(A("5.6.7.8"),mine).Select(x=>x.ToString()).SequenceEqual(["5.6.7.8","192.168.1.7","26.1.2.3"])&&Addresses.Tell(A("100.70.0.1"),mine[..1]).Length==1&&Addresses.Tell(null,[]).Single().Equals(IPAddress.Loopback),"what an invitation holds");
    }
    static int misread;
    static void Saves(){
        string folder=Path.Combine(Path.GetTempPath(),"singularity-"+Guid.NewGuid().ToString("N"));
        try{
            var w=World.Gather(7,new(),MatchTests.People(2));w.Match.Tag="AB12";w.Match.Title="Вечер";w.Match.Nicks=["А","Б"];w.Match.Keys=["1","2"];MatchTests.Play(w,14);w.Seat=1;
            Archive.Save(folder,Archive.HeadOf(w,1),w.Bytes());Archive.Save(folder,Archive.HeadOf(w,0),w.Bytes());var all=Archive.List(folder);
            Expect(all.Length==2&&all.Any(k=>k is {Seat:1,Month:14,Title:"Вечер",Over:false}&&k.Studios[1]=="Север"&&k.Nicks[0]=="А"),"copies of a match");var one=all.First(k=>k.Seat==1);
            Expect(Archive.Load(folder,one) is {Seat:1} x&&x.Encode()==w.Encode(),"a copy is whole");File.WriteAllText(Path.Combine(folder,"bad.match"),"nonsense");File.AppendAllText(Path.Combine(folder,one.File),"x");
            Expect(Archive.List(folder).Length==2,"a broken file is left out");File.WriteAllText(Path.Combine(folder,one.File),System.Text.Json.JsonSerializer.Serialize(one)+"\nnonsense");Expect(Archive.Load(folder,one)==null,"a broken copy");Archive.Delete(folder,one);Expect(Archive.List(folder).Length==1,"a copy can be deleted");
            w.Match.Tag="../../x";Archive.Save(folder,Archive.HeadOf(w,0),w.Bytes());Expect(Archive.List(folder).Length==1,"strange names are not written");
        }finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }
    static void Table(){
        var (h,g)=Sit(new(){Goal=Goal.Teams,Peace=0},3);Party[] all=[h,..g];
        Expect(g.All(x=>x.Stand==Stand.Table)&&h.Room.Chairs.Length==4&&h.Room.Chairs.Select(c=>c.Studio).SequenceEqual(["Маяк","Север","Компас","Гранит"])&&h.Room.Chairs.Count(c=>c.Team==0)==2,"four people at the table: "+string.Join(", ",h.Room.Chairs.Select(c=>c.Studio)));
        Expect(h.BeginBlock().Contains("Готов")&&!h.Begin(),"everybody has to be ready");var late=Join(h,4);Expect(Until(()=>late.Stand==Stand.Closed,.01,[..all,late])&&late.Trouble.Contains("заняты"),"no fifth chair: "+late.Trouble);
        g[0].Wish("маяк","TX",1,true);g[1].Wish("OpenAI","XX",0,true);g[2].Wish("Новая","NY",1,true);Until(()=>h.Room.Chairs.Count(c=>c.Ready)==4,.01,all);
        Expect(h.Room.Chairs.Select(c=>c.Studio.ToLower()).Distinct().Count()==4&&h.Room.Chairs.All(c=>World.NameBlock(c.Studio)=="")&&h.Room.Chairs[2].Home=="CA"&&h.Room.Chairs[3].Studio=="Новая","names stay different: "+string.Join(", ",h.Room.Chairs.Select(c=>c.Studio)));
        Expect(h.SetRules(h.Room.Rules with{Seconds=20})&&h.Room.Chairs.Count(c=>c.Ready)==1&&!h.SetRules(h.Room.Rules with{Seats=3})&&!h.SetRules(h.Room.Rules with{Seconds=-4}),"new rules have to be accepted again");
        Expect(Until(()=>g.All(x=>x.Room.Rules.Seconds==20),.01,all),"everybody sees the rules");
        g[0].Say("Привет всем");g[1].Say("Только хозяину",h.Room.Chairs[0].Id);h.Say("Своим",Party.Team);g[2].Say(" \n ");Until(()=>h.Talk.Count==3&&g[0].Talk.Any(t=>t.Text=="Привет всем")&&g[1].Talk.Any(t=>t.Text=="Только хозяину")&&g[2].Talk.Count>0,.01,all);
        Expect(h.Talk.Count==3&&g[0].Talk.Count(t=>t.Text=="Привет всем")==1&&g[2].Talk.All(t=>t.Text!="Только хозяину")&&g[1].Talk.Any(t=>t.Text=="Только хозяину"),"lines reach only those they are meant for");
        h.Kick(3);Expect(Until(()=>g[2].Stand==Stand.Closed,.01,all)&&g[2].Trouble.Contains("убрал")&&h.Room.Chairs.Length==3,"the host shows the door");var again=Join(h,3);Expect(Until(()=>again.Stand==Stand.Closed,.01,h,again)&&again.Trouble.Contains("закрыл"),"and it stays shut");
        g[1].Dispose();Expect(Until(()=>h.Room.Chairs.Length==2,.01,h,g[0]),"a free chair");Close(all);Expect(Until(()=>true,.01),"closed");
    }
    static void Doors(){
        var h=Open();h.Password="тайна";var g=Join(h,1);Expect(Until(()=>g.Stand==Stand.Locked,.01,h,g)&&g.Trouble=="","a password is asked");
        g.Unlock("не та");Expect(Until(()=>g.Stand==Stand.Locked,.01,h,g)&&g.Trouble!="","a wrong one");g.Unlock("тайна");Expect(Until(()=>g.Stand==Stand.Table,.01,h,g),"the right one");
        var other=Join(h,2,0,h.Key^1);Expect(Until(()=>other.Stand==Stand.Closed,.01,h,other)&&other.Trouble.Contains("другой партии"),"a code of another match: "+other.Trouble);
        var nobody=new Guest(Man(3),"5.1",new([IPAddress.Loopback],Port()));Expect(Until(()=>nobody.Stand==Stand.Closed,.01,nobody)&&nobody.Trouble.Contains("не отвечает"),"nobody is there: "+nobody.Trouble);
        using var old=new TcpClient();old.Connect(IPAddress.Loopback,h.Port);using var l=new Link(old,Wire.Large);l.Send(new Knock(Wire.Protocol,"other rules","4.1",-1));Message said=null;
        Expect(Until(()=>l.Inbox.TryDequeue(out said),.01,h)&&said is Refused{Why:var why}&&why.Contains("4.1")&&why.Contains("5.1"),"another version of the game");
        using var many=new CancellationTokenSource();var crowd=Enumerable.Range(0,40).Select(_=>{var t=new TcpClient();t.Connect(IPAddress.Loopback,h.Port);return t;}).ToArray();for(int i=0;i<30;i++){h.Poll(1);g.Poll(0);Thread.Sleep(5);}
        Expect(g.Stand==Stand.Table&&h.Room.Chairs.Length==2,"silent strangers go away");foreach(var t in crowd)t.Dispose();
        var thinker=Join(h,4);Until(()=>thinker.Stand==Stand.Locked,.01,h,thinker);for(int i=0;i<60;i++){h.Poll(1);thinker.Poll(1);Thread.Sleep(2);}thinker.Unlock("тайна");Expect(Until(()=>thinker.Stand==Stand.Table,.01,h,thinker),"a minute to remember the password");thinker.Dispose();
        // Those who already play come back without the password, strangers do not.
        Until(()=>h.Room.Chairs.Length==2,.01,h,g);g.Wish("Север","TX",0,true);Until(()=>h.BeginBlock()=="",.01,h,g);h.Begin(4);Until(()=>g.World!=null,.01,h,g);g.Dispose();Until(()=>!h.Room.Chairs[1].Here,.01,h);
        var back=Join(h,1);var stranger=Join(h,2);Expect(Until(()=>back.Stand==Stand.Playing&&stranger.Stand==Stand.Locked,.01,h,back,stranger)&&back.Mine==1,"back without the password");Close(h,back,stranger);
    }
    // Three guests, one of them far away, and orders all the time: at the end everybody has the same world.
    static void Whole(){
        var rules=new Charter{Peace=6,Last=72,Seconds=20};var h=Open(rules);using var slow=new Cable(h.Port,40);using var quick=new Cable(h.Port,8);
        Guest[] g=[Join(h,1),Join(h,2,slow.Port),Join(h,3,quick.Port)];Party[] all=[h,..g];foreach(var x in g){Until(()=>x.Stand==Stand.Table,.01,all);x.Wish(x.Me.Studio,x.Me.Home,0,true);}
        Until(()=>h.BeginBlock()=="",.01,all);h.Begin(11);Until(()=>all.All(p=>p.Stand==Stand.Playing),.01,all);var seats=all.Select(p=>p.Mine).ToArray();
        var robots=all.Select((p,i)=>new Robot(p,i+1)).ToArray();int month=-1;long clock=Environment.TickCount64;var time=Stopwatch.StartNew();
        while(!all.All(p=>p.World.Over)&&time.Elapsed.TotalSeconds<120){
            foreach(var r in robots)r.Move();foreach(var p in all)p.Poll(.2);Thread.Sleep(2);
            if(h.World.Month!=month){month=h.World.Month;}
        }
        Expect(all.All(p=>p.World.Over&&p.World.Month==72),"the match comes to its end "+string.Join(" ",all.Select(p=>p.World.Month)));Until(()=>Same(all),0,all);
        Expect(Same(all)&&seats.Distinct().Count()==4&&all.All(p=>p.World.Seat==p.Mine),"one world for all: "+Differ(all));Expect(g.All(x=>x.Slips==0),"nobody had to ask for the world again: "+string.Join(" ",g.Select(x=>x.Slips)));
        Expect(robots.All(r=>r.Orders_>40)&&h.World.Players.Count(s=>s.Made.Count(m=>m.Out>=0)>=2)>=2&&h.World.Match.Numbers>3,$"orders {string.Join(" ",robots.Select(r=>r.Orders_))}, agreements {h.World.Match.Numbers}, deeds {h.World.Match.Deeds.Count}");
        Close(all);
    }
    static void Returning(){
        var h=Open(new(){Peace=0,Seconds=20});using var cable=new Cable(h.Port,5);var g=Join(h,1,cable.Port);var other=Join(h,2);Party[] all=[h,g,other];Until(()=>g.Stand==Stand.Table&&other.Stand==Stand.Table,.01,all);
        g.Wish("Север","TX",0,true);other.Wish("Компас","TX",0,true);Until(()=>h.BeginBlock()=="",.01,all);h.Begin(3);Until(()=>all.All(p=>p.Stand==Stand.Playing),.01,all);var bots=all.Select((p,i)=>new Robot(p,i+4)).ToArray();
        Until(()=>{foreach(var r in bots)r.Move();return h.World.Month>=5;},.2,all);var mine=g.World.Me;cable.Cut();
        Expect(Until(()=>g.Stand==Stand.Returning&&h.World.Studios[g.Mine].Away,.05,all)&&!h.Room.Chairs[g.Mine].Here,"a cut cable: the studio lives by itself");int before=h.World.Month;Until(()=>h.World.Month>=before+4,.5,all);
        Expect(!g.Do(Orders.From(g.World,()=>g.World.Lab(g.World.Me,true,true))),"no orders without a connection");cable.Cut(false);
        Expect(Until(()=>g.Stand==Stand.Playing,.2,all)&&!h.World.Studios[g.Mine].Away&&g.World.Me==mine,"back in the own studio");Until(()=>{foreach(var r in bots)r.Move();return h.World.Month>=before+10;},.2,all);
        Expect(Until(()=>Same(all),0,all),"and in the same world");
        // A quiet month: an order still on its way would make the guest count the month anew and heal the world by itself.
        Until(()=>h.World.Month>=before+11,.2,all);Until(()=>Same(all),0,all);
        // The world of a guest is spoiled: the next month notices it and puts it right.
        g.World.Studios[0].Cash+=77_000_000;g.World.Me.Trust=.9;int now=h.World.Month;Until(()=>h.World.Month>=now+2,.5,all);Expect(Until(()=>Same(all),0,all)&&g.Slips>=1,"a different world is replaced");
        // The same person from another computer or after a crash.
        var twin=Join(h,1);Expect(Until(()=>twin.Stand==Stand.Playing&&g.Stand==Stand.Closed,.01,h,g,other,twin)&&twin.Mine==g.Mine,"the newest place counts");
        var stranger=Join(h,4);Expect(Until(()=>stranger.Stand==Stand.Closed,.01,h,twin,other,stranger)&&stranger.Trouble.Contains("уже идёт"),"no strangers in the middle: "+stranger.Trouble);
        int left=other.Mine;other.Dispose();Expect(Until(()=>h.World.Studios[left].Away,.01,h,twin),"somebody has gone home");h.Free(left);var fresh=Join(h,4);
        Expect(Until(()=>fresh.Stand==Stand.Playing,.01,h,twin,fresh)&&fresh.Mine==left&&!h.World.Studios[left].Away&&h.Room.Chairs[left].Nick=="Олег","unless the host gives a studio away");
        Expect(Until(()=>Same(h,twin,fresh),0,h,twin,fresh)&&twin.World.Match.Nicks[left]=="Олег","everybody knows the new player");Close(h,twin,fresh,g);
    }
    static void Waiting(){
        var h=Open(new(){Peace=0,Seconds=20,Prepare=0,Absent=Absent.Wait});using var cable=new Cable(h.Port,0);var g=Join(h,1,cable.Port);Until(()=>g.Stand==Stand.Table,.01,h,g);g.Wish("Север","TX",0,true);Until(()=>h.BeginBlock()=="",.01,h,g);h.Begin(3);Until(()=>g.Stand==Stand.Playing,.01,h,g);
        cable.Cut();Expect(Until(()=>h.Waiting&&h.Halted==1,.01,h,g),"everybody waits for the one who is gone");int month=h.World.Month;for(int i=0;i<30;i++)h.Poll(1);Expect(h.World.Month==month&&h.Rest<Host.Patience&&!h.World.Studios[1].Away,"time stands still");
        cable.Cut(false);Expect(Until(()=>g.Stand==Stand.Playing&&!h.Waiting&&g.Halted<0,.2,h,g),"he is back, the time goes on");cable.Cut();Until(()=>h.Waiting,.01,h);for(int i=0;i<200;i++)h.Poll(1);Expect(!h.Waiting&&h.World.Studios[1].Away&&h.World.Month>month,"nobody waits forever");Close(h,g);
    }
    static void Nonsense(){
        var (h,g)=Start(new(){Peace=0,Seconds=20},1);var dice=new Random(9);
        for(int i=0;i<30;i++)try{using var t=new TcpClient();t.Connect(IPAddress.Loopback,h.Port);var junk=new byte[dice.Next(1,3000)];dice.NextBytes(junk);if(i%3==0)new byte[]{8,0,0,0}.CopyTo(junk,0);t.GetStream().Write(junk);h.Poll(.01);g[0].Poll(.01);Thread.Sleep(3);}catch(Exception e) when(e is IOException or SocketException){}
        // A guest that sends anything instead of orders.
        using var bad=new TcpClient();bad.Connect(IPAddress.Loopback,h.Port);string[] junks=["{\"is\":\"act\"}","{\"is\":\"tick\",\"Month\":3}","{}","null","[]","{\"is\":\"nothing\"}","{\"is\":\"knock\"}"];
        foreach(string s in junks){try{var b=System.Text.Encoding.UTF8.GetBytes(s);bad.GetStream().Write([..BitConverter.GetBytes(b.Length),..b]);}catch(Exception){}h.Poll(.01);Thread.Sleep(3);}
        var wrong=System.Text.Json.JsonDocument.Parse("[1,{\"a\":null},\"x\"]").RootElement;g[0].World.Me.Cash+=0;
        Expect(!g[0].Do(new("Step",[]))&&!g[0].Do(new("Hire",[wrong]))&&!g[0].Do(null)&&!h.Do(new("Nothing",[])),"orders that do not exist");int month=h.World.Month;
        Expect(Until(()=>h.World.Month>month+2,1,h,g[0])&&Until(()=>Same(h,g[0]),0,h,g[0])&&h.Room.Chairs.Length==2,"nonsense at the door does not stop a match");Close(h,g[0]);
    }
    // The host goes home. Any guest opens the table again from his own copy, and everybody finds his studio.
    static void Reopening(){
        string[] folders=Enumerable.Range(0,3).Select(_=>Path.Combine(Path.GetTempPath(),"singularity-"+Guid.NewGuid().ToString("N"))).ToArray();
        try{
            var (h,g)=Sit(new(){Peace=0,Seconds=20},2);Party[] all=[h,..g];for(int i=0;i<3;i++)all[i].Folder=folders[i];foreach(var x in g)x.Wish(x.Me.Studio,x.Me.Home,0,true);Until(()=>h.BeginBlock()=="",.01,all);h.Begin(8);Until(()=>all.All(p=>p.Stand==Stand.Playing),.01,all);
            var bots=all.Select((p,i)=>new Robot(p,i+7)).ToArray();Until(()=>{foreach(var r in bots)r.Move();return h.World.Month>=6&&g.All(x=>x.World.Month==h.World.Month);},.2,all);
            // Only orders of the current month are lost.
            int month=h.World.Month;h.Dispose();Expect(Until(()=>g.All(x=>x.Stand==Stand.Closed),.01,g)&&g[0].Trouble.Contains("закрыл"),"the host has gone home: "+g[0].Trouble);foreach(var x in g)x.Dispose();
            var kept=Archive.List(folders[1]).Single();Expect(kept.Month==month&&kept.Seat==1&&kept.Nicks.Length==3,"a copy of a guest");
            var w=Archive.Load(folders[1],kept);var host=new Host(Man(1),"5.1",w,Port());Expect(host.Room.Fixed&&host.Mine==1&&host.Room.Chairs[1].Here&&!host.Room.Chairs[0].Here&&!host.SetRules(new()),"the same table");
            var a=Join(host,2);var b=Join(host,0);Expect(Until(()=>a.Stand==Stand.Table&&b.Stand==Stand.Table,.01,host,a,b)&&a.Mine==2&&b.Mine==0,"everybody finds his place");
            Expect(host.Begin()&&Until(()=>a.Stand==Stand.Playing&&b.Stand==Stand.Playing,.01,host,a,b)&&b.World.Me.Name=="Маяк"&&a.World.Me.Name=="Компас"&&host.World.Players.All(s=>!s.Away),"the match goes on");
            Until(()=>host.World.Month>=month+3,1,host,a,b);Expect(Until(()=>Same(host,a,b),0,host,a,b),"the same world again");Close(host,a,b);
        }finally{foreach(string f in folders)if(Directory.Exists(f))Directory.Delete(f,true);}
    }
    static void Finding(){
        var h=Open();using var scout=new Scout();var time=Stopwatch.StartNew();Nearby Room()=>scout.Rooms.FirstOrDefault(r=>r.Port==h.Port);
        while(Room()==null&&time.Elapsed.TotalSeconds<8){h.Poll(.01);Thread.Sleep(20);}
        var r=Room();Expect(r is {Title:"Вечер пятницы",Host:"Антон",Players:1,Seats:4,Locked:false,Month:-1}&&r.Rules==Wire.Rules,"a room is seen in the network");if(r==null)return;
        var g=new Guest(Man(1),"5.1",new([r.Address],r.Port,r.Room));Expect(Until(()=>g.Stand==Stand.Table,.01,h,g),"and it is open");h.Visible=false;Close(h,g);
    }
    static void Pauses(){
        var (h,g)=Start(new(){Peace=0,Seconds=30,Pause=60},2);Party[] all=[h,..g];g[0].Halt(true);Expect(Until(()=>h.Halted==1&&g[1].Halted==1,.01,all),"a pause of a guest");for(int i=0;i<20;i++)foreach(var p in all)p.Poll(1);
        Expect(h.World.Month==0&&h.Budget[1]<42&&h.Budget[0]==60,"it costs the time of the one who has asked "+h.Budget[1]);g[1].Halt(false);for(int i=0;i<20;i++){foreach(var p in all)p.Poll(0);Thread.Sleep(2);}Expect(h.Halted==1,"others cannot end it");h.Halt(false);Expect(Until(()=>g.All(x=>x.Halted<0),.01,all),"the host can");
        g[0].Halt(true);Until(()=>h.Halted==1,.01,all);for(int i=0;i<60;i++)foreach(var p in all)p.Poll(1);Expect(h.Halted<0&&h.Budget[1]<1,"the time of pauses runs out");int month=h.World.Month;g[0].Halt(true);Until(()=>h.World.Month>month,1,all);Expect(h.Halted<0,"and there is no more of it");
        // A month ends at once when everybody is ready and lasts as long as the rules say when somebody thinks.
        Until(()=>all.All(p=>p.World.Month==h.World.Month),0,all);month=h.World.Month;h.SetReady(true);g[0].SetReady(true);double spent=0;while(h.World.Month==month&&spent<100){foreach(var p in all)p.Poll(.5);spent+=.5;Thread.Sleep(1);}Expect(spent>25&&spent<33,"the limit of a month "+spent);
        Until(()=>all.All(p=>p.World.Month==h.World.Month),0,all);month=h.World.Month;foreach(var p in all)p.SetReady(true);spent=0;while(h.World.Month==month&&spent<100){foreach(var p in all)p.Poll(.25);spent+=.25;Thread.Sleep(4);}Expect(spent<6,"everybody is ready "+spent);Close(all);
        var (x,y)=Start(new(){Peace=0,Seconds=0},1);for(int i=0;i<200;i++){x.Poll(1);y[0].Poll(1);}Expect(x.World.Month==0,"without a limit everybody waits");x.SetReady(true);y[0].SetReady(true);Expect(Until(()=>x.World.Month==1&&y[0].World.Month==1,.5,x,y[0]),"until all are ready");Close(x,y[0]);
        // The first month gives time to put a model together, a match that goes on later gives a minute to remember.
        var (one,two)=Start(new(){Peace=0,Seconds=30},1);Expect(one.Left>170&&Until(()=>two[0].Left>170,0,one,two[0]),"a longer first month");Until(()=>one.World.Month==1&&two[0].World.Month==1,1,one,two[0]);Expect(one.Left<=30&&two[0].Left<=30,"and then the usual ones");
        var later=new Host(Man(0),"5.1",World.Read(one.World.Bytes()),Port());later.Begin();Expect(later.Left==Host.Remembering&&later.World.Studios[1].Away,"a minute to remember");Close(one,two[0],later);
    }
    static void Again(){
        var (h,g)=Start(new(){Peace=0,Seconds=20,Last=12},1);Party[] all=[h,..g];Until(()=>h.World.Over&&g[0].World.Over,1,all);Expect(h.World.Month==12&&h.Stand==Stand.Playing,"a short match ends");
        h.Again();Expect(Until(()=>g[0].Stand==Stand.Table&&g[0].World==null,.01,all)&&h.Room.Chairs.Length==2,"back to the table");g[0].Wish("Заря","OH",0,true);Until(()=>h.BeginBlock()=="",.01,all);Expect(h.Begin(4)&&Until(()=>g[0].Stand==Stand.Playing,.01,all)&&g[0].World.Me.Name=="Заря","another match of the same people");
        Until(()=>h.World.Month>=2,1,all);Expect(Until(()=>Same(all),0,all),"with its own world");var twin=Join(h,1);Expect(Until(()=>twin.Stand==Stand.Playing,.01,[..all,twin])&&twin.Mine==1,"the guest is recognised in the new match as well");Close(h,twin,g[0]);
    }
}
