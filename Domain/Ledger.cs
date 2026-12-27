using System.Text.Json.Serialization;
namespace Singularity;

// The books of one model: what was spent before its release, and what every month on sale has brought and taken.
public sealed class Book {
    public const int Power=0,People=1,Rights=2,Ads=3;
    public static readonly string[] Names={"Мощность","Инженеры","Оценщики и права","Реклама"};
    public double[] Spent {get;set;}=new double[4];
    // Month after month since the release.
    public List<double> Clients {get;set;}=new();
    public List<double> Income {get;set;}=new();
    public List<double> Costs {get;set;}=new(); // power for the answers and people who look after the clients
    // The day of the release: the place among the models of the same kind, how many of them there were, points to the best of them and its name.
    public int Place {get;set;}
    public int Rivals {get;set;}
    public double Edge {get;set;}
    public string Best {get;set;}
    public double Part {get;set;} // the best share of the money of its own buyers that it has had
    public int Reign {get;set;} // months as the strongest model of the world
    public int Podium {get;set;} // months among the three strongest
    public int Took {get;set;} // months from the first texts to the last check
    [JsonIgnore] public double Made=>Spent.Sum();
    [JsonIgnore] public double Earned=>Income.Sum()-Costs.Sum();
    [JsonIgnore] public double Profit=>Earned-Made;
    // The month in which the model has returned everything spent on it. Nothing means that it has not yet.
    [JsonIgnore] public int Back{get{double left=Made;for(int i=0;i<Income.Count;i++){left-=Income[i]-Costs[i];if(left<=0)return i+1;}return 0;}}
    // The same with a guess: the last months go on as they are.
    public double Payback(){
        if(Back>0)return Back;if(Income.Count==0)return double.PositiveInfinity;
        double month=Income.TakeLast(3).Average()-Costs.TakeLast(3).Average();return month<=0?double.PositiveInfinity:Income.Count-Profit/month;
    }
}
public sealed partial class Model {
    public Book Book {get;set;}=new();
    public int Trade {get;set;}=-1; // the test it got extra lessons for
    public double Glow {get;set;} // what the records of its studio add to its worth
    // The same model on paper: nothing that happens to it touches the real one.
    public Model Copy(){var m=(Model)MemberwiseClone();m.Scores=(double[])Scores.Clone();m.Price=(double[])Price.Clone();m.Barred=Barred.ToList();m.Book=new();m.Came=null;return m;}
}
// All models of one number. The large one opens a generation, the others live on it.
public sealed record Generation(string Family,int Gen,List<Model> Models){
    public Model Flagship=>Models.Find(m=>m.Kind==Origin.New)??Models[0];
    // The model that buyers judge the generation by: a mentor stays at home, and its best pupil speaks for it.
    public Model Front=>Flagship.Mentor?Models.Where(m=>m.Out>=0).MaxBy(m=>m.Book.Income.Sum())??Flagship:Flagship;
    public int From=>Models.Where(m=>m.Out>=0).Min(m=>m.Out);
    public double Made=>Models.Sum(m=>m.Book.Made);
    public double Income=>Models.Sum(m=>m.Book.Income.Sum());
    public double Costs=>Models.Sum(m=>m.Book.Costs.Sum());
    public double Profit=>Income-Costs-Made;
    // Money of the whole generation by month since its first release.
    public Book Sum(){
        var b=new Book();int from=From;
        foreach(var m in Models){
            for(int i=0;i<4;i++)b.Spent[i]+=m.Book.Spent[i];
            int off=Math.Max(0,m.Out-from);while(b.Income.Count<off+m.Book.Income.Count){b.Income.Add(0);b.Costs.Add(0);b.Clients.Add(0);}
            for(int i=0;i<m.Book.Income.Count;i++){b.Income[off+i]+=m.Book.Income[i];b.Costs[off+i]+=m.Book.Costs[i];b.Clients[off+i]+=m.Book.Clients[i];}
        }
        return b;
    }
}
// How good a release was: a number up to a hundred, a word for it and the four things it is made of.
public record Bar(string Name,int Value,string Why);
public record Grade(int Score,string Word,bool Early,Bar[] Bars);
// One way to earn more, in dollars a month.
public record Tip(string What,string How,double Gain){
    public int Skill {get;init;}=-1;
    public Tier? Place {get;init;}
    public bool Price {get;init;}
    public string Tool {get;init;}
}
public sealed partial class World {
    // A server works for three years, a building for ten.
    public const int Life=36,Walls=120;
    // Dollars that one PF of the studio costs in a month: electricity, halls and rent, and the price of servers and buildings spread over their years.
    public double UnitCost(Studio s){
        double lent=Lent(s)?s.Boost:0,pf=s.OwnPF()+s.Rented+s.LeasedPF()+lent;if(pf<=0)return RentPrice();
        double wear=0;foreach(var x in s.Sites){foreach(var b in x.Racks)if(Month-b.Since<Life)wear+=(double)b.Paid/Life;if(x.Kind==Plot.Own)wear+=(double)BuildCost(x.Land,x.MW,x.Cooling)/Walls;}
        return (PowerBill(s)+HallBill(s)+wear+(s.Rented+lent)*RentPrice()+LeaseBill(s))/pf;
    }
    // What is still to be paid for a training: power, people, raters. The road says when every stage comes: by then power is cheaper and people are dearer.
    public double[] Estimate(Studio s,IReadOnlyList<Stage> stages,double rights,double[] road,double from=0){
        double power=0,people=0,unit=UnitCost(s);
        for(int i=0;i<stages.Count;i++){
            int then=Month+(int)Math.Round(Math.Min(Far,from+road[i]*.5));double left=1-Math.Min(1,stages[i].Done);
            power+=left*stages[i].Work*unit*Math.Pow(Fair(then)/Fair(),.75);people+=left*stages[i].Labour*People.Wage(then);from+=road[i];
        }
        return [power,people,rights,0];
    }

    // The five tests that everybody looks at first.
    public static double Mark(Model m)=>m.Scores.Take(Skills.Written).Average();
    static double Mark(Model m,int trade)=>trade>=0?m.Scores[trade]:Mark(m);
    // Models of the rivals on the same shelf, the best one of every studio.
    public List<Model> Peers(Studio s,Model m)=>Studios.Where(x=>x!=s&&!x.Closed).Select(x=>x.Models.Where(y=>y.Live&&y.Home==m.Home&&(m.Home>0||m.Trade>=0||y.Tier==m.Tier)).MaxBy(y=>Mark(y,m.Trade))).Where(y=>y!=null).ToList();
    void Enroll(Studio s,Model m){
        var all=Peers(s,m);var best=all.MaxBy(x=>Mark(x,m.Trade));double mine=Mark(m,m.Trade);var b=m.Book;
        b.Rivals=all.Count;b.Best=best?.Name;b.Edge=best==null?0:Math.Round(mine-Mark(best,m.Trade));b.Place=1+all.Count(x=>Mark(x,m.Trade)>mine);
    }
    // Buyers that a model was made for.
    bool Aimed(Model m,int niche,int sort){
        var n=Market.Niches[niche];if(n.Home!=m.Home||Dawns[niche]>Month)return false;
        return m.Trade>=0?n.Needs[m.Trade]>=.3:Tiers.Of(m.Tier).Mix[sort]>=.2;
    }
    double Slice(Studio s,Model m){
        double mine=0,all=0;
        foreach(var x in Studios)if(!x.Closed)foreach(var o in x.Offers)if(o.Income>0&&Aimed(m,o.Niche,o.Sort)){all+=o.Income;if(x==s&&s.Models[o.Model]==m)mine+=o.Income;}
        return all<=0?0:mine/all;
    }
    // One more month in the books of every model on sale.
    void Enter(Studio s,Dictionary<Model,double> fees){
        double unit=UnitCost(s);
        foreach(var m in s.Models){
            double fee=fees.GetValueOrDefault(m);if(!m.Live&&fee<=0)continue;
            double clients=0,income=fee,costs=0;
            foreach(var o in s.Offers)if(s.Models[o.Model]==m){clients+=o.Clients;income+=o.Income-FeeOf(s,o);costs+=LoadOf(s,o)*unit+o.Income*(Support+(o.Way==Way.Deal?Market.Staff:0));}
            m.Book.Clients.Add(Digits4(clients));m.Book.Income.Add(Digits4(income));m.Book.Costs.Add(Digits4(costs));m.Book.Part=Math.Max(m.Book.Part,Slice(s,m));
        }
    }
    // Records of the world make a name for the whole studio: up to an eighth of the worth of all its models.
    public const double Crown=.12;
    public double Halo(Studio s){
        double have=0,all=0;
        for(int i=0;i<Skills.Count;i++){
            double mine=0,best=0;foreach(var x in Studios)if(!x.Closed)foreach(var m in x.Models)if(m.Live&&m.Own&&m.Scores[i]>0){if(x==s)mine=Math.Max(mine,m.Scores[i]);else best=Math.Max(best,m.Scores[i]);}
            if(mine<=0&&best<=0)continue;double weight=i<Skills.Written?1:.5;all+=weight;if(mine>best)have+=weight;
        }
        return all<=0?0:Crown*have/all;
    }
    void Shine(Studio s){double h=Halo(s);foreach(var m in s.Models)m.Glow=h;}
    void Rule(){
        var top=Studios.Where(s=>!s.Closed).SelectMany(s=>s.Models).Where(m=>m.Live&&m.Own&&m.Home==0).OrderByDescending(Mark).Take(3).ToArray();
        for(int i=0;i<top.Length;i++){top[i].Book.Podium++;if(i==0)top[i].Book.Reign++;}
    }

    public static readonly (int From,string Word)[] Words=[(78,"Прорыв"),(62,"Успех"),(45,"Неплохо"),(28,"Слабо"),(0,"Провал")];
    static string Word(double score)=>Words.First(w=>score>=w.From).Word;
    static int Cut(double v)=>(int)Math.Round(Math.Clamp(double.IsNaN(v)?0:v,0,100));
    static Bar Money(Book b){
        double months=b.Payback();string why=b.Back>0?$"Окупилась за {b.Back} мес.":b.Income.Count==0?"Продажи ещё не начались.":double.IsInfinity(months)?"Пока не возвращает того, что на неё потратили.":months>120?"Окупится нескоро.":$"Окупится примерно через {Math.Max(1,Math.Ceiling(months-b.Income.Count))} мес.";
        return new("Деньги",Cut(100*Math.Exp(-months/18)),why);
    }
    static Grade Total(bool early,params (Bar Bar,double Weight)[] parts){double all=parts.Sum(p=>p.Weight);int score=Cut(parts.Sum(p=>p.Bar.Value*p.Weight)/all);return new(score,Word(score),early,parts.Select(p=>p.Bar).ToArray());}
    public Grade Judge(Studio s,Model m){
        var b=m.Book;string at=m.Trade>=0?$" в тесте «{Skills.Names[m.Trade]}»":"";
        var force=new Bar("Сила",b.Rivals==0?85:Cut(60+.5*b.Edge),b.Rivals==0?"Соперников на этом месте ещё не было.":b.Place==1?$"В день выхода сильнее всех{at}: «{b.Best}» отстала на {b.Edge:F0} б.":$"В день выхода {b.Place}-е место из {b.Rivals+1}{at}, до «{b.Best}» не хватило {-b.Edge:F0} б.");
        var pull=new Bar("Спрос",Cut(50*b.Part*(1.5+b.Rivals)),b.Part<.005?"Своих покупателей пока не нашла.":$"Забирала до {b.Part:P0} денег своих покупателей.");
        double part=m.Hoped is {} h&&m.Came is {} c?h[1]<=0?1:c[1]/h[1]:-1;bool early=b.Income.Count<Check;
        var hope=new Bar("Ожидания",part<0?0:Cut(70*part),part>=0?$"Через {Check} мес. приносила {part:P0} от прогноза.":m.Hoped==null?"Что обещал прогноз, неизвестно.":"Прогноз проверится через три месяца после выхода.");
        return Total(early,(force,.3),(pull,.3),(Money(b),.25),(hope,part<0?1e-9:.15));
    }
    public List<Generation> Generations(Studio s)=>s.Made.Where(m=>!m.Fresh).GroupBy(m=>(m.Family,m.Gen)).Where(g=>g.Any(m=>m.Out>=0)).Select(g=>new Generation(g.Key.Family,g.Key.Gen,g.OrderBy(m=>m.Tier).ThenBy(m=>m.Out).ToList())).OrderBy(g=>g.From).ToList();
    // A generation is judged by its flagship, by its part of the whole market, by its money and by how many of its models really earn.
    public Grade Judge(Studio s,Generation g){
        var b=g.Sum();int from=g.From;double best=0;bool small=g.Flagship.Mentor;
        // Models of a mentor have only the buyers of devices.
        double Whole(int month)=>small?Studios.Sum(x=>x.Made.Where(m=>m.Home>0&&m.Out>=0&&month>=m.Out).Sum(m=>m.Book.Income.ElementAtOrDefault(month-m.Out))):Studios.Sum(x=>x.Pages.Find(p=>p.Month==month) is {} p?p.Income:0);
        for(int i=0;i<b.Income.Count;i++){double all=Whole(from+i);if(all>0)best=Math.Max(best,b.Income[i]/all);}
        int rivals=Studios.Count(x=>x!=s&&x.Made.Any(m=>m.Out>=0&&(!small||m.Home>0)));double[] parts=g.Models.Select(m=>m.Book.Income.Sum()).ToArray();double sum=parts.Sum(),even=sum<=0?0:1/parts.Sum(v=>v/sum*(v/sum));int earn=parts.Count(v=>v>.05*sum);
        var line=new Bar("Линейка",Cut(sum<=0?0:25+37*(Math.Min(even,3)-1)),sum<=0?"Модели ещё ничего не принесли.":earn<2?"Почти все деньги приносит одна модель.":$"Доход делят {earn switch{2=>"две модели",3=>"три модели",4=>"четыре модели",_=>earn+" моделей"}}.");
        return Total(b.Income.Count<Check,(Judge(s,g.Front).Bars[0],.25),(new("Спрос",Cut(50*best*(1+rivals)),best<.005?"Покупателей пока нет.":$"Забирала до {best:P0} {(small?"всех денег за модели на устройствах":"всего рынка")}."),.3),(Money(b),.3),(line,.15));
    }

    // Every sort of buyers in every open niche, once the habits have settled. Rivals and their prices stay as they are.
    double Steady(Studio s,IReadOnlyCollection<Model> mine,double[] rest,double unit){
        double sum=0;int n=Market.Sorts.Length;
        for(int i=0;i<Market.Niches.Length;i++)if(Dawns[i]<=Month)for(int k=0;k<n;k++){
            var picks=Picks(s,i,k,mine);if(picks.Count==0)continue;var parts=Split(picks.Select(p=>p.Gain).ToArray(),Heat(i,k));
            double pull=Math.Exp(picks.Max(p=>p.Gain)/Heat(i,k)),one=0;for(int j=0;j<parts.Length;j++)one+=parts[j]*(Earn(i,k,picks[j],unit)-picks[j].Pay*Support);sum+=Size(i,k,Month)*pull/(pull+rest[i*n+k])*one;
        }
        return sum;
    }
    double[] Rests(Studio s)=>Enumerable.Range(0,Market.Niches.Length*Market.Sorts.Length).Select(v=>v/Market.Sorts.Length is var i&&Dawns[i]<=Month?Rest(s,i,v%Market.Sorts.Length):0).ToArray();
    // The model as it would be: nobody has trained it yet.
    Model Sketch(Studio s,Design d,Origin kind,Tier tier,Model teacher=null){
        var bend=Guess(s);var n=Needs(s,d,bend,teacher);var minds=Minds(s,d,bend,1,null,teacher);
        return new(){Name="",Design=d,Kind=kind,Tier=tier,Minds=minds,Scores=Rules.Tests(d,minds),Load=n.Load,Speed=Rules.SpeedOf(d,n,Month),Glow=s.Models.Count>0?s.Models[^1].Glow:0};
    }
    // What would bring more money, the most useful first. Every line changes one thing and leaves the rest as it is.
    public List<Tip> Improve(Studio s,Model m,int most=8){
        var list=new List<Tip>();if(m==null||!m.Live||s.Closed)return list;
        double[] rest=Rests(s);double unit=UnitCost(s);var others=OnSale(s).Where(x=>x!=m).ToArray();bool[] open=m.Price.Select(v=>v>0).ToArray();
        double Whole(Model x,params Model[] more)=>Steady(s,[..others,x,..more],rest,unit);
        Model Changed(Action<Model> change){var x=m.Copy();change(x);if(m.Auto)x.Price=Prices(s,x,open,m);return x;}
        var same=Changed(_=>{});double now=Whole(same);
        void Say(double gain,string what,string how,Func<Tip,Tip> more=null){if(gain>Math.Max(500,now*.004)){var t=new Tip(what,how,gain);list.Add(more?.Invoke(t)??t);}}
        // Tests: as good as the best rival, or thirty points further ahead of it.
        var field=Studios.Where(x=>x!=s&&!x.Closed).SelectMany(x=>x.Models).Where(x=>x.Live&&x.Home==m.Home).ToArray();
        for(int i=0;i<Skills.Count;i++){
            int skill=i;if(!Market.Niches.Where((n,k)=>n.Home==m.Home&&Dawns[k]<=Month&&n.Needs[skill]>0).Any())continue;
            var best=field.Where(x=>x.Scores[skill]>0).MaxBy(x=>x.Scores[skill]);double top=best?.Scores[skill]??0,have=m.Scores[skill];
            if(have<=0){
                var a=Array.Find(Engineer.Abilities,a=>a.Skill==skill);double would=Math.Min(top>0?top:1e9,Mark(m)*.9);
                Say(Whole(Changed(x=>x.Scores[skill]=would))-now,$"Новое умение: {Skills.Names[skill].ToLower()}",s.Can(a.Knob,a.Level)?$"Включите в следующей модели «{Knobs.All[a.Knob].Name}: {Knobs.All[a.Knob].Levels[a.Level].Name.ToLower()}».":$"Сначала нужно исследование «{Science.Studies[Science.Gate(a.Knob,a.Level)].Name}».",t=>t with{Skill=skill});continue;
            }
            bool behind=top>have+10;double to=behind?top:have+30;
            Say(Whole(Changed(x=>x.Scores[skill]=to))-now,behind?$"{Skills.Names[skill]}: {have:F0} б., у «{best.Name}» {top:F0}":$"{Skills.Names[skill]}: ещё 30 баллов к {have:F0}",Lever(s,m,skill),t=>t with{Skill=skill});
        }
        if(m.Home==0){
            double fast=field.Where(x=>x.Tier==m.Tier).Select(x=>x.Speed).DefaultIfEmpty(0).Max();
            if(fast>m.Speed*1.1)Say(Whole(Changed(x=>x.Speed=fast))-now,$"Скорость: {m.Speed:F0} слов в секунду, у соперников до {fast:F0}",Lighter(s,m,true));
            Say(Whole(Changed(x=>x.Load*=.7))-now,"Ответы дешевле на треть",Lighter(s,m,false));
        }
        if(!m.Auto){var x=m.Copy();x.Price=Prices(s,x,open,m);Say(Whole(x)-now,"Цена","Инженер поставил бы другие цены. Верните ему выбор в «Моих моделях».",t=>t with{Price=true});}
        if(m.Barred.Count>0)Say(Whole(Changed(x=>x.Barred.Clear()))-now,"Выключенные инструменты: "+string.Join(", ",m.Barred.Take(3).Select(c=>Tools.Get(c).Name.ToLower())),"Включите их в «Инструментах», новой модели для этого не нужно.",t=>t with{Tool=m.Barred[0]});
        // The best tool that the build of the model does not allow.
        var closed=Tools.All.Where(t=>t.From<=Month&&m.Scores[t.Skill]>0&&Tools.Block(m.Design,t,Month)!="").Select(t=>(Tool:t,Gain:Whole(Changed(x=>{foreach(var (k,v) in t.Set)if(x.Design.Set[k]<v)x.Design=x.Design.With(k,v);if(x.Design.Set[Knobs.Context]<t.Memory)x.Design=x.Design.With(Knobs.Context,t.Memory);}))-now)).OrderByDescending(t=>t.Gain).FirstOrDefault();
        if(closed.Tool!=null)Say(closed.Gain,$"Инструмент «{closed.Tool.Name}»",Tools.Block(m.Design,closed.Tool,Month)+".",t=>t with{Tool=closed.Tool.Code});
        if(s.Trust<.85){double was=s.Trust;s.Trust=Math.Min(1,was+.2);double gain;try{gain=Whole(Changed(_=>{}))-now;}finally{s.Trust=was;}Say(gain,$"Доверие: {s.Trust:P0}","Оно растёт на 1 % в месяц, пока клиенты не ждут ответов. Громкий релиз с рекордом добавляет ещё.");}
        double served=Service(s.PF()*s.Serve,s.Busy);
        if(served<.99)Say(s.Offers.Where(o=>s.Models[o.Model]==m).Sum(o=>o.Income)*(1/Math.Max(.2,served)-1),"Клиенты ждут ответов",$"Не хватает {Dates.Short(s.Busy-s.PF()*s.Serve)} ПФ. Добавьте серверы или возьмите мощность на бирже.");
        // Buyers that this generation does not reach: a smaller model for them can be made of the large one, unless the next generation is almost ready.
        // A mentor is not on sale itself, so its pupils tell what is missing beside them.
        var head=m.Home==0?m:Bound(s,Mode.Devices)?s.Models.Find(x=>x.Mentor&&x.Own&&x.Family==m.Family&&x.Gen==m.Gen):null;
        if(head is {Own:true,Kind:Origin.New or Origin.Update}&&!(s.Project is {Kind:Origin.New} next&&next.Family==m.Family&&Road(s,next).Sum()<Ripe)){
            foreach(var t in Enum.GetValues<Tier>()){
                if(t==Tier.Flagship||s.Models.Any(x=>x.Family==m.Family&&x.Gen==m.Gen&&x.Tier==t&&!x.Off)||s.Side is {} p&&p.Family==m.Family&&p.Gen==m.Gen&&p.Tier==t)continue;
                if(!s.Has("distil")||!s.Can(Knobs.Home,Tiers.Of(t).Home)||Small(s,head,t) is not {} d||head.Mentor&&Tiers.Of(t).Home==0)continue;
                var x=Sketch(s,d,Origin.Student,t,head);x.Price=Prices(s,x,Usual(s,x.Home));
                Say(Whole(same,x)-now,$"В поколении нет места «{Tiers.Of(t).Name.ToLower()}»",$"Поручите второй команде: {Tiers.Of(t).About.Split('.')[0].ToLower()}.",y=>y with{Place=t});
            }
            if(m.Kind==Origin.New&&UpdateBlock(s,m) is "" or "Вторая команда занята"){
                var d=Refreshed(s,m);var x=m.Copy();x.Design=d;x.Scores=Rules.Tests(d,Sum(d,Guess(s),Math.Min(1,m.Done+.2),s.Craft.Points,Fresh,Origin.Update,0,null,null));x.Price=Prices(s,x,open,m);
                Say(Whole(x)-now,"Обновление этой модели","Вторая команда добавит свежие тексты и новые уроки, это намного быстрее нового поколения.");
            }
        }
        return list.OrderByDescending(t=>t.Gain).Take(most).ToList();
    }
    // The setting and the study that raise one test most while everything else stays as it is.
    string Lever(Studio s,Model m,int skill){
        var bend=Guess(s);double[] gift=s.Craft.Points;double Test(Design d,double[] more)=>Rules.Tests(d,Sum(d,bend,m.Done,more,m.Lift,m.Kind,0,null,null))[skill];
        double was=Test(m.Design,gift),old=Test(m.Design,m.Gift??gift),most=6;int knob=-1,level=0;
        for(int k=1;k<Knobs.Count;k++)if(k!=Knobs.Home)foreach(int v in s.Choices(k)){if(v==m.Design.Set[k])continue;var d=m.Design.With(k,v);if(Knobs.Sources.All(q=>d.Set[q]==0))continue;double up=Test(d,gift)-was;if(up>most){most=up;knob=k;level=v;}}
        Study study=null;double learned=6;
        foreach(var x in Science.Studies){if(x.Gain.Length==0||StudyBlock(s,x)!="")continue;var more=(double[])gift.Clone();foreach(var (trait,points) in x.Gain)more[trait]+=points;double up=Test(m.Design,more)-was;if(up>learned){learned=up;study=x;}}
        var words=new List<string>();
        if(was-old>=6)words.Add($"Открытия после её обучения уже дадут новой модели +{was-old:F0} б.");
        if(knob>=0)words.Add($"Настройка «{Knobs.All[knob].Name}: {Knobs.All[knob].Levels[level].Name.ToLower()}» добавит +{most:F0} б.");
        if(study!=null)words.Add($"Исследование «{study.Name}» добавит +{learned:F0} б.");
        return words.Count==0?"Поможет только модель большего размера.":string.Join(" ",words.Take(2));
    }
    // The setting that makes answers quicker or cheaper and costs the tests almost nothing.
    string Lighter(Studio s,Model m,bool speed){
        var bend=Guess(s);double Good(Design d)=>Rules.Tests(d,Sum(d,bend,m.Done,m.Gift,m.Lift,m.Kind,0,null,null)).Take(Skills.Written).Average();
        var was=Needs(s,m.Design,bend);double mark=Good(m.Design),most=.05;int knob=-1,level=0;
        for(int k=1;k<Knobs.Count;k++)if(k!=Knobs.Home)foreach(int v in s.Choices(k)){
            if(v==m.Design.Set[k])continue;var d=m.Design.With(k,v);if(Knobs.Sources.All(q=>d.Set[q]==0))continue;var n=Needs(s,d,bend);
            double gain=(speed?Rules.SpeedOf(d,n,Month)/Rules.SpeedOf(m.Design,was,Month)-1:1-n.Load/was.Load)-Math.Max(0,mark-Good(d))/60;if(gain>most){most=gain;knob=k;level=v;}
        }
        return knob<0?"Поможет модель поменьше: дообучите ученика.":$"Больше всего поможет «{Knobs.All[knob].Name}: {Knobs.All[knob].Levels[level].Name.ToLower()}».";
    }
}
