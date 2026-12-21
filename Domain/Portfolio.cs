using static Singularity.Race.Products;
namespace Singularity.Race;

// Planning uses public live offers, the firm's own measurements and an independent
// synthetic demand sample. No access to queued rival price changes or future sales.
public static class Portfolio {
    public static void Decide(World w,Firm f){
        if(w.Period>=w.Months-1||f.Closed)return;
        var publicOffers=w.Firms.Where(x=>!x.Closed).SelectMany(x=>x.Products)
            .Where(x=>x.Live!=null).Select(x=>x.Live).ToArray();
        double gain=0;
        Plan addition=null;
        foreach(var family in f.Models.GroupBy(m=>m.Field)){
            int field=family.Key;
            var sample=Audience(w.Seed+329*f.Name.Length+911,w.Period,field);
            for(int ch=0;ch<3;ch++){
                int key=field*3+ch;
                var current=f.Products.Find(x=>x.Key==key);
                var competitors=publicOffers.Where(p=>p.Field==field&&(p.Channel==2)==(ch==2)).ToArray();
                var last=f.Reports.Where(x=>x.Key==key).TakeLast(2).ToArray();
                int best=int.MinValue;
                Plan candidate=null;
                foreach(var m in family.OrderByDescending(x=>x.AtMonth(w.Period)).Take(2))
                foreach(int review in ch==2?new[]{0}:new[]{0,5})
                foreach(int factor in new[]{3,5,7,9,12,16}){
                    var p=new Plan(field,ch,m.Spec,Step[ch]*factor,review,1);
                    var quality=Audit(m,w.Period,review);
                    int n=0,u=0;
                    foreach(var c in sample){
                        double cost=BuyerCost(p,quality,c);
                        if(cost>=c.Manual*c.Units)continue;
                        // Buyers may already be locked into another provider.
                        double alternative=competitors.Length==0?c.Manual*c.Units:
                            competitors.Min(a=>Charge(a,c.Units))+c.Units*c.Stakes*.16;
                        if(cost>alternative+c.Migration)continue;
                        if(ch<2&&u+c.Units>MaxUnits(p)*4L)continue;
                        u+=c.Units;n++;
                    }
                    int count=1+w.Firms.Count(x=>x!=f&&!x.Closed&&x.Products.Any(y=>y.Live?.Key==key));
                    n/=count;u/=count;
                    p=p with{Capacity=Math.Clamp((int)Math.Ceiling(u/(double)MaxUnits(p)),1,4)};
                    int value=Report(p,w.Period,n,u).Profit;
                    if(value>best){best=value;candidate=p;}
                }
                if(current==null){
                    double value=best*Math.Min(6,w.Months-1-w.Period)-Setup[ch];
                    if(value>gain&&f.Cash>=Setup[ch]+12000+f.Payroll()){gain=value;addition=candidate;}
                }else if(last.Length==2&&last.All(r=>r.Profit<0)&&(best<=0||current.Bill?.Profit<0)){
                    w.Withdraw(f,key);
                }else if(current.Live!=null){
                    var live=current.Live;var bill=current.Bill;
                    if(bill.Refused>0&&bill.Profit>0&&live.Capacity<4)
                        w.Publish(f,live with{Capacity=live.Capacity+1});
                    else if(bill.Profit<=0||bill.Lost>bill.Joined+2||best>bill.Profit*1.35)
                        w.Publish(f,candidate);
                }
            }
        }
        if(addition!=null)w.Publish(f,addition);
        // Missing lines of business can justify an independent R&D run.
        if(f.Cash>30000&&f.Available(0,w.Now)==w.Now&&w.Period<w.Months-3){
            var field=Enumerable.Range(0,3).FirstOrDefault(i=>!f.Models.Any(m=>m.Field==i)
                &&!f.Jobs.Any(j=>Calendar.Order(j.Plan.RequestId,w.Seed).Field==i),-1);
            if(field>=0)w.Develop(f,Calendar.Presets[1],field,0);
        }
    }
}
