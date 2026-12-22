using Singularity.Race;
using static Singularity.Race.Calendar;
static class TechnologyTests {
    public static void Run(){
        void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        var old=new Firm{Installed=new[]{1,2,3}};
        Check(old.Knows(2)&&!old.Knows(11),"legacy array");
        var w=new World{Period=55,Now=Month(55),Firms=new(){new Firm{Name="A",Cash=300000},new Firm{Name="B",Closed=true}}};
        var f=w.Me;
        foreach(int id in new[]{4,5,8,11,1})Check(!w.Implement(f,id,0),"gate "+id);
        foreach(int id in new[]{3,4,0,5,6,7,1,8,9,10,2,11}){
            int node=id==1?4:0;
            var q=w.PlanTool(f,id,node);
            var cash=f.Cash;
            Check(q.Block==""&&w.Implement(f,id,node)&&cash-f.Cash==q.Job.Cost,"start "+id+" "+q.Block);
            w.Advance(q.Job.End);
            Check(f.Knows(id)&&f.Build==null&&!w.Implement(f,id,node),"finish "+id);
        }
        var p=new Plan(0,0,Presets[1],5,0,2);
        var a=Products.Report(p,1,20,500,owner:f);
        var b=Products.Report(p,1,20,500);
        Check(a.Service==b.Service-40&&a.Inference<b.Inference&&f.AppFee()==4000&&f.Onboarding()==1000&&f.SetupFee(0)==1600,"fees");
        var saved=Session.Decode(new Session(11,w,0,Presets[1],0,9000,"").Encode()).Race.Me;
        Check(f.Installed.SequenceEqual(saved.Installed),"save");
        Console.WriteLine("12 projects, dependencies, GPU gate, charges, discounts, legacy array and save roundtrip passed");
    }
}
