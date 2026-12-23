using static Singularity.Race.Calendar;
namespace Singularity.Race;

// Rivals see posted prices, public launches of large models and their own books.
// Announced trainings are public as well. They follow the same rules as the player.
// A character only changes what a studio prefers.
public sealed partial class World {
    record Rivalry(double Size,double[] Tones,Niche Terms,(double[] Worth,double Price)[] Others);
    Rivalry Survey(Firm f,int niche,bool ahead){
        var n=Terms(niche);var tones=Enumerable.Range(0,n.Tone?3:1).ToArray();
        var others=Firms.Where(o=>o!=f&&!o.Closed).SelectMany(o=>{
            var list=o.Listings.Where(l=>l.Niche==niche).Select(l=>(tones.Select(t=>Appeal(o,o.Nets[l.Net],niche,t)).ToArray(),(double)l.Price)).ToList();
            // A model in training will probably enter every niche it covers.
            if(ahead&&list.Count==0&&o.Run is {} r&&(r.Plan.Skills&n.Skills)==n.Skills){
                var net=new Net{Plan=r.Plan,Era=r.Era,Power=r.Power};var worth=tones.Select(t=>Appeal(o,net,niche,t)).ToArray();
                double cost=Serving(o,n,net);if(worth.Max()>cost)list.Add((worth,cost+(worth.Max()-cost)*.45));
            }
            return list;
        }).ToArray();
        return new(NicheSize(niche,Math.Max(Period,EraMonth(n.Era)+(ahead?4:1))),tones.Select(t=>ToneShare(niche,t)).ToArray(),n,others);
    }
    double[] Worths(Firm f,Net net,int niche,Rivalry r)=>r.Tones.Select((_,t)=>Appeal(f,net,niche,t)).ToArray();
    static double Crowd(Rivalry r,double[] worth,double price)=>r.Size*r.Tones.Select((share,t)=>share*Pull(r,worth,price,t)).Sum();
    // The share of buyers with one taste that such an offer ends up with.
    static double Pull(Rivalry r,double[] worth,double price,int t)=>Split(r.Others.Select(
        o=>o.Worth[t]<=0?double.NegativeInfinity:o.Worth[t]-o.Price).Append(worth[t]<=0?double.NegativeInfinity:worth[t]-price).ToArray(),r.Terms)[^1];
    // Best posted price against today's offers, with the buyers it would settle at.
    (int Price,double Profit) BestPrice(Firm f,Net net,int niche,Rivalry r){
        double cost=Serving(f,r.Terms,net);
        var worth=Worths(f,net,niche,r);
        double top=worth.Max();int price=0;double best=double.NegativeInfinity;
        if(top<=cost+1)return (0,best);
        foreach(double share in new[]{.1,.18,.26,.34,.42,.5,.6,.7,.8}){
            int p=Math.Max(1,(int)Math.Round(cost+(top-cost)*share));
            double profit=Crowd(r,worth,p)*(p-cost)-DeskCost(f,0);
            if(profit>best){best=profit;price=p;}
        }
        return (price,best);
    }
    // A character keeps a habitual distance between the price and the cost of serving.
    int Priced(Firm f,int niche,int net,int price){
        if(Character(f) is not {} p)return price;
        double cost=Serving(f,Terms(niche),f.Nets[net]);
        return Math.Max((int)Math.Ceiling(cost)+1,(int)Math.Round(cost+(price-cost)*p.Margin));
    }
    IEnumerable<int> OpenFor(int era)=>Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=era);
    public void PlanSales(Firm f){
        if(!Eras||!Trading(f)||f.Nets.Count==0)return;
        // Weakest niches are reviewed first, so an overstretched studio leaves those.
        foreach(int i in OpenFor(Era()).Where(i=>f!=Me||!Closed(i)).OrderBy(i=>f.Listings.Find(l=>l.Niche==i)?.Last?.Profit??int.MaxValue).ToArray()){
            var survey=Survey(f,i,false);
            var choice=f.Nets.Select((net,id)=>(Id:id,Plan:BestPrice(f,net,i,survey))).MaxBy(x=>x.Plan.Profit);
            var old=f.Listings.Find(l=>l.Niche==i);
            int order=f.Listings.Count-(old==null?0:1);
            if(choice.Plan.Profit<=DeskCost(f,order)-DeskCost(f,0)){if(old!=null)Leave(f,i);continue;}
            int wanted=Priced(f,i,choice.Id,choice.Plan.Price);
            int price=old==null||old.Net!=choice.Id?wanted:(int)Math.Round((old.Price+wanted)/2d);
            if(Duelling is {} duel&&duel.Who==f.Name&&duel.Niche==i&&Period<duel.Until)price=Math.Min(price,duel.Price);
            if(old==null)Record(f,$"Новая ниша · {Niches.All[i].Name} · {price} $ в месяц",true);
            Offer(f,i,choice.Id,price);
        }
    }
    public IEnumerable<NetPlan> Designs(){
        var needs=OpenFor(Era()).Select(i=>Niches.All[i].Skills).ToArray();
        int all=0;for(int s=0;s<Niches.Skills.Length;s++)if(Niches.SkillEra[s]<=Era())all|=1<<s;
        var sets=needs.Concat(from a in needs from b in needs select a|b).Append(all).Distinct();
        return from skills in sets from size in Labs?new[]{0,1,2,3}:new[]{0,1,2} from kind in new[]{0,1,2}
            from tone in (skills&Niches.Talk)!=0?new[]{0,1,2}:new[]{0} select new NetPlan(size,skills,tone,kind);
    }
    // Extra monthly profit over what the studio's present models can earn in the same niches.
    double Prospect(Firm f,NetPlan p,Dictionary<int,Rivalry> surveys,Dictionary<int,double> current){
        var net=Probe(f,p);double gain=0;var fresh=new List<double>();
        foreach(var (i,survey) in surveys){
            if((p.Skills&survey.Terms.Skills)==0)continue;
            double like=Character(f)?.Likes[i]??1,now=current[i],best=Math.Max(now,BestPrice(f,net,i,survey).Profit);
            if(p.Size>=2&&p.Kind==0&&(!Labs||f.Lab.Knows(Topics.Pupil))&&(p.Skills&survey.Terms.Skills)==survey.Terms.Skills)for(int size=0;size<2;size++){
                var light=Advise(f,new NetPlan(size,survey.Terms.Skills,p.Tone,1));
                best=Math.Max(best,BestPrice(f,Probe(f,light),i,survey).Profit-TrainingCost(light,f)/12d);
            }
            if(now>0)gain+=(best-now)*like;else if(best>0)fresh.Add(best*like);
        }
        int order=current.Values.Count(x=>x>0);
        foreach(double profit in fresh.OrderDescending()){
            double extra=profit-DeskCost(f,order++)+DeskCost(f,0);
            if(extra<=0)break;
            gain+=extra;
        }
        return gain;
    }
    public void PlanTraining(Firm f,Func<NetPlan,bool> allow=null,double appetite=0){
        if(!Eras||!Trading(f)||Era()==0){Rehearse(f);return;}
        int reserve=f.Commitments()*Buffer(f);
        if(f.Run!=null){
            if(f.Run.Rest>0&&Period>=f.Run.Check)Decide(f,f.Run.Forecast>=0&&f.Cash-f.Run.Rest>f.Commitments());
            return;
        }
        int id=Firms.IndexOf(f);
        var habit=Character(f);
        if(appetite==0)appetite=habit?.Appetite??Mix(unchecked(Seed*449+id*83),.35,.75);
        int budget=(int)Math.Min(f.Cash*appetite,f.Cash-reserve);
        if(budget<Niches.Sizes[0].Cost/2)return;
        var surveys=OpenFor(Era()).ToDictionary(i=>i,i=>Survey(f,i,true));
        var current=surveys.ToDictionary(x=>x.Key,x=>Math.Max(0,f.Nets.Select(n=>BestPrice(f,n,x.Key,x.Value).Profit).DefaultIfEmpty(0).Max()));
        NetPlan pick=null;double value=0;
        // With a laboratory a large model is weighed twice: sensibly built and as strong as possible.
        foreach(var p in Designs().Where(p=>allow==null||allow(p)).SelectMany(p=>!Labs?[p]:p.Size>=2?new[]{Advise(f,p),Advise(f,p,2)}:[Advise(f,p,Thrifty(f)?0:1)])){
            int cost=TrainingCost(p,f);
            if(cost>budget||TrainingBlock(f,p)!="")continue;
            int horizon=Math.Min(Months-1-Period-TrainingMonths(p),24);
            // Each studio reads the same market a little differently.
            double view=Mix(unchecked(Seed*907+id*331+Era()*67+p.Skills*11+p.Size*5+p.Kind*3),.6,1.4)*(habit==null?1:p.Kind==2?habit.Open:p.Size>=2&&p.Kind==0?habit.Large:1);
            double net=Prospect(f,p,surveys,current)*horizon*.7*view*(p.Size>=2&&p.Kind==0?.9:1)-cost+(allow==null?Pride(f,p):0);
            if(net>value&&net>.25*cost){value=net;pick=p;}
        }
        if(pick!=null)Train(f,pick);
    }
}
