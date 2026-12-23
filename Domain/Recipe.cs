using static Singularity.Race.Calendar;
namespace Singularity.Race;

// Everything inside a model beyond its size and skills. Layers: 0 plain, 1 SwiGLU, 2 experts.
// Focus: 0 plain, 1 fast, 2 grouped attention. Memory: 0..3. Length: 0 short, 1 normal, 2 long.
// Polish is a set of bits over Recipes.Polish. Press: 0 none, 1 eight bits, 2 four bits.
// Mix keeps ten parts of data over six sources, four bits each. Zero means an even mix for the skills.
public record Recipe(int Layers=0,int Focus=0,int Memory=0,int Length=1,int Polish=0,int Press=0,int Mix=0);
public record Part(string Name,double Value);
// What a recipe promises before training. Every number follows the same rules for all studios.
public record Forecast(double[] Power,int Cost,int First,int Months,double Serve,double Slow,double Risk,double Spread);
public static class Recipes {
    public const int Web=0,Books=1,Dialogs=2,Repos=3,Papers=4,Made=5,Parts=10;
    public static readonly string[] Sources={"Сайты","Книги и статьи","Диалоги","Код","Документы","Синтетика"};
    // Share of each source a skill learns from best. Rows follow Niches.Skills.
    static readonly double[][] Diet={[.4,.2,0,0,.4],[.4,.6,0,0,0],[.4,.1,.5,0,0],[.2,.5,.3,0,0],[.2,.1,0,.7,0],[.1,0,.3,.3,.3]};
    public static readonly (string Name,int Topic,string Gives)[] Layers={("Обычные",-1,"Проверенный вариант без особенностей."),
        ("SwiGLU",Topics.Gated,"Сильнее во всех умениях, обучение на 8 % дороже."),("Смесь экспертов",Topics.Experts,"Обслуживание на 40 % дешевле, ответы вдвое быстрее. Обучение на 20 % дороже, большие модели ломаются чаще.")};
    public static readonly (string Name,int Topic,string Gives)[] Focus={("Обычное",-1,"Годится для короткой памяти."),
        ("Быстрое",Topics.Flash,"Обучение на 15 % дешевле."),("Групповое",Topics.Grouped,"Обучение на 15 % дешевле, обслуживание на 25 % дешевле. Модель чуть слабее.")};
    public static readonly (string Name,int Topic,string Gives)[] Memory={("2 тыс. слов",-1,"Хватает для коротких вопросов."),
        ("8 тыс. слов",Topics.Rotary,"Письмо или небольшая статья целиком."),("32 тыс. слов",Topics.Flash,"Большой договор или несколько файлов кода."),("200 тыс. слов",Topics.Vast,"Целая книга или весь проект.")};
    public static readonly (string Name,int Topic,string Gives)[] Length={("Короткое",-1,"На треть дешевле, но модель заметно слабее."),
        ("Обычное",-1,"Разумное соотношение цены и силы."),("Долгое",Topics.Laws,"В полтора раза дороже и на месяц дольше. Сильнее во всём.")};
    public static readonly (string Name,int Topic,string Gives)[] Press={("Без сжатия",-1,"Полная сила модели."),
        ("8 бит",Topics.Bits8,"Обслуживание на 35 % дешевле, потери почти незаметны."),("4 бита",Topics.Bits4,"Обслуживание на 55 % дешевле, модель немного слабее.")};
    // Gains per skill, a price of training and a price of serving.
    public static readonly (string Name,int Topic,double[] Gain,double Cost,double Serve,string Gives)[] Polish={
        ("Оценки людей",Topics.People,[.5,3,3,.5,0,0],.1,1,"Люди выбирают лучшие ответы. Общение и тексты живее."),
        ("Инструкции",Topics.Orders,[1,1,1,1,1,1],.06,1,"Модель точнее выполняет просьбы. Вдвое меньше потерь от лишних умений."),
        ("Рассуждения",Topics.Chain,[.5,0,0,4,4,2],.08,1.15,"Решает по шагам. Помогает коду и объяснению, ответы дороже."),
        ("Поиск по документам",Topics.Search,[4,.5,0,1.5,0,1],.05,1.1,"Сверяется с источниками. Помогает разбору текста."),
        ("Инструменты",Topics.Tools,[3,0,0,0,1,5],.08,1.05,"Умеет искать, считать и нажимать кнопки."),
        ("Правила",Topics.Rules,[1,1,1,1,1,1],.05,1,"Реже говорит лишнее. Доверие клиентов растёт быстрее."),
        ("Долгие размышления",Topics.Thinking,[2,0,0,7,7,5],.25,1.6,"Думает перед ответом. Огромная прибавка, но медленно и дорого.")};
    // Lucky pairings. The player sees the riddle at once and the exact recipe after the first hit.
    public static readonly (string Name,string Riddle,string Exact,Func<NetPlan,Recipe,bool> Fits,double[] Gain)[] Combos={
        ("Домашний учитель","Хорошему учителю нужны книги и время.","Умение «Объяснение», не меньше 5 частей книг, долгое обучение",(p,r)=>Has(p,Niches.Teaching)&&Share(r.Mix,Books)>=5&&r.Length==2,[0,0,0,3,0,0]),
        ("Живая речь","Чтобы говорить как люди, слушайте людей дважды.","Умение «Общение», не меньше 6 частей диалогов, «Оценки людей»",(p,r)=>Has(p,Niches.Talk)&&Share(r.Mix,Dialogs)>=6&&(r.Polish&1)!=0,[0,0,3,0,0,0]),
        ("Старший программист","Много кода мало. Нужно ещё объяснять каждый шаг.","Умение «Код», не меньше 7 частей кода, «Рассуждения»",(p,r)=>Has(p,Niches.Code)&&Share(r.Mix,Repos)>=7&&(r.Polish&4)!=0,[0,0,0,0,3,0]),
        ("Архивариус","Держит в памяти целую полку и знает, где искать.","Умение «Разбор текста», память от 32 тыс. слов, «Поиск по документам»",(p,r)=>Has(p,Niches.Reading)&&r.Memory>=2&&(r.Polish&8)!=0,[3,0,0,0,0,0]),
        ("Умелые руки","Инструмент полезен тому, кто читал и чертежи, и инструкции.","Умение «Действия», не меньше 3 частей кода и 3 частей документов, «Инструменты»",(p,r)=>Has(p,Niches.Acting)&&Share(r.Mix,Repos)>=3&&Share(r.Mix,Papers)>=3&&(r.Polish&16)!=0,[0,0,0,0,0,3]),
        ("Лёгкие эксперты","Когда работают не все и пишут коротко.","Слои «Смесь экспертов» и сжатие до 8 бит: обслуживание ещё на 20 % дешевле",(p,r)=>r.Layers==2&&r.Press==1,[0,0,0,0,0,0]),
        ("Писатель с редактором","Один талант, много книг и строгие правила.","Только умение «Тексты», не меньше 7 частей книг, «Оценки людей»",(p,r)=>p.Skills==Niches.Writing&&Share(r.Mix,Books)>=7&&(r.Polish&1)!=0,[0,3,0,0,0,0]),
        ("Прилежный ученик","Маленький, зато учился у большого и дольше всех.","Маленькая копия своей большой модели, долгое обучение",(p,r)=>p.Kind==1&&p.Size==0&&r.Length==2,[2,2,2,2,2,2])};
    static bool Has(NetPlan p,int skill)=>(p.Skills&skill)!=0;
    public static int Share(int mix,int source)=>mix>>4*source&15;
    public static int Pack(int[] parts)=>parts.Select((v,i)=>v<<4*i).Sum();
    public static int[] Unpack(int mix)=>Enumerable.Range(0,Sources.Length).Select(i=>Share(mix,i)).ToArray();
    public static bool Whole(int mix)=>mix==0||mix>>24==0&&Unpack(mix).Sum()==Parts;
    static int[] Ids(int skills)=>Enumerable.Range(0,Niches.Skills.Length).Where(i=>(skills>>i&1)!=0).ToArray();
    // Ten parts that suit all chosen skills equally.
    static readonly Dictionary<(int,int),int> even=new();
    public static int Even(int skills,int made=0){
        lock(even){
            if(even.TryGetValue((skills,made),out int known))return known;
            var ids=Ids(skills);var want=Enumerable.Range(0,5).Select(k=>ids.Average(i=>Diet[i][k])*(Parts-made)).ToArray();
            var parts=want.Select(x=>(int)x).Append(made).ToArray();
            while(parts.Sum()<Parts){int k=Enumerable.Range(0,5).MaxBy(j=>want[j]-parts[j]);parts[k]++;}
            return even[(skills,made)]=Pack(parts);
        }
    }
    // How well a mix feeds one skill: 0 to 1, where 1 is the ideal diet. Made data fills any gap evenly.
    public static double Fit(int skills,int mix,int skill){
        var ids=Ids(skills);double sum=0,made=Share(mix,Made)/(double)Parts;
        for(int k=0;k<5;k++)sum+=Math.Sqrt((Share(mix,k)/(double)Parts+made*ids.Average(i=>Diet[i][k]))*Diet[skill][k]);
        return Math.Min(1,sum);
    }
    static double Ideal(int skills,int skill){
        var ids=Ids(skills);return Enumerable.Range(0,5).Sum(k=>Math.Sqrt(ids.Average(i=>Diet[i][k])*Diet[skill][k]));
    }
    // An even mix scores zero. Leaning towards one skill helps it and starves the rest.
    public static double Feed(int skills,int mix,int skill){
        int made=Share(mix,Made);
        return 16*(Fit(skills,mix,skill)-Ideal(skills,skill))+Math.Min(3,made)*(skill is 3 or 4?.8:.3)-Math.Max(0,made-3)*1.8;
    }
    // The source this skill misses most, or -1.
    public static int Hunger(int skills,int mix,int skill)=>Enumerable.Range(0,5).Select(k=>(k,Gap:Diet[skill][k]-Share(mix,k)/(double)Parts)).Where(x=>x.Gap>.12).OrderByDescending(x=>x.Gap).Select(x=>x.k).FirstOrDefault(-1);
    public static readonly double[] MemoryGain={1.4,.6,.3,.5,1.2,1.4};
    public static IEnumerable<int> Bits(int set)=>Enumerable.Range(0,Polish.Length).Where(i=>(set>>i&1)!=0);
    public static int Count(int set)=>System.Numerics.BitOperations.PopCount((uint)set);
}
public sealed partial class World {
    static bool Open(Firm f,int topic)=>topic<0||f.Lab.Knows(topic);
    public int PolishSlots(Firm f)=>1+(f.Lab.Knows(Topics.Orders)?1:0)+(f.Lab.Knows(Topics.Rules)?1:0);
    public string RecipeBlock(Firm f,NetPlan p){
        var r=p.Recipe??new();
        if(r.Layers is <0 or >2||r.Focus is <0 or >2||r.Memory is <0 or >3||r.Length is <0 or >2||r.Press is <0 or >2||r.Polish<0||r.Polish>=1<<Recipes.Polish.Length||!Recipes.Whole(r.Mix))return "Проверьте настройки модели";
        int missing=new[]{Recipes.Layers[r.Layers].Topic,Recipes.Focus[r.Focus].Topic,Recipes.Memory[r.Memory].Topic,Recipes.Length[r.Length].Topic,Recipes.Press[r.Press].Topic,
            Recipes.Share(r.Mix,Recipes.Made)>0?Topics.Synthetic:-1}.Concat(Recipes.Bits(r.Polish).Select(i=>Recipes.Polish[i].Topic)).Append(p.Size==2?Topics.Cards:p.Size==3?Topics.Cluster:-1).Append(p.Kind==1?Topics.Pupil:-1).FirstOrDefault(t=>!Open(f,t),-1);
        if(missing>=0)return "Сначала изучите «"+Topics.All[missing].Name+"»";
        if(r.Layers==2&&p.Size==0)return "Смесь экспертов подходит средним моделям и крупнее";
        return Recipes.Count(r.Polish)>PolishSlots(f)?"Мест для доводки: "+PolishSlots(f):"";
    }
    // Where the strength of one skill comes from. Order matters for the screen only.
    public List<Part> Anatomy(Firm f,NetPlan p,int skill){
        var r=p.Recipe??new();var lab=f.Lab;var size=Niches.Sizes[p.Size];int n=Niches.Count(p.Skills),mix=r.Mix==0?Recipes.Even(p.Skills):r.Mix;
        var list=new List<Part>{new("Размер",size.Base+Niches.Ease[skill])};
        void Add(string name,double value){if(Math.Abs(value)>.04)list.Add(new(name,value));}
        double loss=size.Spread*Math.Pow(n-1,.7);
        Add("Другие умения",-loss*((r.Polish&2)!=0?.5:1));
        if(p.Kind==1)Add("Учёба у большой модели",2);
        if(p.Kind==2)Add("Открытая основа",lab.Knows(Topics.Adapters)?-1:-3);
        Add("Слои",r.Layers==1?2:r.Layers==2?p.Size>=2?1.5:.8:0);
        Add("Внимание",r.Focus==2?-.6:0);
        Add("Память",r.Memory*Recipes.MemoryGain[skill]);
        Add("Данные",Recipes.Feed(p.Skills,mix,skill));
        Add("Длительность",r.Length==0?-4:r.Length==2?2.5:0);
        double polish=Recipes.Bits(r.Polish).Sum(i=>Recipes.Polish[i].Gain[skill]);
        if((r.Polish&1)!=0&&lab.Knows(Topics.Judge))polish+=skill is 1 or 2?3:skill==3?1.5:.5;
        Add("Доводка",polish);
        Add("Сжатие",r.Press==1?-.5:r.Press==2?-2:0);
        double known=(lab.Knows(Topics.Stable)?1:0)+(lab.Knows(Topics.Clean)?1:0)+(lab.Knows(Topics.Unique)?1.5:0)+(lab.Knows(Topics.Volume)&&p.Size<2?2:0)+
            (lab.Knows(Topics.Corpus)&&skill is 0 or 1 or 3?2:0)+(!lab.Knows(Topics.CodeBase)?0:skill==4?3:skill==5?1.5:0)+
            (lab.Knows(Topics.Merge)&&f.Nets.Any(x=>x.Power!=null&&x.Power[skill]>0)?1.5:0);
        Add("Открытия лаборатории",known);
        return list;
    }
    public double Strength(Firm f,NetPlan p,int skill)=>(p.Skills>>skill&1)==0?0:Anatomy(f,p,skill).Sum(x=>x.Value);
    static double Serve(NetPlan p){
        var r=p.Recipe??new();
        double x=Niches.Sizes[p.Size].Serve*(r.Layers==2?.6:1)*(r.Focus==2?.75:1)*(1+.1*r.Memory)*(r.Press==1?.65:r.Press==2?.45:1);
        foreach(int i in Recipes.Bits(r.Polish))x*=Recipes.Polish[i].Serve;
        return Recipes.Combos[5].Fits(p,r)?x*.8:x;
    }
    static double Drag(NetPlan p){
        var r=p.Recipe??new();
        return Niches.Sizes[p.Size].Slow*(r.Layers==2?.5:1)*(r.Press==2?.8:1)+((r.Polish&64)!=0?.6:0);
    }
    // Own servers take over a part of the bill.
    public double OwnShare(Firm f)=>Math.Min(.25,f.Hardware.Bays.Where(b=>b!=null).Sum(b=>Hardware.Catalog[b.Model].Speed)/75*.05);
    double RecipeCost(Firm f,NetPlan p){
        var r=p.Recipe??new();var lab=f.Lab;
        double x=(r.Layers==1?1.08:r.Layers==2?1.2:1)*(r.Focus>0?.85:1)*(1+.06*r.Memory)*(r.Length==0?.65:r.Length==2?1.5:1)*(1+Recipes.Bits(r.Polish).Sum(i=>Recipes.Polish[i].Cost));
        return x*(lab.Knows(Topics.Thrift)?.9:1)*(lab.Knows(Topics.Volume)?.9:1)*(lab.Knows(Topics.Compact)?.85:1)*(p.Kind==2&&lab.Knows(Topics.Adapters)?.75:1)*(1-OwnShare(f));
    }
    // Chance that a large training goes wrong.
    public double Risk(Firm f,NetPlan p)=>p.Size<2?0:(.3-(f.Lab.Knows(Topics.Stable)?.1:0)+(p.Recipe?.Layers==2?.08:0))*(f.Lab.Knows(Topics.Transfer)?.5:1);
    public double Spread(Firm f)=>f.Lab.Knows(Topics.Laws)?.8:1.8;
    public Forecast Predict(Firm f,NetPlan p){
        int cost=TrainingCost(p,f);
        return new(Enumerable.Range(0,Niches.Skills.Length).Select(s=>Strength(f,p,s)).ToArray(),cost,p.Size>=2?cost*3/10:cost,TrainingMonths(p),Serve(p),Drag(p),Risk(f,p),Spread(f));
    }
    // What buyers and rivals take for granted grows with the field.
    static readonly (int Month,double Level)[] Standard={(17,0),(29,2.5),(36,4.5),(47,8.5),(58,12),(72,15.5)};
    public static double Norm(int now){
        double m=MonthsBetween(0,now);
        if(m<=Standard[0].Month)return 0;
        for(int i=1;i<Standard.Length;i++)if(m<=Standard[i].Month)return Standard[i-1].Level+(Standard[i].Level-Standard[i-1].Level)*(m-Standard[i-1].Month)/(Standard[i].Month-Standard[i-1].Month);
        return Standard[^1].Level;
    }
    // A model that does not exist yet, judged by its promise.
    public Net Probe(Firm f,NetPlan p)=>!Labs?new(){Plan=p,Era=Era()}:new(){Plan=p,Era=Era(),Power=Enumerable.Range(0,Niches.Skills.Length).Select(s=>Strength(f,p,s)).ToArray()};
    // The engineer's advice. Goal 0 saves money, 1 is sensible, 2 is as strong as the studio can make.
    public NetPlan Advise(Firm f,NetPlan p,int goal=1){
        if(!Labs)return p;
        var lab=f.Lab;
        int layers=p.Size>=1&&lab.Knows(Topics.Experts)&&(goal<2||!lab.Knows(Topics.Gated))?2:lab.Knows(Topics.Gated)?1:0;
        int focus=goal<2&&lab.Knows(Topics.Grouped)?2:lab.Knows(Topics.Flash)?1:0;
        int far=lab.Knows(Topics.Vast)?3:lab.Knows(Topics.Flash)?2:lab.Knows(Topics.Rotary)?1:0;
        bool long_=(p.Skills&(Niches.Reading|Niches.Code|Niches.Acting))!=0;
        int memory=goal==2?far:long_?Math.Min(far,1+goal):goal==1?Math.Min(1,far):0;
        int press=goal==2?0:goal==1?lab.Knows(Topics.Bits8)?1:0:lab.Knows(Topics.Bits4)?2:lab.Knows(Topics.Bits8)?1:0;
        var ids=Enumerable.Range(0,Niches.Skills.Length).Where(i=>(p.Skills>>i&1)!=0).ToArray();
        double Gain(int i){
            double x=ids.Average(s=>Recipes.Polish[i].Gain[s]);
            if(i==0&&lab.Knows(Topics.Judge))x+=ids.Average(s=>s is 1 or 2?3:s==3?1.5:.5);
            if(i==1)x+=Niches.Sizes[p.Size].Spread*Math.Pow(ids.Length-1,.7)*.5;
            return i==6&&goal<2?0:x;
        }
        int polish=Enumerable.Range(0,Recipes.Polish.Length).Where(i=>lab.Knows(Recipes.Polish[i].Topic)&&Gain(i)>=(goal==0?1.4:.6)).OrderByDescending(Gain).Take(PolishSlots(f)).Sum(i=>1<<i);
        int made=lab.Knows(Topics.Synthetic)?goal==0?1:3:0;
        return p with{Recipe=new(layers,focus,memory,goal==2&&lab.Knows(Topics.Laws)?2:1,polish,press,Recipes.Even(p.Skills,made))};
    }
    // Lucky pairings the plan would hit, known to the studio or not.
    public static int Pairings(NetPlan p)=>Enumerable.Range(0,Recipes.Combos.Length).Where(i=>Recipes.Combos[i].Fits(p,p.Recipe??new())).Sum(i=>1<<i);
}
