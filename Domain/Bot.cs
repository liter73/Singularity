namespace Singularity;

// Taste is the order of tests a studio cares about. Appetite is the share of money it dares to spend.
// Lab is the share of the sales for studies, Dare how often they run ahead of the world, Open how often they are published.
// First is the number of its first model in the campaign, Reach the size of its large models next to those of the boldest studios.
// Site is how it chooses places for data centers: balance, cheap electricity or quick connection. Ahead is its power next to what it needs.
public record Persona(string Name,string Brand,int From,long Cash,double[] Taste,double Appetite,double Price,string Home,double Devices=.4,double Lab=.12,double Dare=.3,double Open=.6,int First=1,double Reach=1,int Site=-1,double Ahead=1){
    // What everybody knows about the studio.
    public string About {get;init;}="";
}
public static class Bot {
    public static Persona Of(Studio s)=>Array.Find(All,x=>x.Name==s.Name);
    public static readonly Persona[] All={
        new("OpenAI","GPT",0,6_000_000,[1,1.2,1.5,1,1.2,1,.8,1.6,1.4,1.3,1.3],.8,1,"TX",.4,.14,.35,.35,2){About="Тратит смелее всех и берётся за любые умения: разговор, картинки, голос, видео."},
        new("Google","Gemini",0,9_000_000,[1.6,1,.9,1,1.2,1.6,1.4,1.2,1.2,1.8,.8],.55,1,"OR",.5,.16,.25,.85){About="Бережёт деньги, много вкладывает в науку и почти все открытия публикует."},
        new("AI21","Jurassic",Dates.At(2019,6),4_000_000,[.8,2.2,.7,.4,.6,.3,1.3,.2,.2,.1,.3],.6,.9,"VA",.3,.08,.1,.6,1,.45){About="Небольшая студия, которая живёт текстами. За размером моделей не гонится."},
        new("Cohere","Command",Dates.At(2020,3),8_000_000,[1.4,.8,1.8,.5,.7,.6,1.8,.2,.7,.1,.8],.6,1.1,"NY",.4,.1,.15,.6,1,.5){About="Работает на компании: документы, поиск и поддержка. Модели делает скромного размера."},
        new("Anthropic","Claude",Dates.At(2021,5),70_000_000,[.9,.8,1,2,1.8,.7,1.3,.2,.3,.1,2],.75,1.1,"IN",.3,.15,.4,.5){About="Делает ставку на код, рассуждения и работу по шагам. Продаёт дороже других."},
        new("Mistral AI","Mistral",Dates.At(2023,6),250_000_000,[.9,1,1,1.4,.9,.7,1.4,.3,.9,.1,.8],.7,.65,"IL",.8,.12,.25,.9,1,.5){About="Продаёт дёшево, любит устройства и отдаёт свои модели всем желающим."},
        new("DeepSeek","DeepSeek",Dates.At(2023,9),400_000_000,[.8,.6,.7,1.7,1.9,.4,.9,.3,.2,.1,1.2],.7,.55,"IA",.6,.2,.6,1,1,.65){About="Самые низкие цены на рынке и свои открытия раньше остальных. Модели открывает."},
        // The first LLaMA of February 2023 is a gift to scholars, so Meta goes on with the second one.
        new("Meta","Llama",Dates.At(2023,2),250_000_000,[1.1,1.2,1.5,.8,.7,1.4,.6,1.1,1.1,1,.5],.7,.8,"OH",.6,.08,.3,.95,2,.7){About="Открывает почти всё, что делает, и собирает вокруг себя разработчиков со всего мира."},
        new("xAI","Grok",Dates.At(2023,7),1_000_000_000,[1.2,.7,1.1,1.1,1.5,.9,.6,1,.7,1.1,1.2],.95,.9,"TN",.1,.13,.35,.25,1,1.2,2,1.8){About="Сначала строит мощность с запасом, потом учит на ней самые большие модели."}};
    // When a studio opens its models: the licence, the wait after the training and the first month. Devices are easier to share.
    static (Licence Deal,int Wait,int From) Habit(string name,bool device,int month)=>name switch{
        // Since the spring of 2026 Meta keeps its large models for itself.
        "Meta" when device||month<Dates.At(2026,4)=>(Licence.Terms,1,Dates.At(2023,7)),"xAI"=>(Licence.Terms,14,Dates.At(2024,3)),
        "Mistral AI"=>(Licence.Free,device?1:8,Dates.At(2023,9)),"DeepSeek"=>(Licence.Free,device?1:3,Dates.At(2023,11)),
        "Google" when device=>(Licence.Terms,3,Dates.At(2024,2)),"OpenAI"=>(Licence.Free,device?6:16,Dates.At(2025,8)),
        "Cohere"=>(Licence.Study,5,Dates.At(2024,3)),_=>(Licence.Closed,0,0)};
    static void Share(World w,Studio s){
        // Meta opens everything it makes, the others one model at a time.
        if(s.Name=="Meta"){foreach(var m in s.Made.Where(m=>m.Open==Licence.Closed&&m.Out>=0&&Habit(s.Name,m.Home>0,w.Month) is var h&&h.Deal!=Licence.Closed&&w.Month>=h.From&&w.Month-m.Made>=h.Wait).ToArray())w.Release(s,m,Habit(s.Name,m.Home>0,w.Month).Deal);return;}
        var ripe=s.Made.Where(m=>m.Open==Licence.Closed&&m.Done>=1&&Habit(s.Name,m.Home>0,w.Month) is var h&&h.Deal!=Licence.Closed&&w.Month>=h.From&&w.Month-m.Made>=h.Wait).MaxBy(m=>m.Made);
        if(ripe==null||s.Made.Any(m=>m.Home==ripe.Home&&m.Open!=Licence.Closed&&(m.Made>=ripe.Made||w.Month-m.Opened<5)))return;
        w.Release(s,ripe,Habit(s.Name,ripe.Home>0,w.Month).Deal);
    }
    const double Spare=.25;
    static double Lean(World w,Studio s,int salt)=>.85+.3*new Random(unchecked(w.Seed*397+s.Name.Sum(c=>c)*31+salt)).NextDouble();
    // Releases what is ready, keeps prices fresh and takes old models off the shelf.
    public static void Trade(World w,Studio s,double greed,bool loud=true){
        foreach(var m in s.Models.Where(m=>m.Fresh&&!World.Waits(s,m)).ToArray()){
            if(!m.Fresh)continue; // it has come out together with the large one
            w.Charge(s,m,w.Prices(s,m,World.Usual(s,m.Home)),true);
            int star=Enumerable.Range(0,Skills.Count).Where(i=>m.Scores[i]>0).MaxBy(i=>m.Scores[i]-w.Record(i,s));
            w.Launch(s,m,loud&&m.Kind==Origin.New&&m.Scores[star]>w.Record(star,s)-40?(long)Math.Min(s.Cash*.06,w.AdScale(s)):0,star);
        }
        foreach(var group in s.Models.Where(m=>m.Live).GroupBy(m=>m.Home))foreach(var m in group.OrderByDescending(m=>m.Made).Skip(group.Key==0?5:2))w.Withdraw(s,m,true);
        if(greed!=1&&w.Month%3==0)foreach(var m in s.Models.Where(m=>m.Live&&m.Auto))for(int k=0;k<4;k++)m.Price[k]=Math.Round(m.Price[k]*greed,2);
    }
    // The next large model: the niches that pay most for the taste of the studio decide what it should be good at.
    public static Design Plan(World w,Studio s,double[] taste,double alarm=0){
        if(w.Bound(s,Mode.Devices))return Engineer.Teacher(w,s,s.Made.LastOrDefault(m=>m.Kind==Origin.New)?.Design??Design.Basic(),w.Reads(s,w.Target(s)),null,w.Target(s),1);
        int soon=w.Month+8;var dice=new Random(unchecked(w.Seed*53+s.Name.Sum(c=>c)*7+s.Models.Count*101));
        double Pays(int k,double power)=>Market.Niches[k].Needs.Select((v,i)=>v*taste[i]).Sum()*Math.Pow(Math.Max(Market.Niches[k].Crowd,w.Size(k,soon))*Market.Niches[k].Budget,power);
        var aims=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==0&&w.Near(s,k)).
            Select(k=>(Niche:k,Weight:Pays(k,.5)*(.6+.8*dice.NextDouble())*(alarm>0&&w.Leader.Clients(k)>.3*w.Size(k,w.Month)?1-.5*alarm:1))).OrderByDescending(a=>a.Weight).Take(4).ToArray();
        // Now and then a studio adds buyers it does not serve yet, for example those who need video.
        if(s.Models.Count>3&&dice.NextDouble()<Spare){
            var fresh=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==0&&w.Dawn(k)<=soon&&w.Near(s,k)&&s.Clients(k)<1).
                Select(k=>(Niche:k,Weight:Pays(k,.25)*(.4+1.2*dice.NextDouble()))).OrderByDescending(a=>a.Weight).Take(1).ToArray();
            if(fresh.Length>0)aims=[..aims.Take(2),(fresh[0].Niche,aims.Length>0?aims[0].Weight:1)];
        }
        if(aims.Length==0)return null;
        double all=aims.Sum(a=>a.Weight),size=w.Target(s);
        var from=s.Made.LastOrDefault(m=>m.Kind==Origin.New)?.Design??Design.Basic();
        foreach(var (skill,knob,level) in Engineer.Abilities)
            if(aims.Any(a=>Market.Niches[a.Niche].Needs[skill]>0)&&from.Set[knob]<level&&s.Can(knob,level))from=from.With(knob,level);
        return Engineer.Tune(w,s,from,w.Reads(s,size),(t,n,d)=>aims.Sum(a=>a.Weight/all*Math.Max(-.4,Engineer.Value(w,d,t,n,a.Niche,Tiers.Of(Tier.Flagship).Mix,Engineer.Lead(d.Size)))),null,1,null,size);
    }
    // What the second team makes of it: small models for the cloud and for devices, a specialist, later an update.
    public static List<Follow> Family(World w,Studio s,double[] taste,double devices){
        var list=new List<Follow>();var dice=new Random(unchecked(w.Seed*71+s.Name.Sum(c=>c)*11+w.Month*17));
        if(s.Has("distil")){
            list.Add(new(Tier.Middle));list.Add(new(Tier.Small));
            for(int h=1;h<5;h++)if(s.Can(Knobs.Home,h)&&Enumerable.Range(0,Market.Niches.Length).Any(k=>Market.Niches[k].Home==h&&w.Dawn(k)<=w.Month+8)&&dice.NextDouble()<devices)list.Add(new(Tiers.At(h)));
        }
        int best=Enumerable.Range(0,Skills.Written).MaxBy(i=>taste[i]*(.8+.4*dice.NextDouble()));
        if(dice.NextDouble()<.6)list.Add(new(Tier.Flagship,Origin.Tuned,best));
        list.Add(new(Tier.Flagship,Origin.Update));
        return list;
    }
    // Servers of its own are better, but the reading does not wait for them: a part of the free money goes to the cloud for one training.
    static void Borrow(World w,Studio s){
        w.Lend(s,0);double lack=w.Wanted(s).Training-w.Force(s);if(!s.Policy.Cloud||lack<=0)return;
        double months=Rules.Reading(w.Target(s)),purse=w.Spendable(s)*(s.Policy.Found||s.Policy.Expand?.15:.5);
        w.Lend(s,Math.Min(Math.Min(lack,w.Vacant(s)),purse/(months*w.RentPrice())));
    }
    // A rival sees how its fresh flagship sells before it chooses the size of the next one. The player has the forecast of the engineer for that.
    public const int Look=2;
    public static void Learn(World w,Studio s,string brand,double[] taste,double devices=.4,double alarm=0){
        if(s.Project!=null||s.Models.Any(m=>m.Fresh)||w.Closing(s))return;
        var last=s.Made.LastOrDefault(m=>m.Kind==Origin.New);if(!s.Human&&last?.Out>=0&&w.Month-last.Out<Look)return;
        Borrow(w,s);
        var design=Plan(w,s,taste,alarm);if(design==null)return;
        // A model no better than the last one of its kind is not worth the wait.
        if(last!=null&&w.Month-last.Made<8&&w.Scores(s,design,w.Guess(s)).Zip(last.Scores).Max(p=>p.First-p.Second)<18)return;
        w.Start(s,design,brand,null,w.Bound(s,Mode.Devices)?w.Options(s,design):Family(w,s,taste,devices));
    }
    // A careful player for the tests and the pictures: trains one model after another and leaves the rest to the rules of its studio.
    public static void Play(World w,Studio s,double[] taste=null,string brand=null){
        if(Short(w,s))w.Raise(s,.12);
        s.Policy.Spend=.65;Trade(w,s,1);Learn(w,s,brand??w.Brand(s),taste??Enumerable.Repeat(1.0,Skills.Count).ToArray());
    }
    // The studio of a player who has left: it finishes what it has begun, starts the next model and sells a part only to stay alive.
    public static void Sit(World w,Studio s){
        if(s.Cash<0&&s.Owned>.35)w.Raise(s,.12);
        foreach(var m in s.Models.Where(m=>m.Out<0&&!World.Waits(s,m)).ToArray())if(m.Out<0)w.Launch(s,m);
        var last=s.Families.MaxBy(f=>f.Gen);if(s.Project==null)Learn(w,s,last?.Name??w.Brand(s),Enumerable.Repeat(1.0,Skills.Count).ToArray());
    }
    // Money ends soon, or a young studio needs more power for its next model than it can buy.
    static bool Short(World w,Studio s){
        if(s.Cash<10*w.Running(s)&&s.Sales()<w.Running(s))return true;if(s.Rounds>=4||w.Month-s.LastRound<12)return false;
        int best=Power.Newest(w.Month,1);var (clients,training)=w.Wanted(s);return s.Cash<.6*(clients+training-s.PF())*w.Price(best)/Power.Machines[best].PF;
    }
    public static void Act(World w,Studio s){
        var p=Of(s);if(p==null)return;
        // A studio sells its parts while it is young, later only when money runs short.
        if(s.Owned>.35&&Short(w,s))w.Raise(s,.12);
        // When somebody runs far ahead, the others spend more, sell cheaper and look for buyers the leader does not hold.
        double alarm=s==w.Leader?0:w.Alarm;var o=s.Policy;
        o.Spend=Math.Min(.95,p.Appetite*Lean(w,s,7)*w.Might+.2*alarm);o.Bet=(.25+.25*p.Appetite)*Lean(w,s,w.Month/12)*(1+.5*alarm);o.Aim=Aim(w,s,p);s.Crew.Part=p.Lab;
        Trade(w,s,p.Price*(1-.2*alarm));Learn(w,s,p.Brand,p.Taste,p.Devices,alarm);
        w.Suggest(s,p.Taste,p.Dare);Share(w,s);
    }
    // How much larger the next model is. A studio that sells cheap answers keeps its distance from the largest models of the world, and one that builds power first wants to pass them.
    public const double Step=3;
    static double Aim(World w,Studio s,Persona p)=>p.Reach==1?0:Math.Clamp(w.Studios.Where(x=>!x.Closed).Max(w.Tried)*Step*p.Reach/w.Tried(s),1.6,Math.Max(1.6,w.Affords(s)*Math.Max(1,p.Reach)));
}
public sealed partial class World {
    // What new people have seen where they worked before: half of what the studios of the world have tried.
    double Learning()=>.5*Studios.Where(x=>!x.Closed).Select(Tried).DefaultIfEmpty(1).Average();
    // Studios that come late are born rich, with people, a hall and servers of their own.
    void Furnish(Studio s,string home){
        s.Crew.Researchers=Math.Round(People.Folk(Month));s.Crew.Engineers=Math.Round(Rules.Team(s.Skilled*2));
        int best=Power.Newest(Month,1);long price=Power.Price(best,Month);int count=(int)Math.Min(HallMost*1000/Power.Machines[best].KW,s.Cash*.3/price);
        var hall=new Site{Kind=Plot.Hall,State=home,MW=HallMost,Cooling=Power.Machines[best].Cooling,Since=Month};s.Sites.Add(hall);
        if(count>0){hall.Racks.Add(new(best,count,Month,price*count));Pay(s,-(long)count*price,Costs.Machines);}
    }
    // The player who joins late has worked in silence as well, for longer: a model is ready and waits for its release. It knows the newest studies, so it is made smaller than those of the leaders, and theirs stay a bit stronger.
    void Debut(Studio s){
        double size=.4*Studios.Where(x=>!x.Closed).Max(Tried);var d=Engineer.ForNiche(this,s,Design.Basic(),6,Reads(s,size),null,null,Engineer.Others,size);string name=s.Name!=NoName&&FamilyBlock(s.Name)==""?s.Name:"Атлас";
        var p=new Project{Design=d,Family=name,Name=Free(s,Label(name,1,Tiers.Word(s.Name,Tier.Flagship))),Stages=Stages(s,Origin.New,d,Bends),Kind=Origin.New,Gift=(double[])s.Craft.Points.Clone()};
        p.Started=Month-(int)Math.Ceiling(p.Stages.Sum(t=>t.Months));foreach(var t in p.Stages){t.Done=1;p.Book.Spent[Book.Power]+=Math.Round(t.Work*UnitCost(s));p.Book.Spent[Book.People]+=Math.Round(t.Labour*People.Wage(Month));}
        Begin(s,p,false,Needs(s,d,Bends).Money);Finish(s,p);
    }
    void Arrive(){
        // In an older campaign the player may already bear one of these names.
        foreach(var p in Bot.All.Where(p=>p.From==Month&&Plays(p)&&Studios.All(x=>!x.Name.Equals(p.Name,StringComparison.OrdinalIgnoreCase)))){
            // People who found a studio later bring their experience along.
            var s=new Studio{Name=p.Name,Cash=(long)(p.Cash*Might),Skilled=Learning()*(p.From==0?2:1),Sites=[Start(States.Get(p.Home))]};Studios.Add(s);Study(s);
            s.Policy.Taste=p.Site<0?s.Name.Length%3:p.Site;s.Policy.Ahead=p.Ahead;s.Policy.Reserve=4+s.Name.Length%4;
            // Late studios have been working in silence for half a year.
            if(p.From>24){Furnish(s,p.Home);Bot.Learn(this,s,p.Brand,p.Taste);if(s.Project!=null)foreach(var t in s.Project.Stages)if(t.Kind==Phase.Prepare)t.Done=1;else if(t.Kind==Phase.Read)t.Done=.6;}
            Tell(s,p.From==0?$"{p.Name} уже работает рядом.":$"На рынок выходит {p.Name}.",false,Topic.Release);
        }
    }
}
