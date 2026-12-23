namespace Singularity.Next;

// Taste is the order of tests a studio cares about. Appetite is the share of money it dares to spend.
// Lab is the share of the pool for studies, Dare how often they run ahead of the world, Open how often they are published.
public record Persona(string Name,int From,long Cash,double[] Taste,double Appetite,double Price,double Devices=.15,double Lab=.15,double Dare=.3,double Open=.6);
public static class Bot {
    public static Persona Of(Studio s)=>Array.Find(All,x=>x.Name==s.Name);
    public static readonly Persona[] All={
        new("OpenAI",0,3_000_000,[1,1.2,1.5,1,1.2,1,.8,1.6,1.4,1.3,1.3],.8,1,.15,.14,.35,.35),
        new("Google",0,6_000_000,[1.6,1,.9,1,1.2,1.6,1.4,1.2,1.2,1.8,.8],.6,1,.15,.1,.25,.85),
        new("AI21",Dates.At(2019,6),1_500_000,[.8,2.2,.7,.4,.6,.3,1.3,.2,.2,.1,.3],.55,.9,.15,.08,.1,.6),
        new("Cohere",Dates.At(2020,3),4_000_000,[1.4,.8,1.8,.5,.7,.6,1.8,.2,.7,.1,.8],.55,1.1,.15,.1,.15,.6),
        new("Anthropic",Dates.At(2021,5),60_000_000,[.9,.8,1,2,1.8,.7,1.3,.2,.3,.1,2],.75,1.1,.15,.15,.4,.5),
        new("Mistral AI",Dates.At(2023,6),200_000_000,[.9,1,1,1.4,.9,.7,1.4,.3,.9,.1,.8],.7,.65,.6,.12,.25,.9),
        new("DeepSeek",Dates.At(2023,9),350_000_000,[.8,.6,.7,1.7,1.9,.4,.9,.3,.2,.1,1.2],.7,.55,.4,.22,.6,1)};
    // When a studio opens its models: the licence, the wait after the training and the first month. Devices are easier to share.
    static (Licence Deal,int Wait,int From) Habit(string name,bool device)=>name switch{
        "Mistral AI"=>(Licence.Free,device?1:8,Dates.At(2023,9)),"DeepSeek"=>(Licence.Free,device?1:3,Dates.At(2023,11)),
        "Google" when device=>(Licence.Terms,3,Dates.At(2024,2)),"OpenAI"=>(Licence.Free,device?6:16,Dates.At(2025,8)),
        "Cohere"=>(Licence.Study,5,Dates.At(2024,3)),_=>(Licence.Closed,0,0)};
    static void Share(World w,Studio s){
        var ripe=s.Made.Where(m=>m.Open==Licence.Closed&&m.Done>=1&&Habit(s.Name,m.Home>0) is var h&&h.Deal!=Licence.Closed&&w.Month>=h.From&&w.Month-m.Made>=h.Wait).MaxBy(m=>m.Made);
        if(ripe==null||s.Made.Any(m=>m.Home==ripe.Home&&m.Open!=Licence.Closed&&(m.Made>=ripe.Made||w.Month-m.Opened<5)))return;
        w.Release(s,ripe,Habit(s.Name,ripe.Home>0).Deal);
    }
    const double Side=.25;
    static double Lean(World w,Studio s,int salt)=>.85+.3*new Random(unchecked(w.Seed*397+s.Name.Sum(c=>c)*31+salt)).NextDouble();
    // The price that brings most money while nobody answers it.
    public static double BestPrice(World w,Studio s,int niche,Model m){
        var kit=w.BestKit(niche,m);double worth=w.Worth(niche,m,s.Trust,0,kit),budget=Market.Niches[niche].Budget,best=0,price=worth*.5;
        double cost=m.Load*Market.Niches[niche].Usage/1000*w.RentPrice()*.6*World.KitLoad(kit);
        var rivals=w.Studios.Where(x=>x!=s&&!x.Closed).SelectMany(x=>x.Offers.Where(o=>o.Niche==niche).Select(o=>w.Worth(niche,x.Models[o.Model],x.Trust,0,o.Kit)-o.Price)).ToArray();
        for(int i=1;i<20;i++){
            double p=worth*i/20,heat=.16*budget;
            double own=Math.Exp((worth-p)/heat),share=own/(own+w.Aside(niche)+rivals.Sum(r=>Math.Exp(r/heat)));
            if(share*(p-cost)>best){best=share*(p-cost);price=p;}
        }
        return Math.Max(price,.01);
    }
    // Puts every model where it earns most and leaves niches that bring nothing.
    public static void Trade(World w,Studio s,double greed){
        for(int i=0;i<Market.Niches.Length;i++){
            if(w.Dawn(i)>w.Month)continue;
            int best=-1;double profit=0,price=0;
            for(int m=Math.Max(0,s.Models.Count-8);m<s.Models.Count;m++){
                double p=BestPrice(w,s,i,s.Models[m])*greed,worth=w.Worth(i,s.Models[m],s.Trust,0,w.BestKit(i,s.Models[m]));
                double gain=(worth-p)*.5+p-s.Models[m].Load*Market.Niches[i].Usage/1000*w.RentPrice()*.6;
                if(worth>0&&p<worth&&gain>profit){best=m;profit=gain;price=p;}
            }
            if(best<0)w.Leave(s,i);else{w.Offer(s,i,best,price);w.Pair(s,i,w.BestMate(s,i,s.Models[best]));}
        }
    }
    // Buys power for clients first, then for the next model.
    public static void Grow(World w,Studio s,double appetite,double lab=.12){
        int newest=Power.Newest(w.Month);
        if(s.Machines.Any(b=>b.Machine<newest)&&w.Month-Power.Machines[newest].From>=4)w.Renew(s);
        long free=(long)(Math.Max(0,s.Cash-6*w.Payroll(s))*appetite);
        if(s.Draw()>.7*s.Site()&&s.Building.Count==0)
            for(int p=Power.Places.Length-1;p>0;p--)if(Power.Places[p].Price<=free*.5&&w.Build(s,p)){free-=Power.Places[p].Price;break;}
        int count=Math.Min(w.Fits(s,newest),(int)(free*.5/Power.Price(newest,w.Month)));
        if(count>0)w.Buy(s,newest,count);
        double lack=Math.Max(0,s.Busy*1.2-s.PF()*.45+s.Rented);
        w.Rent(s,Math.Min(Math.Min(lack,w.RentLimit()),Math.Max(0,s.Cash*.12)/w.RentPrice()));
        double serve=Math.Clamp(s.Busy*1.15/Math.Max(1e-9,s.PF()),.05,.7);
        w.Divide(s,(1-serve)*(1-lab),serve);
    }
    // Trains for one group of buyers at a time: the clouds pay most, devices need a small model of their own.
    public static void Learn(World w,Studio s,double[] taste,double months,double devices=.15){
        if(s.Project!=null)return;
        int soon=w.Month+4;var dice=new Random(unchecked(w.Seed*53+s.Name.Sum(c=>c)*7+s.Models.Count*101));
        var homes=Enumerable.Range(1,4).Where(h=>s.Can(Knobs.Home,h)&&Market.Niches.Where((n,i)=>n.Home==h&&w.Dawn(i)<=w.Month).Any()).ToArray();
        int home=homes.Length>0&&s.Models.Count>3&&dice.NextDouble()<devices?homes[dice.Next(homes.Length)]:0;
        var aims=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==home&&w.Near(s,k)).
            Select(k=>(Niche:k,Weight:Market.Niches[k].Needs.Select((v,i)=>v*taste[i]).Sum()*Math.Sqrt(Math.Max(Market.Niches[k].Crowd,w.Size(k,soon))*Market.Niches[k].Budget)*(.6+.8*dice.NextDouble()))).OrderByDescending(a=>a.Weight).Take(3).ToArray();
        // Now and then a studio trains a model for one kind of buyers it does not serve yet, for example those who need video.
        if(home==0&&s.Models.Count>3&&dice.NextDouble()<Side){
            var fresh=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==0&&w.Dawn(k)<=soon&&w.Near(s,k)&&s.Offers.All(o=>o.Niche!=k)).
                Select(k=>(Niche:k,Weight:Market.Niches[k].Needs.Select((v,i)=>v*taste[i]).Sum()*Math.Pow(Math.Max(Market.Niches[k].Crowd,w.Size(k,soon))*Market.Niches[k].Budget,.25)*(.4+1.2*dice.NextDouble()))).OrderByDescending(a=>a.Weight).Take(1).ToArray();
            if(fresh.Length>0)aims=fresh;
        }
        if(aims.Length==0)return;
        double all=aims.Sum(a=>a.Weight);
        var from=s.Models.LastOrDefault(m=>m.Home==home)?.Design??Design.Basic().With(Knobs.Home,home);
        foreach(var (skill,knob,level) in Engineer.Abilities){
            bool wanted=aims.Any(a=>Market.Niches[a.Niche].Needs[skill]>0);
            if(wanted&&from.Set[knob]<level&&s.Can(knob,level))from=from.With(knob,level);
        }
        // Small models for devices learn from the strongest model of the studio.
        var teacher=home>0&&s.Has("distil")?s.Models.Concat(w.Library().Where(x=>x.Model.Open==Licence.Free).Select(x=>x.Model)).Where(m=>m.Home==0&&m.Design.Size>20&&w.Teaches(s,m)).MaxBy(m=>m.Design.Size):null;
        var design=Engineer.Tune(w,s,from,home>0?Math.Min(months,2):months,(t,n,d)=>aims.Sum(a=>a.Weight/all*Math.Max(-.4,Engineer.Value(w,d,t,n,a.Niche))),null,1,teacher);
        // A model no better than the last one of its kind is not worth the wait.
        var last=s.Models.LastOrDefault(m=>m.Home==home);
        if(last!=null&&w.Month-last.Made<10&&w.Scores(s,design,w.Guess(s),1,null,teacher).Zip(last.Scores).Max(p=>p.First-p.Second)<18)return;
        w.Start(s,design,$"{s.Name} {s.Models.Count+1}",teacher);
    }
    public static void Act(World w,Studio s){
        var p=Of(s);if(p==null)return;
        if(s.Owned>.35&&(s.Cash<14*w.Payroll(s)||w.Month-s.LastRound>=12))w.Raise(s,.12);
        Learn(w,s,p.Taste,3.5*Lean(w,s,w.Month/12),p.Devices);Trade(w,s,p.Price);Grow(w,s,p.Appetite*Lean(w,s,7),p.Lab);
        w.Suggest(s,p.Taste,p.Dare);Share(w,s);
    }
}
public sealed partial class World {
    void Arrive(){
        foreach(var p in Bot.All.Where(p=>p.From==Month)){
            var s=new Studio{Name=p.Name,Cash=p.Cash};Studios.Add(s);Study(s);
            // Late studios are born rich and come with servers of their own.
            if(p.From>24){
                int place=Array.FindLastIndex(Power.Places,x=>x.From<=Month&&x.Price<=p.Cash*.25);if(place>0){s.Places.Add(place);Pay(s,-Power.Places[place].Price,Costs.Places);}
                int count=Math.Min(Fits(s,Power.Newest(Month)),(int)(p.Cash*.35/Power.Price(Power.Newest(Month),Month)));
                if(count>0){s.Machines.Add(new(Power.Newest(Month),count,Month,Power.Price(Power.Newest(Month),Month)));Pay(s,-(long)count*Power.Price(Power.Newest(Month),Month),Costs.Machines);}
            }
            Tell(s,p.From==0?$"{p.Name} уже работает рядом.":$"На рынок выходит {p.Name}.");
        }
    }
}
