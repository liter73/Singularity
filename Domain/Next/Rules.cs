namespace Singularity.Next;
using static Knobs;
using static Skills;

// Everything the maker shows apart from the tests. Money is paid once, risk is the chance of a setback in a month.
public readonly record struct Demand(double Memory,double Work,double Load,double Speed,double Risk,double Money,double Device,double Texts);
public record Part(int Skill,string Why,double Points);

// These are the rules of a game, not a calculation of real training. Every setting gives points on a curve
// with a peak, and the peak moves with the other settings and a little with every new campaign.
public static class Rules {
    public const double Smallest=.1,Largest=100_000;
    public static double Rank(double size)=>Math.Log10(size/Smallest); // 0 for the smallest model, 6 for the largest
    // Points for size. Every doubling is worth the same.
    public static double Strength(double size)=>100+40*Math.Log2(1+size/Smallest);
    // An unfinished model knows only a part of what its size allows.
    public static double Ready(double done)=>.45+.55*Math.Pow(Math.Clamp(done,0,1),.6);
    public static double BestDepth(double size)=>10+16*Rank(size);
    static double Hill(double x,double peak,double width,double height){double d=(x-peak)/width;return height*Math.Max(-1.6,1-d*d);}
    static readonly double[] Loss={.6,.33,.14,.04};
    public static double Setback(Design d)=>Loss[d.Set[Backups]];

    public static bool Has(Design d,int skill)=>skill switch{Sight=>d.Set[Images]>0,Docs=>d.Set[Images]==2||d.Set[Images]==3,Draw=>d.Set[Images]==3,Skills.Voice=>d.Set[Knobs.Voice]>0,Skills.Video=>d.Set[Knobs.Video]>0,Skills.Act=>d.Set[Knobs.Act]>0,_=>true};
    // Bends say how far the peak of every setting has moved, from -1 to 1. Without a list of parts only the sums are made.
    public static double[] Scores(Design d,double[] bend,double done=1,List<Part> parts=null){
        var t=new double[Skills.Count];var set=d.Set;double rank=Rank(d.Size);
        void Add(int skill,double points,string why){t[skill]+=points;if(parts!=null&&Math.Abs(points)>=.5)parts.Add(new(skill,why,points));}
        void Curve(int skill,double x,double peak,double width,double height,string low,string high,string good){
            double p=Hill(x,peak,width,height);Add(skill,p,p>=height*.3?good:x<peak?low:high);}
        void Written(double points,string why){for(int i=0;i<Skills.Written;i++)Add(i,points,why);}
        void All(double points,string why){for(int i=0;i<Skills.Count;i++)Add(i,points,why);}

        All(Strength(d.Size)*Ready(done),"Размер модели");
        // Build.
        double deep=Math.Log2(Layers[set[Depth]]/BestDepth(d.Size))-.8*bend[Depth];
        Curve(Reason,deep,.3,1.1,48,"Мало слоёв","Слишком много слоёв","Удачная глубина");Curve(Skills.Code,deep,.15,1.1,36,"Мало слоёв","Слишком много слоёв","Удачная глубина");
        Curve(Facts,deep,-.1,1.2,20,"Мало слоёв","Слишком много слоёв","Удачная глубина");Curve(Text,deep,-.25,1.2,20,"Мало слоёв","Слишком много слоёв","Удачная глубина");
        Curve(Talk,deep,-.35,1.2,16,"Мало слоёв","Слишком много слоёв","Удачная глубина");Curve(Skills.Act,deep,.2,1.2,24,"Мало слоёв","Слишком много слоёв","Удачная глубина");
        for(int i=Sight;i<=Skills.Video;i++)Curve(i,deep,i==Docs?.1:-.2,1.2,26,"Мало слоёв","Слишком много слоёв","Удачная глубина");
        int look=set[Attention],talk=set[Context];
        if(look==1){Written(-6,"Внимание видит только соседние слова");Add(Docs,-30,"Внимание видит только соседние слова");}
        if(look==2){Add(Reason,-26,"Mamba хуже рассуждает");Add(Skills.Code,-16,"Mamba хуже рассуждает");Add(Docs,14,"Mamba легко читает длинное");Add(Skills.Video,14,"Mamba легко читает длинное");}
        if(look==3)All(-5,"GQA чуть менее точна");
        double crowd=set[Experts];
        if(crowd>0){
            double best=Math.Max(0,(rank-2.9)*3.2+1.5*bend[Experts]),extra=Math.Max(0,crowd-best);
            All(3*Math.Min(crowd,best),"Эксперты делят работу");if(extra>0)All(-6*Math.Pow(extra,1.25),"Экспертов больше, чем нужно такому размеру");
            if(Fed[set[Volume]]<1+.05*crowd)Written(-3*crowd,"Экспертам не хватает текстов");
        }
        // Long talk needs long texts.
        double books=d.Share(Books),held=talk>5&&books<.12+.012*talk?.35:1;string far=held<1?"Длинная память без книг":"Память разговора";
        Add(Text,3*Math.Min(talk,3),far);Add(Facts,held*3*Math.Min(talk,6),far);Add(Talk,held*5*Math.Min(talk,6),far);Add(Skills.Code,held*7*Math.Min(talk,8),far);
        Add(Reason,held*4*Math.Min(talk,6),far);Add(Docs,held*13*Math.Min(talk,10),far);Add(Skills.Video,held*9*Math.Min(talk,10),far);Add(Skills.Act,held*9*Math.Min(talk,10),far);
        double tongue=1+.75*rank+1.5*bend[Words];const string few="Словарь мал",many="Словарь велик для модели",fair="Удачный словарь";
        Curve(Text,set[Words],tongue+.3,2.2,20,few,many,fair);Curve(Talk,set[Words],tongue+.6,2.2,18,few,many,fair);Curve(Facts,set[Words],tongue,2.4,12,few,many,fair);
        Curve(Skills.Code,set[Words],tongue-1,2.4,14,few,many,fair);Curve(Skills.Voice,set[Words],tongue+1,2.2,18,few,many,fair);
        // Abilities take strength from the rest, large models hardly notice it.
        double strain=Math.Clamp(1.75-.27*rank,.25,1.6);
        if(set[Images]>0)Written(-(set[Images]==1?9:set[Images]==2?13:20)*strain,"Часть силы ушла на картинки");
        if(set[Knobs.Voice]>0)Written(-8*set[Knobs.Voice]*strain,"Часть силы ушла на речь");
        if(set[Knobs.Video]>0)Written(-13*set[Knobs.Video]*strain,"Часть силы ушла на видео");
        if(set[Knobs.Act]>0)Written(-5*set[Knobs.Act]*strain,"Часть силы ушла на действия");
        Add(Sight,set[Images]==1?25:18,"Учится видеть");Add(Docs,-50,"Мелкий шрифт и таблицы");Add(Skills.Voice,set[Knobs.Voice]==2?30:5,"Учится слушать");
        Add(Skills.Video,set[Knobs.Video]==2?15:0,"Учится снимать");Add(Skills.Act,set[Knobs.Act]==2?25:-15,"Учится действовать");
        if(set[Fusion]==1){
            for(int i=Sight;i<=Skills.Video;i++)Add(i,38,"Единая модель для всех чувств");
            if(set[Images]+set[Knobs.Voice]+set[Knobs.Video]>0)Written(rank<3.4?-16:5,rank<3.4?"Модель мала, чтобы учить всё сразу":"Чувства помогают понимать мир");
            else Written(-12,"Единая модель без картинок и речи");
        }
        // Texts.
        double fed=Math.Log2(Fed[set[Volume]])-.4*bend[Volume];
        All(fed<0?-62*Math.Pow(-fed,1.2):26*(1-Math.Exp(-1.3*fed)),fed<0?"Недоучена: мало текстов":"Прочитала больше обычного");
        string[] names={"Доля сайтов","Доля книг","Доля разговоров","Доля программ","Доля науки и задач"};
        for(int i=0;i<Skills.Written;i++)Add(i,130*(Math.Sqrt(d.Share(Sources[i]))-.45),names[i]);
        Add(Reason,Hill(d.Share(Knobs.Code),.26+.08*bend[Knobs.Code],.3,22),"Программы учат рассуждать");
        double noise=d.Share(Talks);if(noise>.4)Add(Facts,-120*(noise-.4),"Слишком много болтовни");
        Add(Docs,60*Math.Sqrt(books)-20,"Книги учат читать");Add(Sight,50*Math.Sqrt(d.Share(Web))-20,"Сайты дают подписи к картинкам");Add(Draw,40*Math.Sqrt(d.Share(Web))+30*Math.Sqrt(books)-25,"Описания учат рисовать");
        Add(Skills.Video,40*Math.Sqrt(d.Share(Web))+40*Math.Sqrt(noise)-30,"Записи с разговорами учат снимать");Add(Skills.Act,50*Math.Sqrt(d.Share(Knobs.Code))-15,"Программы учат действовать");Add(Skills.Voice,60*Math.Sqrt(noise)-25,"Разговоры учат слушать");
        double wash=set[Clean]-3*bend[Clean];const string dirty="Много мусора в текстах",sterile="Тексты слишком вычищены",neat="Чистые тексты";
        Curve(Facts,wash,6.5,4.5,26,dirty,sterile,neat);Curve(Text,wash,5,4.5,18,dirty,sterile,neat);Curve(Talk,wash,3.5,4.5,14,dirty,sterile,neat);
        Curve(Skills.Code,wash,6,4.5,18,dirty,sterile,neat);Curve(Reason,wash,6.5,4.5,18,dirty,sterile,neat);Curve(Sight,wash,5.5,4.5,18,dirty,sterile,neat);Curve(Draw,wash,4.5,4.5,20,dirty,sterile,neat);Curve(Docs,wash,6,4.5,16,dirty,sterile,neat);Curve(Skills.Video,wash,4,4.5,18,dirty,sterile,neat);Curve(Skills.Voice,wash,4,4.5,14,dirty,sterile,neat);
        if(set[Synthetic]>0){
            double fake=Made[set[Synthetic]]-.14*bend[Synthetic];bool checks=set[Tasks]>=3;
            void Fake(int skill,double peak,double height){double p=height-height*Math.Pow((fake-peak)/peak,2);Add(skill,Math.Max(p,-2.5*height),p>=0?"Искусственные тексты помогают":"Модель повторяет сама себя");}
            Fake(Skills.Code,checks?.4:.2,checks?34:18);Fake(Reason,checks?.4:.2,checks?38:18);Fake(Facts,.12,10);Fake(Text,.1,10);Fake(Talk,.15,12);
        }
        // Training.
        double rush=set[Pace]+1-2.2*bend[Pace],calm=5-1.5*Math.Max(0,deep)+(set[Optimizer]==2?1.5:0);
        for(int i=0;i<Skills.Count;i++)Curve(i,rush,calm,4,16,"Слишком робкий темп","Слишком резкий темп","Удачный темп");
        if(set[Optimizer]==1)All(9,"AdamW меньше зубрит");
        if(set[Digits]==3)All(-7,"Числа FP8 округляют");
        // Lessons after reading.
        if(set[Raters]>0){
            double kind=set[Raters]-2.8*bend[Raters],force=set[Method] switch{1=>.85,2=>.92,_=>1};
            Curve(Talk,kind,6.5,6,60*force,"Мало оценок людей","Модель поддакивает","Людям приятно с ней говорить");Curve(Skills.Voice,kind,6,6,40*force,"Мало оценок людей","Модель поддакивает","Людям приятно с ней говорить");
            Curve(Text,kind,5,6,22*force,"Мало оценок людей","Модель поддакивает","Пишет так, как просят");Curve(Draw,kind,6,6,30*force,"Мало оценок людей","Рисует одно и то же","Рисует так, как просят");
            if(kind>7)Add(Facts,-9*(kind-7),"Модель поддакивает");
            // Strict rules and the wish to please pull in different directions.
            double quarrel=Math.Max(0,set[Raters]+set[Care]-13);if(quarrel>0&&set[Method]!=1)Add(Talk,-9*quarrel,"Приятность спорит с осторожностью");
        }
        if(set[Tasks]>0){
            double drill=set[Tasks]-2.8*bend[Tasks],use=.45+.55*Math.Min(1,set[Thinking]/5.0);
            Curve(Reason,drill,7,7,95*use,"Мало задач с проверкой","Модель натаскали на задачи","Задачи с проверкой");Curve(Skills.Code,drill,6.5,7,75*use,"Мало задач с проверкой","Модель натаскали на задачи","Задачи с проверкой");
            Curve(Skills.Act,drill,6,7,60*use,"Мало задач с проверкой","Модель натаскали на задачи","Задачи с проверкой");Add(Talk,-4.5*set[Tasks],"Стала суше от задач");Add(Text,-2.5*set[Tasks],"Стала суше от задач");
        }
        if(set[Thinking]>0){
            double muse=set[Thinking];Add(Reason,9*Math.Min(muse,8),"Думает перед ответом");Add(Skills.Code,6*Math.Min(muse,7),"Думает перед ответом");Add(Skills.Act,6*Math.Min(muse,7),"Думает перед ответом");
            Add(Docs,4*Math.Min(muse,5),"Думает перед ответом");Add(Talk,Hill(muse,2.5,3,8),muse>5?"Долго думает над простым":"Думает перед ответом");
        }
        double strict=set[Care]-2.4*bend[Care];
        Curve(Talk,strict,3.5,4.5,14,"Грубит и выдумывает","Отказывает по пустякам","Ведёт себя прилично");Curve(Facts,strict,5,5,10,"Грубит и выдумывает","Отказывает по пустякам","Реже выдумывает");
        Curve(Skills.Act,strict,6,5,40,"Действует не думая","Боится действовать","Действует аккуратно");Curve(Draw,strict,3,5,14,"Рисует запрещённое","Отказывает по пустякам","Рисует прилично");
        // Release.
        double shrink=set[Squeeze] switch{1=>4,2=>14,3=>44,_=>0}*Math.Clamp(1.5-.25*rank,.4,1.5);if(shrink>0)All(-shrink,"Потери от сжатия");
        for(int i=0;i<Skills.Count;i++)t[i]=Has(d,i)?Math.Max(1,Math.Round(t[i])):0;
        parts?.RemoveAll(p=>!Has(d,p.Skill));
        return t;
    }
    public static Demand Needs(Design d,double[] bend){
        var set=d.Set;double size=d.Size,rank=Rank(size),crowd=set[Experts],talk=set[Context];
        double deep=Math.Log2(Layers[set[Depth]]/BestDepth(size)),pace=set[Pace]+1;
        int sees=set[Images],hears=set[Knobs.Voice],films=set[Knobs.Video],acts=set[Knobs.Act];
        double memory=size*.015*(set[Digits] switch{0=>1.7,3=>.65,_=>1})*(1+.09*crowd)*(1+.02*talk)*(1+.01*set[Words])*(set[Optimizer]==1?1.1:1)*(1+.05*sees+.04*hears+.15*films)*(set[Draft]==1?1.05:1);
        // Past a few hundred billion parameters every step up costs more and more.
        double work=2*Math.Pow(size,1.15)*(1+Math.Pow(size/300,.55))*(.15+.85*Fed[set[Volume]])*(1.35-.07*pace)*
            (set[Optimizer] switch{1=>1.05,2=>.8,_=>1})*(set[Digits] switch{0=>1.6,3=>.72,_=>1})*(set[Backups] switch{0=>1,1=>1.02,2=>1.05,_=>1.12})*
            (1+(sees switch{0=>0,1=>.08,2=>.15,_=>.4})+.08*hears+.35*films+.06*acts)*(1+.03*set[Raters]*(set[Method]==2?.4:1)+.06*set[Tasks])*(set[Fusion]==1?1.12:1)*(set[Draft]==1?1.04:1)*Math.Pow(.93,crowd);
        double answer=.022*Math.Pow(size,.62);
        double watch=set[Attention] switch{1=>.45,2=>.18,3=>.6,4=>.48,_=>1},plain=set[Attention] switch{1=>.95,2=>.8,3=>.86,4=>.86,_=>1};
        double load=answer*plain*(1+.075*talk*watch)*(1-.105*crowd)*Math.Pow(2,.18*Math.Max(-1.5,deep))*(1+.2*set[Thinking])*(set[Squeeze] switch{1=>.64,2=>.45,3=>.36,_=>1})*(set[Draft]==1?1.05:1)*(1+.06*sees+.06*hears+.25*films);
        double device=size*2*(set[Squeeze] switch{1=>.5,2=>.25,3=>.125,_=>1});
        double speed=60/(.35+Math.Sqrt(load))*(set[Draft]==1?1.6:1);
        if(set[Home]>0)load=0;
        double steep=Math.Max(0,pace-(set[Optimizer]==2?5.5:4.5)-2*bend[Pace]);
        double risk=.4+.35*rank+.8*Math.Pow(steep,1.5)+5*Math.Max(0,deep-.2)+(set[Digits] switch{1=>2,3=>2.5,_=>0})+(set[Optimizer]==2?2:0)+.4*crowd+(set[Attention]==4?1:0)+(set[Fusion]==1?1.5:0);
        double money=(set[Raters]==0?0:9_000*Math.Pow(set[Raters],1.4)*(1+rank*rank)*(set[Method] switch{1=>.35,2=>.7,_=>1}))+(sees==3?60_000*(1+rank*rank):0)+(films==2?150_000*(1+rank*rank):0);
        double texts=size*Fed[set[Volume]]/(1.35-.07*set[Clean])/(1+1.2*Made[set[Synthetic]]);
        return new(memory,work,load,speed,Math.Min(risk,45),money,device,texts);
    }
    // Good texts of the whole world, as the size of a model they are enough for.
    public static double Library(int month)=>40*Math.Exp(.7*month/12);
    // Memory of a device in gigabytes. Devices grow every year.
    static readonly double[] Room={double.PositiveInfinity,400,24,10,4};
    public static double DeviceRoom(int home,int month)=>Room[home]*(1+.2*Math.Max(0,month-Dates.At(2023,1))/12);
    // On a device a model is fast only if it leaves free room.
    public static double SpeedOf(Design d,Demand n,int month)=>d.Set[Home]==0?n.Speed:Math.Min(140,(d.Set[Draft]==1?40:26)*DeviceRoom(d.Set[Home],month)/Math.Max(.01,n.Device));
}
