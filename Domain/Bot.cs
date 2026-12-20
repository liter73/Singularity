using static Singularity.Race.Calendar;
namespace Singularity.Race;
public static class Bot {
    public static void Act(World w,Firm f){
        foreach(var o in w.Market.Where(x=>x.Due>w.Now).OrderByDescending(x=>x.Limit)){
            Proposal best=null;double value=0;
            foreach(var spec in Presets.Concat(new Spec[]{new(12,768,35),new(20,1024,27),new(24,1024,32),new(32,1280,24)}).Concat(Presets.Take(2).Select(x=>x with{Public=true})).Concat(f.Models.Select(x=>x.Spec)).Distinct())
            foreach(int node in f.Hardware.Routes(w.Now)){
                var p=new Proposal(o.Id,spec,node,1000);
                var q=w.Price(f,p);
                if(q.Block!=""||q.Forecast<o.Pass-1)continue;
                int cap=o.Limit-(int)Math.Ceiling((100-q.Forecast)*o.ErrorCost);
                int ask=(int)Math.Floor(cap*f.Ask/500)*500;
                double chance=Math.Clamp((q.Forecast-o.Pass+2)/4,.05,1);
                double v=chance*ask-q.Cost;
                if(q.FreeCash<12000 && chance<.75) continue;
                if(ask>=1000&&v>value){best=p with{Price=ask};value=v;}
            }
            if(best!=null)w.Submit(f,best);
        }
        // Compare avoided rentals over the remaining campaign to capital tied up.
        var h=f.Hardware;
        if(h.Bays[1]==null&&h.Orders.Count==0&&w.Period is >=2 and <30){
            double projected=h.CloudSpend*(35-w.Period)/(double)w.Period;
            foreach(int id in new[]{3,1,0}){
                int price=Hardware.Price(id,w.Now);
                if(f.Cash-price<60000||projected*Math.Min(1,Hardware.Catalog[id].Speed/75)<price*.6)continue;
                if(w.Buy(f,1,id))break;
            }
        }
        Portfolio.Decide(w,f);
        if(w.Period<33&&f.Cash>60000&&f.Available(0,w.Now)<=w.Now+10*Calendar.Day&&!f.Research.Any()&&f.Trials.Count<6){
            var weakest=f.Models.OrderBy(x=>x.Quality).FirstOrDefault(m=>!f.Trials.Any(t=>t.Field==m.Field));
            if(weakest!=null&&weakest.Quality<87){
                var s=new Spec(20,1024,30,false,CellGraph.Normal(weakest.Field==1?CellGraph.Hybrid:CellGraph.Local));
                if(!w.Compare(f,s,weakest.Field,0,5500))w.Experiment(f,s,weakest.Field,0,3000,true,82);
            }
        }
    }
}
