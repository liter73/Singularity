using Singularity;
// The rules of a match of several people: how it is set up, agreements, attacks and everything that keeps them honest.
static class MatchTests {
    static int failed,asked;
    static void Expect(bool good,string what){lock(typeof(MatchTests)){asked++;if(!good){failed++;Console.WriteLine("Failed: "+what);}}}
    static readonly string[] titles=["Маяк","Север","Компас","Гранит"];
    public static Entry[] People(int count,Goal goal=Goal.Alone)=>Enumerable.Range(0,count).Select(i=>new Entry(titles[i],new[]{"CA","TX","WA","NY"}[i],i%2)).ToArray();
    static double[] Taste(int i)=>Enumerable.Range(0,Skills.Count).Select(k=>.7+.6*new Random(i*31+k).NextDouble()).ToArray();
    public static void Play(World w,int month=int.MaxValue,Action<World> more=null){
        while(!w.Over&&w.Month<month){foreach(var s in w.Players)if(!s.Closed)Bot.Play(w,s,Taste(w.Id(s)));more?.Invoke(w);w.Step();}
    }
    public static int Run(){
        failed=asked=0;
        Action[] all=[Founding,Sharing,Deals,Limits,Poaching,Listening,Advancing,Complaining,Rescue,Leaving,Commands,Repeating,Endings];
        Parallel.ForEach(all,t=>{try{t();}catch(Exception e){Expect(false,t.Method.Name+": "+e.Message+string.Join("",e.StackTrace?.Split('\n').Take(4)??[]));}});
        Console.WriteLine(failed==0?$"A match: founding, agreements, attacks, orders, saves and endings, {asked} checks: True":failed+" checks of a match failed");
        return failed==0?0:1;
    }
    static World Table(int count=3,Charter rules=null,int month=0,int seed=5){var w=World.Gather(seed,rules??new(){Peace=0},People(count,rules?.Goal??Goal.Alone));if(month>0)Play(w,month);return w;}
    static void Founding(){
        var w=Table(3);Expect(w.Players.Count()==3&&w.Players.All(s=>s.Human&&s.Cash==2_500_000&&s.Sites.Count==1)&&w.Studios.Count==5&&w.Studios.Skip(3).All(s=>!s.Human),"three people and two rivals of the first day");
        w.Seat=2;Expect(w.Me.Name=="Компас"&&w.Me==w.Studios[2],"every player looks from his own seat");
        Expect(World.GatherBlock(new(),People(1))!=""&&World.GatherBlock(new(){Seats=2},People(3))!=""&&World.GatherBlock(new(),[new("Маяк"),new("маяк")])!=""&&World.GatherBlock(new(),[new("Google"),new("Маяк")])!=""&&World.GatherBlock(new(){Goal=Goal.Teams},[new("А"),new("Б")])!=""&&World.GatherBlock(new(){Goal=Goal.Together,Rivals=[]},People(2))!=""&&World.GatherBlock(new(){Force=double.NaN},People(2))!="","a wrong table is refused");
        foreach(var (name,_,rules) in Charter.Presets)Expect(World.GatherBlock(rules,People(4,rules.Goal))==""&&World.Gather(1,rules,People(4,rules.Goal)).Players.Count()==4,"preset "+name);
        var few=World.Gather(5,new(){Rivals=["Anthropic"],Force=1.3},People(2));Play(few,40);Expect(few.Studios.Count==3&&few.Studios[2].Name=="Anthropic","only the chosen rivals come");
        Expect(few.Size(0,60)<w.Size(0,60)&&w.Size(0,60)>World.Create(5).Size(0,60),"the market follows the number of studios");
        Expect(w.Vacant(w.Me)<World.Create(5).Vacant(World.Create(5).Me),"more studios, smaller parts of the clouds");
        var one=World.Gather(5,new(),[new("А",Odds:2),new("Б")]);Expect(one.Studios[0].Cash==5_000_000&&one.Studios[1].Cash==2_500_000,"a head start");
        w.Month=w.Last;Expect(w.Over,"the last month");Expect(World.Gather(5,new(){Last=Charter.Ends[0]},People(2)).Last==72,"a shorter match");
    }
    // Everybody has the same world: the seat changes nothing.
    static void Sharing(){
        var a=Table(3,null,30);var b=World.Decode(a.Encode());b.Seat=1;Play(a,60);Play(b,60);Expect(a.Encode()==b.Encode(),"a world that was sent to a friend goes on the same way");
        Expect(a.Notes.Any(n=>n.Studio=="Север"&&!a.Heard(n))&&a.Notes.Where(n=>n.Studio is "" or "Маяк" or "OpenAI").All(a.Heard),"private news stay private");
    }
    static void Deals(){
        var w=Table(3,null,60);var (a,b,c)=(w.Studios[0],w.Studios[1],w.Studios[2]);a.Cash=b.Cash=50_000_000;long total=a.Cash+b.Cash,worth=w.Valuation(a);
        bool Close(Studio x,Studio y,Terms give,Terms take,int months=12,bool peace=false){bool ok=w.Offer(x,y,give,take,months,peace);string why=w.OfferBlock(x,y,give,take,months,peace);Expect(ok,"an offer: "+why);return ok&&w.Agree(y,w.Match.Numbers);}
        Expect(w.OfferBlock(a,b,new(),new(),12,false)!=""&&w.OfferBlock(a,b,new(1_000_000_000_000),new(),12,false)!=""&&w.OfferBlock(a,b,new(PF:double.NaN),new(),12,false)!=""&&w.OfferBlock(a,b,new(Share:.5),new(),12,false)!=""&&w.OfferBlock(a,w.Studios[3],new(1),new(),1,false)!=""&&w.OfferBlock(a,b,new(Monthly:5),new(),99,false)!="","bad offers are refused");
        Expect(Close(a,b,new(1_000_000),new(Monthly:90_000)),"a loan");Expect(a.Cash==49_000_000&&b.Cash==51_000_000&&a.Cash+b.Cash==total&&w.Valuation(a)==worth,"money moves and the value of a studio does not");
        long had=a.Open[(int)Costs.Pacts];w.Step();Expect(had==-1_000_000&&a.Pages[^1].Sums[(int)Costs.Pacts]==-910_000&&b.Pages[^1].Sums[(int)Costs.Pacts]==910_000,"monthly payments "+a.Pages[^1].Sums[(int)Costs.Pacts]);
        for(int i=0;i<11;i++)w.Step();Expect(w.PactsOf(a).Count()==0,"the loan ends in time");
        double free=w.Lendable(a),pf=Math.Round(free/2,2),hisPF=b.PF(),mine=a.PF();
        if(free>.1){Expect(Close(a,b,new(PF:pf),new(Monthly:(long)(pf*w.RentPrice())),6),"a lease between friends");Expect(Math.Abs(b.PF()-hisPF-pf)<1e-6&&Math.Abs(mine-a.PF()-pf)<1e-6,"power works for the other");
            var pact=w.PactsOf(a).Single();Expect(w.Undo(a,pact.Id)&&w.PactsOf(a).Count()==1&&w.Undo(b,pact.Id)&&w.PactsOf(a).Count()==0&&Math.Abs(b.PF()-hisPF)<1e-6,"both have to agree to end it");}
        else Expect(false,"nothing to lend "+free);
        Study Fresh()=>Science.Studies.FirstOrDefault(x=>!a.Has(x.Code)&&w.StudyBlock(b,x)==""&&!w.Published(x.Code));for(int i=0;i<24&&Fresh()==null;i++)w.Step();var x=Fresh();a.Learn(x.Code);a.Secrets.Add(x.Code);
        Expect(Close(a,b,new(Studies:[x.Code]),new(5_000_000)),"a study for money");Expect(b.Reached[x.Code]==World.Told&&!b.Has(x.Code),"the rest has to be learned");
        b.Queue.Clear();b.Queue.Add(x.Code);b.Helper=false;b.Crew.Auto=false;b.Crew.Researchers=b.Crew.WantResearchers=5000;for(int i=0;i<6&&!b.Has(x.Code);i++)w.Step();b.Crew.Researchers=b.Crew.WantResearchers=5;
        Expect(b.Has(x.Code)&&(w.Papers.TryGetValue(x.Code,out var paper)?paper.Studio!=b.Name:b.Secrets.Contains(x.Code)),"an entrusted secret is not published by itself");
        var m=a.Made.Where(m=>m.Live&&m.Home==0).MaxBy(m=>m.Scores.Max());b.Cash=Math.Max(b.Cash,50_000_000);
        Expect(Close(a,b,new(Model:m.Name,Fee:.3),new(2_000_000)),"a licence");var copy=b.Models[^1];Expect(!copy.Own&&copy.Owner==a.Name&&w.LicenceOf(b,copy)?.Fee==.3,"the model of a friend");
        Expect(w.OfferBlock(c,b,new(Model:c.Made.First(m=>m.Live).Name),new(1),1,false)!="","one licence at a time");
        w.Launch(b,copy);for(int i=0;i<4;i++)w.Step();double income=b.Offers.Where(o=>b.Models[o.Model]==copy).Sum(o=>o.Income);long before=a.Pages[^1].Sums[(int)Costs.Pacts];w.Step();
        Expect(income==0||Math.Abs(a.Pages[^1].Sums[(int)Costs.Pacts]-income*.3)<2,"a part of the income goes to the author "+income);
        double owned=c.Owned,stake=w.Stake(b);b.Cash=Math.Max(b.Cash,(long)w.Valuation(c));Expect(Close(c,b,new(Share:.1),new((long)(w.Valuation(c)*.1))),"a part of a studio");
        Expect(Math.Abs(c.Owned-owned+.1)<1e-9&&Math.Abs(w.Stake(b)-stake-w.Valuation(c)*.1)<w.Valuation(c)*.01,"it counts for its owner");
        c.LastRound=-99;double part=b.Holdings[2];w.Raise(c,.1);Expect(Math.Abs(b.Holdings[2]-part*.9)<1e-9,"new investors make every part smaller");
        Expect(Close(a,c,new(),new(),12,true)&&w.PoachBlock(a,c,true).Contains("перемирие"),"a truce");
        Expect(w.Offer(a,b,new(10),new(),1,false)&&w.Decline(b,w.Match.Numbers)&&!w.Agree(b,w.Match.Numbers),"a refusal");w.Offer(a,b,new(10),new(),1,false);for(int i=0;i<World.Waiting;i++)w.Step();Expect(w.Match.Pacts.All(p=>p.Signed),"an old offer goes away");
    }
    static void Limits(){
        var w=Table(3,null,60);var (a,b)=(w.Studios[0],w.Studios[1]);b.Cash=1_000_000_000;double left=w.AidLeft(b);
        Expect(left<20*b.Sales(12)&&w.OfferBlock(b,a,new((long)(left*1.2)),new(),1,false).Contains("подарок"),"a gift has a limit "+left);
        long saved=a.Cash;a.Cash=20_000_000;Expect(w.OfferBlock(b,a,new(900_000_000),new(Monthly:80_000_000),12,false).Contains("подарок"),"a promise that cannot be kept is no return");a.Cash=saved;
        Expect(w.Offer(b,a,new((long)(left*.6)),new(),1,false)&&w.Agree(a,w.Match.Numbers)&&!w.Offer(b,a,new((long)(left*.6)),new(),1,false),"two gifts share the limit");
        var team=Table(4,new(){Goal=Goal.Teams,Peace=0},40);var (x,y,z)=(team.Studios[0],team.Studios[1],team.Studios[2]);x.Cash=100_000_000;
        Expect(team.Mates(x,z)&&!team.Mates(x,y)&&team.OfferBlock(x,z,new(90_000_000),new(),1,false)==""&&team.OfferBlock(x,y,new(90_000_000),new(),1,false)!=""&&team.PoachBlock(x,z,true).Contains("команде"),"team mates share everything and never fight");
        var no=Table(2,new(){Deals=false,Poach=false,Push=false,Distil=false,Accuse=false,Peace=0},30);Expect(no.OfferBlock(no.Studios[0],no.Studios[1],new(1),new(),1,false)!=""&&no.PoachBlock(no.Studios[0],no.Studios[1],true)!=""&&no.PushBlock(no.Studios[0],0)!="","what the host has forbidden");
        var m=a.Made.First(m=>m.Live&&m.Home==0);w.Charge(a,m,[1,.01,0,0]);Expect(m.Price[1]>=w.LeastPrice(m)&&w.LeastPrice(m)>0,"answers are not given away");
        var alone=World.Create(5);Expect(alone.LeastPrice(m)==0&&alone.AidLeft(alone.Me)==0&&!alone.Offer(alone.Me,alone.Studios[1],new(1),new(),1,false)&&!alone.Push(alone.Me,0),"nothing of it exists in the campaign");
    }
    static void Poaching(){
        var w=Table(3,null,48);var (a,b,c)=(w.Studios[0],w.Studios[1],w.Studios[2]);foreach(var s in new[]{a,b,c}){s.Cash=100_000_000;s.Crew.Auto=false;}
        b.Crew.Researchers=100;double had=a.Crew.Researchers;var x=Science.Studies.First(x=>w.StudyBlock(a,x)==""&&!w.Published(x.Code)&&w.StudyBlock(b,x)=="");b.Learn(x.Code);b.Secrets.Add(x.Code);
        Expect(w.Poach(a,b,true)&&a.Crew.Researchers==had+20&&b.Crew.Researchers==80&&a.Reached.Values.Any(v=>v==.5),"a fifth of them and half of a secret "+b.Crew.Researchers);
        Expect(w.PoachBlock(c,b,true).Contains("Недавно")&&w.PoachBlock(a,c,false).Contains("заняты"),"the victim is safe for half a year");
        w.Shield(c,true,false);c.Crew.Engineers=100;Expect(w.Poach(b,c,false)&&c.Crew.Engineers==94,"people who are kept stay "+c.Crew.Engineers);
        // Engineers hold up a model once and hurry the other one.
        var t=Table(2);var (o,v)=(t.Studios[0],t.Studios[1]);foreach(var q in new[]{o,v}){q.Cash=100_000_000;q.Crew.Auto=false;q.Crew.Engineers=q.Crew.WantEngineers=30;if(q.Project==null)t.Start(q,Design.Basic(5),"Проба");}
        double Rest(Studio q)=>q.Project.Stages.Sum(z=>(1-z.Done)*z.Months);double mine=Rest(o),theirs=Rest(v);var plan=t.PoachPlan(o,v,false);double usual=t.Advice(o).Engineers;
        Expect(t.Poach(o,v,false)&&Math.Abs(Rest(v)-theirs-World.Lag)<1e-6&&Math.Abs(mine-Rest(o)-plan.Early)<1e-6&&plan.Early>0,"their model is later, the own one earlier");Expect(t.PoachPlan(o,v,false).Late==0,"one model is held up once");Expect(t.PoachPlan(o,t.Studios[2],false).Early==0,"and hurried once");
        Expect(t.Advice(o).Engineers==usual+plan.Count,$"new people stay: {t.Advice(o).Engineers} instead of {usual}");
        Expect(!w.Poach(a,w.Studios[3],true),"rivals are left alone");var calm=Table(2);calm=World.Gather(5,new(),People(2));Expect(calm.PoachBlock(calm.Studios[0],calm.Studios[1],true).Contains("Мирный"),"the first year is peaceful");
    }
    static void Listening(){
        int caught=0,learned=0;
        for(int seed=1;seed<=12;seed++){
            var w=Table(2,null,60,seed);var (a,b)=(w.Studios[0],w.Studios[1]);a.Cash=b.Cash=200_000_000;var m=b.Made.Where(m=>m.Live&&m.Home==0&&m.Open==Licence.Closed).MaxBy(m=>m.Scores.Max());if(m==null)continue;
            for(int i=0;i<m.Minds.Length;i++)m.Minds[i]+=200;if(a.Project==null)w.Start(a,Design.Basic(20),"Атлас");if(a.Project?.Now is not {Kind:<=Phase.Lessons})continue;
            var lift=a.Project.Lift;double trust=a.Trust;long cash=b.Cash;Expect(w.Distil(a,b,m),"lessons: "+w.DistilBlock(a,b,m));Expect(b.Cash>cash,"answers are paid for");string name=a.Project.Name;w.Step();
            if(a.Trust<trust-.1)caught++;else if(a.Project?.Name==name&&a.Project.Lift!=null&&a.Project.Lift.Sum()>(lift?.Sum()??0)+20)learned++;
            Expect(!w.Distil(a,b,m),"once for one model");
        }
        Expect(caught>0&&learned>0,$"sometimes it is noticed {caught}, sometimes not {learned}");
    }
    static void Advancing(){
        var w=Table(3,null,60);var a=w.Me;a.Cash=500_000_000;int best=Enumerable.Range(0,Market.Niches.Length).MaxBy(a.Income);var calm=World.Decode(w.Encode());
        Expect(w.Push(a,best)&&!w.Push(a,best),"an advance");for(int i=0;i<5;i++){w.Step();calm.Step();}
        Expect(a.Clients(best)>calm.Me.Clients(best)*1.02&&a.Pages.TakeLast(5).Sum(p=>p.Sums[(int)Costs.Ads])<calm.Me.Pages.TakeLast(5).Sum(p=>p.Sums[(int)Costs.Ads]),"more buyers for more money");
        for(int i=0;i<2;i++)w.Step();Expect(!w.Advances(a).Any(),"half a year");Expect(w.Push(a,best)&&w.Halt(a,best)&&!w.Advances(a).Any(),"it can be stopped");
    }
    static void Complaining(){
        var w=Table(4,null,60);var g=w.Studios[0];foreach(var s in w.Players)s.Cash=100_000_000;Expect(w.AccuseBlock(w.Studios[1],w.Studios[2])!="","only a leader can be accused");
        foreach(var p in g.Pages.TakeLast(3).ToArray())g.Pages[g.Pages.IndexOf(p)]=p with{Sums=p.Sums.Select((v,i)=>i==0?v+3_000_000_000:v).ToArray()};Expect(w.Giant()==g,"far ahead");
        double part=w.Quota(g);Expect(w.Votes(g)==2&&w.Accuse(w.Studios[1],g)&&g.Curbed<w.Month&&!w.Accuse(w.Studios[1],g)&&w.Accuse(w.Studios[2],g)&&g.Curbed==w.Month+World.Inspection,"most of the others have to sign");
        Expect(w.Quota(g)<part&&w.PoachBlock(g,w.Studios[1],true).Contains("проверяют")&&w.AccuseBlock(w.Studios[3],g)!="","the leader is held back for a year");
        var two=Table(2,null,30);Expect(two.Votes(two.Studios[0])==1,"one signature is enough for two");
    }
    static void Rescue(){
        var w=Table(2,null,20);var s=w.Studios[1];s.Policy.On=false;double owned=s.Owned;s.Cash=-1_000_000_000;w.Step();w.Step();
        Expect(!s.Closed&&s.Saved&&s.Cash>0&&Math.Abs(s.Owned-owned/2)<1e-9,"investors save a studio once "+s.Cash);s.Cash=-1_000_000_000_000;w.Step();w.Step();Expect(s.Closed&&!w.Over,"and never again, the match goes on");
        w.Me.Saved=true;w.Me.Cash=-1_000_000_000_000;w.Step();w.Step();Expect(w.Me.Closed&&w.Over,"nobody is left");
        var hard=Table(2,new(){Second=false,Peace=0},20);var x=hard.Studios[1];x.Cash=-1_000_000_000;hard.Step();hard.Step();Expect(x.Closed,"no second chance");
    }
    static void Leaving(){
        var w=Table(2);w.Leave(w.Studios[1],true);while(w.Month<72){Bot.Play(w,w.Me);w.Step();}
        var s=w.Studios[1];Expect(!s.Closed&&s.Made.Count(m=>m.Out>=0)>=3&&s.Sales()>0,$"a studio without its player lives on: {s.Made.Count(m=>m.Out>=0)} models");
        w.Leave(s,false);Expect(!s.Away&&w.Notes.Any(n=>n.Text.Contains("вернулся")),"and waits for him");
    }
    static void Commands(){
        foreach(string name in Orders.Names)Expect(Orders.Known(name),"a command "+name);
        var w=Table(3,null,60);var far=World.Decode(w.Encode());far.Seat=1;var s=w.Me;s.Cash=far.Studios[0].Cash=2_000_000_000;var m=s.Made.First(m=>m.Live);var b=w.Studios[1];
        void Both(System.Linq.Expressions.Expression<Func<bool>> call){
            var o=Orders.From(w,call);var sent=System.Text.Json.JsonSerializer.Deserialize<Order>(System.Text.Json.JsonSerializer.Serialize(o));bool here=Orders.Run(w,0,o),there=Orders.Run(far,0,sent);
            Expect(here&&there&&w.Encode()==far.Encode(),$"the same order there: {o.Do} {here} {there}");
        }
        int five=5;Both(()=>w.Hire(s,five,7,false));Both(()=>w.Charge(s,m,new[]{10.0,20,0,0},false));Both(()=>w.Found(s,States.Get("IA"),Plot.Own,20,0));Both(()=>w.Found(s,States.Get("OH"),Plot.Hall,1,0));var site=s.Sites[^1];Both(()=>w.Abandon(s,site));
        Both(()=>w.Divide(s,.4,false));Both(()=>w.Rent(s,.5));Both(()=>w.Direct(s,new Policy{Spend=.3,Avoid=new(){"TX"}}));Both(()=>w.Lab(s,false,true));Both(()=>w.Second(s,1,false));Both(()=>w.Equip(s,m,"search",false));Both(()=>w.Wish(s,m,Licence.Free));Both(()=>w.Rename(s,"Полюс"));
        Both(()=>w.Offer(s,b,new Terms(1000,0,0,null,null,0,0),new Terms(1000,0,0,null,null,0,0),1,true));Both(()=>w.Poach(s,b,false));Both(()=>w.Shield(s,true,true));Both(()=>w.Queue(s,null,new List<Follow>{new(Tier.Small,Origin.Student,0,m.Name)}));
        var study=Science.Studies.First(x=>w.StudyBlock(s,x)=="");Both(()=>w.Pursue(s,study.Code,true));Both(()=>w.Drop(s,study.Code));if(s.Project==null)Both(()=>w.Start(s,Design.Basic(10),"Полюс",null,null));Both(()=>w.Sell(s,s.Project,new[]{1.0,2,0,0},false,Licence.Closed,new List<string>()));
        Expect(!Orders.Run(far,1,new("Encode",[]))&&!Orders.Run(far,1,new("Step",[]))&&!Orders.Run(far,9,new("Hire",[]))&&!Orders.Run(far,1,new("Hire",[]))&&!Orders.Run(far,1,null),"only commands, only whole ones");
        string was=far.Encode();foreach(var bad in new[]{"null","{}","\"x\"","-1","1e300","[1,2,3]"}){var e=System.Text.Json.JsonDocument.Parse(bad).RootElement;foreach(string name in Orders.Names)for(int n=1;n<7;n++)Orders.Run(far,2,new(name,Enumerable.Repeat(e,n).ToArray()));}
        Expect(World.Decode(far.Encode()).Studios.Count==far.Studios.Count,"nonsense does not break the world");for(int i=0;i<3;i++)far.Step();
    }
    // The world of the host, sent in the middle of a match with agreements and attacks.
    static void Repeating(){
        var w=Table(3,null,50);var (a,b)=(w.Studios[0],w.Studios[1]);a.Cash=b.Cash=90_000_000;w.Offer(a,b,new(1_000_000),new(Monthly:90_000),12,true);w.Agree(b,w.Match.Numbers);w.Shield(a,true,true);foreach(int i in Enumerable.Range(0,8))w.Push(a,i);w.Poach(w.Studios[2],a,true);
        var x=World.Decode(w.Encode());Expect(x.Encode()==w.Encode(),"nothing is lost in a save");Play(w,75);Play(x,75);Expect(x.Encode()==w.Encode(),"and it goes on the same way");
    }
    static void Endings(){
        var w=Table(3,null,80);var r=w.Results();Expect(r.Count(x=>x.Won)==1&&r.First(x=>x.People).Won&&r.Length==w.Studios.Count,"one winner among the players");
        var t=Table(4,new(){Goal=Goal.Teams},60).Results();Expect(t.Count(x=>x.People)==2&&t.First(x=>x.People) is {Won:true,Studios.Length:2},"a team wins");
        var g=Table(2,new(){Goal=Goal.Together},60);var all=g.Results();Expect(all.Count(x=>x.People)==1&&all[0].People==all.Any(x=>x.Won),"together against the rivals");
        var one=World.Create(5);Play(one,50);Expect(one.Results().Count(x=>x.People)==1,"the campaign has results as well");
    }
    // Automatic matches: what a player gets next to the campaign of one player.
    public static void Report(string[] args){
        int seeds=args.Length>1?int.Parse(args[1]):4;
        void Row(string name,Func<int,World> make,Action<World> more=null){
            var got=new System.Collections.Concurrent.ConcurrentBag<(double Me,double Rival,double Late,int Closed,int First)>();
            Parallel.For(0,seeds,i=>{
                var w=make(i+1);double mid=0;Play(w,int.MaxValue,x=>{if(x.Month==84)mid=x.Players.Average(x.Standing);more?.Invoke(x);});
                got.Add((w.Players.Average(w.Standing),w.Studios.Where(s=>!s.Human).Select(w.Standing).DefaultIfEmpty(0).Max(),mid,w.Players.Count(s=>s.Closed),w.Players.Count(s=>w.Place(s)==1)));
            });
            Console.WriteLine($"{name,-34} игрок {Dates.Short(got.Average(g=>g.Me)),10}  в 2025 {Dates.Short(got.Average(g=>g.Late)),10}  соперник {Dates.Short(got.Average(g=>g.Rival)),10}  закрылось {got.Sum(g=>g.Closed)}  первых {got.Sum(g=>g.First)}/{seeds}");
        }
        Row("Один, как в кампании",i=>World.Create(i,"Маяк"));
        foreach(int n in new[]{2,3,4}){int k=n;
            Row($"{n} игрока, все соперники",i=>World.Gather(i,new(),People(k)));
            Row($"{n} игрока, три соперника",i=>World.Gather(i,new(){Rivals=["OpenAI","Google","Anthropic"]},People(k)));
            Row($"{n} игрока, без соперников",i=>World.Gather(i,new(){Rivals=[]},People(k)));
        }
    }
    // Friends who try to use every hole: what it brings to the first player, to the second and to the third.
    public static void Holes(string[] args){
        int seeds=args.Length>1?int.Parse(args[1]):5;string only=args.Length>2?args[2]:"";
        var plain=new double[seeds][];
        void Row(string name,Action<World,Studio,Studio,Studio> trick,Func<Charter,Charter> rules=null){
            if(only!=""&&name!="Честная игра"&&!name.Contains(only))return;
            var end=new double[seeds][];int done=0;
            Parallel.For(0,seeds,i=>{var c=new Charter{Peace=0};var w=World.Gather(i+1,rules?.Invoke(c)??c,People(3));int n=0;Play(w,int.MaxValue,x=>{if(trick==null)return;int had=x.Match.Numbers+x.Match.Deeds.Count;trick(x,x.Studios[0],x.Studios[1],x.Studios[2]);if(x.Match.Numbers+x.Match.Deeds.Count>had)n++;});end[i]=w.Players.Select(w.Standing).Append(w.Studios.Skip(3).Max(w.Standing)).ToArray();Interlocked.Add(ref done,n);});
            if(trick==null)plain=end;
            // Any small change makes the robots decide differently later on, so every number stands with its error. The last one is what the first two have together.
            string Part(int k){var logs=Enumerable.Range(0,seeds).Select(i=>Math.Log(Math.Max(1,end[i][k])/Math.Max(1,plain[i][k]))).ToArray();double mean=logs.Average(),error=Math.Sqrt(logs.Sum(v=>(v-mean)*(v-mean))/Math.Max(1,seeds-1)/seeds);return $"×{Math.Exp(mean):0.00} ±{error*100,2:0} %";}
            double both=Enumerable.Range(0,seeds).Sum(i=>end[i][0]+end[i][1])/Enumerable.Range(0,seeds).Sum(i=>plain[i][0]+plain[i][1]);
            Console.WriteLine($"{name,-40} первый {Part(0)}  второй {Part(1)}  третий {Part(2)}  соперник {Part(3)}  вместе ×{both:0.00}  раз {done/(double)seeds:0.#}");
        }
        void Deal(World w,Studio a,Studio b,Terms give,Terms take,int months=12){if(w.OfferBlock(a,b,give,take,months,false)==""&&w.Offer(a,b,give,take,months,false)&&!w.Agree(b,w.Match.Numbers))w.Decline(a,w.Match.Numbers);}
        Row("Честная игра",null);
        Row("Сто долларов в начале",(w,a,b,c)=>{if(w.Month==3)Deal(w,b,a,new(100),new());});
        Row("Второй дарит первому деньги",(w,a,b,c)=>{if(w.Month%6==0)Deal(w,b,a,new((long)Math.Min(b.Purse*.8,w.AidLeft(b)*.95)),new());});
        Row("Второй дарит первому доли",(w,a,b,c)=>{if(w.Month%6==0)Deal(w,b,a,new(Share:Math.Round(Math.Min(.2,Math.Min(b.Owned-.21,w.AidLeft(b)/w.Valuation(b)*.95)),4)),new());});
        Row("Второй дарит без предела",(w,a,b,c)=>{if(w.Month%3==0)Deal(w,b,a,new((long)(b.Purse*.8)),new());},c=>c with{Aid=-1});
        Row("Платят друг другу по кругу",(w,a,b,c)=>{if(w.PactsOf(a).Count()==0&&w.Month>12){long v=a.Sales()/2;Deal(w,a,b,new(Monthly:v),new(Monthly:v));}});
        Row("Меняются открытиями",(w,a,b,c)=>{foreach(var (x,y) in new[]{(a,b),(b,c),(a,c)}){string[] New(Studio s,Studio t)=>s.Learned.Where(k=>w.StudyBlock(t,Science.Get(k))==""&&t.Reached.GetValueOrDefault(k)<.6).Take(2).ToArray();var g=New(x,y);var h=New(y,x);if(g.Length>0&&h.Length>0)Deal(w,x,y,new(Studies:g),new(Studies:h));}});
        Row("Меняются лицензиями",(w,a,b,c)=>{if(w.Month%4!=0)return;foreach(var (x,y) in new[]{(a,b),(b,a)})if(x.Made.Where(m=>m.Live&&m.Home==0).MaxBy(m=>m.Scores.Max()) is {} m)Deal(w,x,y,new(Model:m.Name,Fee:.3),new());});
        Row("Второй и третий дают первому мощность",(w,a,b,c)=>{foreach(var x in new[]{b,c})if(w.PactsOf(x).Count()==0){double pf=w.Lendable(x)*.5;if(pf>1)Deal(w,x,a,new(PF:pf),new(Monthly:(long)(pf*w.RentPrice()*.55)));}});
        void Lure(World w,Studio s,Studio x){if(s.Project?.Stages.Any(t=>t.Done<1&&t.Kind!=Phase.Read)!=true||!w.Poach(s,x,false))w.Poach(s,x,true);}
        Row("Первый переманивает у обоих",(w,a,b,c)=>{foreach(var x in new[]{b,c})Lure(w,a,x);});
        Row("Первый переманивает, а их удерживают",(w,a,b,c)=>{foreach(var x in new[]{b,c}){if(!x.Loyal)w.Shield(x,true,false);Lure(w,a,x);}});
        Row("Все переманивают у всех",(w,a,b,c)=>{Lure(w,a,b);Lure(w,b,c);Lure(w,c,a);});
        Row("Второй и третий бьют первого",(w,a,b,c)=>{foreach(var x in new[]{b,c})Lure(w,x,a);});
        Row("Первый учится по чужим ответам",(w,a,b,c)=>{foreach(var x in new[]{b,c})if(x.Made.Where(m=>m.Live&&m.Home==0).MaxBy(m=>m.Scores.Max()) is {} m)w.Distil(a,x,m);});
        Row("Первый всегда наступает",(w,a,b,c)=>{foreach(int i in Enumerable.Range(0,Market.Niches.Length).OrderByDescending(a.Income).Take(2))w.Push(a,i);});
        Row("Наступают все трое",(w,a,b,c)=>{foreach(var x in new[]{a,b,c})foreach(int i in Enumerable.Range(0,Market.Niches.Length).OrderByDescending(x.Income).Take(2))w.Push(x,i);});
        Row("Жалобы на лидера",(w,a,b,c)=>{if(w.Giant() is {} g)foreach(var x in new[]{a,b,c})w.Accuse(x,g);});
    }
    // One decision at a time: the same world with it and without it, some months later.
    public static void Moves(string[] args){
        int seeds=args.Length>1?int.Parse(args[1]):6;string only=args.Length>2?args[2]:"";
        var worlds=new System.Collections.Concurrent.ConcurrentBag<(int Month,string World)>();
        Parallel.For(0,seeds,i=>{var w=World.Gather(i+1,new(){Peace=0},People(3));foreach(int month in new[]{36,60,84,108}){Play(w,month);worlds.Add((month,w.Encode()));}});
        void Row(string name,Func<World,Studio,Studio,bool> act,int wait=9){
            if(!name.Contains(only))return;
            var got=new System.Collections.Concurrent.ConcurrentBag<(int Month,double Cash,double Stake,double Other,double Income)>();
            Parallel.ForEach(worlds,x=>{
                var a=World.Decode(x.World);var b=World.Decode(x.World);if(!act(b,b.Studios[0],b.Studios[1]))return;Play(a,x.Month+wait);Play(b,x.Month+wait);
                double income=a.Studios[0].Sales(12)*12.0;got.Add((x.Month,(b.Me.Cash-a.Me.Cash)/income,b.Stake(b.Me)/a.Stake(a.Me)-1,b.Stake(b.Studios[1])/a.Stake(a.Studios[1])-1,income));
            });
            if(got.IsEmpty){Console.WriteLine(name+": ни разу");return;}
            Console.WriteLine($"{name,-40} раз {got.Count,3}  деньги {Middle(got.Select(g=>g.Cash))*100:+0.0;-0.0} % годовой выручки  доля {Middle(got.Select(g=>g.Stake))*100:+0.0;-0.0} %  другой {Middle(got.Select(g=>g.Other))*100:+0.0;-0.0} %   по годам {string.Join(" ",got.GroupBy(g=>g.Month).OrderBy(g=>g.Key).Select(g=>$"{Dates.Year(g.Key)}: {Middle(g.Select(x=>x.Stake))*100:+0;-0}"))}");
        }
        static double Middle(IEnumerable<double> v){var a=v.Order().ToArray();return (a[(a.Length-1)/2]+a[a.Length/2])/2;}
        static int[] Mine(Studio s)=>Enumerable.Range(0,Market.Niches.Length).Where(i=>s.Income(i)>0).OrderByDescending(s.Income).ToArray();
        Row("Наступление в главной нише",(w,a,b)=>Mine(a) is {Length:>0} m&&w.Push(a,m[0]));
        Row("Наступление в третьей нише",(w,a,b)=>Mine(a) is {Length:>2} m&&w.Push(a,m[2]));
        Row("Переманить исследователей",(w,a,b)=>w.Poach(a,b,true),18);
        Row("Переманить инженеров",(w,a,b)=>w.Poach(a,b,false),18);
        Row("Переманить инженеров, удержание включено",(w,a,b)=>w.Shield(b,true,false)&&w.Poach(a,b,false),18);
        Row("Удержание включено год",(w,a,b)=>w.Shield(a,true,false),12);
        Row("Защита ответов включена год",(w,a,b)=>w.Shield(a,false,true),12);
        Row("Учиться по чужим ответам",(w,a,b)=>b.Made.Where(m=>m.Live&&m.Home==0).MaxBy(m=>m.Scores.Max()) is {} m&&w.Distil(a,b,m),14);
        Row("Дать половину мощности взаймы",(w,a,b)=>w.Offer(a,b,new(PF:w.Lendable(a)*.5),new(Monthly:(long)(w.Lendable(a)*.5*w.RentPrice()*.7)),12,false)&&w.Agree(b,w.Match.Numbers),12);
        Row("Продать лицензию за треть дохода",(w,a,b)=>a.Made.Where(m=>m.Live&&m.Home==0).MaxBy(m=>m.Scores.Max()) is {} m&&w.Offer(a,b,new(Model:m.Name,Fee:.35),new(),0,false)&&w.Agree(b,w.Match.Numbers),12);
        Row("Продать десятую часть студии",(w,a,b)=>w.Offer(a,b,new(Share:.1),new((long)Math.Min(b.Purse,w.Valuation(a)*.1)),0,false)&&w.Agree(b,w.Match.Numbers),12);
        Row("Проверка лидера",(w,a,b)=>{a.Curbed=w.Month+12;return true;},12);
    }
}
