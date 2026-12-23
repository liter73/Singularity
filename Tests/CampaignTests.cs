using Singularity;
// The rules of the campaign: one pool of power, own models, niches from the first day.
static class CampaignTests {
    static int failed;
    static void Expect(bool good,string what){if(!good){failed++;Console.WriteLine("Failed: "+what);}}
    static readonly double[] Even=Enumerable.Repeat(1.0,Skills.Count).ToArray();
    static readonly double[] Flat=new double[Knobs.Count];
    static Model Ready(World w,Design d,string name="М"){var n=Rules.Needs(d,Flat);return new(){Name=name,Design=d,Scores=Rules.Scores(d,Flat),Load=n.Load,Speed=n.Speed};}
    // Puts a finished model on sale without a training.
    static Model Sell(World w,Studio s,Design d,string name="М",params double[] price){
        var m=Ready(w,d,name);m.Auto=price.Length==0;s.Models.Add(m);m.Price=price.Length==0?w.Prices(s,m,World.Usual(s,m.Home)):price;
        Expect(w.Launch(s,m),"a release: "+w.LaunchBlock(s,m,0,0));return m;
    }
    static World Alone(int seed=5){var w=World.Create(seed);w.Studios.RemoveRange(1,w.Studios.Count-1);return w;}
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
        failed=0;Pool();Queue();Learning();Making();Studying();Children();Selling();Tooling();Openness();Names();Promises();Saving();Statistics();Campaigns();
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
        foreach(var s in w.Studios)Expect(s.LearnedAt.Keys.ToHashSet().SetEquals(s.Learned)&&s.LearnedAt.Values.All(m=>m>=0&&m<=w.Month),$"{s.Name}: every study has its month");
        Expect(w.Papers.All(p=>p.Value.Studio==""||w.Studios.Find(s=>s.Name==p.Value.Studio).LearnedAt[p.Key]<=p.Value.Month),"nobody publishes before learning");
        foreach(var s in w.Studios)foreach(var m in s.Models)Expect(Measures.Say(Measures.Of("kind"),Measures.Of("kind").Read(w,s,m))==m.Kind switch{Origin.New=>"новая",Origin.Student=>"ученик",Origin.Tuned=>"дообучена",_=>"новая форма"},$"{m.Name}: origin");
        string save=w.Encode();var x=World.Decode(save);Expect(x.Me.LearnedAt.SequenceEqual(w.Me.LearnedAt),"months of studies are saved");Expect(x.Me.History(Measures.Find("pf")).SequenceEqual(w.Me.History(Measures.Find("pf"))),"history is saved");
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
        for(int i=0;i<3;i++)w.Step();Expect(s.Places.Contains(1)&&w.BuyBlock(s,0,2)=="","a hall brings current");
        double before=s.PF();Expect(w.Rent(s,10)&&s.PF()==before+10&&!w.Rent(s,-1)&&!w.Rent(s,1e12)&&!w.Rent(s,double.NaN),"rent");
        long month=(long)(10*w.RentPrice());cash=s.Open[(int)Costs.Rent];w.Step();Expect(Math.Abs(-s.Pages[^1].Sums[(int)Costs.Rent]-month)<month*.1+2,"rent is paid monthly");
        w.Rent(s,0);Expect(w.Sign(s,10)&&s.LeasedPF()==10&&s.Leases[0].Monthly<=10*w.RentPrice()*.7,"a contract is cheaper than rent");
        Expect(!w.Divide(s,.8,.4)&&!w.Divide(s,double.NaN,0)&&w.Divide(s,.5,.4)&&s.Plan==.5&&s.Train==0&&Math.Abs(s.Trials()-.6)<1e-9,"three shares make one pool");
        s.Cash=50_000_000;while(w.Month<Dates.At(2020,8))w.Step();
        double old=s.OwnPF();var plan=w.RenewPlan(s);Expect(plan.Count>0&&w.Renew(s)&&s.Machines.Count==0,"renewal sells the old servers");
        w.Step();Expect(s.OwnPF()>=old&&s.Machines.All(b=>b.Machine==1),"and brings at least as much power");
    }
    // Servers and clouds are the same for everybody, so nobody can buy the whole world.
    static void Queue(){
        var w=World.Create(6);w.Me.Cash=1_000_000_000;for(int i=0;i<Dates.At(2025,6);i++)w.Step();
        var s=w.Me;s.Cash=1_000_000_000_000;s.Places=[3,3,3];s.Machines=[new(3,10,w.Month,0)];s.Coming.Clear();s.Taken=0;
        int fits=w.Fits(s,3);long price=w.Price(3);double part=fits*Power.Machines[3].PF/w.Output();
        Expect(part>.13&&part<=Power.Part+1e-9,$"one studio gets a sixth of the servers: {part:P0}");
        Expect(w.Buy(s,3,fits)&&w.Fits(s,3)==0&&w.BuyBlock(s,3,1).Contains("не продадут"),"the queue ends");
        Expect(w.Price(3)>price&&w.Price(3)<=price*1.5,"a rush makes servers dearer for all");
        w.Step();Expect(w.Fits(s,3)>0,"the next month opens the queue again");
        double room=w.Vacant(s);Expect(room>0&&!w.Rent(s,room*1.01)&&w.Rent(s,room)&&w.Vacant(s)<1e-3&&!w.Sign(s,room*.1),"rent and contracts share one part of the cloud");
        Expect(w.Rent(s,0)&&w.Sign(s,room*.5)&&w.Vacant(s)<room*.51,"a contract takes its part");
        // Attention costs a large studio more than a small one.
        Expect(w.AdScale(w.Studios.MaxBy(x=>x.Sales()))>w.AdScale(new(){Name="Малая"})*3,"advertising grows with the studio");
        // The place counts the last year and not the last month.
        var a=w.Studios[1];var b=w.Studios[2];foreach(var x in w.Studios)x.Track["share"]=[1];
        a.Track["share"]=[..Enumerable.Repeat(10d,11),0];b.Track["share"]=[..Enumerable.Repeat(1d,11),30];Expect(w.Place(a)==1&&w.Place(b)==2,"one good month does not win");
        a.Track["share"]=[1000,..Enumerable.Repeat(2d,12)];Expect(w.Place(b)==1,"old glory does not win either");
    }
    static void Learning(){
        var w=World.Create(5);var s=w.Me;var d=Design.Basic(40);
        Expect(w.TrainBlock(s,d)=="","one billion parameters fits the first server: "+w.TrainBlock(s,d));
        Expect(w.TrainBlock(s,d.With(Knobs.Size,100)).Contains("видеопамять"),"thirty billion do not");
        Expect(w.TrainBlock(s,d.With(Knobs.Size,999))!=""&&w.TrainBlock(s,new([1,2]))!=""&&w.TrainBlock(s,d.With(Knobs.Tasks,3)).Contains("исследование"),"bad settings are refused");
        w.Divide(s,1,0);w.Start(s,d,"Проба");double need=s.Project.Need;int months=0;while(s.Project!=null&&months<30){w.Step();months++;}
        Expect(months>=Math.Ceiling(need)&&s.Models.Count==1&&s.Known.All(k=>k>0),"training takes the promised time "+months+" "+need);
        w.Start(s,d,"Рано");Expect(!w.Finish(s),"nothing to stop yet");for(int i=0;i<2;i++)w.Step();
        Expect(w.Finish(s)&&s.Models[1].Scores.Sum()<s.Models[0].Scores.Sum(),"an unfinished model is weaker");
        s.Cash=100_000_000;w.Rent(s,15);w.Divide(s,.5,.3);double before=s.Known[Knobs.Depth];
        Expect(w.Try(s,d,Knobs.Depth)&&!w.Try(s,d,Knobs.Depth)&&!w.Try(s,d,Knobs.Attention),"a trial measures a smooth setting");
        w.Step();Expect(s.Known[Knobs.Depth]>before+.3&&s.Trial.Count==0,"a trial teaches");
        var doubt=w.Doubt(s,Knobs.Depth);double truth=w.Guess(s)[Knobs.Depth]/s.Known[Knobs.Depth];Expect(doubt.Low<=truth+1e-9&&truth<=doubt.High+1e-9&&doubt.High-doubt.Low<1.3,"the peak is inside the doubt");
        var early=World.Create(5);for(int k=0;k<Knobs.Count;k++){var knob=Knobs.All[k];Expect(early.Me.Can(k,knob.Start),"start of "+knob.Name);Expect(knob.Group is >=0 and <6&&knob.About.Length>20,"words of "+knob.Name);}
        int first=Enumerable.Range(0,Knobs.Count).Count(k=>early.Me.Choices(k).Length>1);Expect(first is >=10 and <=17,"settings of 2019: "+first);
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
    // Every study is reachable, opens something and keeps its promise.
    static void Studying(){
        var codes=Science.Studies.Select(x=>x.Code).ToHashSet();Expect(codes.Count==Science.Studies.Length,"codes of studies");
        foreach(var x in Science.Studies){
            Expect(x.After.All(a=>codes.Contains(a)&&Science.Get(a).From<=x.From),"order of "+x.Code);
            Expect(x.Opens.All(o=>o.From<=o.To&&o.To<Knobs.All[o.Knob].Levels.Length&&o.From>0),"levels of "+x.Code);
            Expect(x.Opens.Length>0||x.Sharp.Length>0||x.Gain.Length>0||x.Trust>0||x.Memory*x.Work*x.Load*x.Texts*x.Risk*x.Library*x.Trial*x.Lab*x.Tune!=1||x.Code=="distil","use of "+x.Code);
            Expect(x.From>0&&x.From<Dates.Last&&x.Name.Length<=30&&x.About.EndsWith('.')&&x.Real.EndsWith('.'),"words of "+x.Code);
        }
        for(int k=0;k<Knobs.Count;k++)for(int v=0;v<Knobs.All[k].Levels.Length;v++)Expect(Science.Studies.Sum(x=>x.Opens.Count(o=>o.Knob==k&&o.From<=v&&v<=o.To))==(Science.Gate(k,v)<0?0:1),"one key for "+Knobs.All[k].Name+" "+v);
        var w=World.Create(5);var s=w.Me;w.Studios.RemoveRange(1,w.Studios.Count-1);s.Helper=false;s.Hide=true;s.Cash=500_000_000;w.Rent(s,60);w.Divide(s,0,.1);
        Expect(!s.Can(Knobs.Clean,8)&&w.Pursue(s,"filter")&&!w.Pursue(s,"copies")&&w.StudyBlock(s,Science.Get("copies")).Contains("Отбор"),"a study waits for the one before it");
        double wait=w.StudyMonths(s,Science.Get("filter"));int months=0;while(!s.Has("filter")&&months<40){w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);w.Rent(s,60);months++;}
        Expect(months==Math.Ceiling(wait-1e-9)&&months>=5,$"a study takes the promised time {wait} {months}");
        Expect(s.Can(Knobs.Clean,8)&&s.Firsts.Contains("filter")&&s.Secrets.Contains("filter")&&!w.Published("filter"),"the first in the world has a secret");
        double cost=w.StudyNeed(Science.Get("filter")),trust=s.Trust;Expect(w.Publish(s,"filter")&&s.Fame==1&&s.Trust>trust&&w.StudyNeed(Science.Get("filter"))<cost*.3,"a publication brings fame and helps everybody");
        Expect(!w.Publish(s,"filter")&&!w.Pursue(s,"filter"),"nothing is published twice");
        w.Pursue(s,"copies");while(!s.Has("copies")&&w.Month<40){w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);w.Rent(s,60);}Expect(s.Secrets.Contains("copies"),"a secret is kept");
        while(!w.Published("copies"))w.Step();Expect(!s.Secrets.Contains("copies")&&w.Month<=Science.Get("copies").From,"every secret ends");
        // Without a lab a studio learns what everybody knows.
        var lazy=World.Create(6);lazy.Me.Cash=900_000_000;lazy.Me.Helper=false;while(lazy.Month<60)lazy.Step();
        var loud=World.Create(5);loud.Me.Helper=false;loud.Studios.RemoveRange(1,loud.Studios.Count-1);loud.Me.Cash=500_000_000;loud.Rent(loud.Me,60);loud.Divide(loud.Me,0,.1);loud.Pursue(loud.Me,"filter");while(!loud.Me.Has("filter"))loud.Step();Expect(loud.Published("filter")&&loud.Papers["filter"].Studio==loud.Me.Name&&loud.Me.Secrets.Count==0,"a discovery is published at once unless the studio hides it");
        Expect(lazy.Me.Has("clip")&&lazy.Me.Firsts.Count==0&&!lazy.Me.Has("mixtral"),"old works are common knowledge");
        // An early ability opens its niche early.
        var (y,me)=Rich(Dates.At(2021,11));me.Learn("diffusion");int draw=Array.FindIndex(Market.Niches,n=>n.Name=="Реклама и дизайн");Expect(y.Near(me,draw)&&y.Dawn(draw)==Market.Niches[draw].From,"a niche worth preparing for");
        y.Start(me,Engineer.ForNiche(y,me,Design.Basic(),draw,5),"Кисть");me.Project.Done=me.Project.Need;y.Step();Expect(y.Dawn(draw)==Market.Niches[draw].From&&y.Launch(me,me.Models[^1]),"buyers do not know about a model before its release");Expect(y.Dawn(draw)<Market.Niches[draw].From&&y.Dawn(draw)==y.Month+2,"the first painter wakes the buyers");
    }
    // Descendants of a finished model and the ways out of a setback.
    static void Children(){
        var (w,s)=Rich(Dates.At(2024,6));w.Studios.RemoveRange(1,w.Studios.Count-1);var big=Engineer.ForNiche(w,s,Design.Basic(),6,4);
        void Done(){s.Project.Done=s.Project.Need;Expect(w.Finish(s),"finish");}
        Expect(w.Start(s,big,"Учитель"),"a teacher");Done();var teacher=s.Models[^1];
        var small=big.With(Knobs.Size,Math.Max(0,World.Below(teacher)-40));Expect(small.Size<teacher.Design.Size/2&&w.TrainBlock(s,big,teacher)!="","a pupil is smaller");
        double alone=w.Needs(s,small,Flat).Work,taught=w.Needs(s,small,Flat,teacher).Work;var plain=w.Scores(s,small,w.Guess(s));var bright=w.Scores(s,small,w.Guess(s),1,null,teacher);
        Expect(taught<alone*.6&&bright.Zip(plain).All(p=>p.First>=p.Second)&&bright.Sum()>plain.Sum()+100,"lessons are cheaper and better");
        Expect(w.Start(s,small,"Ученик",teacher),"a pupil "+w.TrainBlock(s,small,teacher));Done();var pupil=s.Models[^1];Expect(pupil.Kind==Origin.Student&&pupil.Parent=="Учитель"&&pupil.Scores.Zip(teacher.Scores).All(p=>p.First<=p.Second+1),"a pupil does not beat the teacher");
        foreach(var m in new[]{teacher,pupil}){
            var after=w.Tuned(m,Skills.Code);Expect(w.Tune(s,m,Skills.Code,m.Name+": код")&&!w.Finish(s),"lessons need time");Done();var t=s.Models[^1];
            Expect(t.Scores.Zip(after).All(p=>Math.Abs(p.First-p.Second)<=1)&&t.Scores[Skills.Code]>m.Scores[Skills.Code]+40&&t.Scores[Skills.Talk]<m.Scores[Skills.Talk],"lessons keep the promise of "+m.Name);
            var parts=new List<Part>();w.Truth(t,parts);Expect(Math.Abs(parts.Where(p=>p.Skill==Skills.Code).Sum(p=>p.Points)-t.Scores[Skills.Code])<6,"reasons of a descendant");
        }
        var form=w.Recut(teacher,2,1,0);var cast=w.Recasted(teacher,form);Expect(w.Recast(s,teacher,form,"Учитель 4 бита")&&s.Project.Need<teacher.Design.Size,"another form");Done();
        Expect(s.Models[^1].Load<teacher.Load&&s.Models[^1].Scores.SequenceEqual(cast)&&w.RecastBlock(s,teacher,teacher.Design)!="","a compressed model is cheaper");
        for(int way=0;way<3;way++){
            w.Start(s,big,"Срыв");var p=s.Project;p.Done=p.Need/2;double need=p.Need;int pace=p.Design.Set[Knobs.Pace];Expect(w.Recover(s,way)&&!w.Recover(s,3),"a way out");
            Expect(way switch{0=>p.Done<need/2&&p.Need==need,1=>p.Design.Set[Knobs.Pace]==Math.Max(0,pace-2)&&p.Need>need,_=>p.Done==need/2&&p.Scars==1},"what the way "+way+" costs");
            Done();if(way==2)Expect(s.Models[^1].Scores.Zip(teacher.Scores).All(q=>q.First<=q.Second),"a scar stays");
        }
        var b=World.Decode(w.Encode());Expect(b.Encode()==w.Encode(),"descendants are saved");
    }
    // How the lab of a careful player and of the rivals goes.
    public static void Lab(){
        // The same player with a different lab: none, a calm one, a large one that runs ahead.
        foreach(var (lab,dare) in new[]{(0,0),(.06,0),(.12,0),(.2,0),(.2,.5),(.3,.7),(.45,.8)}){
            var line=new List<string>();double firsts=0,early=0;
            for(int seed=1;seed<=6;seed++){
                var w=World.Create(seed);var s=w.Me;s.Helper=false;
                while(!w.Over){
                    if(s.Cash<10*w.Payroll(s)||w.Month-s.LastRound>=14)w.Raise(s,.12);
                    Bot.Learn(w,s,Even,3);Bot.Trade(w,s,1);Bot.Grow(w,s,.65,lab);if(lab>0)w.Suggest(s,Even,dare);w.Step();
                }
                firsts+=s.Firsts.Count/6.0;early+=Enumerable.Range(0,Market.Niches.Length).Count(i=>w.Dawn(i)<Market.Niches[i].From)/6.0;line.Add(s.Closed?"закрыта":Dates.Short(s.Pages.Sum(p=>p.Income)));
            }
            Console.WriteLine($"Лаборатория {lab:P0}, смелость {dare:P0}: открытий {firsts:F1}, ниш раньше {early:F1}, выручка за партию "+string.Join(", ",line));
        }
        foreach(int seed in new[]{1,2,3}){
            var w=World.Create(seed);var when=new Dictionary<string,int>();
            while(!w.Over){
                Play(w,Even);w.Step();foreach(var c in w.Me.Learned)when.TryAdd(c,w.Month);
                if(w.Month%24==0)Console.WriteLine($"{seed} {Dates.Name(w.Month),-15}"+string.Join("  ",w.Studios.Select(s=>$"{s.Name.Split(' ')[0]} {s.Learned.Count}/{s.Firsts.Count}/{s.Secrets.Count}")));
            }
            Console.WriteLine("Отставание игрока, мес.: "+string.Join(" ",Science.Studies.Where(x=>when.ContainsKey(x.Code)).Select(x=>x.Code+(when[x.Code]-x.From).ToString("+0;-0;0"))));
            Console.WriteLine("Опубликовано раньше истории: "+string.Join(" ",w.Papers.Where(p=>p.Value.Month<Science.Get(p.Key).From).Select(p=>$"{p.Key}-{Science.Get(p.Key).From-p.Value.Month}({p.Value.Studio})")));
            Console.WriteLine("Ниши раньше: "+string.Join(", ",Market.Niches.Select((n,i)=>(n,i)).Where(p=>w.Dawn(p.i)<p.n.From).Select(p=>$"{p.n.Name} -{p.n.From-w.Dawn(p.i)}")));
        }
    }
    // A studio with a large pool in some later month.
    // Open models through a campaign, and three ways to live: a usual studio, one that opens its models, one without servers of its own.
    public static void Open(){
        foreach(var (name,way) in new[]{("обычная",0),("без своих серверов",3),("сильная",4),("сильная, открывает всё",5),("сильная, открывает старое",6)}){
            double fans=0;var kits=new System.Collections.Concurrent.ConcurrentBag<double>();
            var results=Enumerable.Range(1,6).AsParallel().AsOrdered().Select(seed=>{
                var w=World.Create(seed);
                while(!w.Over){if(way==3)Lean(w);else if(way>3)Strong(w);else Play(w,Even);
                    if(way>4){var m=w.Me.Made.Where(m=>m.Open==Licence.Closed&&m.Done>=1&&w.Month-m.Made>=(way==5?1:14)).MaxBy(m=>m.Made);if(m!=null&&!w.Me.Made.Any(x=>x.Open!=Licence.Closed&&x.Home==m.Home&&w.Month-x.Opened<5))w.Release(w.Me,m,Licence.Free);}
                    w.Step();}
                foreach(var o in w.Me.Offers)kits.Add(o.Kit.Count);
                return (Fans:w.Me.Fans(),Text:w.Me.Closed?"закрыта":$"{Dates.Short(w.Valuation(w.Me)*w.Me.Owned)} (выручка {Dates.Short(w.Me.Sales())}, место {1+w.Studios.Count(s=>s!=w.Me&&!s.Closed&&w.Valuation(s)>w.Valuation(w.Me))})");
            }).ToArray();fans=results.Sum(r=>r.Fans);
            Console.WriteLine($"{name}: доля в конце {string.Join("; ",results.Select(r=>r.Text))}; разработчиков {Dates.Short(fans/6)}, инструментов на нишу {kits.DefaultIfEmpty(0).Average():F1}");
        }
    }
    // Trials, a laboratory and rounds as often as investors agree.
    static void Strong(World w){
        var s=w.Me;if(s.Cash<10*w.Payroll(s)||w.Month-s.LastRound>=12)w.Raise(s,.12);
        int ask=Enumerable.Range(0,Knobs.Count).Where(k=>w.TrialBlock(s,k)=="").OrderBy(k=>s.Known[k]).FirstOrDefault(-1);if(ask>=0&&s.Trial.Count==0&&s.Models.Count>0)w.Try(s,s.Models[^1].Design,ask);
        Bot.Learn(w,s,Bot.All[0].Taste,3,.25);Bot.Trade(w,s,1);Bot.Grow(w,s,.75,.2);
    }
    // No halls and no data centres: strangers' open models as a base, small models for devices, a little rent.
    static void Lean(World w){
        var s=w.Me;if(s.Cash<10*w.Payroll(s)||w.Month-s.LastRound>=14)w.Raise(s,.12);
        var base_=w.Library().Where(x=>w.TakeBlock(s,x)==""&&World.Appeal(x.Model)>s.Models.Where(m=>m.Home==x.Model.Home).Select(World.Appeal).DefaultIfEmpty(0).Max()+15).MaxBy(x=>World.Appeal(x.Model));
        if(base_!=null)w.Take(s,base_);
        if(s.Project==null&&s.Models.LastOrDefault(m=>!m.Own&&m.Tunes<3&&m.Home!=0)is{} own&&w.Month-own.Made<8)w.Tune(s,own,Enumerable.Range(0,Skills.Count).Where(i=>own.Scores[i]>0).MaxBy(i=>Market.Niches.Where((n,k)=>n.Home==own.Home&&w.Dawn(k)<=w.Month).Sum(n=>n.Needs[i]*n.Budget)),own.Parent+" "+(own.Tunes+2));
        if(s.Project==null&&s.Models.LastOrDefault(m=>!m.Own&&m.Home==0) is {} big)foreach(int home in new[]{1,2})if(!s.Models.Any(m=>m.Home==home&&World.Appeal(m)>World.Appeal(big)-40)){var form=w.Recut(big,s.Can(Knobs.Squeeze,2)?2:0,0,home);if(w.Recast(s,big,form,big.Parent+" "+home))break;}
        Bot.Learn(w,s,Even,2,.9);Bot.Trade(w,s,1);
        int newest=Power.Newest(w.Month);if(s.Machines.Any(b=>b.Machine<newest)&&w.Month-Power.Machines[newest].From>=4)w.Renew(s);
        int count=Math.Min(w.Fits(s,newest),(int)(s.Cash*.4/Power.Price(newest,w.Month)));if(count>0&&s.Places.Count==1)w.Buy(s,newest,count);
        double lack=Math.Max(0,s.Busy*1.2-s.PF()*.45+s.Rented);w.Rent(s,Math.Min(Math.Min(lack+3,w.Vacant(s)+s.Rented),Math.Max(0,s.Cash*.08)/w.RentPrice()));
        double serve=Math.Clamp(s.Busy*1.15/Math.Max(1e-9,s.PF()),.05,.7);w.Divide(s,(1-serve)*.85,serve);
    }
    static (World,Studio) Rich(int month,int seed=5){
        var w=World.Create(seed);var s=w.Me;w.Month=month;s.Cash=3_000_000_000;foreach(var x in Science.Studies.Where(x=>x.From<=month)){w.Papers[x.Code]=new(x.From,"");s.Learn(x.Code);}s.Machines.Add(new(Power.Newest(month),300,month,0));w.Divide(s,.6,.3);return (w,s);
    }
    public static void Makers(){
        foreach(int year in new[]{2019,2021,2023,2025,2027,2029}){
            var (w,s)=Rich(Dates.At(year,7));if(year<2023){s.Machines.Clear();s.Machines.Add(new(Power.Newest(w.Month),year==2019?4:30,w.Month,0));}
            Console.WriteLine($"=== {year}, {Dates.Short(s.PF())} ПФ, {w.TB(s):F1} ТБ, аренда {w.RentPrice():F0}");
            for(int i=0;i<Market.Niches.Length;i++){
                var n=Market.Niches[i];if(n.From>w.Month)continue;
                var clock=System.Diagnostics.Stopwatch.StartNew();var d=Engineer.ForNiche(w,s,Design.Basic(),i,4);if(i==0)Console.WriteLine($"{clock.Elapsed.TotalMilliseconds:F1} мс");var bend=w.Guess(s);var t=Rules.Scores(d,bend);var c=Rules.Needs(d,bend);
                Console.WriteLine($"{n.Name,-24}{Dates.Short(d.Size*1e9),-10} нужно {n.Needs.Select((v,k)=>v*t[k]).Sum():F0} порог {w.Floor(i,w.Month):F0} подходит {w.Fit(i,t,w.Month):F2} облегчение {Market.Ease(n,Rules.SpeedOf(d,c,w.Month),d.Set[Knobs.Care]):F2} груз {c.Load:F3} цена {c.Load*n.Usage/1000*w.RentPrice():F2}/{n.Budget} скор {Rules.SpeedOf(d,c,w.Month):F0} риск {c.Risk:F1} | "+
                    string.Join(" ",Enumerable.Range(1,Knobs.Count-1).Select(k=>Knobs.All[k].Levels[d.Set[k]].Name.Split(' ')[0])));
            }
        }
    }
    static void Selling(){
        var w=Alone();var s=w.Me;var m=Ready(w,Design.Basic());s.Models.Add(m);w.Step();
        Expect(s.Offers.Count==0&&w.Outlook(s,w.OnSale(s)).Count==0,"nothing is sold before the release");
        Expect(!w.Launch(s,m)&&!w.Charge(s,m,[0,0,0,5])&&!w.Charge(s,m,[-1,0,0,0])&&!w.Charge(s,m,[0,0,2,0])&&w.Charge(s,m,[0,20,0,0]),"prices");
        Expect(w.Launch(s,m)&&!w.Launch(s,m)&&m.Live&&s.Offers.Count>0,"a release sells everywhere at once");
        foreach(int i in Enumerable.Range(0,Market.Niches.Length))Expect(s.Offers.Any(o=>o.Niche==i)==(w.Dawn(i)<=w.Month&&w.Worth(i,m,s.Trust)>0),"a model goes where it is good enough: "+Market.Niches[i].Name);
        for(int i=0;i<6;i++)w.Step();
        Expect(s.Offers[0].Clients>0&&s.Pages[^1].Income>0&&s.Offers[0].Price==20*Market.Niches[0].Usage,"the first niche pays in 2019");
        double busy=s.Busy,clients=s.Offers[0].Clients;Expect(busy>0,"clients take power");
        w.Divide(s,1,0);w.Step();Expect(s.Offers[0].Clients<clients*.5,"without power clients leave");
        Expect(w.Withdraw(s,m,true),"off the shelf");w.Step();Expect(s.Offers.Count==0,"a model off the shelf is not sold");
        // Every way finds its buyers, and all of them together reach more than any single one.
        var (x,me)=Rich(Dates.At(2025,6));me.Trust=.7;me.Machines.Add(new(Power.Newest(x.Month),200_000,x.Month,0));var d=Late().With(Knobs.Home,0);var p=Ready(x,d,"Все пути");me.Models.Add(p);var all=x.Prices(me,p,[true,true,true,false]);
        double Money(double[] price){p.Price=price;return x.Outlook(me,[p]).Sum(l=>l.Later*l.Pick.Pay);}
        double most=Money(all);var ways=x.Outlook(me,[p]).Where(l=>l.Later>0).Select(l=>l.Pick.Way).Distinct().Count();Expect(ways==3,"three ways are in use: "+ways);
        for(int k=0;k<3;k++){var one=new bool[4];one[k]=true;double alone=Money(x.Prices(me,p,one));Expect(alone>0&&alone<most*1.02,$"way {k} alone brings {alone/most:P0}");}
        // A loud release with a record brings people, an empty boast costs trust.
        p.Price=all;int star=Enumerable.Range(0,Skills.Count).First(i=>p.Scores[i]>0);long ad=(long)x.AdScale(me);p.Scores[star]=x.Record(star,me)+10;
        var good=x.Promise(me,p,ad,star);p.Scores[star]-=200;var bad=x.Promise(me,p,ad,star);p.Scores[star]+=200;Expect(good.Buzz>bad.Buzz&&good.Trust>0&&bad.Trust<0&&x.Promise(me,p,0,star).Buzz==0,"what a show brings");
        var loud=World.Decode(x.Encode());long cash=loud.Me.Cash;Expect(loud.Launch(loud.Me,loud.Me.Models[^1],ad,star)&&loud.Me.Cash==cash-ad&&x.Launch(me,p),"two releases");x.Step();loud.Step();
        Expect(loud.Me.Offers.Sum(o=>o.Clients)>me.Offers.Sum(o=>o.Clients)*1.1,"people come faster after a show");Expect(loud.Me.Pages[^1].Sums[(int)Costs.Ads]==-ad,"advertising is in the books");
        // Three months later the forecast meets the books.
        me.Machines.Add(new(Power.Newest(x.Month),400_000,x.Month,0));x.Divide(me,.1,.85);Expect(p.Hoped is [>0,>0]&&p.Came==null,"a forecast at the release");for(int i=1;i<World.Check;i++)x.Step();
        Expect(p.Came is [>0,>0]&&p.Verdict.Length>10&&p.Came[1]/p.Hoped[1] is >.6 and <1.6,$"the forecast comes true: {p.Came?[1]/p.Hoped?[1]:P0}");
        Expect(x.Notes.Any(z=>z.About==Topic.Release&&z.Quiet&&z.Text.StartsWith("Итог релиза"))&&x.Notes.Where(z=>z.Text.StartsWith("Модель")&&z.Text.Contains("готова")).All(z=>z.About==Topic.Model),"news know what they are about");
        for(int k=0;k<Market.Niches.Length;k++){var n=Market.Niches[k];
            Expect(n.Needs.Length==Skills.Count&&Math.Abs(n.Needs.Sum()-1)<1e-9,"needs of "+n.Name);
            for(int t=n.From;t<Dates.Last;t++)Expect(w.Size(k,t+1)>=w.Size(k,t)&&w.Size(k,t)<=n.Peak,"size of "+n.Name);}
        w=Alone();w.Me.Models.Add(m);Expect(w.Raise(w.Me,.1)&&!w.Raise(w.Me,.1)&&w.Me.Owned==.9,"one round at a time");
    }
    // The numbers shown before a decision come true if nobody else moves.
    // Which tools the studios of a campaign really use.
    public static void Kits(){
        var use=new System.Collections.Concurrent.ConcurrentDictionary<string,int>();var sellers=new System.Collections.Concurrent.ConcurrentDictionary<(int,int),int>();var money=new System.Collections.Concurrent.ConcurrentDictionary<(int,int),double>();
        var lines=Enumerable.Range(1,4).AsParallel().AsOrdered().Select(seed=>{
            var w=World.Create(seed);var text=new List<string>();
            while(!w.Over){Play(w,Even);w.Step();foreach(var o in w.Studios.SelectMany(s=>s.Offers))foreach(var c in o.Kit)use.AddOrUpdate(c,1,(_,n)=>n+1);
                foreach(var o in w.Studios.Where(s=>!s.Closed).SelectMany(s=>s.Offers).Where(o=>o.Clients>0)){sellers.AddOrUpdate((o.Niche,w.Month),1,(_,n)=>n+1);money.AddOrUpdate((o.Niche,w.Month),o.Income,(_,n)=>n+o.Income);}
                if(seed==1&&w.Month is 60 or 96 or 143)foreach(var f in w.Studios.Where(f=>!f.Closed).OrderByDescending(f=>f.Sales()).Take(3).Append(w.Me))text.Add($"{Dates.Name(w.Month)} {f.Name} {Dates.Short(f.Sales())}: "+string.Join("; ",f.Offers.OrderByDescending(o=>o.Income).Take(5).Select(o=>$"{Market.Niches[o.Niche].Name} {Dates.Short(o.Income)} [{string.Join(" ",o.Kit)}]")));}
            return text;}).ToArray();
        foreach(var t in lines.SelectMany(l=>l))Console.WriteLine(t);
        foreach(var (n,i) in Market.Niches.Select((n,i)=>(n,i)))Console.WriteLine($"{n.Name,-24} {string.Join(" ",new[]{60,84,96,108,120,132,143}.Select(m=>$"{Dates.Year(m)}: {sellers.GetValueOrDefault((i,m))/4.0:F1} {Dates.Short(money.GetValueOrDefault((i,m))/4),-9}"))}");
        Console.WriteLine(string.Join(", ",Tools.All.Select(t=>$"{t.Name} {use.GetValueOrDefault(t.Code)}")));
    }
    static void Tooling(){
        Expect(Tools.All.Select(t=>t.Code).Distinct().Count()==Tools.All.Length,"codes of tools");
        foreach(var t in Tools.All){
            Expect(t.About.EndsWith('.')&&t.Real.EndsWith('.')&&t.Name.Length<=26&&t.For.Length>1,"words of "+t.Code);
            Expect(t.For.All(f=>f.Niche<Market.Niches.Length&&f.Worth>0)&&t.For.Select(f=>f.Niche).Distinct().Count()==t.For.Length,"niches of "+t.Code);
            Expect(t.Set.All(x=>x.Level<Knobs.All[x.Knob].Levels.Length)&&t.From<Dates.Last&&t.Memory<Knobs.Memory.Length,"needs of "+t.Code);
        }
        Expect(Enumerable.Range(0,Market.Niches.Length).Count(i=>Tools.All.Any(t=>Tools.Worth(t,i)>0))>=Market.Niches.Length-3,"almost every niche wants tools");
        var (w,s)=Rich(Dates.At(2025,1));foreach(var x in Science.Studies.Where(x=>x.From<=w.Month))s.Learn(x.Code);
        var d=Design.Basic(150).With(Knobs.Act,1).With(Knobs.Context,8).With(Knobs.Books,8).With(Knobs.Voice,2).With(Knobs.Images,2).With(Knobs.Raters,6);int chat=Array.FindIndex(Market.Niches,n=>n.Name=="Чат-помощник");
        var plain=Ready(w,Design.Basic(150),"Простая");Expect(w.BestKit(chat,plain).All(c=>Tools.Get(c).Set.Length==0),"a plain model keeps plain tools");
        var m=Sell(w,s,d,"Помощник");var o=s.Offers.Find(x=>x.Niche==chat);
        Expect(o!=null&&o.Kit.Count>0&&o.Kit.Count<=Tools.Room(d),"the engineer picks tools");
        o.Clients=1000;double load=w.LoadOf(s,o),worth=w.Worth(chat,m,s.Trust,0,o.Kit);string first=o.Kit[0];
        Expect(w.Equip(m,first,false)&&!w.Equip(m,first,false),"a release without a tool");w.Step();Expect(!o.Kit.Contains(first),"the choice of the player stays");
        Expect(World.KitLoad(o.Kit)*.99<World.KitLoad(o.Kit.Append(first))&&Tools.Block(d,Tools.Get("film"),w.Month).Contains("Видео"),"a tool costs power and needs its ability");
        Expect(w.Equip(m,first,true),"back to the engineer");w.Step();Expect(o.Kit.Contains(first),"a tool returns");
        var b=World.Decode(w.Encode());Expect(b.Encode()==w.Encode(),"tools are saved");
    }
    static void Openness(){
        foreach(var g in Commons.Gifts){var d=Commons.Plan(g);Expect(d.Set.Length==Knobs.Count&&d.Set.Where((v,k)=>v<0||v>=Knobs.All[k].Levels.Length).Count()==0&&Math.Abs(Math.Log(d.Size/g.Size))<.05,"design of "+g.Name);
            Expect(Rules.Needs(d,Flat).Device<=Rules.DeviceRoom(g.Home,g.From),"fits its place: "+g.Name);}
        var (w,s)=Rich(Dates.At(2021,5));while(w.Month<Dates.At(2024,6))w.Step();var llama=w.Library().First(x=>x.Model.Name=="Llama 3");var strict=w.Library().First(x=>x.Model.Name=="LLaMA");
        Expect(!w.Take(s,strict)&&w.TakeBlock(s,strict)!="","a licence for science is no base");Expect(w.Take(s,llama)&&!w.Take(s,llama),"a base is taken once");
        var m=s.Models[^1];Expect(m.Owner=="Meta"&&!m.Own&&w.OpenBlock(s,m,Licence.Free)!=""&&!w.Teaches(s,m),"a stranger's model stays a stranger's");
        long value=w.Valuation(s);s.Models.Remove(m);Expect(value==w.Valuation(s),"investors do not pay for a stranger's model");
        var own=Sell(w,s,Design.Basic(170).With(Knobs.Books,8),"Своя");var cost=w.OpenCost(s,own,Licence.Free);Expect(cost.After<cost.Before&&own.Open==Licence.Closed,$"an open model sells worse {cost}");
        Expect(w.Release(s,own,Licence.Free)&&!w.Release(s,own,Licence.Terms)&&w.Teaches(w.Studios[1],own),"an open model stays open");for(int i=0;i<6;i++)w.Step();Expect(own.Fans>100&&s.Fans()==own.Fans,"developers come "+own.Fans);
        var b=World.Decode(w.Encode());Expect(b.Encode()==w.Encode(),"open models are saved");for(int i=0;i<4;i++){w.Step();b.Step();}Expect(b.Encode()==w.Encode(),"and go on the same way");
    }
    // How a careful player ends with each amount of money at the start.
    public static void Starts(){
        foreach(long cash in new long[]{300_000,600_000,3_000_000}){
            var ends=Enumerable.Range(1,8).AsParallel().AsOrdered().Select(seed=>{var w=World.Create(seed,World.NoName,cash);while(!w.Over){Play(w,Even);w.Step();}
                return w.Me.Closed?"закрыта "+Dates.Name(w.Month):$"{Dates.Short(w.Valuation(w.Me)*w.Me.Owned)} (место {1+w.Studios.Count(s=>s!=w.Me&&!s.Closed&&w.Valuation(s)*s.Owned>w.Valuation(w.Me)*w.Me.Owned)})";});
            Console.WriteLine($"{Dates.Short(cash)} $: {string.Join("; ",ends)}");
        }
    }
    // How many times a year the largest model, the pool and the best mark of a studio grow.
    public static void Pace(){
        var rows=Enumerable.Range(1,6).AsParallel().AsOrdered().Select(seed=>{
            var w=World.Create(seed);var list=new List<(int Year,bool Me,double Size,double Pool,double Mark,double Sales,int Made)>();
            while(!w.Over){Play(w,Even);w.Step();if(w.Month%12==0)foreach(var s in w.Studios.Where(s=>!s.Closed&&s.Made.Any()))list.Add((w.Month/12,s==w.Me,s.Made.Max(m=>m.Design.Size),s.PF(),s.Made.Max(m=>m.Scores.Max()),s.Sales(),s.Made.Count()));}
            return list;}).SelectMany(l=>l).ToArray();
        static double Mid(IEnumerable<double> v){var a=v.Order().ToArray();return a.Length==0?0:a[a.Length/2];}
        foreach(bool me in new[]{false,true}){Console.WriteLine(me?"Игрок":"Соперники");
            for(int y=1;y<=12;y++){var r=rows.Where(x=>x.Year==y&&x.Me==me).ToArray();var top=r.Length==0?0:r.Max(x=>x.Size);
                Console.WriteLine($"  {2018+y}: модель {Dates.Short(Mid(r.Select(x=>x.Size))*1e9),-9} (самая большая {Dates.Short(top*1e9),-9}) пул {Dates.Short(Mid(r.Select(x=>x.Pool))),-9} оценка {Mid(r.Select(x=>x.Mark)):F0} выручка {Dates.Short(Mid(r.Select(x=>x.Sales))),-9} моделей {Mid(r.Select(x=>(double)x.Made))}");}}
    }
    static void Names(){
        var w=World.Create(3,"Маяк",300_000);var s=w.Me;Expect(s.Cash==300_000&&s.Name=="Маяк","name and money at the start");
        Expect(World.NameBlock(" openai ")!=""&&World.NameBlock("Meta")!=""&&World.NameBlock(" ")!=""&&World.NameBlock(new string('а',World.NameLimit+1))!=""&&World.NameBlock("Дальний свет")=="","names that are taken");
        w.Papers["shape"]=new(0,"Маяк");w.Step();string rival=w.Studios[1].Name;Expect(!w.Rename(rival)&&w.Rename(" Дальний свет ")&&s.Name=="Дальний свет","a new name");
        Expect(w.Papers["shape"].Studio==s.Name&&w.Notes.All(n=>n.Studio!="Маяк")&&w.Notes.Any(n=>n.Studio==s.Name),"papers and news follow the name");
    }
    static void Promises(){
        var w=Alone();var s=w.Me;w.Rent(s,40);s.Cash=50_000_000;s.Helper=false;var m=Sell(w,s,Design.Basic(),"М",0,12,0,0);
        var before=w.Outlook(s,[m]);var first=before.First(l=>l.Niche==0);long cash=w.Forecast(s)-s.Cash,had=s.Cash;w.Step();
        Expect(Near(s.Offers[0].Clients,first.Soon,.03),$"clients in a month {first.Soon} and {s.Offers[0].Clients}");Expect(Near(s.Cash-had,cash,.05),$"cash in a month {cash} and {s.Cash-had}");
        for(int i=0;i<11;i++){w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);}
        Expect(Near(s.Offers[0].Clients,first.Later,.1),$"clients in a year {first.Later} and {s.Offers[0].Clients}");
        m.Price=[0,900,0,0];Expect(w.Outlook(s,[m]).First(l=>l.Niche==0).Later<s.Offers[0].Clients*.06,"a mad price drives everybody away");
        // Power and cloud chosen for one release.
        w=Alone();s=w.Me;s.Cash=50_000_000;w.Divide(s,.5,.3);var d=Design.Basic(40);double slow=w.MonthsFor(s,d);Expect(w.Lend(s,3)&&!w.Lend(s,1e9)&&w.MonthsFor(s,d)<slow&&w.Room(s)>w.TB(s),"cloud for one training makes it faster");
        double plan=w.MonthsFor(s,d);Expect(w.Start(s,d,"Своя мощность")&&s.Train==.5,"the release takes its part of the pool");int months=0;while(s.Project!=null&&months<40){w.Step();months++;}Expect(months==(int)Math.Ceiling(plan-1e-9)&&s.Boost==0&&s.Train==0&&s.Models[^1].Out<0,"the cloud is given back and the model waits for its release");
        // A step far beyond the experience of a studio is risky.
        Expect(w.Leap(s,s.Made.Max(q=>q.Design.Size)*2.9)==0&&w.Leap(s,s.Made.Max(q=>q.Design.Size)*12)>1.9,"a leap");
        static bool Near(double a,double b,double part)=>Math.Abs(a-b)<=Math.Max(2,Math.Abs(b)*part);
    }
    static void Saving(){
        var a=World.Create(9);for(int i=0;i<30;i++){Play(a,Even);a.Step();}
        var b=World.Decode(a.Encode());Expect(a.Encode()==b.Encode(),"a save is complete");
        for(int i=0;i<30;i++){Play(a,Even);a.Step();Play(b,Even);b.Step();}
        Expect(a.Encode()==b.Encode(),"a loaded campaign goes the same way");
        var json=System.Text.Json.Nodes.JsonNode.Parse(a.Encode());json["Edition"]=World.Now-1;bool refused=false;try{World.Decode(json.ToJsonString());}catch(FormatException){refused=true;}Expect(refused,"saves of other rules are refused");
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
