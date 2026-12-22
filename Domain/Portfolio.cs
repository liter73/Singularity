using static Singularity.Race.Products;
namespace Singularity.Race;

// A snapshot of posted prices and measured quality, never next month's rival drafts.
// Score the whole addressable segment. A customer who prefers a competitor will not
// generate revenue for us just because there are two firms in the market.
public static class Portfolio {
    record Alternative(Firm Firm,int Index,Product Product,Metrics Quality);
    record Lead(Customer Buyer,double Limit,bool Ours,bool Current,double SwitchCost);

    public static void Decide(World w,Firm f,bool assistant=false){
        if(w.Period>=w.Months-1||f.Closed)return;
        int id=w.Firms.IndexOf(f);
        int repriced=0;
        var offers=w.Firms.Where(x=>!x.Closed).SelectMany(owner=>owner.Products
            .Where(item=>item.Live!=null).Select(item=>{
                var p=item.Live;
                var m=owner.Models.First(m=>m.Field==p.Field&&m.Spec==p.Model);
                return new Alternative(owner,w.Firms.IndexOf(owner),item,Audit(m,w.Period+1,p.Review));
            })).ToArray();
        var owners=new Dictionary<int,Alternative>();
        foreach(var x in offers)foreach(int account in x.Product.Accounts)owners[account]=x;
        double gain=0;
        Plan addition=null;
        foreach(var family in f.Models.GroupBy(m=>m.Field)){
            int field=family.Key;
            var sample=Audience(w.Seed,w.Period,field);
            var prospects=Audience(unchecked(w.Seed+1093*(id+1)),w.Period,field);
            var shortlist=family.OrderByDescending(x=>x.AtMonth(w.Period)).Take(2)
                .Append(family.MinBy(x=>x.Spec.Size)).Distinct().ToArray();
            for(int ch=0;ch<3;ch++){
                int key=field*3+ch;
                var current=f.Products.Find(x=>x.Key==key);
                if(assistant&&(current?.Live==null||current.Retire||current.Draft!=null))continue;
                var rivals=offers.Where(x=>x.Product!=current&&x.Product.Live.Field==field&&
                    (x.Product.Live.Channel==2)==(ch==2)).ToArray();
                var leads=new List<Lead>();
                for(int ci=0;ci<sample.Length;ci++){
                    owners.TryGetValue(sample[ci].Id,out var prior);
                    var c=prior?.Firm==f?sample[ci]:prospects[ci];
                    if(c.Private!=(ch==2))continue;
                    double limit=c.Manual*c.Units;
                    foreach(var x in rivals){
                        double cost=BuyerCost(x.Product.Live,x.Quality,c)+Integration(w.Seed,x.Index,c);
                        if(prior!=null&&prior.Firm!=x.Firm)cost+=c.Migration;
                        limit=Math.Min(limit,cost);
                    }
                    leads.Add(new(c,limit,prior?.Firm==f,prior!=null&&prior.Product==current,
                        Integration(w.Seed,id,c)+(prior!=null&&prior.Firm!=f?c.Migration:0)));
                }
                int best=int.MinValue;
                Plan candidate=null;
                foreach(var m in assistant?family.Where(m=>m.Spec==current.Live.Model):shortlist)
                foreach(int review in assistant?new[]{current.Live.Review}:ch==2?new[]{0}:new[]{0,5})
                foreach(int factor in new[]{3,4,5,6,7,8,9,10,12,16}){
                    var p=new Plan(field,ch,m.Spec,Step[ch]*factor,review,1);
                    var quality=Audit(m,w.Period+1,review);
                    if(assistant)p=p with{Capacity=current.Live.Capacity};
                    int n=0,u=0,limit=MaxUnits(p);
                    foreach(var l in leads){
                        var c=l.Buyer;
                        if(l.Ours&&!l.Current)continue;
                        // Long-run quote, without assuming that locked accounts move immediately.
                        if(BuyerCost(p,quality,c)+l.SwitchCost>=l.Limit||u+c.Units>limit*(assistant?1L:4L))continue;
                        u+=c.Units;n++;
                    }
                    if(!assistant)p=p with{Capacity=Math.Clamp((int)Math.Ceiling(u/(double)limit),1,4)};
                    int value=Report(p,w.Period,n,u,owner:f).Profit;
                    if(value>best){best=value;candidate=p;}
                }
                if(assistant){
                    if(best>0&&current.Bill!=null&&current.Live.Price!=candidate.Price&&
                        best>current.Bill.Profit*1.12&&w.Publish(f,candidate)){
                        current.AutoPrice=true;repriced++;
                    }
                }else if(current==null){
                    double value=best*Math.Min(6,w.Months-1-w.Period)-f.SetupFee(ch);
                    if(value>gain&&f.Cash>=f.SetupFee(ch)+f.Commitments()){gain=value;addition=candidate;}
                }else if(current.Live!=null&&current.Bill is {} bill){
                    var last=f.Reports.Where(x=>x.Key==key).TakeLast(2).ToArray();
                    var live=current.Live;
                    if(bill.Profit<0&&last.Length==2&&last.All(r=>r.Profit<0)&&best<=0)
                        w.Withdraw(f,key);
                    else if(bill.Refused>0&&bill.Profit>0&&live.Capacity<4)
                        w.Publish(f,live with{Capacity=live.Capacity+1});
                    else if(best>0&&(bill.Profit<=0||bill.Lost>bill.Joined+2||best>bill.Profit*1.12))
                        w.Publish(f,candidate);
                }
            }
        }
        if(assistant){
            if(repriced>0)w.Record(f,$"Отдел продаж · новых тарифов на следующий месяц {repriced}");
            if(f.NextIntro==null){
                w.PlanOutreach(f);f.AutoIntro=f.NextIntro!=null;
            }
            return;
        }
        if(addition!=null){
            var impact=w.QuoteSales(f,addition);
            int setup=f.SetupFee(addition.Channel);
            if(impact.Gain*Math.Min(6,w.Months-w.Period-1)>setup&&f.Cash>=setup+2*f.Commitments()&&w.Publish(f,addition))
                w.Record(f,$"{Calendar.Areas[addition.Field]} · {Names[addition.Channel]} · прогноз прироста {impact.Gain} $/мес. с учётом переходов между тарифами");
        }
        w.PlanOutreach(f);
        // Missing lines of business can justify an independent R&D run.
        if(f.Cash<Math.Max(30000,3*f.Commitments())||w.Period>=w.Months-3||f.Research.Count>0)return;
        var gaps=Enumerable.Range(0,3).Where(i=>!f.Models.Any(m=>m.Field==i)
            &&!f.Jobs.Any(j=>Calendar.Order(j.Plan.RequestId,w.Seed).Field==i)).ToArray();
        if(gaps.Length==0)return;
        var unmet=gaps.ToDictionary(i=>i,i=>Math.Max(1,Audience(w.Seed,w.Period,i).Length-
            offers.Where(o=>o.Product.Live.Field==i).Sum(o=>o.Product.Accounts.Count)));
        var focus=gaps.MaxBy(i=>unmet[i]);
        var choice=(from corpus in Science.Mix
                    from baseModel in Calendar.Presets
                    let model=baseModel with{Corpus=corpus}
                    from node in f.Hardware.Routes(w.Now)
                    where f.Hardware.Get(node,w.Now).Problem(model)==""
                    let q=w.StudyQuote(f,model,focus,node)
                    where q.End<w.Now+30*Calendar.Day&&q.Cost<f.Cash-2*f.Commitments()
                    let score=gaps.Sum(i=>unmet[i]*Math.Max(0,Science.Base(model,i)-75))-
                        q.Cost*.14-(q.End-w.Now)*.004
                    orderby score descending select (q,score)).FirstOrDefault();
        if(choice.score>0&&w.Develop(f,choice.q.Model,focus,choice.q.Node))
            w.Record(f,$"Свободный спрос · {Calendar.Areas[focus]} · {Science.Sources[Array.IndexOf(Science.Mix,choice.q.Model.Corpus)]} · {choice.q.Cost} $");
    }
}
