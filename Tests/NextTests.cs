using Singularity.Next;
// The campaign without orders: one pool of power, own models, niches from the first day.
static class NextTests {
    static int failed;
    static void Expect(bool good,string what){if(!good){failed++;Console.WriteLine("Failed: "+what);}}
    static readonly double[] Even=[1,1,1,1,1];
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
        failed=0;Pool();Learning();Selling();Promises();Saving();Campaigns();
        Console.WriteLine(failed==0?"Pool of power, own models, niches from 2019, saves and automatic campaigns: True":failed+" checks failed");
        return failed==0?0:1;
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
        var w=World.Create(5);var s=w.Me;var d=new Design(1,[1,1,1,1,1]);
        Expect(w.TrainBlock(s,d)=="","one billion parameters fits the first server");
        Expect(w.TrainBlock(s,d with{Size=20}).Contains("видеопамять"),"twenty billion do not");
        Expect(w.TrainBlock(s,d with{Size=double.NaN})!=""&&w.TrainBlock(s,d with{Focus=[1,1]})!=""&&w.TrainBlock(s,d with{Focus=[0,0,0,0,0]})!="","bad settings are refused");
        w.Divide(s,1,0);w.Start(s,d,"Проба");int months=0;while(s.Project!=null&&months<9){w.Step();months++;}
        Expect(months==(int)Math.Ceiling(Rules.Work(d))&&s.Models.Count==1,"training takes the promised time "+months);
        w.Start(s,d,"Рано");Expect(!w.Finish(s),"nothing to stop yet");w.Step();
        Expect(w.Finish(s)&&s.Models[1].Scores.Sum()<s.Models[0].Scores.Sum(),"an unfinished model is weaker");
        var code=Rules.Scores(new(10,[0,0,0,1,0]));var even=Rules.Scores(new(10,Even));
        Expect(code[Skills.Code]>even[Skills.Code]&&code[Skills.Talk]<even[Skills.Talk],"focus helps one test and hurts others");
        for(double x=.1;x<5e4;x*=3)Expect(Rules.Strength(x*2)>Rules.Strength(x)&&Rules.Work(d with{Size=x*2})>2*Rules.Work(d with{Size=x}),"size "+x);
        s.Cash=long.MaxValue/4;Expect(Math.Abs(Rules.Work(new(w.SizeByTime(s,3),Even))-s.PF()*s.Train*3)<1e-6&&w.SizeByMemory(s)>8,"the limits are known");
    }
    static void Selling(){
        var w=World.Create(5);var s=w.Me;w.Studios.RemoveRange(1,w.Studios.Count-1);
        s.Models.Add(new(){Name="М",Design=new(1,Even),Scores=Rules.Scores(new(1,Even))});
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
        s.Models.Add(new(){Name="М",Design=new(1,Even),Scores=Rules.Scores(new(1,Even))});w.Rent(s,40);s.Cash=50_000_000;
        var before=w.Outlook(s,0,s.Models[0],8);w.Offer(s,0,0,8);long cash=w.Forecast(s)-s.Cash,had=s.Cash;w.Step();
        Expect(Near(s.Offers[0].Clients,before.Soon,.03),$"clients in a month {before.Soon} and {s.Offers[0].Clients}");Expect(Near(s.Cash-had,cash,.05),$"cash in a month {cash} and {s.Cash-had}");
        for(int i=0;i<11;i++){w.Step();w.Studios.RemoveRange(1,w.Studios.Count-1);}
        Expect(Near(s.Offers[0].Clients,before.Later,.1),$"clients in a year {before.Later} and {s.Offers[0].Clients}");
        Expect(w.Outlook(s,0,s.Models[0],1e6)==(Math.Floor(Market.Size(0,w.Month+1)*.7*s.Offers[0].Share),0),"a mad price drives everybody away");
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
