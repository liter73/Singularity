using Singularity.Race;
using static Singularity.Race.Calendar;
static class BenchmarkTests {
    public static void Run(){
        void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
        var w=World.Start();var f=w.Me;var a=Presets[1] with{Corpus=Science.Mix[1]};var b=a with{Corpus=Science.Mix[2]};
        Check(Science.Base(a,0)>Science.Base(b,0)&&Science.Base(a,1)<Science.Base(b,1),"corpus tradeoff");
        Check(!CellGraph.Shape(a with{Corpus=new(65,60)})&&CellGraph.Shape(a with{Corpus=new(45,28)}),"mix bounds");
        var quote=w.PlanStage(f,a,0,0);
        Check(w.Experiment(f,a,0,0,6000,true)&&!w.Experiment(f,a,2,1,6000,true),"single training run");
        w.Advance(20*Day);
        Check(f.Trials.Single().Paid==quote.Total&&f.ModelCount()==1&&f.Models.Count==3,"one bill, three tests");
        Check(f.Models.All(m=>Math.Abs(m.Quality-Science.Truth(a,m.Field,w.Seed))<.00001),"independent of tracked test");
        var p=new Plan(1,0,a,5,0,1);
        string Save()=>new Session(11,w,0,a,0,9000,"").Encode();
        string before=Save();
        var result=w.QuoteSales(f,p);
        Check(result.Gain==result.Bill.Profit&&Save()==before,"non-mutating quote");
        Check(w.Publish(f,p)&&w.Publish(f,p with{Field=2}),"one network in multiple markets");
        Check(Session.Decode(Save()).Race.Me.Models.SequenceEqual(f.Models),"benchmark save");
        int cash=f.Cash;
        Check(Enumerable.Range(0,51).All(i=>w.FirstHall(i,0).Hours<=Site.Hours(0))&&cash==f.Cash,"regional forecasts");
        var rival=new Firm{Name="Studio"};w.Firms.Add(rival);
        Portfolio.Decide(w,rival);
        Check(rival.Research.Any(x=>x.Model.Corpus!=null)&&rival.Cash<300000,"independent research");
        w.Advance(Month(4));
        Check(rival.Models.Count>=3&&w.Firms.Skip(1).Any(r=>r.Products.Count>0),"rivals commercialize");
        foreach(var company in w.Firms)Console.WriteLine($"{company.Name} cash {company.Cash} models {company.ModelCount()} products {company.Products.Count} sales {company.ProductSales}");
    }
}
