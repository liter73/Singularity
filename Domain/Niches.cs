using System.Text.Json.Serialization;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

// Weights run from 1 (barely matters) to 5 (decides). Money is dollars per buyer per month.
public record Niche(string Name,int Skills,int Era,double Enough,double Budget,double Usage,int Buyers,
    int Quality,int Breadth,int Price,int Speed,int Trust,bool Tone=false);
// Kind 0 is trained from scratch, 1 is a light version of an own large model, 2 adapts open weights.
public record NetPlan(int Size,int Skills,int Tone=0,int Kind=0){
    public Recipe Recipe {get;init;} // only in campaigns with a laboratory
}
public sealed class Net {
    public NetPlan Plan {get;set;}
    public int Era {get;set;}
    public double Luck {get;set;}
    // Campaigns with a laboratory measure every model once, on an absolute scale.
    public double[] Power {get;set;}
    public double[] Promise {get;set;}
    public string Name {get;set;}
    public int Made {get;set;}
}
public sealed class Training {
    public NetPlan Plan {get;set;}
    public int Era {get;set;}
    public int Check {get;set;}
    public int Due {get;set;}
    public int Paid {get;set;}
    public int Rest {get;set;}
    public int Forecast {get;set;}
    public double Luck {get;set;}
    public double[] Power {get;set;}
    public string Name {get;set;}
}
public record NicheBill(int Month,int Clients,int Sales,int Serving,int Desk){
    [JsonIgnore] public int Profit=>Sales-Serving-Desk;
}
public sealed class NicheOffer {
    public int Niche {get;set;}
    public int Net {get;set;}
    public int Price {get;set;}
    public double[] Share {get;set;}=new double[3];
    public NicheBill Bill {get;set;}
    public NicheBill Last {get;set;}
}
public static class Niches {
    public const int Reading=1,Writing=2,Talk=4,Teaching=8,Code=16,Acting=32,Desk=4000;
    public static readonly string[] Skills={"Разбор текста","Тексты","Общение","Объяснение","Код","Действия"};
    public static readonly string[] Tones={"Тёплый","Деловой","Игровой"};
    public static readonly int[] SkillEra={0,1,1,2,2,3};
    public static readonly double[] Ease={5,4,8,0,-6,-10};
    public static readonly (string Name,double Base,double Spread,int Cost,double Serve,double Slow,int Months)[] Sizes={
        ("Маленькая",70,7,25000,.8,0,1),("Средняя",82,5,90000,2.4,.4,2),("Большая",93,2.8,300000,7.5,1,3),
        ("Огромная",102,2,850000,17,1.4,4)};
    public static readonly double[] EraCost={.55,.55,1,1.1}; // training gets dearer with every era
    public static readonly string[] EraNames={"Классификаторы","Тексты","Чат-помощники","Агенты"};
    public static readonly int[] EraStart={0,At(2020,6,11),At(2022,11,30),At(2023,11,6)};
    // The documents niche of 2019 is the older market of orders, products and contracts.
    public static readonly Niche[] All={
        new("Тексты",Writing,1,78,18,.7,8000,3,1,4,2,2),
        new("Поддержка клиентов",Reading|Talk,1,80,34,1.4,4000,3,3,3,4,5),
        new("Общение",Talk,2,74,11,1,18000,2,1,5,4,3,true),
        new("Учёба",Talk|Teaching,2,76,15,.8,10000,4,3,4,1,3,true),
        new("Программирование",Code,2,80,48,1.5,5000,5,1,2,3,3),
        new("Всё в одном",Writing|Talk|Teaching|Code,2,76,34,1.3,4500,3,5,3,2,3),
        new("Автоматизация работы",Reading|Code|Acting,3,74,130,3,1600,4,4,2,5,5)};
    public static int Count(int skills)=>System.Numerics.BitOperations.PopCount((uint)skills);
    public static string SkillName(int skill)=>Skills[System.Numerics.BitOperations.Log2((uint)skill)];
    public static IEnumerable<int> Bits(int skills)=>Enumerable.Range(0,Skills.Length).Where(i=>(skills>>i&1)!=0).Select(i=>1<<i);
    public static double Score(NetPlan p,int skill)=>Sizes[p.Size].Base+Ease[System.Numerics.BitOperations.Log2((uint)skill)]
        -Sizes[p.Size].Spread*Math.Pow(Count(p.Skills)-1,.7)+(p.Kind==1?2:p.Kind==2?-3:0);
    // How much one buyer would pay a month before preferring to go without.
    public static double Worth(Niche n,NetPlan plan,Func<int,double> quality,double trust,int tone,double slow=-1){
        double sum=0;int covered=0,needed=0;
        foreach(int skill in Bits(n.Skills)){
            needed++;if((plan.Skills&skill)==0)continue;
            double q=quality(skill),fit=Math.Clamp(1-(n.Enough-q)/(34-4*n.Quality),0,1);
            if(fit>0)covered++;
            sum+=fit+Math.Clamp(q-n.Enough,0,15)*.002*n.Quality;
        }
        if(covered==0)return 0;
        return n.Budget*sum/needed*Math.Pow(covered/(double)needed,.2*n.Breadth)*Math.Max(.2,1-.06*n.Speed*(slow<0?Sizes[plan.Size].Slow:slow))*
            (1+.06*n.Trust*(trust-.5))*(!n.Tone?1:plan.Tone==tone?1.1:.9);
    }
    // Two niches fit one team. Each further one needs a dearer department.
    public static int DeskCost(int order)=>Desk+3000*Math.Max(0,order-1);
    public static double Serving(Niche n,NetPlan p)=>Sizes[p.Size].Serve*n.Usage+.6;
}
public sealed partial class Firm {
    public List<Net> Nets {get;set;}=new();
    public Training Run {get;set;}
    public List<NicheOffer> Listings {get;set;}=new();
    public double[] Trust {get;set;}=Enumerable.Repeat(.3,Niches.All.Length).ToArray();
}
public sealed partial class World {
    // Off in saves made before the niche market. Those campaigns finish under their own rules.
    public bool Eras {get;set;}
    public int Era()=>Eras?Array.FindLastIndex(Niches.EraStart,t=>t<=Now):0;
    static int EraMonth(int era)=>Enumerable.Range(0,73).Last(m=>Month(m)<=Niches.EraStart[era]);
    static double Mix(int seed,double low,double high)=>low+(high-low)*new Random(seed).NextDouble();
    public int NicheSize(int niche,int period){
        var n=Niches.All[niche];int age=period-EraMonth(n.Era)-1;
        return !Eras||age<0?0:(int)(n.Buyers*Mix(unchecked(Seed*613+niche*97),.6,1.4)*(.35+.65*Math.Min(1,age/9d))*(1+.01*age));
    }
    // Taste for a character differs from campaign to campaign.
    double ToneShare(int niche,int tone){
        if(!Niches.All[niche].Tone)return tone==0?1:0;
        double Raw(int t)=>Mix(unchecked(Seed*389+niche*53+t*7),.5,1.5);
        return Raw(tone)/(Raw(0)+Raw(1)+Raw(2));
    }
    public Niche Terms(int niche)=>Niches.All[niche] with{Budget=Niches.All[niche].Budget*Mix(unchecked(Seed*271+niche*41),.85,1.15)};
    // Demand for the first market halves in two steps, a quarter over the year after each of the next two eras.
    public double Fade()=>!Eras||Era()==0?1:1-.25*Math.Min(1,(Now-Niches.EraStart[1])/(365d*Day))-(Era()<2?0:.25*Math.Min(1,(Now-Niches.EraStart[2])/(365d*Day)));
    // One month asks for the same buyers many times. Callers may overwrite their copy.
    readonly Dictionary<(int Seed,int Field),Customer[]> crowd=new();
    int crowdMonth=-1;
    internal Customer[] Clientele(int seed,int field){
        if(crowdMonth!=Period){crowd.Clear();crowdMonth=Period;}
        if(!crowd.TryGetValue((seed,field),out var all))crowd[(seed,field)]=all=Products.Audience(seed,Period,field);
        return all[..(int)(all.Length*Fade())];
    }
    public double Quality(Net n,int skill){
        if(Labs&&n.Power!=null)return n.Power[System.Numerics.BitOperations.Log2((uint)skill)]-Norm(Now);
        double q=Niches.Score(n.Plan,skill)+n.Luck;
        for(int e=n.Era+1;e<=Era();e++)q-=6*Math.Min(1,(Now-Niches.EraStart[e])/(180d*Day));
        return q;
    }
    // The studio matters only in campaigns with a laboratory: its methods and servers cut the bill.
    public int TrainingCost(NetPlan p,Firm f=null)=>(int)Math.Round(Niches.Sizes[p.Size].Cost*(1+.25*(Niches.Count(p.Skills)-1))*
        (Labs&&Era()==0?.3:Niches.EraCost[Era()])*(p.Kind==1?.5:p.Kind==2?.4:1)*(Labs&&f!=null?RecipeCost(f,p):1));
    public int TrainingMonths(NetPlan p)=>(p.Kind==0?Niches.Sizes[p.Size].Months:1)+(Now-Month(Period)>15*Day?1:0)+(p.Recipe?.Length==2?1:0);
    // Servers and speed belong to the finished model, methods of running it to the studio.
    public double Serving(Firm f,Niche n,Net net)=>!Labs?Niches.Serving(n,net.Plan):Serve(net.Plan)*(f.Lab.Knows(Topics.Stream)?.85:1)*n.Usage+.6;
    public double Slowness(Firm f,Net net)=>!Labs?Niches.Sizes[net.Plan.Size].Slow:Drag(net.Plan)*(f.Lab.Knows(Topics.Draft)?.5:1);
    public int DeskCost(Firm f,int order)=>(int)(Niches.DeskCost(order)*(Labs&&f.Lab.Knows(Topics.Platform)?.75:1));
    public string TrainingBlock(Firm f,NetPlan p){
        if(!Eras||Era()==0&&!Labs)return "Эпоха ещё не началась";
        if(f.Closed)return "Компания закрыта";
        if(!Trading(f))return "До финала не хватит времени";
        if(p.Size<0||p.Size>(Labs?3:2)||p.Tone is <0 or >2||p.Kind is <0 or >2||p.Skills<=0||p.Skills>=1<<Niches.Skills.Length)return "Выберите размер и умения";
        if(Niches.Bits(p.Skills).Any(s=>Niches.SkillEra[System.Numerics.BitOperations.Log2((uint)s)]>Era()))return "Это умение появится в другой эпохе";
        if(f.Run!=null)return "Дождитесь конца обучения";
        if(p.Kind==1&&(p.Size>=2||Teacher(f,p)==null))return "Нужна своя большая модель с этими умениями";
        if(p.Kind==2&&(p.Size!=1||Era()==0||Period<EraMonth(Era())+9))return "Открытой модели пока нет";
        if(Labs&&RecipeBlock(f,p) is {Length:>0} wrong)return wrong;
        if(Period+TrainingMonths(p)>=Months-1)return "До финала не хватит времени";
        return f.Cash<TrainingCost(p,f)?"Не хватает средств":"";
    }
    // The own large model a light version learns from.
    Net Teacher(Firm f,NetPlan p)=>f.Nets.LastOrDefault(n=>n.Plan.Size>=2&&(n.Era==Era()||Labs&&Period-n.Made<=18)&&(n.Plan.Skills&p.Skills)==p.Skills);
    public bool Train(Firm f,NetPlan p,string name=null){
        if(TrainingBlock(f,p)!="")return false;
        int cost=TrainingCost(p,f),first=p.Size>=2?cost*3/10:cost;double luck=0;int forecast=0;
        if(p.Size>=2){
            var rng=new Random(unchecked(Seed*887+Firms.IndexOf(f)*7919+Period*131+p.Skills));
            double roll=rng.NextDouble();luck=roll<(Labs?Risk(f,p):.2)?-7:roll<.8?0:4;
            forecast=Math.Sign(luck);
            if(rng.NextDouble()>(Labs&&f.Lab.Knows(Topics.Transfer)?.97:.85))forecast=forecast==0?rng.Next(2)*2-1:0;
        }else if(p.Kind==1)luck=Teacher(f,p).Luck/2;
        f.Run=new(){Plan=p,Era=Era(),Luck=luck,Forecast=forecast,Paid=first,Rest=cost-first,Check=Period+1,Due=Period+TrainingMonths(p)};
        if(Labs){f.Run.Power=Predict(f,p).Power;f.Run.Name=NewName(f,p,name);}
        Book(f,-first,"Обучение · "+Niches.Sizes[p.Size].Name+" модель");
        Record(f,$"Обучение · {(Labs?f.Run.Name+", ":"")}{Niches.Sizes[p.Size].Name} модель, умений {Niches.Count(p.Skills)}",true);
        return true;
    }
    // A large model waits at its check. The remaining 70 % is paid only on a go.
    public bool Decide(Firm f,bool go){
        var r=f.Run;
        if(!Trading(f)||r==null||r.Rest==0||Period<r.Check||go&&f.Cash<r.Rest)return false;
        if(!go){f.Run=null;Record(f,"Обучение остановлено");return true;}
        Book(f,-r.Rest,"Обучение · вторая часть");r.Paid+=r.Rest;r.Rest=0;r.Due=Period+(Labs?Math.Max(2,TrainingMonths(r.Plan)-1):2);return true;
    }
    void FinishTraining(Firm f){
        if(f.Run is not {} r||r.Rest>0||Period<r.Due)return;
        if(Labs){Unveil(f,r);return;}
        f.Nets.Add(new(){Plan=r.Plan,Era=r.Era,Luck=r.Luck});f.Run=null;
        Record(f,$"Модель готова · {Niches.Sizes[r.Plan.Size].Name}, умений {Niches.Count(r.Plan.Skills)}",r.Plan.Size==2);
    }
    public bool Offer(Firm f,int niche,int net,int price){
        if(!Eras||!Trading(f)||niche<0||niche>=Niches.All.Length||net<0||net>=f.Nets.Count||Era()<Niches.All[niche].Era||
            (f.Nets[net].Plan.Skills&Niches.All[niche].Skills)==0||price<1||price>2*Niches.All[niche].Budget||f==Me&&Closed(niche))return false;
        var old=f.Listings.Find(l=>l.Niche==niche);
        if(old==null)f.Listings.Add(old=new(){Niche=niche});
        old.Net=net;old.Price=price;return true;
    }
    public bool Leave(Firm f,int niche){
        var old=f.Listings.Find(l=>l.Niche==niche);
        if(!Trading(f)||old==null)return false;
        PayNiche(f,old);f.Listings.Remove(old);return true;
    }
    void PayNiche(Firm f,NicheOffer l){
        l.Last=l.Bill;l.Bill=null;
        if(l.Last is not {} b)return;
        string name=Niches.All[l.Niche].Name;
        Book(f,b.Sales,"Продажи · "+name);Book(f,-b.Serving,"Серверы · "+name);Book(f,-b.Desk,"Отдел · "+name);
        f.Revenue+=b.Sales;
    }
    double Appeal(Firm f,Net net,int niche,int tone)=>Niches.Worth(Terms(niche),net.Plan,s=>Quality(net,s),f.Trust[niche],tone,Slowness(f,net));
    // Logit with an option to buy nothing. Price-sensitive niches switch for smaller differences.
    static double[] Split(double[] surplus,Niche n){
        double heat=.36/n.Price*n.Budget;
        var e=surplus.Select(x=>x<=-n.Budget?0:Math.Exp(x/heat)).ToArray();
        double total=e.Sum()+Math.Exp(.12*n.Budget/heat);
        return e.Select(x=>x/total).ToArray();
    }
    // Only part of the buyers reconsider each month. Trust makes the habit stronger.
    static double Moving(Niche n)=>.4-.05*n.Trust;
    void OpenNiches(){
        if(!Eras)return;
        for(int e=1;e<Niches.EraStart.Length;e++)if(Period==EraMonth(e)-2)
            Announce("Близится новая эпоха: "+Niches.EraNames[e].ToLower()+". Пора копить деньги на модель.");
        for(int e=1;e<Niches.EraStart.Length;e++)if(Period==EraMonth(e)+1)
            Announce($"Началась эпоха «{Niches.EraNames[e]}». Новые ниши: "+string.Join(", ",Niches.All.Where(n=>n.Era==e).Select(n=>n.Name.ToLower()))+".");
        var live=Firms.Where(f=>!f.Closed).ToArray();
        foreach(var f in live)FinishTraining(f);
        if(Me.Run is {Rest:>0} run&&Period==run.Check)Announce("Большая модель: готов прогноз. Решите, продолжать ли обучение.");
        for(int i=0;i<Niches.All.Length;i++){
            int size=NicheSize(i,Period);var n=Terms(i);
            var offers=live.SelectMany(f=>f.Listings.Where(l=>l.Niche==i).Select(l=>(Firm:f,Item:l))).ToArray();
            if(size>0&&offers.Length>0)for(int tone=0;tone<(n.Tone?3:1);tone++){
                var target=Split(offers.Select(o=>{
                    double worth=Appeal(o.Firm,o.Firm.Nets[o.Item.Net],i,tone);
                    return worth<=0?double.NegativeInfinity:worth-o.Item.Price;}).ToArray(),n);
                double moving=Moving(n);
                for(int k=0;k<offers.Length;k++)offers[k].Item.Share[tone]+=moving*(target[k]-offers[k].Item.Share[tone]);
            }
            foreach(var (f,l) in offers){
                int clients=(int)Enumerable.Range(0,3).Sum(t=>size*ToneShare(i,t)*l.Share[t]);
                l.Bill=new(Period,clients,clients*l.Price,(int)Math.Ceiling(clients*Serving(f,n,f.Nets[l.Net])),DeskCost(f,f.Listings.IndexOf(l)));
            }
            foreach(var f in live){
                var l=f.Listings.Find(x=>x.Niche==i);
                bool good=l!=null&&Niches.Bits(n.Skills).All(s=>(f.Nets[l.Net].Plan.Skills&s)!=0&&Quality(f.Nets[l.Net],s)>=n.Enough-8);
                // A famous laboratory is trusted before it sells anything.
                double known=Labs?.3+.003*f.Lab.Fame:.3;
                f.Trust[i]=l==null&&Labs&&f.Trust[i]<known?Math.Min(known,f.Trust[i]+.03):l==null?Math.Max(Math.Min(known,f.Trust[i]),f.Trust[i]-.02):!good?Math.Max(0,f.Trust[i]-.03):
                    f.Listings.Count<=2?Math.Min(1,f.Trust[i]+(Labs&&((f.Nets[l.Net].Plan.Recipe?.Polish??0)&32)!=0?.075:.05)):f.Trust[i]>.7?Math.Max(.7,f.Trust[i]-.03):Math.Min(.7,f.Trust[i]+.03);
            }
        }
    }
}
