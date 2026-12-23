namespace Singularity;

// Taste is the order of tests a studio cares about. Appetite is the share of money it dares to spend.
// Lab is the share of the pool for studies, Dare how often they run ahead of the world, Open how often they are published.
public record Persona(string Name,int From,long Cash,double[] Taste,double Appetite,double Price,double Devices=.15,double Lab=.15,double Dare=.3,double Open=.6);
public static class Bot {
    public static Persona Of(Studio s)=>Array.Find(All,x=>x.Name==s.Name);
    public static readonly Persona[] All={
        new("OpenAI",0,3_000_000,[1,1.2,1.5,1,1.2,1,.8,1.6,1.4,1.3,1.3],.8,1,.15,.14,.35,.35),
        new("Google",0,6_000_000,[1.6,1,.9,1,1.2,1.6,1.4,1.2,1.2,1.8,.8],.5,1,.15,.1,.25,.85),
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
    // Releases what is ready, keeps prices fresh and takes old models off the shelf.
    public static void Trade(World w,Studio s,double greed,bool loud=true){
        foreach(var m in s.Models.Where(m=>m.Out<0).ToArray()){
            w.Charge(s,m,w.Prices(s,m,World.Usual(s,m.Home)),true);
            int star=Enumerable.Range(0,Skills.Count).Where(i=>m.Scores[i]>0).MaxBy(i=>m.Scores[i]-w.Record(i,s));
            w.Launch(s,m,loud&&m.Scores[star]>w.Record(star,s)-40?(long)Math.Min(s.Cash*.06,w.AdScale(s)):0,star);
        }
        foreach(var group in s.Models.Where(m=>m.Live).GroupBy(m=>m.Home))foreach(var m in group.OrderByDescending(m=>m.Made).Skip(group.Key==0?4:2))w.Withdraw(s,m,true);
        if(greed!=1&&w.Month%3==0)foreach(var m in s.Models.Where(m=>m.Live&&m.Auto))for(int k=0;k<4;k++)m.Price[k]=Math.Round(m.Price[k]*greed,2);
    }
    // Buys power for clients first, then for the next model.
    public static void Grow(World w,Studio s,double appetite,double lab=.12,double haste=Haste){
        // Even a rich studio grows step by step: people and suppliers cannot keep up with a jump.
        int newest=Power.Newest(w.Month);
        if(s.Machines.Any(b=>b.Machine<newest)&&w.Month-Power.Machines[newest].From>=4)w.Renew(s);
        long free=(long)(Math.Max(0,s.Cash-6*w.Payroll(s))*appetite);
        if(s.Draw()>.7*s.Site()&&s.Building.Count==0)
            for(int p=Power.Places.Length-1;p>0;p--)if(Power.Places[p].Price<=free*.5&&w.Build(s,p)){free-=Power.Places[p].Price;break;}
        int count=Math.Min(w.Fits(s,newest),(int)(free*.5/w.Price(newest)));count=Math.Min(count,(int)Math.Ceiling(s.PF()*(s.Busy>s.PF()*.6?2:1)*haste/Power.Machines[newest].PF));
        if(count>0)w.Buy(s,newest,count);
        double lack=Math.Max(0,s.Busy*1.2-s.PF()*.45+s.Rented);
        w.Rent(s,Math.Min(Math.Min(lack,w.Vacant(s)+s.Rented),Math.Max(0,s.Cash*.12)/w.RentPrice()));
        double serve=Math.Clamp(s.Busy*1.15/Math.Max(1e-9,s.PF()),.05,.7);
        w.Divide(s,(1-serve)*(1-lab),serve);
    }
    // A careful step for a studio: how much larger the next model is, how often it comes and how fast the pool grows.
    public const double Step=2,Haste=.1;
    public const int Rest=6;
    // Trains for one group of buyers at a time: the clouds pay most, devices need a small model of their own.
    public static void Learn(World w,Studio s,double[] taste,double months,double devices=.15,double alarm=0){
        if(s.Project!=null||s.Models.Count>0&&w.Month-s.Models[^1].Made<Rest/2)return;
        s.Boost=0;int soon=w.Month+4;var dice=new Random(unchecked(w.Seed*53+s.Name.Sum(c=>c)*7+s.Models.Count*101));
        var homes=Enumerable.Range(1,4).Where(h=>s.Can(Knobs.Home,h)&&Market.Niches.Where((n,i)=>n.Home==h&&w.Dawn(i)<=w.Month).Any()).ToArray();
        int home=homes.Length>0&&s.Models.Count>3&&dice.NextDouble()<devices?homes[dice.Next(homes.Length)]:0;
        var aims=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==home&&w.Near(s,k)).
            Select(k=>(Niche:k,Weight:Market.Niches[k].Needs.Select((v,i)=>v*taste[i]).Sum()*Math.Sqrt(Math.Max(Market.Niches[k].Crowd,w.Size(k,soon))*Market.Niches[k].Budget)*(.6+.8*dice.NextDouble())*(alarm>0&&w.Leader.Offers.Any(o=>o.Niche==k&&o.Share>.3)?1-.5*alarm:1))).OrderByDescending(a=>a.Weight).Take(3).ToArray();
        // Now and then a studio trains a model for one kind of buyers it does not serve yet, for example those who need video.
        if(home==0&&s.Models.Count>3&&dice.NextDouble()<Side){
            var fresh=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==0&&w.Dawn(k)<=soon&&w.Near(s,k)&&s.Offers.All(o=>o.Niche!=k||o.Clients<1)).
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
        var design=Engineer.Tune(w,s,from,home>0?Math.Min(months,2):months,(t,n,d)=>aims.Sum(a=>a.Weight/all*Math.Max(-.4,Engineer.Value(w,d,t,n,a.Niche))),null,1,teacher,home>0?double.PositiveInfinity:Step*w.Tried(s));
        // A model no better than the last one of its kind is not worth the wait.
        var last=s.Models.LastOrDefault(m=>m.Home==home);
        if(last!=null&&w.Month-last.Made<14&&w.Scores(s,design,w.Guess(s),1,null,teacher).Zip(last.Scores).Max(p=>p.First-p.Second)<18)return;
        w.Start(s,design,$"{s.Name} {s.Models.Count+1}",teacher);
    }
    public static void Act(World w,Studio s){
        var p=Of(s);if(p==null)return;
        // A studio sells its parts while it is young, later only when money runs short.
        if(s.Owned>.35&&(s.Cash<14*w.Payroll(s)||s.Rounds<4&&w.Month-s.LastRound>=12))w.Raise(s,.12);
        // When somebody runs far ahead, the others build faster, sell cheaper and look for buyers the leader does not hold.
        double alarm=s==w.Leader?0:w.Alarm;
        Learn(w,s,p.Taste,3.5*Lean(w,s,w.Month/12),p.Devices,alarm);Trade(w,s,p.Price*(1-.2*alarm));Grow(w,s,Math.Min(.95,p.Appetite*Lean(w,s,7)+.2*alarm),p.Lab,Haste*(1+.5*alarm));
        w.Suggest(s,p.Taste,p.Dare);Share(w,s);
    }
}
public sealed partial class World {
    void Arrive(){
        foreach(var p in Bot.All.Where(p=>p.From==Month)){
            // People who found a studio later bring their experience along.
            var s=new Studio{Name=p.Name,Cash=p.Cash,Skilled=Studios.Where(x=>!x.Closed).Select(Tried).DefaultIfEmpty(1).Average()*(p.From==0?1:.5)};Studios.Add(s);Study(s);
            // Late studios are born rich and come with servers of their own.
            if(p.From>24){
                int place=Array.FindLastIndex(Power.Places,x=>x.From<=Month&&x.Price<=p.Cash*.25);if(place>0){s.Places.Add(place);Pay(s,-Power.Places[place].Price,Costs.Places);}
                int count=(int)Math.Min((s.Site()-s.Draw())*1000/Power.Machines[Power.Newest(Month)].KW+1e-6,p.Cash*.35/Power.Price(Power.Newest(Month),Month));
                if(count>0){s.Machines.Add(new(Power.Newest(Month),count,Month,Power.Price(Power.Newest(Month),Month)));Pay(s,-(long)count*Power.Price(Power.Newest(Month),Month),Costs.Machines);}
            }
            Tell(s,p.From==0?$"{p.Name} уже работает рядом.":$"На рынок выходит {p.Name}.",false,Topic.Release);
        }
    }
}
