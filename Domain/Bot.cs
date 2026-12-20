using static Singularity.Race.Calendar;
namespace Singularity.Race;
public static class Bot {
    public static void Act(World w,Firm f){
        foreach(var o in w.Market.Where(x=>x.Due>w.Now).OrderByDescending(x=>x.Limit)){
            Proposal best=null;double value=0;
            foreach(var spec in Presets.Concat(new Spec[]{new(12,768,35),new(20,1024,27),new(24,1024,32),new(32,1280,24)}).Concat(Presets.Take(2).Select(x=>x with{Public=true})).Concat(f.Models.Select(x=>x.Spec)).Distinct())
            foreach(int node in new[]{0,1}){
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
        Portfolio.Decide(w,f);
    }
}
