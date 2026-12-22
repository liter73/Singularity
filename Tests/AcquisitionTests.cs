using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Products;

static class AcquisitionTests {
    static void Check(bool state,string text){
        if(!state)throw new Exception(text);
        Console.WriteLine("OK "+text);
    }
    static string Save(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    static World Market(bool duel=false){
        var w=new World{Seed=73,Firms=new(){new Firm{Name="A"},new Firm{Name="B",Closed=!duel}}};
        foreach(var f in w.Firms)f.Models.Add(new(Presets[1],0,94));
        return w;
    }
    static void Next(World w)=>w.Advance(Month(w.Period+1));
    static Plan Line(int price=60)=>new(0,1,Presets[1],price,0,2);
    public static void Run(){
        var w=Market();var f=w.Me;var offer=new Intro(1,false,50,500);
        Check(!w.ScheduleIntro(f,offer)&&!w.DelegateSales(w.Firms[1],true),"no product, closed company");
        w.Publish(f,Line());
        Check(!w.ScheduleIntro(f,offer with{Budget=-10})&&!w.ScheduleIntro(f,offer with{Percent=90})&&
            !w.ScheduleIntro(new Firm(),offer),"discount limits and ownership");
        int cash=f.Cash;
        Check(w.ScheduleIntro(f,offer)&&w.ScheduleIntro(f,offer with{Percent=25})&&w.ScheduleIntro(f,null)
            &&f.Cash==cash&&f.NextIntro==null,"replace and cancel with no upfront spend");
        Check(w.ScheduleIntro(f,offer)&&w.Withdraw(f,1)&&f.NextIntro==null,"delisting cancels offer");
        w.Publish(f,Line());
        var raw=Save(w);var regular=Session.Decode(raw).Race;
        var prediction=w.PreviewIntro(f,offer);
        Check(prediction!=null&&Save(w)==raw,"projection does not change world or clocks");
        w.ScheduleIntro(f,offer);
        var copy=Session.Decode(Save(w)).Race;
        Next(w);Next(copy);Next(regular);
        var p=f.Pilots.Single();var e=p.Effect;var bill=f.Products.Single().Bill;
        Check(e.Credit>0&&e.Credit<=500&&e.Credit==e.Clients*30&&bill.Sales==bill.Clients*60-e.Credit,"rebates capped at actual invoices");
        var other=regular.Me.Products.Single().Bill;
        Check(e.Extra==bill.Clients-other.Clients&&e.Change==bill.Profit-other.Profit&&e.FullPriceChange==e.Change+e.Credit,"counterfactual equals independent no-discount run");
        Check(Save(w)==Save(copy)&&f.NextIntro==null&&p.Second==-1,"mid-campaign save, replay and one-time offer");
        int forecast=f.Forecast(w.Period);
        Next(w);
        Check(f.Cash==forecast&&f.Mix.Last().Products==bill.Sales&&f.ProductSales==bill.Sales&&f.Revenue==bill.Sales,"net receipts posted once");
        Check(f.Pilots.Single().Second==p.Active.Intersect(f.Products.Single().Accounts).Count(),"retention at full price");
        w.Withdraw(f,1);Next(w);
        Check(f.Pilots.Single().Third==0&&w.Transfers.Any(t=>t.Month==3&&t.From==0&&t.To==-1),"retirement and lost customers");
        w.Publish(f,Line());w.ScheduleIntro(f,offer with{Budget=4000});Next(w);
        Check(!f.Pilots.Last().Active.Intersect(p.Active).Any(),"six month buyer cooldown");
        Check(w.Transfers.Sum(t=>t.To==0?t.Count:-t.Count)==f.Products.Single().Accounts.Count,"buyer movements reconcile");

        w=Market(true);f=w.Me;var rival=w.Firms[1];w.Publish(rival,Line(80));Next(w);
        var old=rival.Products.Single(x=>x.Key==1).Accounts.ToHashSet();
        w.Publish(f,Line(40));w.Publish(rival,Line(80));w.ScheduleIntro(rival,null);
        var raid=offer with{Switchers=true,Budget=1500};
        var a=w.PreviewIntro(f,raid);
        w.ScheduleIntro(rival,offer);w.Publish(rival,Line(10));
        Check(a==w.PreviewIntro(f,raid),"sealed discounts and price drafts cannot change forecast");
        w.ScheduleIntro(rival,null);w.Publish(rival,Line(80));
        regular=Session.Decode(Save(w)).Race;
        w.ScheduleIntro(f,raid);Next(w);Next(regular);
        var moved=f.Pilots.Single().Active;
        Check(moved.Length>0&&moved.All(old.Contains)&&w.Transfers.Any(t=>t.From==1&&t.To==0),"offer attracts current rival clients only");
        Check(moved.Any(id=>regular.Firms[1].Products.Any(x=>x.Accounts.Contains(id))&&(id+2)%3!=0),"off-cycle challenge of a renewal");
        Check(!rival.Products.SelectMany(x=>x.Accounts).Intersect(f.Products.SelectMany(x=>x.Accounts)).Any(),"one supplier per task");
        Check(w.ArchiveEntries(rival).All(l=>l.At<Month(w.Period))&&w.ArchiveEntries(rival).Any(),"decision journal delay");
        Check(w.DelegateSales(f,true),"delegate existing sales");
        int products=f.Products.Count;
        Next(w);
        Check(f.Products.Count==products&&f.Products.All(x=>x.Draft==null||x.Draft with{Price=x.Live.Price}==x.Live),"automation cannot train, launch or change service settings");
        w.Publish(f,Line(110));w.ScheduleIntro(f,raid);
        Check(w.DelegateSales(f,false)&&f.Products.Single().Draft.Price==110&&f.NextIntro==raid,"manual overrides survive ending delegation");
        Check(w.Firms[1].Pilots.Count>0||w.Firms[1].NextIntro!=null,"independent rival campaign");

        var imported=System.Text.Json.Nodes.JsonNode.Parse(Save(w));
        imported["Version"]=10;
        foreach(var name in new[]{"NextDiscount","Transfers","TenderLimits"})imported["Race"].AsObject().Remove(name);
        foreach(var co in imported["Race"]["Firms"].AsArray()){
            foreach(var name in new[]{"AutoSales","AutoIntro","Pilots","NextIntro"})co.AsObject().Remove(name);
            foreach(var item in co["Products"].AsArray())item.AsObject().Remove("AutoPrice");
        }
        var migrated=Session.Decode(imported.ToJsonString());
        Check(migrated.Version==11&&migrated.Race.Me.Cash==f.Cash&&migrated.Race.Me.Pilots.Count==0&&
            migrated.Race.Me.Products.Single().Accounts.SequenceEqual(f.Products.Single().Accounts),"1.1 migration keeps live customers");
        Next(migrated.Race);
        Check(migrated.Race.Period==4,"first month after migration");
        w=Market();
        foreach(int id in new[]{0,1,3,4})w.Results.Add(new(id,"A",new[]{new Offer("A",9000,9000,90,"допуск")}));
        w.Period=2;w.Now=Month(2);Next(w);
        Check(w.Market.All(o=>o.Limit==.8*Order(o.Id,w.Seed).Limit),"customer budget follows comparable awards and respects floor");
        int before=w.Market.Last().Limit;w.Advance(w.Market.First().Due);
        Check(before==w.Market.Last().Limit,"tender budget locked through month");
        w.Period=w.Months-1;w.Now=Month(w.Period);
        Check(!w.DelegateSales(w.Me,true)&&!w.ScheduleIntro(w.Me,offer),"no sales beyond end");
    }
}
