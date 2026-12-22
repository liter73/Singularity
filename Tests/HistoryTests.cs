using static Singularity.Race.Calendar;
using Singularity.Race;
static class HistoryTests {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    static World AtMonth(int m)=>new(){Now=Month(m),Period=m,Firms=new(){new Firm{Name="A"},new Firm{Name="B",Closed=true}}};
    public static void Run(){
        foreach(var x in Calendar.Weights){
            Check(!Available(x.Model,x.Date-1)&&Available(x.Model,x.Date),"release "+x.Model.Label);
        }
        var recent=new Weights(Presets[1],0,85,60);
        Check(recent.AtMonth(60)==85&&recent.AtMonth(61)<85,"weight age");
        var world=AtMonth(18);var f=world.Me;
        Check(!world.Implement(f,0,0),"early staffing");
        foreach(var i in new[]{0,1})f.Team.Add(new(new Specialist(i,"Test",i,6,9000,0),9000,0));
        Check(world.Implement(f,0,0)&&!world.Implement(f,0,0)&&!world.Sell(f,0)&&!world.Notice(f,0),"reserved team");
        var copy=Session.Decode(new Session(7,world,0,Presets[1],0,12000,"").Encode()).Race;
        int end=f.Build.End;world.Advance(end);copy.Advance(end);
        Check(copy.Me.Installed[0]==end&&f.Installed[0]==end&&end<Methods.All[0].Paper,"early tool");
        Check(f.Hardware.Get(0,end).Problem(XL)==""&&new Fleet().Get(0,end).Problem(XL)!="","adapter");
        world=AtMonth(54);f=world.Me;
        Check(!world.Implement(f,1,0)&&world.Implement(f,1,4),"A100 test");
        var longModel=Presets[1] with{Context=8192};
        Check(f.Hardware.Get(4,world.Now).Problem(longModel)!="","not ready");
        world.Advance(f.Build.End);
        Check(f.Hardware.Get(4,world.Now).Problem(longModel)==""&&f.Hardware.Get(0,world.Now).Problem(longModel)!="","flash memory");
        Check(!f.Hardware.Routes(Hardware.P5-1).Contains(5)&&f.Hardware.Routes(Hardware.P5).Contains(5),"P5");
        var grouped=Presets[1] with{Graph=CellGraph.Grouped};
        Check(!world.Experiment(f,grouped,0,0,9000,false)&&world.Implement(f,2,0),"GQA required");
        world.Advance(f.Build.End);
        Check(grouped.Size<Presets[1].Size&&world.Experiment(f,grouped,0,0,9000,false),"GQA available");
        Check(!world.Develop(f,Qwen,0,4),"no future weights");
        var tender=AtMonth(60);
        Check(tender.Price(tender.Me,new(181,Presets[1],0,12000)).Block.Contains("охват"),"long context");
        Check(!tender.Buy(tender.Me,1,4),"power");
        tender.Me.Cash=700000;Check(tender.Upgrade(tender.Me,true)&&tender.Buy(tender.Me,1,4),"H100 order");
        tender.Advance(tender.Me.Hardware.Orders.Single().Due);
        Check(tender.Me.Hardware.Get(2,tender.Now).GB==80,"H100 installed");
        var old=AtMonth(37);
        Check(Session.Decode(new Session(6,old,0,Presets[1],0,12000,"").Encode()).Race.Over,"old finale");
        var legacy=System.Text.Json.Nodes.JsonNode.Parse(new Session(6,AtMonth(30),0,Presets[1],0,12000,"").Encode());
        legacy["Race"].AsObject().Remove("Months");legacy["Model"].AsObject().Remove("Context");
        var upgraded=Session.Decode(legacy.ToJsonString());
        Check(upgraded.Model.Context==1024&&upgraded.Race.Months==72,"migration");
        Console.WriteLine("0.8 calendar, gates, memory, reservations, migration passed");
    }
    public static void Season(int seed=73,bool manage=false,bool diversify=false){
        var w=World.Start(seed);w.Me.AutoSales=manage;
        Console.WriteLine($"Seed {seed}, player strategy "+(diversify?"multi-market, 45% of bid headroom":manage?"products + sales desk + managed contracts":"products only"));
        for(int i=0;i<73&&!w.Over;i++){
            if(diversify&&i<72){
                // Same feasible decisions as competitors. A sales-volume strategy prices at
                // 45% of the remaining budget before the common historical adjustments.
                w.Me.Ask=.45;
                Bot.Act(w,w.Me);
                w.Advance(Month(i+1));
                continue;
            }
            if(i is >=41 and <=43)w.Develop(w.Me,new(36,1280,40),i-41,0);
            if(i is >=62 and <=64)w.Develop(w.Me,new(36,1280,39),i-62,0);
            if(i<71)for(int field=0;field<3;field++){
                var m=w.Me.Models.Where(m=>m.Field==field).OrderByDescending(x=>x.AtMonth(i)).FirstOrDefault();
                if(m==null)w.Develop(w.Me,new(24,1024,40),field,field%2);
                else for(int channel=0;channel<3;channel++)if(!manage||!w.Me.Products.Any(x=>x.Key==field*3+channel&&(x.Draft??x.Live).Model==m.Spec))w.Publish(w.Me,new(field,channel,m.Spec,7*Products.Step[channel],0,2));
            }
            if(manage)w.PlanService(w.Me);
            w.Advance(Month(i+1));
            if(i==35)Check(!w.Over&&w.Firms.Count==4,"2022");
            if(i==50)Check(w.Firms.Count==5,"Claude");
            if(i==56)Check(w.Firms.Count==6,"Mistral");
            if(i==59)Check(w.Firms.Count==7,"Gemini");
        }
        Console.WriteLine($"Months {w.Period}, tenders {w.Results.Count}, victory {w.Victory}, cash {w.Me.Cash}");
        Console.WriteLine($"Contract rounds {w.Awards.Count}, awarded {w.Awards.Count(x=>x.Scores.Any())}, competitive {w.Awards.Count(x=>x.Scores.Length>1)}");
        Check(w.Awards.Count==69&&w.Awards.Any(x=>x.Scores.Length>1),"contract competition");
        if(manage)Check(w.Me.ServiceHistory.Count>0&&w.Awards.Any(a=>a.Scores.Length>1&&a.Scores.Any(s=>s.Company==w.Me.Name)),"contested player services");
        Console.WriteLine($"Pilot count {w.Firms.Sum(f=>f.Pilots.Count)}, credit {w.Firms.SelectMany(f=>f.Pilots).Sum(p=>p.Effect.Credit)}, switches {w.Transfers.Where(t=>t.From>=0&&t.To>=0&&t.From!=t.To).Sum(t=>t.Count)}");
        Check(w.Firms.Skip(1).Count(f=>f.Pilots.Count>0)>=2&&w.Transfers.Any(t=>t.From>=0&&t.To>=0&&t.To!=t.From),"rival acquisition");
        Check(w.Firms.Where(f=>!f.Closed).SelectMany(f=>f.Products).SelectMany(x=>x.Accounts).GroupBy(x=>x).All(g=>g.Count()==1),"exclusive accounts");
        foreach(var f in w.Firms){
            Check(f.Pilots.All(p=>p.Effect.Credit<=p.Offer.Budget&&p.Second<=p.Effect.Clients&&p.Third<=p.Second),"retention and credits");
            Console.WriteLine($"  {f.Name} customers {f.Products.Sum(p=>p.Accounts.Count)}, Q profit {w.Quarter(f)}, pilots {f.Pilots.Count}, pilot users {f.Pilots.Sum(p=>p.Effect.Clients)}, net adds {f.Pilots.Sum(p=>p.Effect.Extra)}");
            Check(f.Mix.Count==f.Books.Count&&f.Books.Zip(f.Mix).All(x=>x.First.Income==x.Second.Parts().Sum()),"income history");
            Check(f.ServiceHistory.All(b=>b.Month<w.Months)&&f.Clients.Count==0,"contracts closed");
            Check(f.Cash==300000+f.Ledger.Sum(l=>l.Sum),"balance");
            int rent=f.Ledger.Where(l=>l.Text.StartsWith("Арендаторы")).Sum(l=>l.Sum);
            int seats=f.Ledger.Where(l=>l.Text.StartsWith("Подписка · частные")).Sum(l=>l.Sum);
            int orders=w.Results.Where(r=>r.Winner==f.Name).Sum(r=>r.Bids.Single(b=>b.Name==f.Name).Bid);
            Check(orders+rent+seats+f.ProductSales+f.ServiceHistory.Sum(b=>b.Paid)==f.Revenue,"channel reconciliation");
            Console.WriteLine($"  rent {rent}, app {seats}, B2B {f.ProductSales}, tenders {orders}, contracts {f.ServiceHistory.Sum(b=>b.Paid)}, recent cash sales {f.MonthlySales()}");
            Console.WriteLine($"{f.Name}: revenue {f.Revenue}, wins {f.Wins}, tools {f.Hardware.Tools}, studies {f.Studies.Count}, closed {f.Closed}");
        }
        Check(w.Over&&w.Period==73&&w.Results.Count==198&&w.Firms.Count==7,"season end");
        Check(w.Firms.Skip(1).Any(x=>x.Hardware.Tools!=0)&&w.Firms.Skip(4).Any(x=>x.Revenue>0),"independent firms");
        if(diversify)Check(w.Me.Wins>0&&w.Me.ServiceHistory.Count>0&&w.Me.Pilots.Count>0,"multi-market competition");
        Console.WriteLine("1.2 season passed");
    }
}
