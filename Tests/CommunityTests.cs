using Singularity.Race;
using static Singularity.Race.Calendar;
static class CommunityTests {
    static void Check(bool value,string label){if(!value)throw new Exception(label);}
    static string Save(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    public static void Run(){
        var v5=System.Text.Json.Nodes.JsonNode.Parse(Save(World.Start()));
        v5["Version"]=5;
        var old=v5["Race"].AsObject();old.Remove("Applicants");old.Remove("Alumni");
        foreach(var f in old["Firms"].AsArray()){
            foreach(string k in new[]{"Team","Studies","Diary","Bids"})f.AsObject().Remove(k);
        }
        var migrated=Session.Decode(v5.ToJsonString());
        Check(migrated.Version==11&&migrated.Race.Applicants.Count==4&&migrated.Race.Me.Cash==300000,"v5 migration");
        var w=World.Start();var me=w.Me;var other=w.Firms[1];
        var scientist=w.Applicants[0];var analyst=w.Applicants[2];
        Check(!w.OfferJob(me,scientist.Id,scientist.Ask-1),"salary floor");
        Check(w.OfferJob(me,scientist.Id,scientist.Ask+3000)&&w.OfferJob(other,scientist.Id,scientist.Ask),"competition");
        Check(w.OfferJob(me,analyst.Id,analyst.Ask+3000),"analyst");
        var s=Presets[0] with{Graph=CellGraph.Normal(CellGraph.Local)};
        var solo=w.Design(me,s,0,3,0);
        int startCash=me.Cash;
        var copy=Session.Decode(Save(w)).Race;
        w.Advance(Month(1));copy.Advance(Month(1));
        Check(Save(w)==Save(copy)&&me.Team.Count==2&&!other.Team.Any(x=>x.Person==scientist)&&me.Cash==startCash-12000,"unique hire");
        int salaries=me.Payroll();
        var prepared=w.Design(me,s,0,3,0);
        Check(prepared.Sample>solo.Sample&&prepared.End-w.Now<solo.End,"crew");
        Check(w.Investigate(me,s,0,3,0)&&!w.Investigate(me,s,0,3,0),"one series");
        Check(me.StartFor(0,w.Now,90)==w.Now&&me.StartFor(0,w.Now,10*Day)==prepared.ComputeEnd,"fit before reservation");
        Check(!w.Notice(me,analyst.Id)&&!w.Release(me,1)&&!w.Sell(me,0),"team and node locked");
        copy=Session.Decode(Save(w)).Race;
        w.Advance(prepared.End);copy.Advance(prepared.End);
        Check(Save(copy)==Save(w),"resumed");
        var p=me.Studies.Single();
        Check(p.Data.Length==3&&p.Radius()>0&&me.Models.Count==0,"paired observations");
        Check(!w.Evidence(other).Contains(p)&&w.Prior(me,s,0).Width<7.5,"confidential");
        Check(w.Release(me,1)&&!w.Release(me,1)&&!w.Evidence(other).Contains(p),"writing delay");
        copy=Session.Decode(Save(w)).Race;
        w.Advance(w.Now+World.Writing);
        copy.Advance(w.Now);Check(Save(w)==Save(copy),"publication reload");
        Check(w.Evidence(other).Contains(p)&&w.Evidence(me).Count(x=>x==p)==1,"public protocol");
        Check(w.Prior(other,s,0).Width<7.5&&w.Prior(other,s,1).Width==7.5&&!other.Models.Any(x=>x.Spec==s),"transfer boundary");
        Check(w.Design(me,s,0,5,0).Start==w.Now+Day,"reuse prep");
        Check(w.Notice(me,analyst.Id),"notice");w.Advance(Month(2));
        Check(me.Cash==startCash-24000-salaries-prepared.Cost-World.PaperCost&&me.Team.Count==1,"pay once");
        Check(w.Applicants.Any(x=>x.Id==analyst.Id),"return to pool");
        var insolvent=World.Start();insolvent.Me.Cash=10000;
        Check(!insolvent.OfferJob(insolvent.Me,insolvent.Applicants[0].Id,18000),"cash guard");
        insolvent.Advance(Month(1));Check(insolvent.Me.Closed&&insolvent.Me.Diary.Last().Text.Contains("дефицит"),"exit record");
        var run=World.Start();run.Advance(Month(18));var bot=run.Firms[1];
        Console.WriteLine($"OpenAI 18m: series {bot.Studies.Count}, preprints {run.Papers().Count()}, trials {bot.Trials.Count}, wages {bot.Ledger.Where(x=>x.Text.StartsWith("Оклад")).Sum(x=>-x.Sum)}");
        Check(bot.Studies.Any(x=>x.Data!=null)&&bot.Trials.Any(x=>x.Percent==100)&&bot.Ledger.Any(x=>x.Text.StartsWith("Оклад")),"autonomy");
        foreach(var f in run.Firms)Check(f.Cash==300000+f.Ledger.Sum(l=>l.Sum),"audit");
        Console.WriteLine("0.7 checks passed");
    }
}
