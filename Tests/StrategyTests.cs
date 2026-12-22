using Singularity.Race;
using static Singularity.Race.Calendar;

static class StrategyTests {
    static void Check(bool state,string text){
        if(!state)throw new Exception(text);
        Console.WriteLine("OK "+text);
    }
    static string Save(World w)=>new Session(10,w,0,Presets[1],0,9000,"").Encode();
    static World Trial(int seed=73){
        var w=new World{Seed=seed,Firms=new(){new Firm{Name="A"},new Firm{Name="B",Closed=true}}};
        w.Me.Models.Add(new(Presets[1],0,96));
        w.Me.Models.Add(new(Presets[0],0,65));
        w.Me.Models.Add(new(Presets[2],1,95));
        return w;
    }
    static Site Server(World w,Firm f,int zone,int model=0,int price=180){
        var site=new Site{Region=zone,Paid=World.Zones[zone].Months+1,Bid=price,PublicBid=price,Invested=120000};
        site.Servers.Add(new(0,model,Hardware.Catalog[model].Price,0));
        f.Sites.Add(site);return site;
    }
    public static void Run(){
        var w=Trial();var a=w.Me;var o=w.Contract();var bid=new ServiceBid(0,0,4500,false);
        Check(!w.BidService(a,bid with{Id=1})&&!w.BidService(a,bid with{Model=2})&&
            !w.BidService(a,bid with{Model=1})&&!w.BidService(a,bid with{Fee=o.Budget})&&
            !w.BidService(new Firm(),bid),"invalid offers, quality and total budget");
        Check(w.BidService(a,bid)&&w.BidService(a,bid with{Fee=4000})&&w.WithdrawService(a)&&
            !w.WithdrawService(a)&&!w.BidService(w.Firms[1],bid),"replace, withdraw and closed bidder");
        var review=World.ServiceEstimate(a,o,bid with{Review=true},1,1000);
        var ordinary=World.ServiceEstimate(a,o,bid,1,1000);
        Check(review.Quality>ordinary.Quality&&review.Labor==3000&&ordinary.Support==4200,"review and onboarding costs");
        w.BidService(a,bid);w.Advance(Month(1));var c=a.Clients.Single();
        Check(a.Revenue==0&&a.Offer==null&&a.ServiceHistory.Count==0&&c.Bill.Compute>0,"award before payment, fallback cloud");
        Check(!w.ChangeService(a,c,2,false)&&!w.ChangeService(w.Firms[1],c,0,true),"field and ownership controls");
        int forecast=a.Forecast(w.Period);
        var live=c.Bill;
        Check(w.ChangeService(a,c,1,false)&&c.Bill==live&&a.Forecast(1)==forecast,"billing locked until rollover");
        w.Advance(Month(2));
        Check(a.Cash==forecast&&a.Revenue==live.Paid&&a.Mix.Last().Services==live.Paid&&c.Bill.Credit==2250,"payment, cash forecast and capped credit");
        var clone=Session.Decode(Save(w)).Race;
        var rescued=Session.Decode(Save(w)).Race;var account=rescued.Me.Clients.Single();
        Check(rescued.ChangeService(rescued.Me,account,0,true),"rescue scheduled");
        w.Advance(Month(4));clone.Advance(Month(4));rescued.Advance(Month(4));
        Check(Save(w)==Save(clone)&&a.Clients.Count==0&&a.Diary.Any(l=>l.Text.Contains("клиент ушёл")),"two strikes and deterministic reload");
        Check(rescued.Me.ServiceHistory[2].Credit==0&&rescued.Me.ServiceHistory[2].Labor>0&&account.Misses==0,"successful quality recovery");
        rescued.Advance(Month(8));
        Check(rescued.Me.Clients.Count==0&&rescued.Me.ServiceHistory.Count==o.Months,"natural end with no duplicate payment");

        w=Trial();w.BidService(w.Me,bid);w.Advance(Month(1));
        w.Me.Cash=0;w.BidService(w.Me,new(1,2,4500,false));w.Advance(Month(2));
        Check(w.Me.Closed&&w.Me.Clients.Count==0&&w.Me.Offer==null&&w.Me.ServiceHistory.Count==1,"close accounts on insolvency");

        w=Trial();a=w.Me;var site=Server(w,a,0);
        w.BidService(a,bid);w.Advance(Month(1));
        Check(a.Clients.Single().Bill.Compute==0&&site.Bill.Own>0&&site.Bill.Own+site.Bill.Rented<=site.Bill.Capacity,"own service load displaces rentals");
        Check(w.BidService(a,new(1,2,4500,false)),"second customer");
        w.Advance(Month(2));a.Models.Add(new(Presets[1],w.Contract().Field,96));
        Check(a.Clients.Count==2&&!w.BidService(a,new(2,3,2000,false)),"concurrent account limit");
        w=Trial();var rival=w.Firms[1];rival.Closed=false;
        rival.Models.Add(new(Presets[1],0,88));w.BidService(rival,new(0,0,3000,false));
        w.BidService(w.Me,bid);w.Advance(Month(1));
        Check(w.Awards.Single().Scores.Length==2&&w.Me.Clients.Count==1&&rival.Clients.Count==0,"better quality beats a lower fee");

        w=Trial();a=w.Me;rival=w.Firms[1];rival.Closed=false;
        rival.Models.Add(new(Presets[1],0,96));
        w.PlanService(rival);var initial=rival.Offer;
        w.BidService(a,bid);w.PlanService(rival);
        Check(initial!=null&&rival.Offer==initial,"competitor cannot see sealed offer");
        w.Awards.Add(new(o,new[]{new ServiceScore("A",3000,95,7500),new ServiceScore("B",8000,95,11000)}));
        w.PlanService(rival);
        Check(rival.Offer.Fee<initial.Fee,"competitor reacts to published result");

        site=Server(w,a,2,1);var competitor=Server(w,rival,2,1,200);
        site.Bill=competitor.Bill=new(4608,0,2100,4200,1000,1234);
        var curve=w.RentCurve(site);competitor.Bid=65;
        Check(curve.SequenceEqual(w.RentCurve(site)),"rental estimates ignore unannounced prices");
        competitor.PublicBid=125;
        Check(w.RentCurve(site).MaxBy(r=>r.Net).Cents<curve.MaxBy(r=>r.Net).Cents,"adaptive rental pricing");
        int start=w.Buyers(2,180)*100/w.Demand(2);w.Period=55;
        Check(w.Buyers(2,180)*100/w.Demand(2)<start,"outside cloud limits high-price share");
        w=Trial();w.Period=69;w.Now=Month(69);Check(w.Contract()==null,"no offer beyond campaign horizon");

        w=Trial();site=Server(w,w.Me,0,1,115);
        var root=System.Text.Json.Nodes.JsonNode.Parse(Save(w));root["Version"]=9;
        var me=root["Race"]["Firms"][0].AsObject();
        foreach(string key in new[]{"Mix","Offer","Clients","ServiceHistory"})me.Remove(key);
        root["Race"].AsObject().Remove("Awards");me["Sites"][0].AsObject().Remove("PublicBid");
        var migrated=Session.Decode(root.ToJsonString());
        Check(migrated.Version==10&&migrated.Race.Me.Sites.Single().PublicBid==115&&migrated.Race.Me.Clients.Count==0,"1.0 migration");
    }
}
