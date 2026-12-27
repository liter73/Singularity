using System.Text.Json.Serialization;
namespace Singularity;

// What a player can do against others. Every way costs money, has an answer and leaves a trace.
public enum Strike{Poach,Distil,Push,Accuse}
// Until is the month when it ends or becomes known. To is the studio it is aimed at, Niche the field of an advance, Model the pupil that listens.
// Known: the other side knows about it. Settled: the secret lessons have had their effect. Minds: those who were won over are researchers.
public sealed record Deed(Strike Kind,int From,int To,int Month,int Until,int Niche=-1,string Pupil=null,string Model=null,int Count=0,bool Known=false,bool Settled=false,bool Minds=false,string Sped=null);
public sealed partial class Match {
    public List<Deed> Deeds {get;set;}=new();
    public int Accused {get;set;}=-1; // the studio that a complaint is being written about
    public int Drawn {get;set;} // the month of its first signature
    public List<int> Signed {get;set;}=new();
}
public sealed partial class Studio {
    public bool Loyal {get;set;} // people get more and stay
    public bool Guard {get;set;} // answers are watched for pupils of others
    public int Curbed {get;set;}=-1; // until this month the officials keep an eye on it
}
public sealed partial class World {
    public const double Lure=.2,Loose=.3,Loyalty=1.12,Watching=1.05;
    // Months that a model loses with its engineers and that it gains with new ones, what researchers tell about the settings, the reward next to the sales of the other studio.
    public const double Lag=1,Lead=.5,Hearsay=.33,Reward=.25;
    public const int Bounty=8,Rested=6,Siege=6,Bond=12;
    public bool Shield(Studio s,bool loyal,bool guard){if(Match==null||!Trading(s))return false;s.Loyal=loyal;s.Guard=guard;return true;}
    IEnumerable<Deed> Lately(Strike kind,int months)=>Match.Deeds.Where(d=>d.Kind==kind&&Month-d.Month<months);
    // Reasons that are the same for everything that is aimed at somebody.
    string Hostile(Studio s,Studio x,bool allowed)=>Match==null?"Это возможно только в сетевой партии":!Trading(s)?"Партия завершена":!allowed?"В этой партии так нельзя":x==null||x==s?"Выберите студию":x.Closed?"Студия закрыта":Mates(s,x)?"Вы в одной команде":
        Month<Match.Charter.Peace?$"Мирный срок до {In(Match.Charter.Peace)}":Truce(s,x) is {} p?$"У вас перемирие до {In(p.Until)}":s.Curbed>Month?$"Вас проверяют до {In(s.Curbed)}":"";
    static readonly string[] genitive={"января","февраля","марта","апреля","мая","июня","июля","августа","сентября","октября","ноября","декабря"};
    static string In(int month)=>genitive[month%12]+" "+Dates.Year(month);

    // Those who have been won over stay for a year, even if the studio would not hire so many by itself.
    (double Researchers,double Engineers) Bound(Studio s,double minds,double hands,bool poor){
        if(Match==null||poor)return (minds,hands);
        double Won(bool m)=>Lately(Strike.Poach,Bond).Where(d=>d.From==Id(s)&&d.Minds==m).Sum(d=>d.Count);
        return (Math.Max(minds,Math.Min(s.Crew.Researchers,minds+Won(true))),Math.Max(hands,Math.Min(s.Crew.Engineers,hands+Won(false))));
    }
    // A fifth of the researchers or of the engineers changes sides. Researchers bring a part of a secret along.
    static double Group(Studio x,bool minds)=>minds?x.Crew.Researchers:x.Crew.Engineers;
    // One model is held up only once and hurried only once, or a constant attack would replace the training. Count is what the one who pays may hope for: whether the people are kept is known only afterwards. Late and Early are months for the models of both studios.
    public (int Count,long Cost,double Late,double Early) PoachPlan(Studio s,Studio x,bool minds){
        int count=(int)Math.Max(1,Math.Round(Group(x,minds)*Lure));double own=Math.Max(1,Group(s,minds)*Lure);
        return (count,(long)(count*People.Wage(Month)*(minds?People.Senior:1)*Bounty+Reward*x.Sales()),minds||Handwork(x.Project)==null||Match.Deeds.Any(d=>d.Kind==Strike.Poach&&d.To==Id(x)&&d.Pupil==x.Project.Name)?0:Lag,minds||Handwork(s.Project) is not {} t||Match.Deeds.Any(d=>d.Kind==Strike.Poach&&d.From==Id(s)&&d.Sped==s.Project.Name)?0:Math.Min(Lead*Math.Min(1,count/own),.5*(1-t.Done)*t.Months));
    }
    // The next work on a model that is done by people and not by servers.
    static Stage Handwork(Project p)=>p?.Stages.Find(t=>t.Done<1&&t.Kind!=Phase.Read);
    // So many months in words, to the nearest half.
    public static string About(double months){double v=Math.Max(.5,Math.Round(months*2)/2);return v==.5?"полмесяца":v==1?"месяц":v%1==0?Span((int)v):$"{(int)v},5 месяца";}
    static void Shift(Stage t,double months){double left=(1-t.Done)*t.Months;t.Months*=(left+months)/left;}
    public string PoachBlock(Studio s,Studio x,bool minds)=>Hostile(s,x,Match?.Charter.Poach==true) is {Length:>0} no?no:!x.Human?"Соперники держат своих людей крепко":Group(x,minds)<5?"Там слишком мало людей":
        Lately(Strike.Poach,Rested).Where(d=>d.To==Id(x)).Select(d=>d.Month).DefaultIfEmpty(-1).Max() is >=0 and var last?$"Недавно у них уже переманивали, снова можно с {In(last+Rested)}":Lately(Strike.Poach,3).Any(d=>d.From==Id(s))?"Ваши вербовщики заняты, подождите месяц или два":
        PoachPlan(s,x,minds).Cost>s.Purse?"Не хватает денег":"";
    public bool Poach(Studio s,Studio x,bool minds){
        if(PoachBlock(s,x,minds)!="")return false;
        var (hoped,cost,late,early)=PoachPlan(s,x,minds);double part=x.Loyal?Loose:1;int count=(int)Math.Floor(hoped*part);Pay(s,-cost,Costs.People);string who=minds?"исследователи":"инженеры";
        if(minds){x.Crew.Researchers-=count;s.Crew.Researchers+=count;s.Crew.WantResearchers+=count;x.Crew.WantResearchers=Math.Max(0,x.Crew.WantResearchers-count);}
        else{x.Crew.Engineers-=count;s.Crew.Engineers+=count;s.Crew.WantEngineers+=count;x.Crew.WantEngineers=Math.Max(1,x.Crew.WantEngineers-count);}
        string told="",lost="";
        if(!minds&&count>0){
            if(late>0){Shift(Handwork(x.Project),late*part);lost=$" «{x.Project.Name}» выйдет позже примерно на {About(late*part)}.";}
            if(early>0){Shift(Handwork(s.Project),-early*part);told=$" «{s.Project.Name}» выйдет раньше примерно на {About(early*part)}.";}
        }
        if(minds&&count>0)for(int k=0;k<Knobs.Count;k++)s.Known[k]+=Hearsay*part*Math.Max(0,x.Known[k]-s.Known[k]);
        if(minds&&count>0&&x.Secrets.Where(c=>StudyBlock(s,Science.Get(c))==""&&s.Reached.GetValueOrDefault(c)<.5).OrderByDescending(c=>Science.Get(c).Cost).ThenBy(c=>c,StringComparer.Ordinal).FirstOrDefault() is {} code){s.Reached[code]=.5;told=$" Вместе с ними пришла половина секрета «{Science.Get(code).Name}».";}
        Match.Deeds.Add(new(Strike.Poach,Id(s),Id(x),Month,Month,Pupil:late>0&&count>0?x.Project.Name:null,Count:count,Known:true,Minds:minds,Sped:early>0&&count>0?s.Project.Name:null));
        Tell(s,count==0?$"{x.Name} удерживает своих людей: к вам никто не перешёл.":$"{x.Name} теряет людей, к вам перешли {who}: {count}.{told}",false);
        Tell(x,count==0?$"{s.Name} зовёт к себе ваших людей, но никто не ушёл.":$"{s.Name} переманивает ваших людей, ушли {who}: {count}.{lost}"+(x.Loyal?" Удержание сберегло остальных.":" Удержание в разделе «Игроки» сбережёт остальных."),false);
        return true;
    }

    // The new model of a studio learns from the answers of a closed model of another player.
    public const double Notice=.35,Watched=.8,Echo=.25;
    public long DistilCost(Studio s)=>s.Project?.Stages.Find(t=>t.Kind==Phase.Read) is {} t?Math.Max(50_000,(long)(.12*t.Work*RentPrice())):0;
    // Points for every ability: a quarter of what separates the two models.
    public double[] Overheard(Project p,Model m,double[] bend=null){var own=Minds(p,bend??Bends,1);return m.Minds.Select((v,i)=>Math.Round(Echo*Math.Max(0,v-own[i]))).ToArray();}
    public string DistilBlock(Studio s,Studio x,Model m)=>Hostile(s,x,Match?.Charter.Distil==true) is {Length:>0} no?no:!x.Human?"Соперники сразу узнают чужих учеников":m==null||!x.Models.Contains(m)||!m.Live||m.Home!=0||!m.Own?"Нужна облачная модель, которая сейчас продаётся":
        m.Open!=Licence.Closed?"Модель открыта, по ней можно учить и так":s.Project is not {Now:{} t} p||t.Kind>Phase.Lessons?"Нужна большая модель, которая ещё учится":Match.Deeds.Any(d=>d.Kind==Strike.Distil&&d.From==Id(s)&&d.Pupil==p.Name)?"Эта модель уже слушала чужие ответы":
        Lately(Strike.Distil,Rested).Any(d=>d.To==Id(x))?"Недавно их модель уже пробовали слушать, создатели настороже":Overheard(p,m).Sum()<=0?"Ваша модель уже знает всё, что знает эта":DistilCost(s)>s.Purse?"Не хватает денег":"";
    public bool Distil(Studio s,Studio x,Model m){
        if(DistilBlock(s,x,m)!="")return false;
        long cost=DistilCost(s);Pay(s,-cost,Costs.Pacts);Pay(x,cost,Costs.Pacts);
        Match.Deeds.Add(new(Strike.Distil,Id(s),Id(x),Month,Month+1,-1,s.Project.Name,m.Name));
        Tell(s,$"«{s.Project.Name}» задаёт вопросы модели «{m.Name}». Заметили вас или нет, станет ясно через месяц.",true);return true;
    }
    // Returns whether the owner of the answers has noticed.
    bool Overhear(Deed d){
        var s=Studios[d.From];var x=Studios[d.To];if(s.Closed||x.Closed)return false;
        if(Dice(s,d.Month*13+x.Name.Length)<(x.Guard?Watched:Notice)){
            long fine=2*Math.Max(50_000,(long)(.02*Math.Max(0,s.Cash)));s.Trust=Math.Max(0,s.Trust-.12);Pay(s,-fine,Costs.Pacts);Pay(x,fine,Costs.Pacts);
            Notes.Add(new(Month,"",$"{s.Name} тайно учит модель на ответах «{d.Model}», и это заметили. Доверие падает, штраф {Dates.Short(fine)} $.",false,Topic.Release));
            Tell(x,$"{s.Name} платит вам {Dates.Short(fine)} $ за тайные уроки у вашей «{d.Model}».",false);return true;
        }
        var m=x.Models.Find(m=>m.Name==d.Model);var p=s.Project;
        if(p?.Name!=d.Pupil||p.Now==null||m==null){Tell(s,"Уроки по чужим ответам опоздали: модель уже выучилась.",true);return false;}
        var more=Overheard(p,m);p.Lift=more.Select((v,i)=>v+(p.Lift==null?0:p.Lift[i])).ToArray();
        Tell(s,$"«{p.Name}» узнала из ответов «{m.Name}» много нового, и никто этого не заметил.",false);
        Tell(x,$"Кто-то необычно много расспрашивает вашу «{m.Name}». Защита ответов поможет это заметить.",false);return false;
    }

    // Half a year of advertising and help for the buyers of one niche. An advance of somebody else in the same place cancels it out.
    public const double Drive=.12;
    public long PushCost(int niche)=>(long)Math.Max(15_000,.06*Studios.Where(x=>!x.Closed).Sum(x=>x.Income(niche)));
    public IEnumerable<Deed> Advances(Studio s)=>Match==null?[]:Match.Deeds.Where(d=>d.Kind==Strike.Push&&d.From==Id(s)&&d.Until>Month);
    public string PushBlock(Studio s,int niche)=>Match==null?"Это возможно только в сетевой партии":!Trading(s)?"Партия завершена":!Match.Charter.Push?"В этой партии так нельзя":niche<0||niche>=Market.Niches.Length||Dawn(niche)>Month?"Ниша ещё не открылась":Month<Match.Charter.Peace?$"Мирный срок до {In(Match.Charter.Peace)}":
        s.Curbed>Month?$"Вас проверяют до {In(s.Curbed)}":s.Offers.All(o=>o.Niche!=niche)?"У вас нет модели для этой ниши":Advances(s).Any(d=>d.Niche==niche)?"Наступление уже идёт":Advances(s).Count()>=2?"Сразу можно вести два наступления":PushCost(niche)>s.Purse?"Не хватает денег":"";
    public bool Push(Studio s,int niche){
        if(PushBlock(s,niche)!="")return false;
        Match.Deeds.Add(new(Strike.Push,Id(s),-1,Month,Month+Siege,niche,Known:true));
        Notes.Add(new(Month,s.Name,$"{s.Name} начинает наступление в нише «{Market.Niches[niche].Name}».",true,Topic.Release));return true;
    }
    public bool Halt(Studio s,int niche){
        if(Match==null)return false;int at=Match.Deeds.FindIndex(d=>d.Kind==Strike.Push&&d.From==Id(s)&&d.Until>Month&&d.Niche==niche);if(at<0)return false;
        Match.Deeds[at]=Match.Deeds[at] with{Until=Month};return true;
    }
    // Dollars that an advance adds to the gain of every buyer.
    double Pressed(Studio s,int niche,int sort)=>Match!=null&&Match.Deeds.Any(d=>d.Kind==Strike.Push&&d.Niche==niche&&d.Until>=Month&&Studios[d.From]==s)?Drive*Market.Budget(niche,sort):0;

    // A studio that has run far ahead can be held back when most of the other players sign a complaint.
    public const double Runaway=1.55;
    public const int Inspection=12,Silence=24,Ink=3;
    public Studio Giant(){
        var top=Studios.Where(s=>!s.Closed).Select(s=>(Studio:s,Stake:Stake(s))).OrderByDescending(x=>x.Stake).Take(2).ToArray();
        return top.Length==2&&top[0].Stake>=Runaway*top[1].Stake&&Month>=12?top[0].Studio:null;
    }
    public long AccuseCost(Studio s)=>Math.Max(50_000,s.Sales()/2);
    Studio[] Voters(Studio x)=>Players.Where(s=>!s.Closed&&s!=x&&!Mates(s,x)).ToArray();
    public int Votes(Studio x)=>Voters(x).Length/2+1;
    public string AccuseBlock(Studio s,Studio x)=>Hostile(s,x,Match?.Charter.Accuse==true) is {Length:>0} no?no:Match.Accused!=Id(x)&&Giant()!=x?"Жалуются на того, кто ушёл вперёд хотя бы в полтора раза":Match.Accused>=0&&Match.Accused!=Id(x)?"Сейчас собирают подписи по другой жалобе":
        Match.Accused==Id(x)&&Match.Signed.Contains(Id(s))?"Вы уже подписали":x.Curbed>=0&&Month<x.Curbed-Inspection+Silence?$"Их уже проверяли, новая жалоба возможна с {In(x.Curbed-Inspection+Silence)}":AccuseCost(s)>s.Purse?"Не хватает денег на юристов":"";
    public bool Accuse(Studio s,Studio x){
        if(AccuseBlock(s,x)!="")return false;
        Pay(s,-AccuseCost(s),Costs.People);var m=Match;
        if(m.Accused!=Id(x)){m.Accused=Id(x);m.Drawn=Month;m.Signed.Clear();}
        m.Signed.Add(Id(s));m.Deeds.Add(new(Strike.Accuse,Id(s),Id(x),Month,Month,Known:true));
        if(m.Signed.Count<Votes(x)){Notes.Add(new(Month,"",$"{s.Name} жалуется на монополию: {x.Name}. Подписей {m.Signed.Count} из {Votes(x)}.",false,Topic.Release));return true;}
        x.Curbed=Month+Inspection;m.Accused=-1;m.Signed.Clear();
        foreach(var d in Advances(x).ToArray())Halt(x,d.Niche);
        Notes.Add(new(Month,"",$"Антимонопольная проверка: {x.Name} на год получает только половину новых серверов и облака и не может нападать.",false,Topic.Release));return true;
    }
    // In a match nobody sells answers for less than the servers cost, only to ruin somebody else. This is the price of a million words.
    public double LeastPrice(Model m)=>Match==null||m.Home>0?0:Math.Ceiling(m.Load/1000*RentPrice()*50)/100;
    double[] NoGift(Model m,double[] price){double least=LeastPrice(m);return price.Select((v,k)=>v>0&&k==(int)Way.Api?Math.Max(v,least):v>0&&k==(int)Way.Plan?Math.Max(v,least/2):v).ToArray();}
    void RunStrikes(){
        var m=Match;
        for(int i=0;i<m.Deeds.Count;i++){
            var d=m.Deeds[i];
            if(d.Kind==Strike.Distil&&!d.Settled&&d.Until<=Month)m.Deeds[i]=d with{Settled=true,Known=Overhear(d)};
            if(d.Kind==Strike.Push&&d.Until>=Month&&!Studios[d.From].Closed)Pay(Studios[d.From],-PushCost(d.Niche),Costs.Ads);
        }
        m.Deeds.RemoveAll(d=>Month-Math.Max(d.Month,d.Until)>Silence);
        if(m.Accused>=0&&(Month-m.Drawn>=Ink||Studios[m.Accused].Closed)){m.Accused=-1;m.Signed.Clear();}
    }
}
