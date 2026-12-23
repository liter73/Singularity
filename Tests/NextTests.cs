using Singularity.Next;
// The campaign without orders: one pool of power, own models, niches from the first day.
static class NextTests {
    static int failed;
    static void Expect(bool good,string what){if(!good){failed++;Console.WriteLine("Failed: "+what);}}
    static readonly double[] Even=Enumerable.Repeat(1.0,Skills.Count).ToArray();
    static readonly double[] Flat=new double[Knobs.Count];
    static Model Ready(World w,Design d,string name="М"){var n=Rules.Needs(d,Flat);return new(){Name=name,Design=d,Scores=Rules.Scores(d,Flat),Load=n.Load,Speed=n.Speed};}
    // A careful player: trains, sells, invests and never looks at anything a person could not see.
    public static void Play(World w,double[] taste,double appetite=.65){
        var s=w.Me;
        if(s.Cash<10*w.Payroll(s)||w.Month-s.LastRound>=14)w.Raise(s,.12);
        Bot.Learn(w,s,taste,3);Bot.Trade(w,s,1);Bot.Grow(w,s,appetite);
    }
    public static void Report(){
        foreach(int seed in new[]{1,2}){
            var w=World.Create(seed);
            while(!w.Over){
                Play(w,Even);w.Step();
                if(w.Month%12==0){
                    Console.WriteLine($"— {seed} · {Dates.Name(w.Month)}, аренда ПФ {w.RentPrice():F0} $");
                    foreach(var s in w.Studios.OrderByDescending(s=>s.Closed?0:s.Sales()))Console.WriteLine($"  {s.Name,-13}{(s.Closed?" закрыта":$" деньги {Dates.Short(s.Cash),-10} выручка {Dates.Short(s.Sales()),-10} расходы {Dates.Short(s.Pages.Count==0?0:s.Pages[^1].Running),-10} ПФ {Dates.Short(s.PF()),-9} занято {Dates.Short(s.Busy),-9} места {s.Places.Max()} модель {(s.Models.Count==0?"нет":Dates.Short(s.Models[^1].Design.Size*1e9)+" "+string.Join("/",s.Models[^1].Scores))} ниш {s.Offers.Count} доля {s.Owned:P0}")}");
                }
            }
        }
    }
    public static int Run(){
        failed=0;Pool();Learning();Making();Selling();Promises();Saving();Statistics();Campaigns();
        Console.WriteLine(failed==0?"Pool of power, own models, niches from 2019, saves and automatic campaigns: True":failed+" checks failed");
        return failed==0?0:1;
    }
    static void Statistics(){
        var w=World.Create(7);while(w.Month<60&&!w.Over){Play(w,Even);w.Step();}
        Expect(Measures.All.Select(m=>m.Code).Distinct().Count()==Measures.All.Length&&Measures.All.All(m=>Measures.Groups.Contains(m.Group)),"codes and groups of figures");
        foreach(var s in w.Studios)foreach(var m in Measures.All){
            double now=m.Read(w,s);var past=s.History(m);Expect(double.IsFinite(now)&&Measures.Say(m.Unit,now)!="",$"{s.Name}: {m.Code} is {now}");
            Expect(past.Zip(past.Skip(1)).All(p=>p.Second.Month==p.First.Month+1),$"{s.Name}: {m.Code} has a gap");
            // Rivals spend after the books are closed, so their cash today differs from the last page.
            if(s.Closed||s.Pages.Count==0||m.Code=="cash")continue;
            Expect(past.Length==0?now==0:past[^1].Month==w.Month-1&&Math.Abs(past[^1].Value-now)<=Math.Abs(now)*.001+1e-5,$"{s.Name}: {m.Code} ends with {(past.Length==0?0:past[^1].Value)}, now {now}");
        }
        foreach(var s in w.Studios)foreach(var m in s.Models)foreach(var f in Measures.Models){double v=f.Read(w,s,m);Expect(!double.IsInfinity(v)&&Measures.Say(f,v)!="",$"{m.Name}: {f.Code} is {v}");}
        Expect(Enumerable.Range(0,Market.Niches.Length).Select(Measures.Shelf).Distinct().Count()==3,"three shelves of niches");
        Expect(w.Studios.All(s=>s.Models.Sum(m=>Measures.Of("clients").Read(w,s,m))==Measures.Find("clients").Read(w,s)),"clients of models add up to clients of a studio");
        Expect(Math.Abs(w.Studios.Sum(s=>Measures.Find("part").Read(w,s))-100)<1e-6,"shares of the market make a whole");
        string save=w.Encode();var x=World.Decode(save);Expect(x.Me.History(Measures.Find("pf")).SequenceEqual(w.Me.History(Measures.Find("pf"))),"history is saved");
        foreach(var s in x.Studios){s.Track=new();s.Tracked=-1;}int bare=x.Encode().Length;Expect(save.Length-bare<200*1024,"history takes "+(save.Length-bare)/1024+" KB");
        x.Step();x.Step();Expect(x.Me.Closed||x.Me.History(Measures.Find("pf")).Length==2,"an older save starts its history anew");
    }
    static void Pool(){
        var w=World.Create(5);var s=w.Me;
        Expect(s.PF()==1&&w.TB(s)==.128,"a studio starts with one DGX-1");
        s.Cash=3_000_000;Expect(w.Buy(s,0,2)&&s.PF()==1,"servers do not work before delivery");
        w.Step();Expect(s.PF()==3&&Math.Abs(w.TB(s)-.384)<1e-9,"delivery adds power and memory");
        Expect(w.BuyBlock(s,0,10).Contains("электричества"),"the office is short of current");
        Expect(w.BuyBlock(s,2,1).Contains("2023"),"no servers from the future");
        long cash=s.Cash;w.Build(s,1);Expect(cash-s.Cash==Power.Places[1].Price&&w.BuildBlock(s,1)!="","one building site at a time");
        for(int i=0;i<3;i++)w.Step();Expect(s.Places.Contains(1)&&w.BuyBlock(s,0,10)=="","a hall brings current");
        double before=s.PF();Expect(w.Rent(s,10)&&s.PF()==before+10&&!w.Rent(s,-1)&&!w.Rent(s,1e12)&&!w.Rent(s,double.NaN),"rent");
        long month=(long)(10*w.RentPrice());cash=s.Open[(int)Costs.Rent];w.Step();Expect(Math.Abs(-s.Pages[^1].Sums[(int)Costs.Rent]-month)<month*.1+2,"rent is paid monthly");
        w.Rent(s,0);Expect(w.Sign(s,20)&&s.LeasedPF()==20&&s.Leases[0].Monthly<20*w.RentPrice()*.7,"a contract is cheaper than rent");
        Expect(!w.Divide(s,.8,.4)&&!w.Divide(s,double.NaN,0)&&w.Divide(s,.5,.4)&&Math.Abs(s.Trials()-.1)<1e-9,"three shares make one pool");
        s.Cash=50_000_000;while(w.Month<Dates.At(2020,8))w.Step();
        double old=s.OwnPF();var plan=w.RenewPlan(s);Expect(plan.Count>0&&w.Renew(s)&&s.Machines.Count==0,"renewal sells the old servers");
        w.Step();Expect(s.OwnPF()>=old&&s.Machines.All(b=>b.Machine==1),"and brings at least as much power");
    }
    static void Learning(){
        var w=World.Create(5);var s=w.Me;var d=Design.Basic(40);
        Expect(w.TrainBlock(s,d)=="","one billion parameters fits the first server: "+w.TrainBlock(s,d));
        Expect(w.TrainBlock(s,d.With(Knobs.Size,100)).Contains("видеопамять"),"thirty billion do not");
        Expect(w.TrainBlock(s,d.With(Knobs.Size,999))!=""&&w.TrainBlock(s,new([1,2]))!=""&&w.TrainBlock(s,d.With(Knobs.Tasks,3)).Contains("изобрели"),"bad settings are refused");
        w.Divide(s,1,0);w.Start(s,d,"Проба");double need=s.Project.Need;int months=0;while(s.Project!=null&&months<30){w.Step();months++;}
        Expect(months>=Math.Ceiling(need)&&s.Models.Count==1&&s.Known.All(k=>k>0),"training takes the promised time "+months+" "+need);
        w.Start(s,d,"Рано");Expect(!w.Finish(s),"nothing to stop yet");for(int i=0;i<2;i++)w.Step();
        Expect(w.Finish(s)&&s.Models[1].Scores.Sum()<s.Models[0].Scores.Sum(),"an unfinished model is weaker");
        s.Cash=100_000_000;w.Rent(s,50);w.Divide(s,.5,.3);double before=s.Known[Knobs.Depth];
        Expect(w.Try(s,d,Knobs.Depth)&&!w.Try(s,d,Knobs.Depth)&&!w.Try(s,d,Knobs.Attention),"a trial measures a smooth setting");
        w.Step();Expect(s.Known[Knobs.Depth]>before+.3&&s.Trial.Count==0,"a trial teaches");
        var doubt=w.Doubt(s,Knobs.Depth);double truth=w.Guess(s)[Knobs.Depth]/s.Known[Knobs.Depth];Expect(doubt.Low<=truth+1e-9&&truth<=doubt.High+1e-9&&doubt.High-doubt.Low<1.3,"the peak is inside the doubt");
        var early=World.Create(5);for(int k=0;k<Knobs.Count;k++){var knob=Knobs.All[k];Expect(knob.Levels[knob.Start].From==0,"start of "+knob.Name);Expect(knob.Group is >=0 and <6&&knob.About.Length>20,"words of "+knob.Name);}
        Expect(Enumerable.Range(0,Knobs.Count).Count(k=>Knobs.Open(k,0)) is >=10 and <=17,"settings of 2019: "+Enumerable.Range(0,Knobs.Count).Count(k=>Knobs.Open(k,0)));
        for(int i=0;i<Knobs.SizeSteps;i++){var x=Rules.Needs(d.With(0,i),Flat);var y=Rules.Needs(d.With(0,i+1),Flat);Expect(y.Memory>x.Memory&&y.Work>x.Work&&y.Texts>x.Texts,"needs grow with size "+i);}
        // Every reason adds up to the score that the player sees.
        var rich=Late();var parts=new List<Part>();var sum=Rules.Scores(rich,Flat,1,parts);
        for(int i=0;i<Skills.Count;i++)Expect(Math.Abs(parts.Where(p=>p.Skill==i).Sum(p=>p.Points)-sum[i])<6,"reasons of "+Skills.Names[i]);
    }
    static Design Late(){
        var d=Design.Basic(170);foreach(var (k,v) in new[]{(Knobs.Depth,11),(Knobs.Images,3),(Knobs.Voice,2),(Knobs.Video,2),(Knobs.Act,2),(Knobs.Fusion,1),(Knobs.Raters,6),(Knobs.Tasks,6),(Knobs.Thinking,5),(Knobs.Context,10),(Knobs.Experts,5)})d=d.With(k,v);
        return d;
    }
    // Every setting has to matter, and buyers have to want different models.
    static void Making(){
        var d=Late();var was=Rules.Scores(d,Flat);var cost=Rules.Needs(d,Flat);
        for(int k=0;k<Knobs.Count;k++){
            bool matters=false;foreach(int v in Enumerable.Range(0,Knobs.All[k].Levels.Length)){var x=d.With(k,v);matters|=!Rules.Scores(x,Flat).SequenceEqual(was)||Rules.Needs(x,Flat)!=cost;}
            Expect(matters,"nothing depends on "+Knobs.All[k].Name);
            // No level is the best for every test and every need at once, except the texts that only move points around.
            if(k is Knobs.Size or Knobs.Method or Knobs.Backups or Knobs.Home)continue;
            var all=Enumerable.Range(0,Knobs.All[k].Levels.Length).Select(v=>(Level:v,Score:Rules.Scores(d.With(k,v),Flat),Need:Rules.Needs(d.With(k,v),Flat))).ToArray();
            bool Rules_(int a)=>all.All(o=>o.Level==a||all[a].Score.Zip(o.Score).All(p=>p.First>=p.Second)&&all[a].Need.Load<=o.Need.Load&&all[a].Need.Work<=o.Need.Work&&all[a].Need.Risk<=o.Need.Risk&&all[a].Need.Memory<=o.Need.Memory&&all[a].Need.Speed>=o.Need.Speed&&all[a].Need.Money<=o.Need.Money);
            Expect(!Enumerable.Range(0,all.Length).Any(Rules_),"one level is always right: "+Knobs.All[k].Name);
        }
        var (w,s)=Rich(Dates.At(2026,1));var made=Enumerable.Range(0,Market.Niches.Length).Where(i=>Market.Niches[i].From<=w.Month).Select(i=>(Niche:i,Best:Engineer.ForNiche(w,s,Design.Basic(),i,4))).ToArray();
        double apart=0;int pairs=0;foreach(var a in made)foreach(var b in made)if(a.Niche<b.Niche){apart+=a.Best.Set.Zip(b.Best.Set).Skip(1).Count(p=>p.First!=p.Second);pairs++;}
        Console.WriteLine($"Best models of two niches differ in {apart/pairs:F1} settings of {Knobs.Count-1}");Expect(apart/pairs>=9,"niches want different models");
        foreach(var a in made)Expect(w.Fits(s,a.Best,Rules.Needs(a.Best,w.Guess(s)))&&a.Best.Set[Knobs.Home]==Market.Niches[a.Niche].Home,"the engineer keeps the limits");
        // A studio that has measured everything beats one that has not.
        double gain=0;int count=0;for(int seed=1;seed<=6;seed++){
            var (x,me)=Rich(Dates.At(2025,1),seed);
            foreach(int niche in new[]{5,6,8,14}){
                double Score(double known){Array.Fill(me.Known,known);var best=Engineer.ForNiche(x,me,Design.Basic(),niche,4);Array.Fill(me.Known,1);var t=Rules.Scores(best,x.Guess(me));return Market.Niches[niche].Needs.Select((v,i)=>v*t[i]).Sum();}
                gain+=Score(1)-Score(0);count++;
            }
        }
        Console.WriteLine($"Trials add {gain/count:F0} points");Expect(gain/count>=8,"trials pay");
    }
    // A studio with a large pool in some later month.
    static (World,Studio) Rich(int month,int seed=5){
        var w=World.Create(seed);var s=w.Me;w.Month=month;s.Cash=3_000_000_000;s.Machines.Add(new(Power.Newest(month),300,month,0));w.Divide(s,.6,.3);return (w,s);
    }
    public static void Makers(){
        foreach(int year in new[]{2019,2021,2023,2025,2027,2029}){
            var (w,s)=Rich(Dates.At(year,7));if(year<2023){s.Machines.Clear();s.Machines.Add(new(Power.Newest(w.Month),year==2019?4:30,w.Month,0));}
            Console.WriteLine($"=== {year}, {Dates.Short(s.PF())} ПФ, {w.TB(s):F1} ТБ, аренда {w.RentPrice():F0}");
            for(int i=0;i<Market.Niches.Length;i++){
                var n=Market.Niches[i];if(n.From>w.Month)continue;
                var clock=System.Diagnostics.Stopwatch.StartNew();var d=Engineer.ForNiche(w,s,Design.Basic(),i,4);if(i==0)Console.WriteLine($"{clock.Elapsed.TotalMilliseconds:F1} мс");var bend=w.Guess(s);var t=Rules.Scores(d,bend);var c=Rules.Needs(d,bend);
                Console.WriteLine($"{n.Name,-24}{Dates.Short(d.Size*1e9),-10} нужно {n.Needs.Select((v,k)=>v*t[k]).Sum():F0} порог {Market.Floor(n,w.Month):F0} подходит {Market.Fit(n,t,w.Month):F2} облегчение {Market.Ease(n,Rules.SpeedOf(d,c,w.Month),d.Set[Knobs.Care]):F2} груз {c.Load:F3} цена {c.Load*n.Usage/1000*w.RentPrice():F2}/{n.Budget} скор {Rules.SpeedOf(d,c,w.Month):F0} риск {c.Risk:F1} | "+
                    string.Join(" ",Enumerable.Range(1,Knobs.Count-1).Select(k=>Knobs.All[k].Levels[d.Set[k]].Name.Split(' ')[0])));
            }
        }
    }
    static void Selling(){
        var w=World.Create(5);var s=w.Me;w.Studios.RemoveRange(1,w.Studios.Count-1);
        s.Models.Add(Ready(w,Design.Basic()));
        Expect(w.Offer(s,0,0,8)&&!w.Offer(s,0,3,8)&&!w.Offer(s,0,0,0)&&!w.Offer(s,5,0,8),"offers");
        for(int i=0;i<6;i++)w.Step();
        Expect(s.Offers[0].Clients>0&&s.Pages[^1].Income>0,"the first niche pays in 2019");
        double busy=s.Busy,clients=s.Offers[0].Clients;Expect(busy>0,"clients take power");
        w.Divide(s,1,0);w.Step();Expect(s.Offers[0].Clients<clients*.5,"without power clients leave");
        for(int k=0;k<Market.Niches.Length;k++){var n=Market.Niches[k];
            Expect(n.Needs.Length==Skills.Count&&Math.Abs(n.Needs.Sum()-1)<1e-9,"needs of "+n.Name);
            for(int m=n.From;m<Dates.Last;m++)Expect(Market.Size(k,m+1)>=Market.Size(k,m)&&Market.Size(k,m)<=n.Peak,"size of "+n.Name);}
        Expect(w.Raise(s,.1)&&!w.Raise(s,.1)&&s.Owned==.9,"one round at a time");
    }
    // The numbers shown before a decision come true if nobody else moves.
    static void Promises(){
        var w=World.Create(5);var s=w.Me;w.Studios.RemoveRange(1,w.Studios.Count-1);
        s.Models.Add(Ready(w,Design.Basic()));w.Rent(s,40);s.Cash=50_000_000;
        var before=w.Outlook(s,0,s.Models[0],8);w.Offer(s,0,0,8);long cash=w.Forecast(s)-s.Cash,had=s.Cash;w.Step();
        Expect(Near(s.Offers[0].Clients,before.Soon,.03),$"clients in a month {before.Soon} and {s.Offers[0].Clients}");Expect(Near(s.Cash-had,cash,.05),$"cash in a month {cash} and {s.Cash-had}");
        for(int i=0;i<11;i++){w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);}
        Expect(Near(s.Offers[0].Clients,before.Later,.1),$"clients in a year {before.Later} and {s.Offers[0].Clients}");
        Expect(w.Outlook(s,0,s.Models[0],1e6).Later<s.Offers[0].Clients*.06,"a mad price drives everybody away");
        static bool Near(double a,double b,double part)=>Math.Abs(a-b)<=Math.Max(2,Math.Abs(b)*part);
    }
    static void Saving(){
        var a=World.Create(9);for(int i=0;i<30;i++){Play(a,Even);a.Step();}
        var b=World.Decode(a.Encode());Expect(a.Encode()==b.Encode(),"a save is complete");
        for(int i=0;i<30;i++){Play(a,Even);a.Step();Play(b,Even);b.Step();}
        Expect(a.Encode()==b.Encode(),"a loaded campaign goes the same way");
    }
    static void Campaigns(){
        int alive=0,rivals=0;double grown=0;const int games=6;
        for(int seed=1;seed<=games;seed++){
            var w=World.Create(seed);var sales=new List<long>();
            while(!w.Over){Play(w,Even);w.Step();if(w.Month%24==0)sales.Add(w.Me.Sales());
                foreach(var s in w.Studios)Expect(s.Train+s.Serve<=1+1e-9&&s.PF()>=0&&double.IsFinite(s.PF())&&s.Offers.All(o=>double.IsFinite(o.Clients)&&o.Clients>=0),"numbers stay sound");}
            if(!w.Me.Closed){alive++;grown+=sales.Zip(sales.Skip(1)).Count(p=>p.Second>p.First)/(sales.Count-1d);}
            rivals+=w.Studios.Skip(1).Count(s=>!s.Closed);
        }
        Console.WriteLine($"Survived {alive} of {games}, rivals alive at the end {rivals/(double)games:F1}, growth in {grown/Math.Max(1,alive):P0} of two-year steps");
        Expect(alive>=games-1,"a careful player survives");Expect(rivals>=games*2,"rivals remain");Expect(grown/Math.Max(1,alive)>=.75,"the business keeps growing");
    }
}
