namespace Singularity;

// Where a model comes from: its own training, lessons of a larger model, extra lessons, another form of release or a fresh reading of the same model.
public enum Origin{New,Student,Tuned,Recast,Update}
public sealed partial class Model {
    public string Name {get;set;}
    public string Family {get;set;}
    public int Gen {get;set;}=1;
    public Design Design {get;set;}
    public int Made {get;set;}
    public double Done {get;set;}=1;
    public double[] Minds {get;set;} // abilities
    public double[] Scores {get;set;} // tests
    public double Load {get;set;} // PF that a thousand clients keep busy
    public double Speed {get;set;} // words in a second
    public Origin Kind {get;set;}
    public Tier Tier {get;set;}
    public string Parent {get;set;}
    public double[] Gift {get;set;} // points of the studies known at the start
    public double[] Lift {get;set;} // points of the parent and of extra lessons
    public int Tunes {get;set;}
    public int Scars {get;set;}
    public int Home=>Design.Set[Knobs.Home];
}
// A training goes through stages. Each of them needs power, people and time, and the scarcest of the three sets the pace.
public enum Phase{Prepare,Read,Lessons,Check}
public sealed class Stage {
    public Phase Kind {get;set;}
    public double Work {get;set;} // PF for a month
    public double Labour {get;set;} // engineers for a month
    public double Months {get;set;} // no faster than this
    public double Done {get;set;} // from nothing to one
    public double Rate(double power,double hands)=>Math.Min(1/Months,Math.Min(Work<=0?9:power/Work,Labour<=0?9:hands/Labour));
}
public sealed class Project {
    public static readonly string[] Names={"Подготовка данных","Обучение","Доводка","Проверка"};
    public static readonly string[] About={"Инженеры собирают и чистят тексты, пробуют устройство на малых копиях.","Модель читает тексты. Больше серверов ускоряют её только до предела: у большой модели он дальше.","Люди и задачи с проверкой учат модель отвечать.","Команда ищет ошибки и опасные ответы, прежде чем модель увидят покупатели."};
    public string Name {get;set;}
    public string Family {get;set;}
    public int Gen {get;set;}=1;
    public Design Design {get;set;}
    public List<Stage> Stages {get;set;}=new();
    public int Started {get;set;}
    public int Failures {get;set;}
    public Origin Kind {get;set;}
    public Tier Tier {get;set;}
    public string Parent {get;set;}
    public double[] Gift {get;set;}
    public double[] Lift {get;set;}
    public int Tunes {get;set;}
    public int Scars {get;set;}
    public double[] Fixes {get;set;}
    public string Owner {get;set;}
    public double Read {get;set;}=1; // how much of the planned reading is done or was done by the parent
    public double[] Price {get;set;} // how the finished model will be sold
    public bool Auto {get;set;}=true;
    public Licence Open {get;set;}
    public int Trade {get;set;}=-1;
    public Book Book {get;set;}=new(); // what the work has cost so far
    public List<string> Barred {get;set;}=new();
    public List<Follow> Line {get;set;}=new(); // models that the second team makes of this one
    public bool Mentor {get;set;} // nobody will buy it, it only teaches the smaller ones
    [System.Text.Json.Serialization.JsonIgnore] public bool Long=>Kind is Origin.New or Origin.Student or Origin.Update;
    [System.Text.Json.Serialization.JsonIgnore] public Stage Now=>Stages.Find(x=>x.Done<1-1e-9);
    // Part of the whole way, counted in months.
    public double Part()=>Stages.Sum(x=>x.Months*Math.Min(1,x.Done))/Math.Max(1e-9,Stages.Sum(x=>x.Months));
}
// A model that the second team makes of the large one: a smaller one for its place, one with extra lessons or an update.
public record Follow(Tier Tier,Origin Kind=Origin.Student,int Skill=0,string Base=null);
// Models of one name. People get used to it, and a good name sells the next generation.
public sealed class Family {
    public string Name {get;set;}
    public int Since {get;set;}
    public int Gen {get;set;}
    public double Repute {get;set;}
}
// A small copy of a model that measures one setting.
public sealed class Trial {
    public int Knob {get;set;}
    public double Need {get;set;}
    public double Done {get;set;}
}
public sealed partial class Studio {
    public List<Model> Models {get;set;}=new();
    public List<Family> Families {get;set;}=new();
    public Project Project {get;set;} // the main line: large models
    public Project Side {get;set;} // the second line: everything made of a finished model
    public List<Follow> Line {get;set;}=new(); // what the second line does next
    public bool Ship {get;set;}=true; // the second line releases its models itself
    public List<Trial> Trial {get;set;}=new();
    public double Skilled {get;set;} // billions of parameters its people have already trained elsewhere
    public double Boost {get;set;} // PF rented only for this training
    public int Rescue {get;set;} // what to do when a training falls apart
    // How well the studio knows the peak of every setting, from nothing to one.
    public double[] Known {get;set;}=new double[Knobs.Count];
    public Family Kin(string name)=>Families.Find(f=>f.Name==name);
}
public sealed partial class World {
    // Peaks of a campaign are hidden, a studio sees the part that it has measured.
    double[] bends;
    double[] Bends=>bends??=Enumerable.Range(0,Knobs.Count).Select(k=>new Random(unchecked(Seed*7919+k*104729+13)).NextDouble()*2-1).ToArray();
    public double[] Guess(Studio s)=>Bends.Select((b,k)=>b*s.Known[k]).ToArray();
    // The lowest and the highest place where the peak of a setting can still be.
    public (double Low,double High) Doubt(Studio s,int knob){double b=Bends[knob]*s.Known[knob],off=1-s.Known[knob];return (Math.Max(-1,b-off),Math.Min(1,b+off));}
    public double[] Truth(Model m,List<Part> parts=null)=>Sum(m.Design,Bends,m.Done,m.Gift,m.Lift,m.Kind,m.Scars,m.Fixes,parts);
    // The rules of the maker, then everything the studio adds to them.
    static double[] Sum(Design d,double[] bend,double done,double[] gift,double[] lift,Origin kind,int scars,double[] fixes,List<Part> parts){
        var t=Rules.Minds(d,bend,done,parts);
        void Add(double[] more,string why){
            if(more==null)return;
            for(int i=0;i<t.Length;i++)if(more[i]!=0){t[i]+=more[i];parts?.Add(new(i,why,more[i]));}
        }
        Add(gift,"Открытия исследователей");Add(lift,kind switch{Origin.Student=>"Уроки большой модели",Origin.Update=>"Свежие тексты",_=>"Дообучение"});
        if(scars>0)Add(Enumerable.Repeat(-(double)Scar*scars,t.Length).ToArray(),"След от срыва");
        if(fixes!=null){Add(fixes.Select(v=>Math.Max(0,v)).ToArray(),"Правки после выпуска");Add(fixes.Select(v=>Math.Min(0,v)).ToArray(),"Не хватило закрытых текстов и оценщиков");}
        return t;
    }
    public const int Scar=18;
    public double[] Minds(Studio s,Design d,double[] bend,double done=1,List<Part> parts=null,Model teacher=null)=>Sum(d,bend,done,s.Craft.Points,teacher==null?null:Lesson(teacher,d),Origin.Student,0,null,parts);
    public double[] Minds(Project p,double[] bend,double read,List<Part> parts=null)=>Sum(p.Design,bend,read,p.Gift,p.Lift,p.Kind,p.Scars,p.Fixes,parts);
    public double[] Scores(Studio s,Design d,double[] bend,double done=1,Model teacher=null)=>Rules.Tests(d,Minds(s,d,bend,done,null,teacher));
    public double[] Scores(Project p,double[] bend,double read)=>Rules.Tests(p.Design,Minds(p,bend,read));
    public Demand Needs(Studio s,Design d,double[] bend,Model teacher=null){
        var n=Rules.Needs(d,bend);var c=s.Craft;bool taught=teacher!=null;double leap=taught?0:Leap(s,d.Size),kin=taught?.6:Likeness(s,d);
        return n with{Memory=n.Memory*c.Memory,Work=n.Work*c.Work*(taught?.4:1)*(1+.8*leap),Drill=n.Drill*c.Work*(taught?.6:1),Load=n.Load*c.Load,Risk=n.Risk*c.Risk*(taught?.6:1)*(1-.3*kin)+12*leap,Texts=n.Texts*c.Texts*(taught?.5:1)};
    }
    // Good texts that a studio can find.
    public double Library(Studio s)=>Rules.Library(Month)*s.Craft.Library;
    // A pupil gets a part of what separates it from the teacher, ability by ability.
    double[] Lesson(Model teacher,Design d){
        var own=Rules.Minds(d,Bends);
        return teacher.Minds.Select((v,i)=>Math.Round(.42*Math.Max(0,v-own[i]))).ToArray();
    }

    // How much of the build is already familiar, from nothing to one. Familiar models are prepared faster and fall apart less often.
    public double Likeness(Studio s,Design d)=>s.Made.Where(m=>m.Kind==Origin.New).Select(m=>Likeness(m.Design,d)).DefaultIfEmpty(0).Max();
    static double Likeness(Design a,Design b){
        double sum=0;void Near(int knob,int reach,double weight){if(Math.Abs(a.Set[knob]-b.Set[knob])<=reach)sum+=weight;}
        Near(Knobs.Depth,2,.15);Near(Knobs.Attention,0,.2);Near(Knobs.Experts,1,.2);Near(Knobs.Words,1,.05);Near(Knobs.Fusion,0,.1);Near(Knobs.Optimizer,0,.1);Near(Knobs.Digits,0,.1);Near(Knobs.Images,0,.05);Near(Knobs.Video,0,.05);
        return sum;
    }
    // The way of a new model from the first texts to the last check.
    public List<Stage> Stages(Studio s,Origin kind,Design d,double[] bend,Model from=null){
        var set=d.Set;double rank=Rules.Rank(d.Size),team=Rules.Team(d.Size),kin=kind==Origin.New?Likeness(s,d):.8;var n=Needs(s,d,bend,kind==Origin.Student?from:null);var list=new List<Stage>();
        void Add(Phase step,double work,double months,double people)=>list.Add(new(){Kind=step,Work=work,Months=months,Labour=team*people*months});
        // Every sense, every kind of lessons and every rule has to be taught and then checked, so models get slower to make year after year.
        double lessons=.6+.17*(set[Knobs.Raters]+set[Knobs.Tasks]+set[Knobs.Thinking]),check=.85*rank+.04*rank*set[Knobs.Care]+.2*(set[Knobs.Images]+set[Knobs.Voice]+set[Knobs.Video])+.35*set[Knobs.Act];
        switch(kind){
            case Origin.New:Add(Phase.Prepare,.02*n.Work,(.1+1.55*rank)*(1-.3*kin)*(1+.5*Leap(s,d.Size)),.7);Add(Phase.Read,n.Work,Rules.Reading(d.Size),.3);Add(Phase.Lessons,n.Drill,lessons,.7);Add(Phase.Check,.01*n.Work,check,.5);break;
            // A pupil learns from the notes of its teacher.
            case Origin.Student:Add(Phase.Prepare,0,.3,.4);Add(Phase.Read,n.Work,.17*Rules.Reading(d.Size),.3);Add(Phase.Lessons,n.Drill,.25*lessons,.6);Add(Phase.Check,0,.2*check,.5);break;
            case Origin.Update:Add(Phase.Read,.35*n.Work,.3*Rules.Reading(d.Size),.3);Add(Phase.Lessons,n.Drill,.6*lessons,.7);Add(Phase.Check,0,.4*check,.5);break;
            case Origin.Tuned:Add(Phase.Lessons,TuneWork(s,from),1.4,.6);Add(Phase.Check,0,.6,.5);break;
            default:Add(Phase.Check,RecastWork(from),1,.4);break;
        }
        return list;
    }
    // Months that every stage takes with this power and these people.
    public static double[] Span(IEnumerable<Stage> stages,double power,double hands)=>stages.Select(x=>x.Done>=1?0:x.Rate(power,hands) is var r&&r>0?(1-x.Done)/r:double.PositiveInfinity).ToArray();

    // What a line of work gets while both teams are busy: the main one goes first.
    public (double Power,double Hands) Team(Studio s,Project p){
        double power=s.PF()*Share(s)+(s.Project==null||p==s.Project||Lent(s)?s.Boost:0),hands=s.Crew.Engineers;
        if(s.Project?.Now is not {} a||s.Side?.Now is not {} b)return (power,hands);
        double first=Math.Min(Math.Max(power*.75,power-b.Work/b.Months),a.Work/a.Months),crew=Math.Min(Math.Max(hands*.7,hands-b.Labour/b.Months),a.Labour/a.Months);
        return p==s.Side?(power-first,hands-crew):(Math.Max(power*.75,power-b.Work/b.Months),Math.Max(hands*.7,hands-b.Labour/b.Months));
    }
    public double[] Ahead(Studio s,Project p){var (power,hands)=Team(s,p);return Span(p.Stages,power,hands);}
    // The same when the power grows the way the rules of the studio plan it: a late stage finds more servers than an early one, and more people if the studio is hiring.
    public double[] Road(Studio s,Project p){var (power,hands)=Team(s,p);return Road(s,p.Stages,power,hands);}
    public double[] Road(Studio s,IReadOnlyList<Stage> stages,double power,double hands,double from=0){
        var road=new double[stages.Count];double want=s.Human&&s.Crew.Auto?Advice(s).Engineers:s.Crew.WantEngineers;
        for(int i=0;i<road.Length;i++){var x=stages[i];if(x.Done>=1)continue;double then=Math.Min(Far,from+x.Months*(1-x.Done)*.5);road[i]=Span([x],power*Grown(s,then),hands*Hired(s,want,then))[0];from+=road[i];}
        return road;
    }
    // A small team grows by a couple of people in a month, a large one by a tenth.
    static double Hired(Studio s,double want,double months){
        double have=Math.Max(1,s.Crew.Engineers),slow=Math.Min(months,Math.Max(0,People.Least/People.Grow-have)/People.Least);
        return Math.Clamp(want/have,1,(1+People.Least*slow/have)*Math.Pow(1+People.Grow,months-slow));
    }
    // Power and memory of the next training: a part of the pool and the cloud rented for it.
    public double Force(Studio s)=>s.PF()*Share(s)+s.Boost;
    public double Room(Studio s)=>TB(s)+s.Boost*Density(Month);
    // The largest size a studio has already managed. A step far beyond it costs more and falls apart more often.
    public const double Stride=4.5;
    public double Tried(Studio s)=>Math.Max(Math.Max(1,s.Skilled),s.Made.Where(m=>m.Kind==Origin.New).Select(m=>m.Design.Size).DefaultIfEmpty(0).Max());
    public double Leap(Studio s,double size)=>Math.Max(0,Math.Log2(size/(Stride*Tried(s))));
    static int Largest(Func<int,bool> fits){
        if(!fits(0))return -1;
        int low=0,high=Knobs.SizeSteps;
        while(low<high){int mid=(low+high+1)/2;if(fits(mid))low=mid;else high=mid-1;}
        return low;
    }
    // Levels of size that fit into memory, are read in time, have enough texts and fit the device. -1 when even the smallest does not.
    public (int Memory,int Time,int Texts,int Device) Limits(Studio s,Design d,double months,Model teacher=null){
        double tb=Room(s),have=Force(s)*months,books=Library(s),room=Rules.DeviceRoom(d.Set[Knobs.Home],Month);var flat=Guess(s);
        Demand At(int i)=>Needs(s,d.With(Knobs.Size,i),flat,teacher);
        return (Largest(i=>At(i).Memory<=tb),Largest(i=>At(i).Work<=have),Largest(i=>At(i).Texts<=books),Largest(i=>At(i).Device<=room));
    }
    // The same limits for one size, without the time.
    public bool Fits(Studio s,Design d,Demand n)=>n.Memory<=Room(s)&&n.Texts<=Library(s)&&n.Device<=Rules.DeviceRoom(d.Set[Knobs.Home],Month);
    // A pupil is at most half as large as its teacher.
    public static int Below(Model teacher)=>teacher==null?Knobs.SizeSteps:Math.Max(0,(int)Math.Floor(Knobs.SizeSteps*Math.Log(teacher.Design.Size/2/Rules.Smallest)/Math.Log(Rules.Largest/Rules.Smallest)+1e-9));
    public int LargestSize(Studio s,Design d,double months,Model teacher=null){var l=Limits(s,d,months,teacher);return Math.Min(Below(teacher),Math.Min(Math.Min(l.Memory,l.Time),Math.Min(l.Texts,l.Device)));}
    public string TrainBlock(Studio s,Design d,Model teacher=null){
        if(!Trading(s))return "Партия завершена";
        if(d?.Set?.Length!=Knobs.Count||d.Set.Where((v,k)=>v<0||v>=Knobs.All[k].Levels.Length).Any()||Knobs.Sources.All(k=>d.Set[k]==0))return "Проверьте настройки";
        int early=Array.FindIndex(d.Set.Select((v,k)=>s.Can(k,v)).ToArray(),can=>!can);
        if(early>=0)return $"{Knobs.All[early].Name}: сначала нужно исследование «{Science.Studies[Science.Gate(early,d.Set[early])].Name}»";
        if(teacher!=null&&!s.Has("distil"))return $"Учитель: сначала нужно исследование «{Science.Get("distil").Name}»";
        if(teacher!=null&&!Teaches(s,teacher))return "Лицензия не разрешает учить по этой модели";
        if(teacher!=null&&d.Set[Knobs.Size]>Below(teacher))return "Ученик должен быть хотя бы вдвое меньше учителя";
        if((teacher==null?s.Project:s.Side)!=null)return teacher==null?"Главная команда занята":"Вторая команда занята";
        var n=Needs(s,d,Guess(s),teacher);
        return n.Memory>Room(s)?"Не помещается в видеопамять":n.Texts>Library(s)?"В мире не хватит текстов":n.Device>Rules.DeviceRoom(d.Set[Knobs.Home],Month)?"Не помещается в устройство":
            Force(s)<=0?"Нет мощности для обучения":(long)n.Money>s.Purse?"Не хватает денег на людей и права":"";
    }
    void Begin(Studio s,Project p,bool side,double rights=0){
        p.Book.Spent[Book.Rights]+=rights;
        if(side)s.Side=p;else s.Project=p;
        p.Mentor=Bound(s,Mode.Devices)&&p.Design.Set[Knobs.Home]==0;
        p.Price??=Usual(s,p.Design.Set[Knobs.Home]).Select(on=>on&&!p.Mentor?1.0:0).ToArray();
    }
    // Ways to sell that suit most models of this kind.
    public static bool[] Usual(Studio s,int home)=>home>0?[false,false,false,true]:[true,true,s.Trust>=.4,false];

    // Names inside a family: the number of the generation, then the role.
    static readonly string[] trades={"Факты","Перо","Чат","Код","Логика","Взгляд","Архив","Кисть","Голос","Кадр","Агент"};
    public static string Label(string family,int gen,string word="",Origin kind=Origin.New,int skill=0)=>
        family+(gen>1||kind==Origin.Update?" "+gen:"")+(kind==Origin.Update?".5":"")+(word==""?"":" "+word)+(kind==Origin.Tuned?" "+trades[skill]:"");
    // One name for one model: the second update of a generation is 2.6 and so on.
    static string Free(Studio s,string name){
        bool Taken(string x)=>s.Models.Any(m=>m.Name==x)||s.Project?.Name==x||s.Side?.Name==x;
        if(!Taken(name))return name;for(int i=2;;i++)if(!Taken($"{name} v{i}"))return $"{name} v{i}";
    }
    public static string FamilyBlock(string name)=>string.IsNullOrWhiteSpace(name)?"Введите имя семейства":name.Trim().Length>16?"Не длиннее 16 букв":"";
    // Some studios had made models before the campaign began.
    public int NextGen(Studio s,string family)=>s.Project is {Kind:Origin.New} now&&now.Family==family?now.Gen+1:s.Kin(family) is {} k?k.Gen+1:Bot.Of(s) is {} p&&p.Brand==family?p.First:1;
    // A large model of its own. It opens the next generation of the family.
    public bool Start(Studio s,Design d,string family,Model teacher=null,List<Follow> line=null){
        if(TrainBlock(s,d,teacher)!=""||FamilyBlock(family)!="")return false;
        family=family.Trim();var n=Needs(s,d,Guess(s),teacher);Pay(s,-(long)n.Money,Costs.People);
        if(teacher!=null){
            string kinship=teacher.Own?teacher.Family:family;int age=teacher.Own?teacher.Gen:Math.Max(1,s.Kin(family)?.Gen??1);var tier=TierOf(d,teacher);
            Begin(s,new(){Design=d,Family=kinship,Gen=age,Tier=tier,Name=Free(s,Label(kinship,age,Tiers.Word(s.Name,tier))),Stages=Stages(s,Origin.Student,d,Bends,teacher),Started=Month,Kind=Origin.Student,Parent=teacher.Name,Gift=(double[])s.Craft.Points.Clone(),Lift=Lesson(teacher,d)},true,n.Money);return true;
        }
        int gen=NextGen(s,family);
        Begin(s,new(){Design=d,Family=family,Gen=gen,Name=Free(s,Label(family,gen,Tiers.Word(s.Name,Tier.Flagship))),Stages=Stages(s,Origin.New,d,Bends),Started=Month,Kind=Origin.New,Gift=(double[])s.Craft.Points.Clone(),Line=line??new()},false,n.Money);return true;
    }
    // The place in the generation follows from the size and from the place of work.
    public static Tier TierOf(Design d,Model teacher)=>d.Set[Knobs.Home]>0?Tiers.At(d.Set[Knobs.Home]):d.Size<teacher.Design.Size/15?Tier.Small:Tier.Middle;
    // Extra lessons for one trade: the abilities it needs grow, the others fade a little. Every next lesson of the same model gives less.
    public double[] Lessons(Model m,int skill){
        double gain=58*Math.Pow(.55,m.Tunes);var asks=Rules.Asks[skill];double top=asks.Max(a=>a.Part);
        return Enumerable.Range(0,Traits.Count).Select(i=>(m.Lift==null?0:m.Lift[i])+(asks.FirstOrDefault(a=>a.Trait==i&&a.Part>0) is {Part:>0} a?Math.Round(gain*(.5+.5*a.Part/top)):-Math.Round(gain*.12))).ToArray();
    }
    public double[] Tuned(Model m,int skill)=>Rules.Tests(m.Design,Sum(m.Design,Bends,m.Done,m.Gift,Lessons(m,skill),m.Kind,m.Scars,m.Fixes,null));
    public double TuneWork(Studio s,Model m)=>.02+.12*Rules.Needs(m.Design,Bends).Work*s.Craft.Work*s.Craft.Tune;
    // What the second team begins now has to come out while somebody can still buy it.
    const string Tardy="Не успеет выйти до конца партии";
    bool Late(Studio s,Model from,Origin kind)=>Span(Stages(s,kind,from.Design,Bends,from),1e12,1e12).Sum()>Left-1;
    public string TuneBlock(Studio s,Model m,int skill)=>!Trading(s)?"Партия завершена":Late(s,m,Origin.Tuned)?Tardy:m.Scores[skill]<=0?"Модель этого не умеет":m.Tunes>=3?"Эту модель уже не дообучить":s.Side!=null?"Вторая команда занята":"";
    Project From(Studio s,Model m,Origin kind,Design d,string name)=>new(){Price=m.Price.Any(v=>v>0)&&m.Home==d.Set[Knobs.Home]?(double[])m.Price.Clone():null,Barred=m.Barred.ToList(),Design=d,Family=m.Family,Gen=m.Gen,Name=Free(s,name),Stages=Stages(s,kind,d,Bends,m),Started=Month,Kind=kind,Tier=m.Tier,
        Parent=m.Own?m.Name:m.Parent,Owner=m.Owner,Fixes=m.Fixes,Read=m.Done,Scars=m.Scars,Tunes=m.Tunes,Trade=m.Trade,Gift=m.Gift,Lift=m.Lift};
    public bool Tune(Studio s,Model m,int skill){
        if(TuneBlock(s,m,skill)!="")return false;
        var p=From(s,m,Origin.Tuned,m.Design,Label(m.Family,m.Gen,m.Tier==Tier.Flagship?"":Tiers.Word(s.Name,m.Tier),Origin.Tuned,skill));p.Tunes++;p.Trade=skill;p.Lift=Lessons(m,skill);Begin(s,p,true);return true;
    }
    // The same model in another form: compression, a helper for speed, another place of work.
    public Design Recut(Model m,int squeeze,int draft,int home)=>m.Design.With(Knobs.Squeeze,squeeze).With(Knobs.Draft,draft).With(Knobs.Home,home);
    public double RecastWork(Model m)=>.02+.015*Rules.Needs(m.Design,Bends).Work;
    public string RecastBlock(Studio s,Model m,Design d){
        if(!Trading(s))return "Партия завершена";
        if(d.Same(m.Design))return "Выберите другую форму";
        foreach(int k in new[]{Knobs.Squeeze,Knobs.Draft,Knobs.Home})if(!s.Can(k,d.Set[k]))return $"Сначала нужно исследование «{Science.Studies[Science.Gate(k,d.Set[k])].Name}»";
        return Rules.Needs(d,Bends).Device>Rules.DeviceRoom(d.Set[Knobs.Home],Month)?"Не помещается в устройство":s.Side!=null?"Вторая команда занята":"";
    }
    public bool Recast(Studio s,Model m,Design d,string name){
        if(RecastBlock(s,m,d)!="")return false;
        Begin(s,From(s,m,Origin.Recast,d,name),true);return true;
    }
    public double[] Recasted(Model m,Design d)=>Rules.Tests(d,Sum(d,Bends,m.Done,m.Gift,m.Lift,m.Kind,m.Scars,m.Fixes,null));
    // The same model reads fresh texts and gets the lessons that the studio knows by now.
    public const int Ripe=8;
    static readonly double[] Fresh=[24,12,10,14,12,10,12,10,12,14,16];
    public string UpdateBlock(Studio s,Model m)=>!Trading(s)?"Партия завершена":!m.Own?"Чужую модель можно только дообучить":m.Kind!=Origin.New?"Обновляют только главную модель поколения":Late(s,m,Origin.Update)?Tardy:s.Models.Any(x=>x.Kind==Origin.Update&&x.Family==m.Family&&x.Gen==m.Gen)?"Это поколение уже обновляли":Month-m.Made<Ripe?$"Нового пока мало, обновить можно через {Ripe-Month+m.Made} мес.":s.Side!=null?"Вторая команда занята":"";
    public Design Refreshed(Studio s,Model m){
        var bend=Guess(s);var best=m.Design;double Mark(Design d)=>Rules.Tests(d,Sum(d,bend,Math.Min(1,m.Done+.2),s.Craft.Points,Fresh,Origin.Update,0,null,null)).Where(v=>v>0).Average();double top=Mark(best);
        foreach(int k in new[]{Knobs.Raters,Knobs.Method,Knobs.Tasks,Knobs.Thinking,Knobs.Care,Knobs.Context,Knobs.Raters,Knobs.Tasks})foreach(int v in s.Choices(k)){
            if(k==Knobs.Context&&v>best.Set[k]+2)continue;var x=best.With(k,v);double mark=Mark(x);if(mark>top+1e-9){top=mark;best=x;}}
        return best;
    }
    public bool Update(Studio s,Model m){
        if(UpdateBlock(s,m)!="")return false;
        var p=From(s,m,Origin.Update,Refreshed(s,m),Label(m.Family,m.Gen,Tiers.Word(s.Name,m.Tier),Origin.Update));p.Gift=(double[])s.Craft.Points.Clone();p.Lift=Fresh;p.Scars=0;p.Read=Math.Min(1,m.Done+.2);Begin(s,p,true);return true;
    }

    // Stopping the reading early gives a weaker model sooner: lessons and the check start at once.
    public bool Hurryup(Studio s,Project p){
        if(p==null||p.Now is not {Kind:Phase.Read} t||t.Done<.2-1e-9)return false;
        if(p.Kind!=Origin.Update)p.Read=t.Done;t.Done=1;return true;
    }
    // The model as it would be if the work ended today. The second team learns from it before the last check.
    public Model Draft(Studio s,Project p){
        var n=Needs(s,p.Design,Bends);var minds=Minds(p,Bends,p.Read).Select(v=>Math.Round(v)).ToArray();
        return new(){Name=p.Name,Family=p.Family,Gen=p.Gen,Design=p.Design,Made=Month,Done=p.Read,Minds=minds,Scores=Rules.Tests(p.Design,minds),Load=n.Load,Speed=Rules.SpeedOf(p.Design,n,Month),Kind=p.Kind,Tier=p.Tier,Parent=p.Parent,Gift=p.Gift,Lift=p.Lift,Tunes=p.Tunes,Scars=p.Scars,Owner=p.Owner,Fixes=p.Fixes,Price=p.Price,Auto=p.Auto,Wish=p.Open,Barred=p.Barred,Repute=s.Kin(p.Family)?.Repute??0,Book=p.Book,Trade=p.Trade,Off=p.Mentor};
    }
    // A finished model teaches a little about every setting.
    void Finish(Studio s,Project p){
        bool side=s.Side==p;var m=Draft(s,p);m.Book.Took=Month-p.Started;
        if(m.Auto)m.Price=Prices(s,m,m.Price.Select(v=>v>0).ToArray());
        s.Models.Add(m);
        if(p.Long)for(int k=0;k<Knobs.Count;k++)s.Known[k]+=(p.Kind==Origin.New?.1:.03)*p.Read*(1-s.Known[k]);
        if(side)s.Side=null;else{
            s.Project=null;s.Boost=0;var kin=s.Kin(p.Family);if(kin==null)s.Families.Add(kin=new(){Name=p.Family,Since=Month});kin.Gen=Math.Max(kin.Gen,p.Gen);
            s.Line.RemoveAll(f=>s.Models.Find(x=>x.Name==f.Base) is {} old&&old.Family==p.Family);
            s.Line.AddRange(p.Line.Select(f=>f with{Base=p.Name}));
        }
        bool ship=side&&s.Ship&&s.Human&&!m.Mentor&&!Waits(s,m);
        if(!ship)Tell(s,m.Mentor?$"Учитель «{p.Name}» готов. Маленькие модели теперь можно делать из него.":side&&Waits(s,m)?$"Модель «{p.Name}» готова и ждёт флагмана.":$"Модель «{p.Name}» готова к выпуску.",side&&Waits(s,m),Topic.Model);
        if(ship)Launch(s,m,0,Array.IndexOf(m.Scores,m.Scores.Max()));
    }
    void RunTraining(Studio s){
        double power=s.PF()*s.Train+(Lent(s)?s.Boost:0),hands=s.Crew.Engineers;var main=s.Project;var side=s.Side;
        double Ask(Project p)=>p?.Now is {} t?t.Work/t.Months:0;
        double first=main==null?0:side==null?power:Math.Max(power*.75,power-Ask(side)),crew=main==null?0:side==null?hands:Math.Max(hands*.7,hands-(side.Now is {} q?q.Labour/q.Months:0));
        double used=main==null?0:Advance(s,main,first,crew);
        if(side!=null)Advance(s,side,Math.Max(0,power-used),hands-Math.Min(crew,main?.Now is {} r?r.Labour/r.Months:0));
        if(s.Side==null)Continue(s);
    }
    // One month of work. A stage that ends early leaves the rest of the month to the next one.
    double Advance(Studio s,Project p,double power,double hands){
        double left=1,used=0,unit=UnitCost(s);
        while(left>1e-6&&p.Now is {} t){
            // Without enough memory the reading waits.
            if(t.Kind==Phase.Read&&Needs(s,p.Design,Bends).Memory>Room(s))return used;
            double rate=t.Rate(power,hands);if(rate<=0)return used;
            double time=Math.Min(left,(1-t.Done)/rate);t.Done=Math.Min(1,t.Done+rate*time);used+=rate*time*t.Work;left-=time;
            p.Book.Spent[Book.Power]+=Math.Round(rate*time*t.Work*unit);p.Book.Spent[Book.People]+=Math.Round(rate*time*t.Labour*People.Wage(Month));
            if(t.Kind==Phase.Read&&t.Done<1-1e-9&&p.Long&&new Random(unchecked(Seed*31+Month*1009+Luck(s)*17+(int)p.Kind)).NextDouble()*100<Needs(s,p.Design,Bends).Risk*(p.Kind==Origin.Student?.6:1)){
                p.Failures++;Recover(s,p,s.Rescue);
                if(s.Human)Tell(s,$"Обучение «{p.Name}» сорвалось. "+(s.Rescue switch{0=>"Оно продолжается с запасной копии.",1=>"Оно продолжается с копии в более спокойном темпе.",_=>"Модель учится дальше, но станет слабее во всём."}),true,Topic.Model);
                break;
            }
        }
        if(p.Now==null)Finish(s,p);
        return used;
    }
    // The studio chooses in advance. Ways out of a setback: back to the backup, back with calmer steps, or on with a damaged model.
    public bool Recover(Studio s,Project p,int way){
        if(p?.Now is not {Kind:Phase.Read} t||way is <0 or >2)return false;
        if(way==2){p.Scars++;return true;}
        if(way==1){var calm=p.Design.With(Knobs.Pace,Math.Max(0,p.Design.Set[Knobs.Pace]-2));t.Work*=Rules.Needs(calm,Bends).Work/Rules.Needs(p.Design,Bends).Work;p.Design=calm;}
        t.Done*=1-Rules.Setback(p.Design);return true;
    }

    // A generation begins with its large model: the smaller ones wait for it and come out together with it. Nobody waits for a mentor.
    public static bool Waits(Studio s,Model m)=>m.Kind!=Origin.New&&m.Own&&(s.Project is {Kind:Origin.New,Mentor:false} p&&p.Family==m.Family&&p.Gen==m.Gen||s.Models.Any(x=>x.Kind==Origin.New&&x.Fresh&&x.Family==m.Family&&x.Gen==m.Gen));
    // The second team takes the next model of the line. A small model gets its design from the engineer.
    void Continue(Studio s){
        if(!Trading(s))return;
        // As soon as the large model has read its texts, the smaller ones can be made of it.
        if(Copied(s) is {} p){
            var draft=Draft(s,p);
            foreach(var next in p.Line.Where(f=>f.Kind==Origin.Student).ToArray())if(Make(s,draft,next)){p.Line.Remove(next);return;}
        }
        foreach(var next in s.Line.ToArray()){
            var from=s.Models.Find(m=>m.Name==next.Base);
            // Everything else goes before an update, which waits for new texts.
            if(from!=null&&Early(from,next))continue;
            // A version for a trade waits for the model it is made of.
            if(from!=null&&Source(s,from,next)==null&&s.Line.Any(f=>f.Kind==Origin.Student&&f.Tier==next.Tier&&f.Base==next.Base))continue;
            if(from!=null&&Make(s,from,next)){s.Line.Remove(next);return;}
            if(from==null||Lacks(s,from,next)<=s.Purse)s.Line.Remove(next);
        }
    }
    // Extra lessons go to the model that stands on this place of the generation.
    static Model Source(Studio s,Model from,Follow f)=>f.Kind!=Origin.Tuned||f.Tier==Tier.Flagship||f.Tier==from.Tier?from:s.Models.FindLast(m=>m.Own&&m.Family==from.Family&&m.Gen==from.Gen&&m.Tier==f.Tier&&m.Kind==Origin.Student);
    static Project Copied(Studio s)=>s.Project is {Kind:Origin.New,Now.Kind:>Phase.Read} p&&p.Design.Set[Knobs.Home]==0?p:null;
    bool Early(Model from,Follow f)=>f.Kind==Origin.Update&&Month-from.Made<Ripe;
    // Money for the start of a smaller model, zero when it cannot be made at all. A shortage of money passes, so such a model stays in the line.
    double Lacks(Studio s,Model from,Follow f)=>f.Kind==Origin.Student&&MakeBlock(s,from,f)==""&&Small(s,from,f.Tier) is {} d?Needs(s,d,Guess(s),from).Money:0;
    // What the second team is waiting for while there is something in its line.
    public string Pause(Studio s){
        if(s.Side!=null||!Trading(s)||s.Line.Count+(s.Project?.Line.Count??0)==0)return "";
        if(Copied(s) is {} p&&p.Line.Find(f=>f.Kind==Origin.Student) is {} next)return Short(Draft(s,p),next);
        foreach(var f in s.Line)if(s.Models.Find(m=>m.Name==f.Base) is {} from&&!Early(from,f))return Short(from,f);
        if(s.Line.Count>0)return $"Ждёт свежие тексты для обновления, ещё {Math.Max(1,s.Line.Min(f=>s.Models.Find(m=>m.Name==f.Base)?.Made??Month)+Ripe-Month)} мес.";
        return s.Project.Line.Any(f=>f.Kind==Origin.Student)&&Copied(s)==null?$"Начнёт, когда «{s.Project.Name}» прочитает тексты.":$"Начнёт после выпуска «{s.Project.Name}».";
        string Short(Model from,Follow f)=>Lacks(s,from,f) is var need&&need>s.Purse?$"Ждёт денег: на людей и права нужно {Dates.Short(need)} $.":"Возьмётся за очередь в конце месяца.";
    }
    public string MakeBlock(Studio s,Model from,Follow f)=>f.Kind switch{
        Origin.Update=>UpdateBlock(s,from),Origin.Tuned=>Source(s,from,f) is {} own?TuneBlock(s,own,f.Skill):$"Сначала нужна сама модель: {Tiers.Of(f.Tier).Name.ToLower()}",
        _=>!Trading(s)?"Партия завершена":Late(s,from,Origin.Student)?Tardy:!s.Has("distil")?$"Сначала нужно исследование «{Science.Get("distil").Name}»":!s.Can(Knobs.Home,Tiers.Of(f.Tier).Home)?$"Сначала нужно исследование «{Science.Studies[Science.Gate(Knobs.Home,Tiers.Of(f.Tier).Home)].Name}»":from.Home!=0?"Учить может только облачная модель":s.Side!=null?"Вторая команда занята":Small(s,from,f.Tier)==null?"Не хватает памяти или мощности":""};
    public bool Make(Studio s,Model from,Follow f)=>f.Kind switch{
        Origin.Update=>Update(s,from),Origin.Tuned=>Source(s,from,f) is {} own&&Tune(s,own,f.Skill),
        _=>MakeBlock(s,from,f)==""&&Small(s,from,f.Tier) is {} d&&Start(s,d,from.Family,from)};
    // A pupil for its place in the generation: the clients that pay most there decide what it should be good at.
    public Design Small(Studio s,Model from,Tier tier){
        int home=Tiers.Of(tier).Home;
        var aims=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==home&&Dawn(k)<=Month+4).OrderByDescending(k=>Math.Max(Market.Niches[k].Crowd,Size(k,Month+6))*Market.Niches[k].Budget).Take(3).ToArray();
        if(aims.Length==0)aims=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home==home).Take(1).ToArray();
        var start=from.Design.With(Knobs.Home,home).With(Knobs.Size,Math.Min(from.Design.Set[Knobs.Size],Below(from)));
        double cap=home==0?from.Design.Size*Tiers.Of(tier).Part:double.PositiveInfinity,months=2.5;
        var d=Engineer.Tune(this,s,start,months,(t,n,x)=>aims.Average(a=>Math.Max(-.6,Engineer.Value(this,x,t,n,a,Tiers.Of(tier).Mix,6)))-.6*Math.Max(0,n.Load<=0?0:Math.Log(n.Load/(from.Load*Tiers.Of(tier).Load))),null,1,from,cap);
        return Fits(s,d,Needs(s,d,Guess(s),from))&&d.Set[Knobs.Size]<=Below(from)?d:null;
    }

    // Trials take time of the researchers. They go before the studies.
    public double TrialWork(Studio s)=>.3*People.Folk(Month)*s.Craft.Trial;
    public string TrialBlock(Studio s,int knob)=>!Trading(s)?"Партия завершена":!Knobs.All[knob].Smooth||knob==Knobs.Size?"Здесь нечего измерять":s.Known[knob]>.95?"Вершина уже известна":
        s.Trial.Any(t=>t.Knob==knob)?"Опыт уже идёт":s.Trial.Count>=5?"Сразу можно вести пять опытов":s.Crew.Researchers<1?"Нужны исследователи":"";
    public bool Try(Studio s,int knob){
        if(TrialBlock(s,knob)!="")return false;
        s.Trial.Add(new(){Knob=knob,Need=TrialWork(s)});return true;
    }
    double RunTrials(Studio s,double have){
        // Half of the people at most: the studies go on. No trial is shorter than two months.
        double part=have*.5;
        foreach(var t in s.Trial.ToArray()){
            double use=Math.Min(part,Math.Min(t.Need*.5,t.Need-t.Done));t.Done+=use;part-=use;have-=use;
            if(t.Done<t.Need-1e-9)continue;
            s.Known[t.Knob]=1-(1-s.Known[t.Knob])*.35;s.Trial.Remove(t);
            Tell(s,$"Опыт закончен: «{Knobs.All[t.Knob].Name}» изучено на {s.Known[t.Knob]:P0}.",true,Topic.Science);
        }
        return have;
    }
}
