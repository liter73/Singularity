using Singularity.Race;
using static Singularity.Race.Calendar;
static class TycoonTests {
    public static void Run(){
        void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("OK "+msg);}
        var w=World.FreePlay(73);var f=w.Me;var other=w.Firms[1];
        Check(!w.Finance(f,false,0)&&!w.Finance(f,true,1),"no sales, no funding");
        f.Models.Add(new(Presets[1],0,92));
        Check(w.Subscribe(f,new(0,14,1000))&&w.Construct(f,0)&&!w.Construct(f,0),"launch and book site");
        var site=f.Sites.Single();
        Check(!w.Equip(f,site,0)&&f.Revenue==0,"no speculative income");
        w.Advance(Month(5));
        Check(site.Ready()&&site.Invested==108000&&f.Previous.Sales>0,"fit out, paying seats");
        Check(!w.Equip(f,site,4)&&w.Equip(f,site,1)&&site.Bill.Capacity==0,"release and delivery");
        Check(w.Finance(f,true,1)&&!w.Finance(f,true,0)&&f.Ownership<.76&&w.Finance(f,false,0),"round, cooldown and loan");
        w.Advance(Month(6));
        Check(site.Bill.Capacity==4608&&site.Bill.Own+site.Bill.Rented<=4608&&f.Usage.Cloud==0,"dispatch");
        Check(f.Books.Last().Funding>100000&&f.Books.Last().DebtService>0,"cash categories");
        string Save(World x)=>new Session(11,x,0,Presets[1],0,9000,"").Encode();
        var copy=Session.Decode(Save(w)).Race;
        w.Advance(Month(7));copy.Advance(Month(7));
        Check(Save(w)==Save(copy),"deterministic continuation");
        w.Subscribe(f,null);w.Advance(Month(8));Check(f.Users.Count==0&&f.Usage==null,"cancel at renewal");
        w.Advance(Month(29));
        Check(f.Loan==0&&f.Term==0&&f.Books.Sum(b=>b.DebtService)>100000,"loan amortization");
        Check(f.Books.All(b=>b.Cash==(b.Month==0?300000:f.Books[b.Month-1].Cash)+b.Operating+b.Funding-b.Capex-b.DebtService),"monthly reconciliation");
        Check(w.Firms.Sum(x=>x.Sites.Where(s=>s.Region==0).Sum(s=>s.Bill?.Rented??0))<=w.Demand(0),"regional limit");
        int sale=site.Salvage(Month(30));
        Check(w.ExitSite(f,site)&&!w.Equip(f,site,0),"lock during exit");
        w.Advance(Month(30));
        Check(f.Sites.Count==0&&f.Books.Last().Capex==-sale&&sale>0,"salvage outside sales");
        var low=World.Start();low.Me.Cash=34000;
        low.Construct(low.Me,0);low.Advance(Month(1));
        Check(low.Me.Sites.Single().Paused&&!low.Me.Closed,"auto pause when short of cash");
        var market=World.FreePlay(40);var rival=market.Firms[1];rival.Cash=1000000;
        foreach(var company in market.Firms){
            market.Construct(company,2);
            var project=company.Sites.Single();project.Paid=8;
            project.Bid=company==rival?125:175;
            market.Equip(company,project,1);
        }
        market.Advance(Month(1));
        Console.WriteLine($"Regional market: rival {rival.Sites[0].Bill}, player {market.Me.Sites[0].Bill}, demand {market.Demand(2)}");
        var cheap=rival.Sites[0].Bill;var expensive=market.Me.Sites[0].Bill;
        Check(cheap.Capacity==4608&&cheap.Own+cheap.Rented==4608&&cheap.Rented>0&&
            expensive.Rented==market.Demand(2)-cheap.Rented&&expensive.Own+expensive.Rented<=expensive.Capacity,
            "cheap bid fills all uncommitted hours first, no duplicate rental");
        market.Me.Sites[0].Bid=300;market.Advance(Month(2));
        Check(market.Me.Sites[0].Bill.Rented==0,"outside price limit");
        Check(other.Sites.Count>0&&other.App!=null,"competitor adoption");
    }
}
