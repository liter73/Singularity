using Singularity;
// The rules of the campaign: sites on the map, automation, people, models made in stages, families and buyers.
static partial class CampaignTests {
    static int failed;
    static void Expect(bool good,string what){lock(typeof(CampaignTests))if(!good){failed++;Console.WriteLine("Failed: "+what);}}
    static readonly double[] Flat=new double[Knobs.Count];
    static bool Near(double a,double b,double part)=>Math.Abs(a-b)<=Math.Max(2,Math.Abs(b)*part);
    static double[] Marks(Design d)=>Rules.Tests(d,Rules.Minds(d,Flat));
    static Model Ready(Design d,string name="М"){var n=Rules.Needs(d,Flat);var minds=Rules.Minds(d,Flat);return new(){Name=name,Family=name,Design=d,Minds=minds,Scores=Rules.Tests(d,minds),Load=n.Load,Speed=n.Speed};}
    // Puts a finished model on sale without a training.
    static Model Sell(World w,Studio s,Design d,string name="М",params double[] price){
        var m=Ready(d,name);m.Auto=price.Length==0;s.Models.Add(m);m.Price=price.Length==0?w.Prices(s,m,World.Usual(s,m.Home)):price;
        Expect(w.Launch(s,m),"a release: "+w.LaunchBlock(s,m,0,0));return m;
    }
    // A world without rivals where nothing happens by itself.
    static World Alone(int seed=5){var w=World.Create(seed);Quiet(w);return w;}
    static void Quiet(World w){w.Studios.RemoveRange(1,w.Studios.Count-1);w.Me.Policy.On=false;w.Me.Crew.Auto=false;}
    static void Pass(World w,int months=1){for(int i=0;i<months;i++){w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);}}
    // A large studio in some later month that knows everything published by then.
    static (World,Studio) Rich(int month,int seed=5){
        var w=World.Create(seed);var s=w.Me;w.Month=month;w.Bourse=w.Quiet();s.Cash=3_000_000_000;s.Policy.On=false;s.Crew.Auto=false;s.Crew.Engineers=s.Crew.WantEngineers=2_000;s.Crew.Researchers=s.Crew.WantResearchers=500;s.Skilled=200;
        foreach(var x in Science.Studies.Where(x=>x.From<=month)){w.Papers[x.Code]=new(x.From,"");s.Learn(x.Code);}
        int best=Power.Newest(month,2);s.Sites.Add(new(){Kind=Plot.Own,State="TX",MW=200,Cooling=2,Since=month,Racks=[new(best,(int)Math.Ceiling(2400/Power.Machines[best].PF),month,0)]});return (w,s);
    }
    static Design Late(){
        var d=Design.Basic(170);foreach(var (k,v) in new[]{(Knobs.Depth,11),(Knobs.Images,3),(Knobs.Voice,2),(Knobs.Video,2),(Knobs.Act,2),(Knobs.Fusion,1),(Knobs.Raters,6),(Knobs.Tasks,6),(Knobs.Thinking,5),(Knobs.Context,10),(Knobs.Experts,5)})d=d.With(k,v);
        return d;
    }
    static void Complete(World w,Studio s,bool side=false){var p=side?s.Side:s.Project;foreach(var t in p.Stages)t.Done=1;int had=s.Models.Count;w.Step();Expect(s.Models.Count>had,"a finished model "+p.Name);}

    // Names of single checks run only them.
    public static int Run(params string[] only){
        failed=0;
        Action[] all=[Land,Building,Servers,Exchange,Automation,Queue,Team,Stages,Heavier,Lineup,Patience,Making,Causes,Studying,Families,Buyers,Selling,Tooling,Openness,Names,Promises,Runway,Lending,Books,Crowds,Shelf,Handover,Judging,Hints,Crown,Aims,Foresight,Premiere,Saving,Statistics,Deadline,Beginners,Campaigns,
            Entries,Alone_,Afterwards,Newcomers,Reflection,OpenLab,Gadgets,Specials,Tutoring,Pocketful,Duel,Codes_,Epilogues,Rumours,Hiring];
        if(only.Length>0)all=all.Where(t=>only.Contains(t.Method.Name)).ToArray();
        Parallel.ForEach(all,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},t=>{try{t();}catch(Exception e){Expect(false,t.Method.Name+": "+e.Message+e.StackTrace?.Split('\n').FirstOrDefault());}});
        Console.WriteLine(failed==0?only.Length>0?$"{all.Length} checks: True":"Sites, automation, people, stages, families, buyers, saves and automatic campaigns: True":failed+" checks failed");
        return failed==0?0:1;
    }
    // Every state differs from the others and the numbers follow from tariff, climate and grid.
    static void Land(){
        Expect(States.All.Length==48&&States.All.Select(t=>t.Code).Distinct().Count()==48,"forty-eight states");
        foreach(var t in States.All){
            Expect(t.Tariff is >4 and <25&&t.Mean is >3 and <24&&t.Grid>0&&t.Wait>0&&t.Build is >.8 and <1.4,"figures of "+t.Name);
            for(int c=0;c<Power.Standards.Length;c++)Expect(Power.Pue(t,c) is >1 and <1.5&&(c==0||Power.Pue(t,c)<Power.Pue(t,c-1)),"cooling of "+t.Name);
        }
        // Electricity of one kilowatt of servers for a month: hours, tariff and what the cooling takes.
        var texas=States.Get("TX");Expect(Math.Abs(World.Current(texas,0)-730*.0635*Power.Pue(texas,0))<1e-9,"the bill of a kilowatt");
        Expect(World.Current(States.Get("CA"),0)>World.Current(texas,0)*2.5&&Power.Pue(States.Get("ND"),0)<Power.Pue(States.Get("FL"),0),"a dear state and a hot state");
        for(int i=1;i<Power.Machines.Length;i++)Expect(Power.Machines[i].PF/Power.Machines[i].KW>Power.Machines[i-1].PF/Power.Machines[i-1].KW,"newer servers do more with a kilowatt");
    }
    static void Building(){
        var w=Alone();var s=w.Me;var land=States.Get("IA");
        Expect(s.PF()==1&&s.Sites.Count==1&&s.Sites[0].Kind==Plot.Office,"a studio starts with one server in the office");
        Expect(w.FoundBlock(s,land,Plot.Own,2,0).Contains("от 5")&&w.FoundBlock(s,land,Plot.Own,50,2)!=""&&w.FoundBlock(s,land,Plot.Own,1e6,0).Contains("Сеть")&&w.FoundBlock(s,land,Plot.Hall,5,0)!=""&&w.FoundBlock(s,land,Plot.Own,double.NaN,0)!="","bad plans are refused");
        Expect(w.FoundBlock(s,land,Plot.Own,40,0).Contains("денег"),"a poor studio does not build");
        s.Cash=2_000_000_000;double free=w.Vacant(land);long cost=w.BuildCost(land,20,0);int months=w.BuildMonths(land,20,Job.Found);
        Expect(w.Found(s,land,Plot.Own,20,0)&&!w.Found(s,land,Plot.Own,20,0)&&Math.Abs(free-w.Vacant(land)-20)<1e-9,"a building site takes its part of the grid");
        var x=s.Sites[1];Expect(x.MW==0&&w.FillBlock(s,x,1).Contains("строится")&&!w.Expand(s,x,10),"nothing works before the end");
        Pass(w,months-1);Expect(x.MW==0,"not a month earlier");Pass(w);Expect(x.MW==20&&x.Work==null,"the building is ready in time");
        long paid=-s.Pages.Sum(p=>p.Sums[(int)Costs.Places]);Expect(Near(paid,cost,.01),$"the building is paid for in months {paid} {cost}");
        months=w.BuildMonths(land,10,Job.Expand);Expect(months<w.BuildMonths(land,10,Job.Found)&&w.Expand(s,x,10),"a larger site");Pass(w,months);Expect(x.MW==30,"it has grown "+x.MW);
        while(w.Month<Power.Standards[1].From)Pass(w);
        Expect(w.Fill(s,x,10),"servers for the site "+w.FillBlock(s,x,10));Pass(w,2);double full=x.PF(),pue=x.Pue(),bill=World.Bill(x);
        Expect(!w.Refit(s,x,0)&&!w.Refit(s,x,2)&&w.Refit(s,x,1),"new cooling");Pass(w);Expect(Math.Abs(x.PF()-full/2)<1e-6,"half of the halls stand still");
        while(x.Work!=null)Pass(w);Expect(x.PF()==full&&x.Cooling==1&&x.Pue()<pue&&World.Bill(x)<bill,"less electricity after the work");
        Expect(w.RefitBlock(s,s.Sites[0],1)!="","an office keeps its fans");
        // A site can be given up, but not the last one.
        long cash=s.Cash,worth=w.Worth(x);Expect(w.Leave(s,x)&&s.Cash==cash+worth&&!w.Leave(s,s.Sites[0]),"a site is sold");
        var hall=States.Get("WY");Expect(w.Found(s,hall,Plot.Hall,1,0),"a hall");Pass(w,2);Expect(s.Sites[^1].MW==1&&World.Fee(s.Sites[^1])==World.HallFee*1000,"a hall is rented by the kilowatt");
        Expect(w.Expand(s,s.Sites[^1],1)&&w.Abandon(s,s.Sites[^1])&&!w.Abandon(s,s.Sites[^1]),"work is called off");
    }
    static void Servers(){
        var w=Alone();var s=w.Me;s.Cash=3_000_000;var office=s.Sites[0];
        Expect(w.FillBlock(s,office,20).Contains("электричества"),"the office is short of current");
        Expect(w.Fill(s,office,2)&&s.PF()==1,"servers do not work before delivery");Pass(w);Expect(s.PF()==3&&Math.Abs(w.TB(s)-.384)<1e-9,"delivery adds power and memory");
        double before=s.PF();Expect(w.Rent(s,10)&&s.PF()==before+10&&!w.Rent(s,-1)&&!w.Rent(s,1e12)&&!w.Rent(s,double.NaN),"rent");
        w.Step();long month=(long)(10*w.RentPrice());Expect(Math.Abs(-s.Pages[^1].Sums[(int)Costs.Rent]-month)<2,"rent is paid monthly at the price of the month");
        w.Rent(s,0);Expect(w.Sign(s,10,24)&&s.LeasedPF()==10&&s.Leases[0].Monthly<10*w.RentPrice(),"a long contract is cheaper than rent");
        // Clients are served first, training takes what is left, and the player may divide the pool by hand.
        Expect(!w.Divide(s,1.4,false)&&!w.Divide(s,double.NaN,false)&&w.Divide(s,.7,false)&&s.Keep==.7&&!s.Balance&&w.Divide(s,.7,true),"the pool is divided");
        // Old servers leave, the same electricity gives more.
        s.Leases.Clear();s.Cash=200_000_000;w.Month=Dates.At(2021,1);w.Bourse=w.Quiet();double old=office.PF();var plan=w.SwapPlan(s,office,1,1e9);
        Expect(plan.In>0&&plan.Out>0&&w.Swap(s,office,1,1e9)&&office.Draw()<=office.MW+1e-9,"old servers are replaced");Pass(w,2);Expect(office.PF()>old&&office.Racks.Any(b=>b.Machine==1),"and the site does more");
    }
    // Everybody who buys and sells computing power makes its price.
    static void Exchange(){
        var w=World.Create(3);Expect(w.RentPrice()/w.Fair() is >.7 and <1.5,$"a calm start {w.RentPrice()/w.Fair():F2}");
        var past=new List<double>();while(w.Month<Dates.At(2026,1)){foreach(var x in w.Studios)x.Cash=Math.Max(x.Cash,5_000_000);Bot.Play(w,w.Me);w.Step();past.Add(w.RentPrice()/w.Fair());}
        double Mean(int year,int from,int count)=>past.Skip(Dates.At(year,from)-1).Take(count).Average();
        Expect(Mean(2023,4,12)>1.5*Mean(2021,6,12)&&Mean(2025,7,6)<Mean(2023,4,12)*.75,$"the run after the first chat assistants comes and goes {Mean(2021,6,12):F2} {Mean(2023,4,12):F2} {Mean(2025,7,6):F2}");
        Expect(past.Zip(past.Skip(1)).All(p=>p.Second/p.First is >.6 and <1.6)&&past.Max()/past.Min()>1.8,"the price moves step by step, but it does move");
        Expect(w.Bourse.Past.Count==w.Month&&w.Bourse.Past.All(q=>q.Price>0&&q.Supply>0&&q.Others>=0&&q.Studios>=0&&q.Studios+q.Others<q.Supply*1.4),"every month is written down");
        // A rush of the studios makes power dearer for all, and the clouds build more.
        var a=World.Decode(w.Encode());var b=World.Decode(w.Encode());
        double Halls(World x)=>x.Bourse.Clouds+x.Bourse.Coming.Sum(h=>h.PF);
        foreach(var x in new[]{a,b}){foreach(var s in x.Studios){s.Cash=9_000_000_000_000;s.Policy.On=false;}for(int i=0;i<14;i++){foreach(var s in x.Studios)x.Rent(s,x==b?s.Rented+x.Vacant(s):0);x.Step();}}
        Expect(b.RentPrice()>a.RentPrice()*1.25&&Halls(b)>Halls(a)*1.05,$"a rush {a.RentPrice():F0} {b.RentPrice():F0}, halls {Halls(b)/Halls(a):P0}");
        // A contract keeps its price. In a shortage the long one is cheaper than the rent, in a glut it is not worth it.
        var v=Alone();var me=v.Me;me.Cash=90_000_000;double fair=v.Fair();
        v.Bourse.Price=fair*2;Expect(v.Forward(24)<v.Forward(12)&&v.Forward(12)<v.Forward(6)&&v.Forward(6)<v.RentPrice()&&v.Forward(24)<.6*v.RentPrice(),"a shortage passes, long contracts know it");
        v.Bourse.Price=fair*.55;Expect(v.Forward(6)>v.RentPrice(),"nobody sells a glut for long");v.Bourse.Price=fair;
        Expect(!v.Sign(me,5,7)&&!v.Sign(me,-1,12)&&!v.Sign(me,1e9,12)&&!v.Sign(me,double.NaN,12)&&v.Sign(me,5,12),"terms of contracts");long pay=me.Leases[0].Monthly;Expect(Math.Abs(pay-5*v.Forward(12))<2,"the price of the day");
        double pf=me.PF();Pass(v,3);Expect(me.Leases[0].Monthly==pay&&me.PF()==pf,"three months later it is the same");Pass(v,9);Expect(me.Leases.Count==0&&me.PF()==pf-5,"it ends in time");
        // A studio can sell what it does not need: by the month to whoever comes or for a term at a known price.
        me.Sites[0].Racks=[new(0,8,v.Month,0)];Expect(!v.Give(me,8,12)&&!v.Give(me,-1,12)&&v.Give(me,4,12)&&me.PF()==4,"four of eight are given away for a year");
        Pass(v);long got=me.Pages[^1].Sums[(int)Costs.Spare];me.Policy.Sell=false;Pass(v);long fixed_=me.Pages[^1].Sums[(int)Costs.Spare];Expect(got>fixed_&&fixed_>0,$"spare power is sold only when the studio wants it {got} {fixed_}");
        // The analysts look a year ahead, and in a calm time they are not far from the truth.
        var c=World.Create(8);while(c.Month<30){Bot.Play(c,c.Me);c.Step();}var seen=c.Quotes(12);double off=0;for(int i=0;i<12;i++){Bot.Play(c,c.Me);c.Step();off+=Math.Abs(Math.Log(c.RentPrice()/seen[i]))/12;}Expect(seen.Length==12&&off<.35,$"a forecast of the price is wrong by {off:P0}");
    }
    // The people of the studio follow the rules that the player sets, and nothing else.
    static void Automation(){
        World Year(Action<Policy> rule,int months=30,long cash=900_000_000){
            var w=World.Create(3);w.Studios.RemoveRange(1,w.Studios.Count-1);var s=w.Me;s.Cash=cash;s.Skilled=30;s.Crew.Auto=false;rule(s.Policy);
            for(int i=0;i<months;i++)Pass(w);return w;
        }
        var off=Year(o=>o.On=false).Me;Expect(off.PF()==1&&off.Sites.Count==1&&off.Rented==0&&off.Done.Count==0,"without rules nobody buys anything");
        var on=Year(o=>{}).Me;Expect(on.OwnPF()>20&&on.Sites.Count>1&&on.Done.Count>0,$"the rules build a pool by themselves {on.OwnPF()} {on.Sites.Count}");
        Expect(!Year(o=>o.Found=false).Me.Sites.Any(x=>x.Kind!=Plot.Office),"no new sites");
        Expect(Year(o=>o.Fill=o.Cloud=false).Me.PF()<=on.PF()/4,"no new servers");
        Expect(Year(o=>o.Cloud=false).Me.Rented==0&&Year(o=>o.Fill=o.Found=false).Me.Rented>0,"the cloud when it is allowed");
        long Spent(Studio s)=>-s.Pages.Sum(p=>p.Sums[(int)Costs.Machines]+p.Sums[(int)Costs.Places]);long calm=Spent(Year(o=>o.Spend=.1,10,12_000_000).Me),bold=Spent(Year(o=>o.Spend=.9,10,12_000_000).Me);Expect(calm<bold,$"a small part of the money {calm} {bold}");
        var first=on.Sites.Where(x=>x.Kind!=Plot.Office).Select(x=>x.State).ToArray();var elsewhere=Year(o=>o.Avoid=[..first]).Me;Expect(elsewhere.Sites.Count>1&&!elsewhere.Sites.Any(x=>x.Kind!=Plot.Office&&first.Contains(x.State)),"a state the player avoids stays empty");
        // Each taste finds another kind of place.
        var q=World.Create(4);string Place(int taste){q.Me.Policy.Taste=taste;return q.Advise(q.Me,20,0).Code;}
        Expect(World.Current(States.Get(Place(1)),0)<=World.Current(States.Get(Place(2)),0)&&States.Wait(States.Get(Place(2)),0)<=States.Wait(States.Get(Place(1)),0),"cheap current or a quick start");
        // The reserve is never spent.
        var poor=World.Create(3);poor.Me.Policy.Reserve=12;poor.Me.Policy.Spend=1;long had=poor.Me.Cash;Expect(poor.Spendable(poor.Me)<=Math.Max(0,had-12*(double)poor.Running(poor.Me)*.99),"the reserve stays");
    }
    // Servers and clouds are the same for everybody, so nobody can buy the whole world.
    static void Queue(){
        var (w,s)=Rich(Dates.At(2025,6));s.Cash=1_000_000_000_000;var x=s.Sites[^1];x.Racks=[new(3,1,w.Month,0)];x.MW=5_000;for(int i=0;i<3;i++)w.Orders.Add(0);
        int fits=w.Fits(s,x,1e15);long price=w.Price(3);double part=fits*Power.Machines[3].PF/w.Output();
        Expect(part>.1&&part<=Power.Part+1e-9,$"one studio gets a sixth of the servers: {part:P0}");
        Expect(w.Fill(s,x,fits)&&w.Fits(s,x,1e15)==0&&w.FillBlock(s,x,1).Contains("продадут"),"the queue ends");
        Expect(w.Price(3)>price&&w.Price(3)<=price*1.5,"a rush makes servers dearer for all");
        w.Step();Expect(w.Fits(s,x,1e15)>0,"the next month opens the queue again");
        double room=w.Vacant(s);Expect(room>0&&!w.Rent(s,room*1.01)&&w.Rent(s,room)&&w.Vacant(s)<1e-3&&!w.Sign(s,room*.1,12),"rent and contracts share one part of the cloud");
        Expect(w.Rent(s,0)&&w.Sign(s,room*.5,12)&&w.Vacant(s)<room*.51,"a contract takes its part");
        // The place counts the last year and not the last month.
        var v=World.Create(6);var a=v.Studios[1];var b=v.Studios[2];foreach(var y in v.Studios)y.Track["share"]=[1];
        a.Track["share"]=[..Enumerable.Repeat(10d,11),0];b.Track["share"]=[..Enumerable.Repeat(1d,11),30];Expect(v.Place(a)==1&&v.Place(b)==2,"one good month does not win");
    }
    static void Team(){
        var w=Alone();var s=w.Me;s.Cash=100_000_000;
        Expect(!w.Hire(s,-1,5,false)&&!w.Hire(s,5,0,false)&&!w.Hire(s,double.NaN,5,false)&&w.Hire(s,20,40,false),"hiring");
        Pass(w);Expect(s.Crew.Engineers is >5 and <8,"new people come one by one "+s.Crew.Engineers);Pass(w,40);Expect(s.Crew.Engineers==40&&s.Crew.Researchers==20,"the team is complete");
        long pay=w.Payroll(s);w.Hire(s,2,5,false);Pass(w,12);Expect(s.Crew.Engineers<=8&&w.Payroll(s)<pay/2,"a smaller team costs less");
        // Science needs people and no servers at all.
        var a=Alone();var b=Alone();foreach(var v in new[]{a,b}){v.Me.Cash=500_000_000;v.Me.Crew.Researchers=v.Me.Crew.WantResearchers=30;}
        b.Me.Sites[0].Racks=[new(0,8,0,0)];for(int i=0;i<18;i++){Pass(a);Pass(b);}Expect(a.Me.Learned.Count>3&&a.Me.Learned.SequenceEqual(b.Me.Learned),"servers do not speed up studies");
        var few=Alone();few.Me.Cash=500_000_000;few.Me.Crew.Researchers=few.Me.Crew.WantResearchers=2;for(int i=0;i<18;i++)Pass(few);Expect(few.Me.Learned.Count<a.Me.Learned.Count,"people do");
        var auto=World.Create(5);Expect(auto.Advice(auto.Me) is {Engineers:>=3,Researchers:>=4},"a studio knows whom it needs");
    }
    // A model goes through four stages. Each of them needs its own thing: people, power, time.
    static void Stages(){
        var w=Alone();var s=w.Me;var d=Design.Basic(40);
        Expect(w.TrainBlock(s,d)=="","a small model fits the first server: "+w.TrainBlock(s,d));
        Expect(w.TrainBlock(s,d.With(Knobs.Size,150)).Contains("видеопамять"),"a large one does not");
        Expect(w.TrainBlock(s,d.With(Knobs.Size,999))!=""&&w.TrainBlock(s,new([1,2]))!=""&&w.TrainBlock(s,d.With(Knobs.Tasks,3)).Contains("исследование"),"bad settings are refused");
        s.Cash=100_000_000;s.Crew.Engineers=s.Crew.WantEngineers=30;
        Expect(w.Start(s,d,"Проба")&&!w.Start(s,d,"Проба"),"one main work at a time");var p=s.Project;
        Expect(p.Stages.Select(t=>t.Kind).SequenceEqual([Phase.Prepare,Phase.Read,Phase.Lessons,Phase.Check]),"four stages");
        double need=w.Ahead(s,p).Sum();int months=0;while(s.Project!=null&&months<40){Pass(w);months++;}
        Expect(s.Models.Count==1&&Math.Abs(months-Math.Ceiling(need))<=1&&s.Known.All(k=>k>0),$"the work takes the promised time {months} {need:F1}");
        Expect(months>=5,"even a small model takes months");Expect(s.Kin("Проба")?.Gen==1&&s.Models[0].Name=="Проба","it opens a family");
        // More power shortens the reading only to its limit, more people shorten the lessons.
        var g=Alone();g.Me.Cash=900_000_000;g.Start(g.Me,d,"Мера");var stages=g.Me.Project.Stages;var weak=World.Span(stages,.2,30);var strong=World.Span(stages,1e6,30);var crowd=World.Span(stages,1e6,1e6);var lonely=World.Span(stages,1e6,1);
        Expect(weak[1]>strong[1]&&Math.Abs(strong[1]-stages[1].Months)<1e-9&&crowd[2]<lonely[2]&&Math.Abs(crowd[2]-stages[2].Months)<1e-9,"power for reading, people for lessons");
        Expect(Rules.Reading(2_000)>Rules.Reading(2)*1.7&&Rules.Team(2_000)>Rules.Team(2)*5,"a large model needs months and a crowd");
        // Lessons can start early, the model has read less then.
        Expect(!g.Hurryup(g.Me,g.Me.Project),"nothing to stop yet");while(g.Me.Project.Now.Kind!=Phase.Read||g.Me.Project.Now.Done<.3)Pass(g);
        Expect(g.Hurryup(g.Me,g.Me.Project)&&g.Me.Project.Now.Kind==Phase.Lessons,"an early end of the reading");while(g.Me.Project!=null)Pass(g);Expect(g.Me.Models[0].Done is >.2 and <1&&g.Me.Models[0].Minds.Sum()<s.Models[0].Minds.Sum(),"an unfinished model is weaker");
        // Three ways out of a setback, chosen in advance.
        for(int way=0;way<3;way++){
            var (x,me)=Rich(Dates.At(2024,6));x.Studios.RemoveRange(1,x.Studios.Count-1);Expect(x.Start(me,Design.Basic(150).With(Knobs.Pace,6),"Срыв"),"a training "+x.TrainBlock(me,Design.Basic(150)));
            var q=me.Project;Expect(!x.Recover(me,q,way),"no setback before the reading");q.Stages[0].Done=1;q.Stages[1].Done=.5;double work=q.Stages[1].Work;int pace=q.Design.Set[Knobs.Pace];
            Expect(x.Recover(me,q,way)&&!x.Recover(me,q,3),"a way out");
            Expect(way switch{0=>q.Now.Done<.5&&q.Now.Work==work,1=>q.Design.Set[Knobs.Pace]==pace-2&&q.Now.Done<.5,_=>q.Now.Done==.5&&q.Scars==1},"what the way "+way+" costs");
        }
        for(int i=0;i<Knobs.SizeSteps;i++){var a=Rules.Needs(d.With(0,i),Flat);var b=Rules.Needs(d.With(0,i+1),Flat);Expect(b.Memory>a.Memory&&b.Work>a.Work&&b.Texts>a.Texts,"needs grow with size "+i);}
        Expect(w.Leap(s,w.Tried(s)*4.4)==0&&w.Leap(s,w.Tried(s)*20)>1.9,"a step far beyond the experience is risky");
        // Trials show where the peak of a setting is.
        var t=Alone();t.Me.Cash=50_000_000;t.Me.Crew.Researchers=t.Me.Crew.WantResearchers=12;double knew=t.Me.Known[Knobs.Depth];Expect(t.Try(t.Me,Knobs.Depth)&&!t.Try(t.Me,Knobs.Depth)&&!t.Try(t.Me,Knobs.Attention),"a trial measures a smooth setting");
        Pass(t,3);Expect(t.Me.Known[Knobs.Depth]>knew+.3&&t.Me.Trial.Count==0,"a trial teaches");var doubt=t.Doubt(t.Me,Knobs.Depth);double truth=t.Guess(t.Me)[Knobs.Depth]/t.Me.Known[Knobs.Depth];Expect(doubt.Low<=truth+1e-9&&truth<=doubt.High+1e-9&&doubt.High-doubt.Low<1.4,"the peak is inside the doubt");
    }
    // Every next generation is a longer and a heavier work than the one before it.
    static readonly (double Size,int Year)[] Eras=[(1.5,2019),(10,2020),(100,2022),(700,2024),(3_000,2026),(9_000,2028)];
    static void Heavier(){
        var spans=new List<double>();var works=new List<double>();var teams=new List<double>();
        foreach(var (size,year) in Eras){
            var (w,s)=Rich(Dates.At(year,6));s.Skilled=size/4;
            var d=Design.Basic(Knobs.StepOf(size)).With(Knobs.Raters,year<2022?0:5).With(Knobs.Tasks,year<2024?0:6).With(Knobs.Thinking,year<2024?0:5).With(Knobs.Act,year<2026?0:2);
            var stages=w.Stages(s,Origin.New,d,Flat);spans.Add(World.Span(stages,1e12,1e12).Sum());works.Add(w.Needs(s,d,Flat).Work);teams.Add(Rules.Team(size));
        }
        string said=string.Join(" ",spans.Select(m=>m.ToString("F1")));
        Expect(spans.Zip(spans.Skip(1)).All(p=>p.Second>p.First+.8),"every generation takes longer: "+said);
        Expect(spans[0] is >6 and <9&&spans[^1] is >24 and <32,"from eight months to two years and a half: "+said);
        Expect(works.Zip(works.Skip(1)).All(p=>p.Second>p.First*3)&&teams.Zip(teams.Skip(1)).All(p=>p.Second>p.First*1.4),"more power and more people every time");
    }
    // One large model of a generation and smaller ones made of it. They come out together and each has its own buyers.
    static void Lineup(){
        Expect(Tiers.All.Length==7&&Tiers.All.All(t=>t.About.EndsWith('.')&&t.Name.Length<=20)&&Tiers.All.Select(t=>t.Suffix).Distinct().Count()==7,"seven places in a generation");
        var (w,s)=Rich(Dates.At(2025,1));w.Studios.RemoveRange(1,w.Studios.Count-1);s.Skilled=400;var big=Engineer.ForNiche(w,s,Design.Basic(),6,8);
        Expect(w.Start(s,big,"Север",null,[new(Tier.Middle),new(Tier.Small),new(Tier.Phone)]),"a generation "+w.TrainBlock(s,big));var p=s.Project;Expect(w.NextGen(s,"Север")==2&&w.NextGen(s,"Юг")==1,"a plan made meanwhile is about the next generation");
        // The second team begins as soon as the large model has read its texts.
        p.Stages[0].Done=1;w.Step();Expect(s.Side==null&&p.Now.Kind==Phase.Read,"nothing to copy yet");p.Stages[1].Done=1;w.Step();
        Expect(s.Side is {Tier:Tier.Middle}&&s.Side.Family=="Север"&&s.Project==p,"the middle one starts from the base "+s.Side?.Name);
        Complete(w,s,true);var middle=s.Models[^1];Expect(middle.Tier==Tier.Middle&&middle.Out<0&&middle.Gen==1,"it waits for the large one");
        Expect(w.LaunchBlock(s,middle,0,0).Contains("флагман"),"a generation begins with its flagship: "+w.LaunchBlock(s,middle,0,0));
        while(s.Project!=null){foreach(var t in p.Stages)t.Done=1;w.Step();}var flagship=s.Models.Find(m=>m.Tier==Tier.Flagship);
        Expect(w.Launch(s,flagship)&&middle.Live,"the flagship brings the ready ones along");
        while(s.Side!=null||s.Line.Any(f=>f.Kind!=Origin.Update)){foreach(var t in s.Side?.Stages??[])t.Done=1;w.Step();}
        var small=s.Models.Find(m=>m.Tier==Tier.Small);var phone=s.Models.Find(m=>m.Tier==Tier.Phone);
        Expect(small is {Live:true}&&phone is {Live:true,Home:4},"the rest comes out by itself");
        Expect(flagship.Design.Size/middle.Design.Size is >4 and <9&&flagship.Design.Size/small.Design.Size is >25 and <60,$"sizes {flagship.Design.Size:F0} {middle.Design.Size:F0} {small.Design.Size:F1}");
        double Mark(Model m)=>m.Scores.Take(5).Average();Expect(Mark(flagship)>Mark(middle)+25&&Mark(middle)>Mark(small)+25&&flagship.Load>middle.Load*2&&middle.Load>small.Load*2,$"weaker and cheaper: {Mark(flagship):F0} {Mark(middle):F0} {Mark(small):F0}, {flagship.Load:F2} {middle.Load:F2} {small.Load:F2}");
        Expect(small.Design.Size>0&&s.Models.All(m=>m.Gen==1&&m.Family=="Север"),"one number for all of them");
    }
    // A month without money does not cancel the smaller models of a generation: they wait for their turn.
    static void Patience(){
        var (w,s)=Rich(Dates.At(2025,1));w.Studios.RemoveRange(1,w.Studios.Count-1);s.Skilled=400;s.Helper=s.Policy.Sell=false;var big=Engineer.ForNiche(w,s,Design.Basic(),6,8);
        Expect(w.Pause(s)=="","an empty line waits for nothing");Expect(w.Start(s,big,"Север",null,[new(Tier.Middle),new(Tier.Small),new(Tier.Flagship,Origin.Update)]),"a generation");var p=s.Project;
        Expect(w.Pause(s).Contains("прочитает"),"the second team waits for the base: "+w.Pause(s));p.Stages[0].Done=p.Stages[1].Done=1;long purse=s.Cash;s.Cash=-1_000_000;w.Step();
        Expect(s.Side==null&&p.Line.Count==3&&w.Pause(s).Contains("денег"),$"no money, the line of {p.Line.Count} stays: "+w.Pause(s));
        while(s.Project!=null){foreach(var t in p.Stages)t.Done=1;s.Cash=-1_000_000;w.Step();}
        Expect(s.Side==null&&s.Line.Count(f=>f.Kind==Origin.Student)==2,"it stays after the release too: "+string.Join(", ",s.Line.Select(f=>f.Kind+" "+f.Tier)));
        s.Cash=purse;w.Step();Expect(s.Side is {Tier:Tier.Middle}&&s.Line.Count==2&&w.Pause(s)=="","with money the work goes on "+s.Side?.Name);
        Complete(w,s,true);Expect(s.Side is {Tier:Tier.Small},"and the next one follows");Complete(w,s,true);
        Expect(s.Side==null&&s.Line.Count==1&&w.Pause(s).Contains("свежие тексты"),"an update waits for new texts: "+w.Pause(s));
        // What can never be made leaves the line.
        s.Line.Insert(0,new(Tier.Middle,Origin.Student,0,"Нет такой"));w.Step();Expect(s.Line.Count(f=>f.Base=="Нет такой")==0,"no teacher, no pupil");
    }
    // Every setting has to matter, and buyers have to want different models.
    static void Making(){
        var early=World.Create(5);for(int k=0;k<Knobs.Count;k++){var knob=Knobs.All[k];Expect(early.Me.Can(k,knob.Start),"start of "+knob.Name);Expect(knob.About.Length>20,"words of "+knob.Name);}
        int first=Enumerable.Range(0,Knobs.Count).Count(k=>early.Me.Choices(k).Length>1);Expect(first is >=10 and <=17,"settings of 2019: "+first);
        var d=Late();var was=Rules.Minds(d,Flat);var cost=Rules.Needs(d,Flat);
        for(int k=0;k<Knobs.Count;k++){
            var all=Enumerable.Range(0,Knobs.All[k].Levels.Length).Select(v=>d.With(k,v)).Select(x=>(Mind:Rules.Minds(x,Flat),Test:Marks(x),Need:Rules.Needs(x,Flat))).ToArray();
            Expect(all.Any(o=>!o.Mind.SequenceEqual(was)||o.Need!=cost),"nothing depends on "+Knobs.All[k].Name);
            if(k is Knobs.Size or Knobs.Method or Knobs.Backups or Knobs.Home)continue;
            bool Best(int a)=>all.All(o=>o==all[a]||all[a].Mind.Zip(o.Mind).All(p=>p.First>=p.Second)&&all[a].Test.Zip(o.Test).All(p=>p.First>=p.Second)&&all[a].Need.Load<=o.Need.Load&&all[a].Need.Work<=o.Need.Work&&all[a].Need.Drill<=o.Need.Drill&&all[a].Need.Risk<=o.Need.Risk&&all[a].Need.Memory<=o.Need.Memory&&all[a].Need.Speed>=o.Need.Speed&&all[a].Need.Money<=o.Need.Money&&all[a].Need.Texts<=o.Need.Texts);
            Expect(!Enumerable.Range(0,all.Length).Any(Best),"one level is always right: "+Knobs.All[k].Name);
        }
        var (w,s)=Rich(Dates.At(2026,1));var made=Enumerable.Range(0,Market.Niches.Length).Where(i=>Market.Niches[i].From<=w.Month).AsParallel().AsOrdered().Select(i=>(Niche:i,Best:Engineer.ForNiche(w,s,Design.Basic(),i,4))).ToArray();
        double apart=0;int pairs=0;foreach(var a in made)foreach(var b in made)if(a.Niche<b.Niche){apart+=a.Best.Set.Zip(b.Best.Set).Skip(1).Count(p=>p.First!=p.Second);pairs++;}
        Console.WriteLine($"Best models of two niches differ in {apart/pairs:F1} settings of {Knobs.Count-1}");Expect(apart/pairs>=8,"niches want different models");
        foreach(var a in made)Expect(w.Fits(s,a.Best,w.Needs(s,a.Best,w.Guess(s)))&&a.Best.Set[Knobs.Home]==Market.Niches[a.Niche].Home,"the engineer keeps the limits "+Market.Niches[a.Niche].Name);
        // A studio that has measured everything beats one that has not.
        double gain=0;int count=0;for(int seed=1;seed<=4;seed++){
            var (x,me)=Rich(Dates.At(2025,1),seed);
            foreach(int niche in new[]{5,8,14}){
                double Score(double known){Array.Fill(me.Known,known);var best=Engineer.ForNiche(x,me,Design.Basic(),niche,4);Array.Fill(me.Known,1);var t=x.Scores(me,best,x.Guess(me));return Market.Points(Market.Niches[niche],t);}
                gain+=Score(1)-Score(0);count++;
            }
        }
        Console.WriteLine($"Trials add {gain/count:F0} points");Expect(gain/count>=6,"trials pay");
    }
    // Abilities have causes, tests have abilities. The player sees both, and they add up.
    static void Causes(){
        foreach(var d in new[]{Design.Basic(40),Design.Basic(150),Late()}){
            var parts=new List<Part>();var minds=Rules.Minds(d,Flat,1,parts);
            for(int i=0;i<Traits.Count;i++)Expect(Math.Abs(parts.Where(p=>p.Trait==i).Sum(p=>p.Points)-minds[i])<8,$"causes of «{Traits.Names[i]}» {parts.Where(p=>p.Trait==i).Sum(p=>p.Points):F0} {minds[i]:F0}");
            Expect(parts.All(p=>p.Why.Length>3&&!p.Why.Contains("дбавк")),"every cause has a name");
        }
        for(int i=0;i<Skills.Count;i++)Expect(Rules.Asks[i].Length>1&&Math.Abs(Rules.Asks[i].Sum(a=>a.Part)-1)<.02,"what a test asks for: "+Skills.Names[i]);
        // The weakest ability holds a test back: strong logic without knowledge does not pass it.
        var one=Late();var m=Rules.Minds(one,Flat);var whole=Rules.Tests(one,m);for(int i=0;i<Traits.Count;i++){var less=(double[])m.Clone();less[i]*=.4;var after=Rules.Tests(one,less);Expect(after.Zip(whole).All(p=>p.First<=p.Second+1e-9)&&after.Sum()<whole.Sum(),"an ability is needed somewhere: "+Traits.Names[i]);}
        Expect(Enumerable.Range(0,Skills.Count).All(i=>Marks(Design.Basic(40))[i]==0||Rules.Has(Design.Basic(40),i)),"no eyes, no test of eyes");
    }
    // Every study is reachable, opens something and keeps its promise.
    static void Studying(){
        var codes=Science.Studies.Select(x=>x.Code).ToHashSet();Expect(codes.Count==Science.Studies.Length,"codes of studies");
        foreach(var x in Science.Studies){
            Expect(x.After.All(a=>codes.Contains(a)&&Science.Get(a).From<=x.From),"order of "+x.Code);
            Expect(x.Opens.All(o=>o.From<=o.To&&o.To<Knobs.All[o.Knob].Levels.Length&&o.From>0),"levels of "+x.Code);
            Expect(x.From>0&&x.From<Dates.Last&&x.Name.Length<=30&&x.About.EndsWith('.')&&x.Real.EndsWith('.'),"words of "+x.Code);
        }
        for(int k=0;k<Knobs.Count;k++)for(int v=0;v<Knobs.All[k].Levels.Length;v++)Expect(Science.Studies.Sum(x=>x.Opens.Count(o=>o.Knob==k&&o.From<=v&&v<=o.To))==(Science.Gate(k,v)<0?0:1),"one key for "+Knobs.All[k].Name+" "+v);
        var w=Alone();var s=w.Me;s.Helper=false;s.Hide=true;s.Cash=500_000_000;s.Crew.Researchers=s.Crew.WantResearchers=60;
        Expect(!s.Can(Knobs.Clean,8)&&w.Pursue(s,"filter")&&!w.Pursue(s,"copies")&&w.StudyBlock(s,Science.Get("copies")).Contains("Отбор"),"a study waits for the one before it");
        double wait=w.StudyMonths(s,Science.Get("filter"));int months=0;while(!s.Has("filter")&&months<40){Pass(w);months++;}
        Expect(Math.Abs(months-Math.Ceiling(wait-1e-9))<=1&&months>=5,$"a study takes the promised time {wait} {months}");
        Expect(s.Can(Knobs.Clean,8)&&s.Firsts.Contains("filter")&&s.Secrets.Contains("filter")&&!w.Published("filter"),"the first in the world has a secret");
        double cost=w.StudyNeed(Science.Get("filter")),trust=s.Trust;Expect(w.Publish(s,"filter")&&s.Fame==1&&s.Trust>trust&&w.StudyNeed(Science.Get("filter"))<cost*.31,"a publication brings fame and helps everybody");
        Expect(!w.Publish(s,"filter")&&!w.Pursue(s,"filter"),"nothing is published twice");
        w.Pursue(s,"copies");while(!s.Has("copies")&&w.Month<40)Pass(w);Expect(s.Has("copies"),"the next study");while(!w.Published("copies"))Pass(w);Expect(!s.Secrets.Contains("copies")&&w.Month<=Science.Get("copies").From,"every secret ends");
        var lazy=Alone(6);lazy.Me.Cash=900_000_000;lazy.Me.Helper=false;Pass(lazy,60);Expect(lazy.Me.Has("clip")&&lazy.Me.Firsts.Count==0&&!lazy.Me.Has("mixtral"),"old works are common knowledge");
    }
    // One large model of a generation, and everything the second team makes of it.
    static void Families(){
        var (w,s)=Rich(Dates.At(2024,6));w.Studios.RemoveRange(1,w.Studios.Count-1);s.Skilled=400;var big=Engineer.ForNiche(w,s,Design.Basic(),6,4);
        Expect(w.Start(s,big,"Север",null,[new(Tier.Small),new(Tier.Flagship,Origin.Tuned,Skills.Code)]),"a teacher "+w.TrainBlock(s,big));Complete(w,s);var teacher=s.Models[^1];
        Expect(teacher.Name=="Север"&&teacher.Gen==1&&s.Side?.Kind==Origin.Student&&s.Side.Parent=="Север","the second team takes the first model of the line");Expect(w.Launch(s,teacher),"the large model comes first");
        Complete(w,s,true);var pupil=s.Models[^1];Expect(pupil.Family=="Север"&&pupil.Gen==1&&pupil.Design.Size<=teacher.Design.Size/2&&pupil.Load<teacher.Load&&pupil.Out>=0,"a small model of the family is on sale");
        Expect(s.Side?.Kind==Origin.Tuned,"then the next one");Complete(w,s,true);var tuned=s.Models[^1];
        Expect(tuned.Scores[Skills.Code]>teacher.Scores[Skills.Code]&&tuned.Scores[Skills.Talk]<=teacher.Scores[Skills.Talk]&&tuned.Name=="Север Код","lessons for one trade "+tuned.Name);
        // A pupil learns from the teacher more than it could alone.
        var small=big.With(Knobs.Size,World.Below(teacher)-20);var alone=w.Minds(s,small,Flat);var taught=w.Minds(s,small,Flat,1,null,teacher);
        Expect(taught.Zip(alone).All(p=>p.First>=p.Second)&&taught.Sum()>alone.Sum()+60&&w.Needs(s,small,Flat,teacher).Work<w.Needs(s,small,Flat).Work*.6,"a teacher makes it cheaper and better");
        Expect(w.TrainBlock(s,big,teacher)!="","a pupil is smaller than its teacher");
        foreach(var m in s.Models.ToArray()){var parts=new List<Part>();w.Truth(m,parts);for(int i=0;i<Traits.Count;i++)Expect(Math.Abs(parts.Where(p=>p.Trait==i).Sum(p=>p.Points)-m.Minds[i])<8,$"causes of {m.Name}, {Traits.Names[i]}");}
        // Another form of the same model.
        var form=w.Recut(teacher,2,1,0);var cast=w.Recasted(teacher,form);Expect(w.Recast(s,teacher,form,"Север 4 бита"),"another form "+w.RecastBlock(s,teacher,form));Complete(w,s,true);Expect(s.Models[^1].Load<teacher.Load&&s.Models[^1].Scores.Zip(cast).All(p=>Math.Abs(p.First-p.Second)<=2)&&w.RecastBlock(s,teacher,teacher.Design)!="","a compressed model is cheaper");
        // An update of the same generation, and only one.
        while(w.Month-teacher.Made<World.Ripe)w.Step();Expect(w.Update(s,teacher),"fresh texts "+w.UpdateBlock(s,teacher));Complete(w,s,true);var fresh=s.Models[^1];Expect(fresh.Name=="Север 1.5"&&fresh.Minds.Sum()>teacher.Minds.Sum()&&w.UpdateBlock(s,teacher).Contains("уже"),"an update is better "+fresh.Name);
        // The next generation of the family. A familiar build is prepared faster.
        double again=w.Likeness(s,big);Expect(again>.95&&w.Stages(s,Origin.New,big,Flat)[0].Months<w.Stages(s,Origin.New,big.With(Knobs.Attention,big.Set[Knobs.Attention]==0?1:0).With(Knobs.Experts,big.Set[Knobs.Experts]>3?0:6),Flat)[0].Months,"a familiar build");
        Expect(w.Start(s,big,"Север")&&s.Project.Gen==2&&s.Project.Name=="Север 2","the second generation");Complete(w,s);Expect(s.Kin("Север").Gen==2&&s.Families.Count==1,"one family");
        // The name of a family is worth something: a good generation is remembered.
        Expect(World.FamilyBlock(" ")!=""&&World.FamilyBlock(new string('а',17))!=""&&World.FamilyBlock("Юг")=="","names of families");
        var b=World.Decode(w.Encode());Expect(b.Encode()==w.Encode(),"families are saved");
    }
    // Buyers are not alike: the same models please one sort of them and leave another cold.
    static void Buyers(){
        Expect(Market.Sorts.Length==3&&Math.Abs(Market.Sorts.Sum(b=>b.Heads)-1)<1e-9&&Market.Sorts.All(b=>b.About.EndsWith('.')),"three sorts of buyers");
        double money=Market.Sorts.Sum(b=>b.Heads*b.Budget);Expect(money is >.8 and <1.2&&Market.Money.All(v=>v is >.2 and <.5),$"together they pay as much as an ordinary buyer, and every sort matters {money:F2}");
        var (w,s)=Rich(Dates.At(2025,1));w.Studios.RemoveRange(1,w.Studios.Count-1);s.Skilled=400;s.Trust=.7;
        s.Sites[^1].Racks.Add(new(Power.Newest(w.Month,2),40_000,w.Month,0));
        var big=Engineer.ForNiche(w,s,Design.Basic(),6,8);Expect(w.Start(s,big,"Север",null,[new(Tier.Middle),new(Tier.Small)]),"a generation");
        while(s.Project!=null){foreach(var t in s.Project.Stages.Concat(s.Side?.Stages??[]))t.Done=1;w.Step();}var top=s.Models.Find(m=>m.Tier==Tier.Flagship);w.Launch(s,top);
        while(s.Side!=null||s.Line.Any(f=>f.Kind==Origin.Student)){foreach(var t in s.Side?.Stages??[])t.Done=1;w.Step();}
        for(int i=0;i<12;i++){w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);}
        double Income(Tier t,int sort)=>s.Offers.Where(o=>s.Models[o.Model].Tier==t&&o.Sort==sort).Sum(o=>o.Income);double Of(Tier t)=>Enumerable.Range(0,3).Sum(k=>Income(t,k));double all=Of(Tier.Flagship)+Of(Tier.Middle)+Of(Tier.Small);
        string said=string.Join(", ",new[]{Tier.Flagship,Tier.Middle,Tier.Small}.Select(t=>$"{t} {Of(t)/all:P0} ({string.Join("/",Enumerable.Range(0,3).Select(k=>(Income(t,k)/all).ToString("P0")))})"));Console.WriteLine("Money of a generation: "+said);
        foreach(var t in new[]{Tier.Flagship,Tier.Middle,Tier.Small})Expect(Of(t)>.04*all&&s.Models.Find(m=>m.Tier==t).Book is var b&&b.Income.Sum()-b.Costs.Sum()>2*b.Made,$"every model of a generation earns more than it has cost: {said}");
        Expect(Income(Tier.Flagship,Market.Keen)>.6*Enumerable.Range(0,3).Sum(t=>Income((Tier)t,Market.Keen)),"demanding buyers take the flagship: "+said);
        Expect(Income(Tier.Small,Market.Thrifty)+Income(Tier.Middle,Market.Thrifty)>.9*Enumerable.Range(0,3).Sum(t=>Income((Tier)t,Market.Thrifty)),"thrifty ones take a cheap model: "+said);
        // Together they bring more than the large one alone, whatever its price.
        double whole=w.Outlook(s,w.OnSale(s)).Sum(l=>l.Later*l.Pick.Pay);var price=top.Price;top.Price=w.Prices(new Studio{Name=s.Name,Trust=s.Trust,Models=[top]},top,[true,true,true,false]);
        double lonely=w.Outlook(s,[top]).Sum(l=>l.Later*l.Pick.Pay);top.Price=price;Expect(whole>lonely*1.1,$"a generation earns more than its flagship alone {whole/lonely:P0}");
    }
    static void Selling(){
        var w=Alone();var s=w.Me;var m=Ready(Design.Basic());s.Models.Add(m);w.Step();
        Expect(s.Offers.Count==0&&w.Outlook(s,w.OnSale(s)).Count==0,"nothing is sold before the release");
        Expect(!w.Launch(s,m)&&!w.Charge(s,m,[0,0,0,5])&&!w.Charge(s,m,[-1,0,0,0])&&!w.Charge(s,m,[0,0,2,0])&&w.Charge(s,m,[0,20,0,0]),"prices");
        Expect(w.Launch(s,m)&&!w.Launch(s,m)&&m.Live&&s.Offers.Count>0,"a release sells everywhere at once");
        foreach(int i in Enumerable.Range(0,Market.Niches.Length))Expect(s.Offers.Any(o=>o.Niche==i)==(w.Dawn(i)<=w.Month&&w.Worth(i,m,s.Trust)>0),"a model goes where it is good enough: "+Market.Niches[i].Name);
        Pass(w,6);Expect(s.Offers[0].Clients>0&&s.Pages[^1].Income>0&&s.Offers[0].Price==20*Market.Usage(0,s.Offers[0].Sort),"the first niche pays in 2019");
        double clients=s.Offers[0].Clients;Expect(s.Busy>0,"clients take power");
        s.Sites[0].Racks.Clear();w.Step();Expect(s.Offers.Count==0||s.Offers[0].Clients<clients*.5,"without power clients leave");
        Expect(w.Withdraw(s,m,true),"off the shelf");w.Step();Expect(s.Offers.Count==0,"a model off the shelf is not sold");
        // Every way finds its buyers, and all of them together reach more than any single one.
        var (x,me)=Rich(Dates.At(2025,6));me.Trust=.7;me.Sites[^1].Racks.Add(new(Power.Newest(x.Month,2),200_000,x.Month,0));var d=Late().With(Knobs.Home,0);var p=Ready(d,"Все пути");me.Models.Add(p);var all=x.Prices(me,p,[true,true,true,false]);
        double Money(double[] price){p.Price=price;return x.Outlook(me,[p]).Sum(l=>l.Later*l.Pick.Pay);}
        double most=Money(all);var ways=x.Outlook(me,[p]).Where(l=>l.Later>0).Select(l=>l.Pick.Way).Distinct().Count();Expect(ways>=2,"several ways are in use: "+ways);
        for(int k=0;k<3;k++){var one=new bool[4];one[k]=true;double alone=Money(x.Prices(me,p,one));Expect(alone>0&&alone<most*1.03,$"way {k} alone brings {alone/most:P0}");}
        // A loud release with a record brings people, an empty boast costs trust. The prices stay as they are, so that the forecast can be compared.
        p.Price=all;p.Auto=false;int star=Enumerable.Range(0,Skills.Count).First(i=>p.Scores[i]>0);long ad=(long)x.AdScale(me);p.Scores[star]=x.Record(star,me)+10;
        var good=x.Promise(me,p,ad,star);p.Scores[star]-=200;var bad=x.Promise(me,p,ad,star);p.Scores[star]+=200;Expect(good.Buzz>bad.Buzz&&good.Trust>0&&bad.Trust<0&&x.Promise(me,p,0,star).Buzz==0,"what a show brings");
        var loud=World.Decode(x.Encode());long cash=loud.Me.Cash;Expect(loud.Launch(loud.Me,loud.Me.Models[^1],ad,star)&&loud.Me.Cash==cash-ad&&x.Launch(me,p),"two releases");x.Step();loud.Step();
        Expect(loud.Me.Offers.Sum(o=>o.Clients)>me.Offers.Sum(o=>o.Clients)*1.1,"people come faster after a show");Expect(loud.Me.Pages[^1].Sums[(int)Costs.Ads]==-ad,"advertising is in the books");
        // Three months later the forecast meets the books.
        me.Sites[^1].Racks.Add(new(Power.Newest(x.Month,2),400_000,x.Month,0));Expect(p.Hoped is [>0,>0]&&p.Came==null,"a forecast at the release");for(int i=1;i<World.Check;i++)x.Step();
        Expect(p.Came is [>0,>0]&&p.Verdict.Length>10&&p.Came[1]/p.Hoped[1] is >.7 and <1.4,$"the forecast comes true: {p.Came?[1]/p.Hoped?[1]:P0}");
        for(int k=0;k<Market.Niches.Length;k++){var n=Market.Niches[k];Expect(n.Needs.Length==Skills.Count&&Math.Abs(n.Needs.Sum()-1)<1e-9,"needs of "+n.Name);for(int t=n.From;t<Dates.Last;t++)Expect(w.Size(k,t+1)>=w.Size(k,t)&&w.Size(k,t)<=n.Peak,"size of "+n.Name);}
        w=Alone();w.Me.Models.Add(m);Expect(w.Raise(w.Me,.1)&&!w.Raise(w.Me,.1)&&w.Me.Owned==.9,"one round at a time");
        // A round takes a part of the studio and nothing else: the price of the whole stays, whichever round it is.
        w=World.Create(7);while(w.Month<30){Bot.Play(w,w.Me);w.Step();}
        for(int round=0;round<5;round++){long was=w.Valuation(w.Me);w.Me.LastRound=-99;Expect(w.Raise(w.Me,.1)&&w.Valuation(w.Me)==was,$"round {w.Me.Rounds} changes the price of the studio from {was} to {w.Valuation(w.Me)}");}
    }
    static void Tooling(){
        Expect(Tools.All.Select(t=>t.Code).Distinct().Count()==Tools.All.Length,"codes of tools");
        foreach(var t in Tools.All){
            Expect(t.About.EndsWith('.')&&t.Real.EndsWith('.')&&t.Name.Length<=26&&t.For.Length>1,"words of "+t.Code);
            Expect(t.For.All(f=>f.Niche<Market.Niches.Length&&f.Worth>0)&&t.For.Select(f=>f.Niche).Distinct().Count()==t.For.Length,"niches of "+t.Code);
            Expect(t.Set.All(x=>x.Level<Knobs.All[x.Knob].Levels.Length)&&t.From<Dates.Last&&t.Memory<Knobs.Memory.Length,"needs of "+t.Code);
        }
        var (w,s)=Rich(Dates.At(2025,1));
        var d=Design.Basic(150).With(Knobs.Act,1).With(Knobs.Context,8).With(Knobs.Books,8).With(Knobs.Voice,2).With(Knobs.Images,2).With(Knobs.Raters,6);int chat=Array.FindIndex(Market.Niches,n=>n.Name=="Чат-помощник");
        Expect(w.BestKit(chat,Market.Plain,Ready(Design.Basic(150),"Простая")).All(c=>Tools.Get(c).Set.Length==0),"a plain model keeps plain tools");
        var m=Sell(w,s,d,"Помощник");var o=s.At(chat,Market.Plain);if(o==null){Expect(false,"a helper for the chat");return;}
        Expect(o.Kit.Count>0&&o.Kit.Count<=Tools.Room(d),"the engineer picks tools");string first=o.Kit[0];
        Expect(w.Equip(m,first,false)&&!w.Equip(m,first,false),"a release without a tool");w.Step();Expect(!s.At(chat,Market.Plain).Kit.Contains(first),"the choice of the player stays");
        Expect(w.Equip(m,first,true),"back to the engineer");w.Step();Expect(s.At(chat,Market.Plain).Kit.Contains(first),"a tool returns");
    }
    static void Openness(){
        foreach(var g in Commons.Gifts){var d=Commons.Plan(g);Expect(d.Set.Length==Knobs.Count&&d.Set.Where((v,k)=>v<0||v>=Knobs.All[k].Levels.Length).Count()==0&&Math.Abs(Math.Log(d.Size/g.Size))<.05,"design of "+g.Name);Expect(Rules.Needs(d,Flat).Device<=Rules.DeviceRoom(g.Home,g.From),"fits its place: "+g.Name);}
        var (w,s)=Rich(Dates.At(2021,5));s.Cash=900_000_000_000;while(w.Month<Dates.At(2024,6))w.Step();var llama=w.Library().First(x=>x.Author=="Meta"&&x.Model.Open==Licence.Terms);var strict=w.Library().First(x=>x.Model.Name=="LLaMA");
        Expect(!w.Take(s,strict)&&w.TakeBlock(s,strict)!="","a licence for science is no base");Expect(w.Take(s,llama)&&!w.Take(s,llama),"a base is taken once");
        var m=s.Models[^1];Expect(m.Owner=="Meta"&&!m.Own&&w.OpenBlock(s,m,Licence.Free)!=""&&!w.Teaches(s,m),"a stranger's model stays a stranger's");
        var own=Sell(w,s,Design.Basic(170).With(Knobs.Books,8),"Своя");var cost=w.OpenCost(s,own,Licence.Free);Expect(cost.After<=cost.Before&&own.Open==Licence.Closed,$"an open model sells worse {cost}");
        Expect(w.Release(s,own,Licence.Free)&&!w.Release(s,own,Licence.Terms)&&w.Teaches(w.Studios[1],own),"an open model stays open");for(int i=0;i<6;i++)w.Step();Expect(own.Fans>100&&s.Fans()==own.Fans,"developers come "+own.Fans);
        var b=World.Decode(w.Encode());Expect(b.Encode()==w.Encode(),"open models are saved");for(int i=0;i<4;i++){w.Step();b.Step();}Expect(b.Encode()==w.Encode(),"and go on the same way");
    }
    static void Names(){
        var w=World.Create(3,"Маяк",1_600_000,"WA");var s=w.Me;Expect(s.Cash==1_600_000&&s.Name=="Маяк"&&s.Sites[0].State=="WA","name, money and state at the start");
        Expect(World.NameBlock(" openai ")!=""&&World.NameBlock("Meta")!=""&&World.NameBlock(" ")!=""&&World.NameBlock(new string('а',World.NameLimit+1))!=""&&World.NameBlock("Дальний свет")=="","names that are taken");
        w.Papers["shape"]=new(0,"Маяк");w.Step();string rival=w.Studios[1].Name;Expect(!w.Rename(rival)&&w.Rename(" Дальний свет ")&&s.Name=="Дальний свет","a new name");
        Expect(w.Papers["shape"].Studio==s.Name&&w.Notes.All(n=>n.Studio!="Маяк"),"papers and news follow the name");
    }
    // The numbers shown before a decision come true if nobody else moves.
    static void Promises(){
        var w=Alone();var s=w.Me;Expect(w.Rent(s,20),"power for a year");s.Cash=50_000_000;s.Helper=false;var m=Sell(w,s,Design.Basic(),"М",0,12,0,0);
        double[] Look()=>[w.Outlook(s,[m]).Where(l=>l.Niche==0).Sum(l=>l.Soon),w.Outlook(s,[m]).Where(l=>l.Niche==0).Sum(l=>l.Later)];var first=Look();long cash=w.Forecast(s)-s.Cash,had=s.Cash;w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);
        Expect(Near(s.Clients(0),first[0],.04),$"clients in a month {first[0]} and {s.Clients(0)}");Expect(Near(s.Cash-had,cash,.08),$"cash in a month {cash} and {s.Cash-had}");
        Pass(w,11);Expect(Near(s.Clients(0),first[1],.12),$"clients in a year {first[1]} and {s.Clients(0)}");
        m.Price=[0,900,0,0];Expect(Look()[1]<s.Clients(0)*.06,"a mad price drives everybody away");
        // The cloud for one training ends with it.
        w=Alone();s=w.Me;s.Cash=50_000_000;s.Crew.Engineers=s.Crew.WantEngineers=40;var d=Design.Basic(60);double room=w.Room(s);Expect(w.Lend(s,3)&&!w.Lend(s,1e9)&&w.Room(s)>room,"cloud for one training");
        Expect(w.Start(s,d,"Своя мощность"),"a training in the cloud "+w.TrainBlock(s,d));double plan=w.Ahead(s,s.Project).Sum();int months=0;while(s.Project!=null&&months<40){Pass(w);months++;}Expect(Math.Abs(months-Math.Ceiling(plan))<=1&&s.Boost==0&&s.Models[^1].Out<0,$"the cloud is given back and the model waits for its release {months} {plan:F1}");
    }
    // The forecast of the purse knows when a building is paid for, and it never promises more than there will be.
    static void Runway(){
        var w=Alone();var s=w.Me;var land=States.Get("TX");s.Cash=500_000_000;int months=w.BuildMonths(land,20,Job.Found);long each=w.BuildCost(land,20,0)/months,rest=s.Cash-w.Forecast(s);
        Expect(w.Found(s,land,Plot.Own,20,0),"a site to pay for");long all=s.Cash=each*months+rest*(months+10);double lasts=w.Lasts(s),promise=w.CashIn(s,months+4);var twin=World.Decode(w.Encode());
        Pass(twin,months+4);Expect(Near(all-promise,all-twin.Me.Cash,.01),$"the purse after the building {promise:F0} and {twin.Me.Cash}, it was {all}");int lived=0;while(s.Cash>=0){Pass(w);lived++;}
        Expect(Near(lasts,lived,.12),$"money for {lasts:F1} months, it was there for {lived}");
        foreach(int seed in new[]{1,2}){
            w=World.Create(seed,World.NoName,2_500_000);s=w.Me;int idle=0;while(true){Press(w,0,ref idle);if(s.Models.Any(m=>m.Out>=0))break;w.Step();}
            double had=s.Cash;promise=w.CashIn(s,14);lasts=w.Lasts(s);Expect(w.Lasts(s,2*had)<=1,"an expense that takes more than there is");for(int i=0;i<14;i++){w.Step();Press(w,0,ref idle);}
            Expect(promise>.5*had&&promise<=had&&s.Cash>.8*promise&&lasts>14,$"money after the first release: had {had:F0}, promised {promise:F0}, came {s.Cash}, lasts {lasts:F1}");
        }
    }
    static void Saving(){
        var a=World.Create(9);for(int i=0;i<40;i++){Bot.Play(a,a.Me);a.Step();}
        var b=World.Decode(a.Encode());Expect(a.Encode()==b.Encode(),"a save is complete");
        for(int i=0;i<30;i++){Bot.Play(a,a.Me);a.Step();Bot.Play(b,b.Me);b.Step();}
        Expect(a.Encode()==b.Encode(),"a loaded campaign goes the same way");
        var json=System.Text.Json.Nodes.JsonNode.Parse(a.Encode());json["Edition"]=World.Now-1;bool refused=false;try{World.Decode(json.ToJsonString());}catch(FormatException){refused=true;}Expect(refused,"saves of other rules are refused");
    }
    // A studio without money gets half a year from the bank.
    static void Lending(){
        var w=Alone();var s=w.Me;s.Cash=1_000_000;Expect(w.Lasts(s) is >5 and <10,$"money for some months: {w.Lasts(s):F1}");
        while(w.Lasts(s)>=World.Worry)Pass(w);Pass(w);int said=w.Notes.Count(n=>n.About==Topic.Money);Expect(s.Warned&&said==1,"a warning months before the end");
        Pass(w);Expect(w.Notes.Count(n=>n.About==Topic.Money)==said,"it is said once");
        while(s.Cash>=0)Pass(w);int since=w.Month;Expect(!s.Closed&&s.Owes==since&&s.Limit>=4*w.Running(s)-1&&w.GraceLeft(s)==World.Grace,"the bank lends");
        Pass(w);Expect(!s.Closed&&s.Pages[^1].Sums[(int)Costs.Bank]<0&&s.Pages[^1].Running>0,"interest is in the books");
        // A studio in debt can still sell its model and find investors.
        var m=Ready(Design.Basic());s.Models.Add(m);m.Price=w.Prices(s,m,World.Usual(s,0));Expect(w.Launch(s,m)&&w.RoundBlock(s)==""&&w.FillBlock(s,s.Sites[0],1)!="","a quiet release costs nothing, servers wait");
        var other=World.Decode(w.Encode());Expect(w.Raise(s,.2),"a round in debt");Pass(w);Expect(s.Owes<0&&s.Limit==0&&s.Cash>0,"the debt is returned");
        other.Withdraw(other.Me,other.Me.Models[0],true);for(int i=0;i<20&&!other.Me.Closed;i++){other.Me.Cash=-10_000;Pass(other);}Expect(other.Me.Closed&&other.Month==since+World.Grace,$"half a year and no longer: {other.Month-since}");
        var deep=Alone();deep.Me.Cash=-1;Pass(deep);Expect(!deep.Me.Closed,"debt begins");deep.Me.Cash=-deep.Me.Limit;Pass(deep);Expect(deep.Me.Closed,"no more than the limit");
        // The books of the first saves of these rules are one line shorter.
        var a=World.Create(4);Pass(a,3);foreach(var x in a.Studios){x.Open=x.Open[..9];for(int i=0;i<x.Pages.Count;i++)x.Pages[i]=x.Pages[i] with{Sums=x.Pages[i].Sums[..9]};}
        var b=World.Decode(a.Encode());b.Step();Expect(b.Me.Pages.All(q=>q.Sums.Length==Studio.Kinds&&q.Running>0),"older books still open");
    }
    // A person who presses the buttons of the engineer, rests a month between models and leaves the rest to the studio.
    // Investors: never, when the money ends, whenever they are ready to pay.
    static void Press(World w,int investors,ref int rest){
        var s=w.Me;foreach(var m in s.Models.Where(m=>m.Out<0).ToArray()){m.Price=w.Prices(s,m,World.Usual(s,m.Home));w.Launch(s,m);}
        if(investors==2||investors==1&&w.Lasts(s)<World.Worry)w.Raise(s,.1);
        if(s.Project!=null||++rest<2)return;
        rest=0;var plan=Design.Basic();plan=plan.With(Knobs.Size,Math.Max(0,w.LargestSize(s,plan,6)));var marks=w.Scores(s,plan,w.Guess(s));
        int aim=Enumerable.Range(0,Market.Niches.Length).Where(i=>Market.Niches[i].Home==0&&w.Dawn(i)<=w.Month+3&&Engineer.Abilities.All(a=>Market.Niches[i].Needs[a.Skill]<=0||s.Can(a.Knob,a.Level))).MaxBy(i=>w.Size(i,w.Month+18)*Market.Niches[i].Budget*Math.Max(.01,w.Fit(i,marks,w.Month+10)));
        if(w.Closing(s))return;double size=w.Target(s);var big=Engineer.ForNiche(w,s,plan,aim,w.Reads(s,size),null,null,Engineer.Others,size);w.Start(s,big,"Моя",null,w.Lineup(s,big,"Моя"));
    }
    static World Person(int seed,long cash,int investors,int months,Mode mode=Mode.Usual){var w=World.Create(seed,World.NoName,cash,"CA",mode);int rest=0;while(w.Month<months&&!w.Over){Press(w,investors,ref rest);w.Step();}return w;}
    static void Beginners(){
        const int games=6;World[] Play(long cash,int investors,int months)=>Enumerable.Range(1,games).AsParallel().AsOrdered().Select(seed=>Person(seed,cash,investors,months)).ToArray();
        // Nobody closes on the second model, even with the smallest purse and without investors.
        foreach(long cash in new[]{1_600_000L,2_500_000}){
            var alone=Play(cash,0,36);Expect(alone.All(w=>!w.Me.Closed&&w.Me.Models.Count(m=>m.Kind==Origin.New)>=2),$"{cash}: three years without investors, closed {alone.Count(w=>w.Me.Closed)}, models {string.Join(" ",alone.Select(w=>w.Me.Models.Count))}");
            var asks=Play(cash,1,72);Expect(asks.All(w=>!w.Me.Closed),$"{cash}: investors in time save a studio, closed {asks.Count(w=>w.Me.Closed)}");
        }
        var lost=Play(2_500_000,0,84);int[] Took(World w)=>w.Me.Made.Where(m=>m.Kind==Origin.New).Select(m=>m.Book.Took).ToArray();
        // The first model is made in a hurry, and every generation is more work than the one before. A training that has broken down may take longer than the next one, so the middle campaign counts.
        var spans=lost.Select(Took).ToArray();int[] usual=Enumerable.Range(0,spans.Min(a=>a.Length)).Select(i=>spans.Select(a=>a[i]).Order().ElementAt(games/2)).ToArray();
        Expect(spans.All(a=>a[0]<=11)&&usual.Zip(usual.Skip(1)).All(p=>p.Second>p.First)&&usual[^1]>=1.6*usual[0],"generations take longer and longer: "+string.Join(" ",spans.Select(a=>string.Join("/",a))));
        // Whoever closes has been told long before, and the forecast of a release is worth something.
        foreach(var w in lost.Where(w=>w.Me.Closed))Expect(w.Notes.Any(n=>n.Text.StartsWith("Денег хватит")&&w.Month-n.Month>=9),"months to act before the end");
        var came=lost.SelectMany(w=>w.Me.Models.Where(m=>m.Came!=null&&m.Hoped[1]>0)).Select(m=>m.Came[1]/m.Hoped[1]).Order().ToArray();double Of(double part)=>came[(int)(came.Length*part)];
        Expect(came.Length>30&&Of(.5) is >.8 and <1.25&&Of(.2)>.6&&Of(.8)<1.8,$"forecasts of releases come true: {Of(.2):P0}, {Of(.5):P0} and {Of(.8):P0}");
    }
    static void Statistics(){
        var w=World.Create(7);while(w.Month<72&&!w.Over){Bot.Play(w,w.Me);w.Step();}
        string Named(string text)=>text[text.IndexOf('«')..(text.IndexOf('»')+1)];var told=w.Notes.Where(n=>n.Studio==w.Me.Name&&n.Text.Contains(" выпускает ")).GroupBy(n=>(n.Month,Named(n.Text))).ToArray();
        Expect(told.Length>5&&told.All(g=>g.Count()==1),"a release is told once: "+string.Join(" ",told.Where(g=>g.Count()>1).Select(g=>g.Key.Item2)));
        Model Rival(string name,double score)=>new(){Name=name,Scores=[score]};
        Expect(World.Newcomers([Rival("GPT 6",700)])=="За это время вышла «GPT 6», и часть покупателей ушла к ней."&&World.Newcomers([Rival("Claude 4",690),Rival("GPT 6",700)]).Contains("«GPT 6» и другие"),"a verdict names the strongest newcomer");
        Expect(Measures.All.Select(m=>m.Code).Distinct().Count()==Measures.All.Length&&Measures.All.All(m=>Measures.Groups.Contains(m.Group)),"codes and groups of figures");
        foreach(var s in w.Studios)foreach(var m in Measures.All){
            double now=m.Read(w,s);var past=s.History(m);Expect(double.IsFinite(now)&&Measures.Say(m.Unit,now)!="",$"{s.Name}: {m.Code} is {now}");
            Expect(past.Zip(past.Skip(1)).All(p=>p.Second.Month==p.First.Month+1),$"{s.Name}: {m.Code} has a gap");
        }
        foreach(var s in w.Studios)foreach(var m in s.Models)foreach(var f in Measures.Models){double v=f.Read(w,s,m);Expect(!double.IsInfinity(v)&&Measures.Say(f,v)!="",$"{m.Name}: {f.Code} is {v}");}
        // Money of every model: what it has cost, what it brings and when it has paid for itself.
        var sold=w.Studios.SelectMany(s=>s.Made.Where(m=>m.Out>=0&&m.Book.Income.Count>0).Select(m=>(s,m))).ToArray();double Of(string code,(Studio s,Model m) x)=>Measures.Of(code).Read(w,x.s,x.m);
        Expect(sold.Length>10&&sold.All(x=>Of("cost",x)==x.m.Book.Made&&Of("total",x)==x.m.Book.Profit&&(x.m.Off||Of("gain",x)==x.m.Book.Income[^1]-x.m.Book.Costs[^1])&&Of("score",x)==w.Judge(x.s,x.m).Score),"the money of models");
        Expect(sold.Any(x=>Of("back",x)>0)&&sold.All(x=>x.m.Book.Back>0?Of("back",x)==x.m.Book.Back:double.IsNaN(Of("back",x))),"payback of models");
        foreach(var code in new[]{"unit","halo","reign","grade"})Expect(w.Studios.Any(s=>Measures.Find(code).Read(w,s)>0),"a figure for "+code);
        Expect(w.Studios.All(s=>s.Models.Sum(m=>Measures.Of("clients").Read(w,s,m))==Measures.Find("clients").Read(w,s)),"clients of models add up to clients of a studio");
        Expect(Math.Abs(w.Studios.Sum(s=>Measures.Find("part").Read(w,s))-100)<1e-6,"shares of the market make a whole");
        string save=w.Encode();var x=World.Decode(save);Expect(x.Me.History(Measures.Find("pf")).SequenceEqual(w.Me.History(Measures.Find("pf"))),"history is saved");Expect(save.Length<3_000_000,"a save takes "+save.Length/1024+" KB");
    }
    // The campaign ends with 2030. Nobody begins what would come out later, and the very first model comes sooner than the second one.
    static void Deadline(){
        var (w,s)=Rich(Dates.At(2026,1));s.Skilled=300;Expect(!w.Closing(s)&&w.Timely()>10*s.Skilled,"far from the end the time does not limit a model");
        w.Month=Dates.Last-28;double size=w.Target(s);Expect(!w.Closing(s)&&size<=w.Timely()&&w.Timely()<5*s.Skilled,$"the last generation is as large as it can be finished: {size:F0} of {w.Timely():F0}");
        var big=Engineer.ForNiche(w,s,Design.Basic(),6,w.Reads(s,size),null,null,Engineer.Others,size);var line=w.Lineup(s,big,"Проба");var all=w.Foresee(s,big,"Проба",line).Berths;
        Expect(all.All(b=>w.Month+b.Wait<Dates.Last),"the whole generation comes out in time: "+string.Join(" ",all.Select(b=>b.Wait.ToString("F1"))));
        Expect(w.Start(s,big,"Проба",null,line),"the last flagship "+w.TrainBlock(s,big));Complete(w,s);var top=s.Models.Find(m=>m.Kind==Origin.New);Expect(w.Launch(s,top),"it is sold");
        w.Month=Dates.Last-10;s.Side=null;Expect(w.Closing(s)&&w.MakeBlock(s,top,new(Tier.Middle))=="","ten months are too few for a generation and enough for a small model: "+w.MakeBlock(s,top,new(Tier.Middle)));
        w.Month=Dates.Last-2;s.Side=null;Expect(w.MakeBlock(s,top,new(Tier.Middle)).Contains("до конца партии")&&w.TuneBlock(s,top,Skills.Code).Contains("до конца партии"),"two months are too few for anything");
        w.Month=Dates.Last;Expect(Rules.Reading(w.Target(s)) is >0 and <2,"the maker still counts after the last month: "+Rules.Reading(w.Target(s)));
        // Whoever presses the buttons of the engineer gets the last generation out as well.
        foreach(var end in Enumerable.Range(1,4).AsParallel().Select(seed=>Person(seed,2_500_000,0,Dates.Last)))
            Expect(end.Me.Project==null&&end.Me.Models.Where(m=>m.Kind==Origin.New).All(m=>m.Out>=0),$"no flagship is lost at the end: {end.Me.Project?.Name} {end.Me.Project?.Part():P0}, the last one came out in {Dates.Name(end.Me.Made.Where(m=>m.Kind==Origin.New).Max(m=>m.Out))}");
    }
    // Whole campaigns that play themselves.
    static void Campaigns(){
        const int games=4;var runs=Enumerable.Range(1,games).AsParallel().Select(seed=>{
            var w=World.Create(seed);var sales=new List<long>();
            while(!w.Over){Bot.Play(w,w.Me);w.Step();if(w.Month%24==0)sales.Add(w.Me.Sales());
                foreach(var s in w.Studios)Expect(s.Train+s.Serve<=1+1e-9&&s.PF()>=0&&double.IsFinite(s.PF())&&s.Offers.All(o=>double.IsFinite(o.Clients)&&o.Clients>=0)&&s.Sites.All(x=>x.Draw()<=x.MW+1e-6),"numbers stay sound");}
            foreach(var t in States.All)Expect(w.Studios.Where(s=>!s.Closed).Sum(s=>s.Sites.Where(x=>x.State==t.Code).Sum(x=>x.Claim()))<=States.Grid(t,w.Month)+1e-6,"the grid of "+t.Name);
            // What strangers give away does not outrun the flagships of the studios.
            foreach(var gift in w.Commons.Where(m=>m.Home==0)){
                double second=w.Studios.Select(s=>s.Made.Where(m=>m.Out>=0&&m.Out<=gift.Made&&m.Home==0).Select(World.Mark).DefaultIfEmpty(0).Max()).OrderDescending().ElementAt(1);
                Expect(World.Mark(gift)<=second+3,$"{gift.Name} is no stronger than the second studio: {World.Mark(gift):F0} and {second:F0}");}
            double grown=sales.Zip(sales.Skip(1)).Count(p=>p.Second>p.First)/(sales.Count-1d);
            var alive=w.Studios.Where(s=>!s.Closed).ToArray();return (Mine:!w.Me.Closed,Grown:grown,Rivals:alive.Count(s=>s!=w.Me),Large:alive.Average(s=>s.Made.Count(m=>m.Kind==Origin.New)/((w.Month-(Bot.Of(s)?.From??0))/12d)),States:w.Studios.SelectMany(s=>s.Sites.Where(x=>x.Kind==Plot.Own).Select(x=>x.State)).Distinct().Count(),Place:w.Place(w.Me),Lost:alive.Count(s=>s.Project!=null),Gen:w.Studios.First(s=>s.Name=="OpenAI").Made.Where(m=>m.Kind==Origin.New&&m.Out>=0&&m.Out<Dates.At(2028,1)).Max(m=>m.Gen));
        }).ToArray();
        Console.WriteLine($"Survived {runs.Count(r=>r.Mine)} of {games}, rivals at the end {runs.Average(r=>r.Rivals):F1}, growth in {runs.Average(r=>r.Grown):P0} of two-year steps, {runs.Average(r=>r.Large):F1} large models a year, states with data centers {runs.Average(r=>r.States):F0}, places {string.Join(" ",runs.Select(r=>r.Place))}");
        Expect(runs.All(r=>r.Mine),"a careful player survives");Expect(runs.Average(r=>r.Rivals)>=5,"rivals remain");Expect(runs.Average(r=>r.Grown)>=.75,"the business keeps growing");
        Expect(runs.Average(r=>r.Large) is >.4 and <.8,"a large model is a work of a year and more");Expect(runs.All(r=>r.Gen<=6),"GPT by the end of 2027: "+string.Join(" ",runs.Select(r=>r.Gen)));Expect(runs.Average(r=>r.States)>=5,"studios build in different states");Expect(runs.Average(r=>r.Lost)<=1,$"flagships that never came out {runs.Average(r=>r.Lost):F1}");
    }

    // Long reports for balancing.
    public static void Report(int seeds=2){
        var pages=Enumerable.Range(1,seeds).AsParallel().AsOrdered().Select(seed=>{
            var w=World.Create(seed);var o=new List<string>();
            while(!w.Over){Bot.Play(w,w.Me);w.Step();if(w.Month%12!=0)continue;
                o.Add($"— {seed} · {Dates.Name(w.Month)}, аренда ПФ {w.RentPrice():F0} $");
                foreach(var s in w.Studios.OrderBy(s=>s.Closed).ThenByDescending(s=>s.Sales()))o.Add($"  {s.Name,-13}{(s.Closed?"закрыта":$"деньги {Dates.Short(s.Cash),-9} выручка {Dates.Short(s.Sales()),-9} расходы {Dates.Short(s.Pages.Count==0?0:s.Pages[^1].Running),-9} ПФ {Dates.Short(s.PF()),-8} занято {Dates.Short(s.Busy),-8} МВт {Dates.Short(s.Draw())}/{Dates.Short(s.Sites.Sum(x=>x.MW))} люди {s.Crew.Researchers:F0}+{s.Crew.Engineers:F0} больших {s.Made.Count(m=>m.Kind==Origin.New)} остальных {s.Made.Count(m=>m.Kind!=Origin.New)} размер {Dates.Short(s.Made.Select(m=>m.Design.Size).DefaultIfEmpty(0).Max()*1e9)} оценка {s.Made.Select(m=>m.Scores.Max()).DefaultIfEmpty(0).Max():F0} ниш {s.Offers.Count(x=>x.Clients>0)}")}");
            }
            return o;}).ToArray();
        foreach(var l in pages.SelectMany(p=>p))Console.WriteLine(l);
    }
    // Different ways to play the same campaigns. None of them should always win, and careless ones should lose.
    public static void Tactics(Mode mode,int seeds=8){
        var purses=Starts.Of(mode).Purses;long usual=purses[1];int year=Starts.Of(mode).From+12;
        var ways=new (string Name,long Cash,Action<World> Before)[]{
            ("обычная",usual,w=>{}),("бедное начало",purses[0],w=>{}),("богатое начало",purses[2],w=>{}),
            ("рывок по размеру",usual,w=>w.Me.Policy.Aim=4),("маленькие шаги",usual,w=>w.Me.Policy.Aim=1.6),
            ("много учёных",usual,w=>w.Me.Crew.Part=.25),("мало учёных",usual,w=>w.Me.Crew.Part=.04),
            ("больше инженеров",usual,w=>Hands(w,1.4,year)),("дообучение",usual,Drill),("рывок, дообучение",usual,w=>{w.Me.Policy.Aim=4;Drill(w);}),
            ("без раундов",usual,w=>Rounds(w,0)),("два раунда",usual,w=>Rounds(w,2)),
            ("только облако",usual,w=>w.Me.Policy.Found=w.Me.Policy.Expand=false),("щедрая закупка",usual,w=>w.Me.Policy.Spend=.95),("скупая закупка",usual,w=>w.Me.Policy.Spend=.25)};
        foreach(var r in ways.SelectMany(way=>Enumerable.Range(1,seeds).Select(seed=>(way,seed))).AsParallel().AsOrdered().Select(x=>{
            var w=World.Create(x.seed,World.NoName,x.way.Cash,"CA",mode);while(!w.Over){x.way.Before(w);Bot.Play(w,w.Me);x.way.Before(w);w.Step();}
            return (x.way.Name,Place:w.Me.Closed?0:w.Place(w.Me),Stake:w.Standing(w.Me),Part:w.Standing(w.Me)/w.Studios.Skip(1).Max(w.Standing),w.Me.Owned,Sales:w.Me.Sales());}).ToArray().GroupBy(x=>x.Name))
            Console.WriteLine($"{r.Key,-18} побед {r.Count(x=>x.Place==1)} из {seeds}, места {string.Join(" ",r.Select(x=>x.Place==0?"закрыта":$"{x.Place}")),-20} доля {Dates.Short(r.Average(x=>x.Stake)),9}, к лучшему сопернику {r.Average(x=>x.Part):F2}, у основателей {r.Average(x=>x.Owned):P0}, выручка {Dates.Short(r.Average(x=>x.Sales))}");
        // More engineers than the studio advises until this month.
        static void Hands(World w,double more,int until){
            var c=w.Me.Crew;c.Auto=w.Month>=until;if(!c.Auto){var (r,e)=w.Advice(w.Me);c.WantResearchers=r;c.WantEngineers=Math.Round(e*more);}
        }
        // Investors early and no more of them than that.
        static void Rounds(World w,int most){var s=w.Me;if(s.Rounds<most)w.Raise(s,.12);else s.LastRound=w.Month;}
        // The second team never rests: it teaches the last large model one more trade.
        static void Drill(World w){
            var s=w.Me;var m=s.Models.Where(m=>m.Live&&m.Home==0&&m.Kind==Origin.New).MaxBy(m=>m.Made);
            if(m==null||s.Side!=null||s.Models.Count(x=>x.Kind==Origin.Tuned&&x.Family==m.Family&&x.Gen==m.Gen)>=3)return;
            double Money(int skill)=>Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==0&&w.Dawn(k)<=w.Month).Sum(k=>Market.Niches[k].Needs[skill]*w.Size(k,w.Month)*Market.Niches[k].Budget);
            foreach(int skill in Enumerable.Range(0,Skills.Written).Where(i=>s.Models.All(x=>x.Kind!=Origin.Tuned||x.Trade!=i||x.Gen!=m.Gen)).OrderByDescending(Money))if(w.Tune(s,m,skill))return;
        }
        string[] asks=["никогда","при нужде","всегда"];
        foreach(var r in Enumerable.Range(0,9).AsParallel().AsOrdered().Select(at=>{
            long start=purses[at/3];var all=Enumerable.Range(1,seeds).Select(seed=>Person(seed,start,at%3,Dates.Last,mode)).ToArray();
            return $"по кнопкам, {Dates.Short(start)}, инвесторы {asks[at%3],-9} закрыта {all.Count(w=>w.Me.Closed)} из {seeds}, лет {string.Join(" ",all.Select(w=>w.Month/12))}, места {string.Join(" ",all.Where(w=>!w.Me.Closed).Select(w=>w.Place(w.Me)))}";}))Console.WriteLine(r);
    }
}
