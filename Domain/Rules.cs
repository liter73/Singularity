namespace Singularity;
using static Knobs;
using static Traits;

// Inner abilities of a model. Nobody can see them from outside: people see tests, and every test needs several abilities at once.
public static class Traits {
    public const int Know=0,Tongue=1,Tact=2,Coding=3,Logic=4,Hold=5,Eyes=6,Ears=7,Fancy=8,Self=9,Exact=10,Count=11;
    public static readonly string[] Names={"Знания о мире","Язык","Такт","Программирование","Логика","Удержание","Зрение","Слух","Воображение","Самостоятельность","Точность"};
    public static readonly string[] About={"Сколько фактов модель помнит и насколько они верны.","Насколько свободно она пишет на разных языках.","Как хорошо она понимает, чего хочет собеседник.",
        "Знает ли она языки программирования и чужой код.","Может ли она вывести новое из известного.","Держит ли она в голове длинный текст и не теряет ли нить.","Что она различает на изображениях.","Слышит ли она слова и интонацию.",
        "Может ли она придумать и показать то, чего не видела.","Доводит ли она дело до конца без подсказок.","Проверяет ли она себя и признаёт ли, что не знает."};
}
// Everything the maker shows apart from the tests. Work is reading, Drill is power for lessons. Money is paid once, risk is the chance of a setback in a month.
public readonly record struct Demand(double Memory,double Work,double Drill,double Load,double Speed,double Risk,double Money,double Device,double Texts);
public record Part(int Trait,string Why,double Points);
// One task that people understand, and the mark at which a model solves half of such tasks.
public record Exam(string Name,double Level);

// These are the rules of a game, not a calculation of real training. An ability grows from what the network can hold,
// what it has read about this side of the world, how long it has been learning and what it was taught afterwards.
// All points are invented; the peaks move with the other settings and a little with every new campaign.
public static class Rules {
    public const double Smallest=.1,Largest=100_000;
    public static double Rank(double size)=>Math.Log10(size/Smallest); // 0 for the smallest model, 6 for the largest
    // Points for size. Every doubling is worth the same.
    public static double Strength(double size)=>100+40*Math.Log2(1+size/Smallest);
    public static double BestDepth(double size)=>10+16*Rank(size);
    static double Hill(double x,double peak,double width,double height){double d=(x-peak)/width;return height*Math.Max(-1.6,1-d*d);}
    static readonly double[] Loss={.6,.33,.14,.04};
    public static double Setback(Design d)=>Loss[d.Set[Backups]];

    // What every kind of text teaches: sites, books, talks, code, science. A row gives nothing special when all shares are equal.
    static readonly double[][] diet=[[1,.8,.2,.1,.9],[.7,.9,.7,0,.3],[.4,.3,1,0,.1],[.15,0,0,1,.2],[.05,.2,0,.6,1],[.1,1,.2,.6,.4],[1,.2,0,0,.4],[.3,.2,1,0,0],[.9,.6,.2,0,0],[.3,0,.2,1,.4],[.2,.4,0,.2,1]];
    static readonly string[] sides={"о мире","на разных языках","из разговоров","программ","с задачами","длинных","с подписями к картинкам","живой речи","с описаниями","о работе по шагам","проверенных"};
    // When an ability ripens during the training: language comes first, logic last.
    static readonly double[] ripe=[1,.5,.6,1.1,1.7,1,.8,.8,1,1.4,1.3];
    static readonly (double Peak,double Height)[] deepest=[(-.15,22),(-.3,18),(-.35,16),(.15,32),(.35,46),(.05,22),(-.1,22),(-.3,20),(-.2,24),(.2,26),(0,20)];
    static readonly (double Peak,double Height)[] washed=[(6.5,.55),(5,.35),(3.5,.3),(6,.4),(6.5,.45),(5,.3),(5.5,.4),(4,.3),(4.5,.4),(5.5,.35),(7,.6)];
    // Numeric inputs for other presentations and rule conformance tests.
    public static (double Peak,double Height) DepthCurve(int trait)=>deepest[trait];
    public static (double Peak,double Height) CleanCurve(int trait)=>washed[trait];
    public static double Diet(int trait,int source)=>diet[trait][source];
    public static double Ripeness(int trait)=>ripe[trait];
    // Every next page of the same kind says less that is new.
    static double Taken(double share)=>.2*Math.Pow(share/.2,.65);
    // Doublings of useful reading into points: hunger hurts more than plenty helps.
    static double Fed(double x)=>x<0?-38*Math.Pow(-x,1.12):44*(1-Math.Exp(-.7*x));

    // Bends say how far the peak of every setting has moved, from -1 to 1. Without a list of parts only the sums are made.
    public static double[] Minds(Design d,double[] bend,double done=1,List<Part> parts=null){
        var t=new double[Traits.Count];var set=d.Set;double rank=Rank(d.Size);
        void Add(int trait,double points,string why){t[trait]+=points;if(parts!=null&&Math.Abs(points)>=.5)parts.Add(new(trait,why,points));}
        void Curve(int trait,double x,double peak,double width,double height,string low,string high,string good){
            double p=Hill(x,peak,width,height);Add(trait,p,p>=height*.3?good:x<peak?low:high);}
        void Some(double points,string why,params int[] traits){foreach(int i in traits)Add(i,points,why);}
        void All(double points,string why){for(int i=0;i<Traits.Count;i++)Add(i,points,why);}

        // What the network can hold.
        All(Strength(d.Size),$"Размер: {Dates.Short(d.Size*1e9)}");
        double deep=Math.Log2(Layers[set[Depth]]/BestDepth(d.Size))-.8*bend[Depth];
        for(int i=0;i<Traits.Count;i++)Curve(i,deep,deepest[i].Peak,1.15,deepest[i].Height,"Мало слоёв для такой работы","Слоёв больше, чем нужно","Глубина подходит размеру");
        int look=set[Attention],talk=set[Context];
        if(look==1){Add(Hold,-34,"Окно видит только соседние слова");Add(Logic,-8,"Окно видит только соседние слова");Add(Self,-8,"Окно видит только соседние слова");}
        if(look==2){Add(Hold,18,"Mamba легко держит длинное");Add(Logic,-26,"Mamba хуже связывает далёкие мысли");Add(Coding,-14,"Mamba хуже связывает далёкие мысли");Add(Exact,-8,"Mamba забывает мелочи");}
        if(look==3)All(-5,"GQA чуть менее точна");
        double crowd=set[Experts];
        if(crowd>0){
            double best=Math.Max(0,(rank-2.9)*3.2+1.5*bend[Experts]),extra=Math.Max(0,crowd-best);
            All(3*Math.Min(crowd,best),"Эксперты делят работу");if(extra>0)All(-6*Math.Pow(extra,1.25),"Экспертов больше, чем нужно такому размеру");
            if(Knobs.Fed[set[Volume]]<1+.05*crowd)Some(-3*crowd,"Экспертам не хватает текстов",Know,Tongue,Tact,Coding,Logic);
        }
        // Long talk needs long texts.
        double books=d.Share(Books),held=talk>5&&books<.12+.012*talk?.35:1;string far=held<1?"Длинная память без книг в текстах":"Память разговора: "+All_(Context,talk);
        Add(Hold,held*15*talk-20,far);Add(Self,held*5*Math.Min(talk,10),far);Add(Coding,held*3*Math.Min(talk,8),far);Add(Logic,held*2*Math.Min(talk,8),far);Add(Tact,held*3*Math.Min(talk,6),far);
        double tongue=1+.75*rank+1.5*bend[Words];const string few="Словарь мал",many="Словарь велик для модели",fair="Словарь подходит размеру";
        Curve(Tongue,set[Words],tongue+.4,2.2,24,few,many,fair);Curve(Tact,set[Words],tongue+.6,2.2,12,few,many,fair);Curve(Know,set[Words],tongue,2.4,10,few,many,fair);
        Curve(Coding,set[Words],tongue-1,2.4,12,few,many,fair);Curve(Ears,set[Words],tongue+1,2.2,14,few,many,fair);
        // Senses take a part of the network from the rest, large models hardly notice it.
        double strain=Math.Clamp(1.75-.27*rank,.25,1.6);int[] rest=[Know,Tongue,Tact,Coding,Logic,Exact];
        if(set[Images]>0)Some(-(set[Images]==1?9:set[Images]==2?13:20)*strain,"Часть сети занята картинками",rest);
        if(set[Knobs.Voice]>0)Some(-8*set[Knobs.Voice]*strain,"Часть сети занята речью",rest);
        if(set[Knobs.Video]>0)Some(-13*set[Knobs.Video]*strain,"Часть сети занята видео",rest);
        if(set[Knobs.Act]>0)Some(-5*set[Knobs.Act]*strain,"Часть сети занята действиями",rest);
        if(set[Images]>0)Add(Eyes,set[Images]==1?20:28,"Учится видеть");if(set[Images]==3)Add(Fancy,15,"Учится рисовать");if(set[Knobs.Voice]>0)Add(Ears,set[Knobs.Voice]==2?32:8,"Учится слушать");
        if(set[Knobs.Video]>0){Add(Eyes,10,"Кадры учат видеть движение");Add(Fancy,set[Knobs.Video]==2?20:0,"Учится снимать");}if(set[Knobs.Act]>0)Add(Self,set[Knobs.Act]==2?30:-6,"Учится действовать");
        if(set[Fusion]==1){
            Some(36,"Единая сеть для всех чувств",Eyes,Ears,Fancy);
            if(set[Images]+set[Knobs.Voice]+set[Knobs.Video]>0)Some(rank<3.4?-16:5,rank<3.4?"Модель мала, чтобы учить всё сразу":"Чувства помогают понимать мир",rest);
            else Some(-12,"Единая сеть без картинок и речи",rest);
        }
        // What it has read. Volume, share and cleanness multiply, so they are counted together in doublings.
        double much=Math.Log2(Knobs.Fed[set[Volume]])-.4*bend[Volume],wash=set[Clean]-3*bend[Clean],fake=set[Synthetic]>0?Made[set[Synthetic]]-.14*bend[Synthetic]:0;bool checks=set[Tasks]>=3;
        for(int i=0;i<Traits.Count;i++){
            double share=0,even=0;for(int k=0;k<Sources.Length;k++){share+=diet[i][k]*Taken(d.Share(Sources[k]));even+=diet[i][k]/Sources.Length;}
            double x=0,was=0;
            void Read(double doublings,string why){x+=doublings;double now=Fed(x);Add(i,now-was,why);was=now;}
            Read(much,much<0?"Прочитала меньше, чем нужно такому размеру":"Прочитала больше обычного");
            double part=Math.Log2(Math.Max(.03,share/even));Read(part,part<0?$"Мало текстов {sides[i]}":$"Много текстов {sides[i]}");
            double neat=washed[i].Height*Math.Max(-1.6,1-Math.Pow((wash-washed[i].Peak)/4.5,2));Read(neat,neat>0?"Чистые тексты":wash<washed[i].Peak?"Мусор в текстах":"Слишком строгий отбор: живых текстов мало");
            if(fake>0){
                (double peak,double gain)=i switch{Coding=>(checks?.4:.2,checks?.8:.45),Logic=>(checks?.4:.2,checks?.9:.45),Exact=>(.25,.3),Self=>(checks?.35:.2,.4),Tact=>(.15,.25),Eyes or Ears or Hold=>(.15,.15),_=>(.12,.2)};
                double help=Math.Max(-2.5,1-Math.Pow((fake-peak)/peak,2))*gain;Read(help,help>=0?"Искусственные тексты дают примеры":"Повторяет чужую модель");
            }
            // An unfinished training leaves the late abilities raw.
            if(done<1)Read(ripe[i]*Math.Log2(Math.Clamp(done,.05,1)),ripe[i]>1.2?"Обучение прервано, эта способность созревает последней":"Обучение прервано");
        }
        double noise=d.Share(Talks);if(noise>.4)Some(-120*(noise-.4),"Слишком много болтовни",Know,Exact);
        // How it was trained.
        double rush=set[Pace]+1-2.2*bend[Pace],calm=5-1.5*Math.Max(0,deep)+(set[Optimizer]==2?1.5:0);
        for(int i=0;i<Traits.Count;i++)Curve(i,rush,calm,4,16,"Слишком робкий темп","Слишком резкий темп","Удачный темп");
        if(set[Optimizer]==1)All(9,"AdamW меньше зубрит");
        if(set[Digits]==3){All(-6,"Числа FP8 округляют");Add(Exact,-6,"Числа FP8 округляют");}
        // Lessons after reading.
        if(set[Raters]>0){
            double kind=set[Raters]-2.8*bend[Raters],force=set[Method] switch{1=>.85,2=>.92,_=>1};const string less="Мало оценок людей",flat="Модель поддакивает";
            Curve(Tact,kind,6.5,6,62*force,less,flat,"Люди научили её общаться");Curve(Ears,kind,6,6,30*force,less,flat,"Люди научили её общаться");
            Curve(Tongue,kind,5,6,24*force,less,flat,"Пишет так, как просят");Curve(Fancy,kind,6,6,30*force,less,"Рисует одно и то же","Рисует так, как просят");
            if(kind>7)Some(-9*(kind-7),"Модель поддакивает вместо правды",Know,Exact);
            if(set[Method]==1)Add(Exact,10,"Проверяет себя по списку правил");
            // Strict rules and the wish to please pull in different directions.
            double quarrel=Math.Max(0,set[Raters]+set[Care]-13);if(quarrel>0&&set[Method]!=1)Add(Tact,-9*quarrel,"Приятность спорит с осторожностью");
        }
        if(set[Tasks]>0){
            double drill=set[Tasks]-2.8*bend[Tasks],use=.45+.55*Math.Min(1,set[Thinking]/5.0);const string less="Мало задач с проверкой",much_="Натаскана на задачи, но не понимает их",good="Задачи с проверкой";
            Curve(Logic,drill,7,7,98*use,less,much_,good);Curve(Coding,drill,6.5,7,72*use,less,much_,good);Curve(Self,drill,6,7,62*use,less,much_,good);Curve(Exact,drill,5.5,6,40*use,less,much_,good);
            Add(Tact,-4.5*set[Tasks],"Стала суше от задач");Add(Tongue,-2.5*set[Tasks],"Стала суше от задач");
        }
        // A model has only so much room: too many lessons push out what it has read.
        double load=set[Raters]+set[Tasks]-11-1.2*rank;if(load>0)Some(-7*load,"Уроки вытеснили прочитанное",Know,Tongue,Fancy);
        if(set[Thinking]>0){
            double muse=set[Thinking];const string why="Думает перед ответом";Add(Logic,9*Math.Min(muse,8),why);Add(Coding,6*Math.Min(muse,7),why);Add(Self,6*Math.Min(muse,7),why);Add(Exact,6*Math.Min(muse,6),why);
            Add(Hold,4*Math.Min(muse,6),why);Add(Tact,Hill(muse,2.5,3,8),muse>5?"Долго думает над простым":why);
        }
        double strict=set[Care]-2.4*bend[Care];
        Curve(Tact,strict,3.5,4.5,14,"Грубит и спорит","Отказывает по пустякам","Ведёт себя прилично");Curve(Exact,strict,5.5,5,22,"Выдумывает и не признаётся","Сомневается во всём","Признаёт, что не знает");
        Curve(Self,strict,6,5,34,"Действует не думая","Боится действовать","Действует аккуратно");Curve(Fancy,strict,3,5,14,"Рисует запрещённое","Отказывает по пустякам","Рисует прилично");
        // Release.
        double shrink=set[Squeeze] switch{1=>4,2=>14,3=>44,_=>0}*Math.Clamp(1.5-.25*rank,.4,1.5);if(shrink>0){All(-shrink,"Потери от сжатия");Some(-.5*shrink,"Потери от сжатия",Exact,Logic);}
        return t;
    }
    static string All_(int knob,int level)=>Knobs.All[knob].Levels[level].Name;

    // What a test asks for. The weakest ability holds a test back, a strong one cannot replace it.
    public static readonly (int Trait,double Part)[][] Asks=[
        [(Know,.7),(Exact,.3)],[(Tongue,.65),(Tact,.15),(Hold,.2)],[(Tact,.5),(Tongue,.3),(Exact,.2)],[(Coding,.5),(Logic,.3),(Hold,.2)],[(Logic,.7),(Exact,.2),(Hold,.1)],
        [(Eyes,.75),(Know,.25)],[(Eyes,.4),(Hold,.35),(Exact,.25)],[(Fancy,.8),(Tongue,.2)],[(Ears,.7),(Tact,.3)],[(Eyes,.4),(Fancy,.3),(Hold,.3)],[(Self,.5),(Logic,.25),(Coding,.15),(Exact,.1)]];
    public const double Chain=60;
    static readonly double[] shift=new double[Skills.Count];
    public static bool Has(Design d,int skill)=>skill switch{Skills.Sight=>d.Set[Images]>0,Skills.Docs=>d.Set[Images]==2||d.Set[Images]==3,Skills.Draw=>d.Set[Images]==3,Skills.Voice=>d.Set[Knobs.Voice]>0,Skills.Video=>d.Set[Knobs.Video]>0,Skills.Act=>d.Set[Knobs.Act]>0,_=>true};
    public static double[] Tests(Design d,double[] minds){
        var t=new double[Skills.Count];
        for(int i=0;i<t.Length;i++)if(Has(d,i)){double sum=0;foreach(var (trait,part) in Asks[i])sum+=part*Math.Exp(-minds[trait]/Chain);t[i]=Math.Max(1,Math.Round(shift[i]-Chain*Math.Log(sum)));}
        return t;
    }
    // How much every ability holds this test back, all together one.
    public static double[] Brakes(int skill,double[] minds){
        var a=Asks[skill].Select(x=>x.Part*Math.Exp(-minds[x.Trait]/Chain)).ToArray();double all=a.Sum();return a.Select(x=>x/all).ToArray();
    }
    public static readonly Exam[][] Exams=[
        [new("Назвать столицу страны",250),new("Ответить на вопрос викторины",430),new("Найти ошибку в учебнике",690),new("Ответить как врач-специалист",930)],
        [new("Закончить предложение",230),new("Перевести письмо",420),new("Написать статью без правки",640),new("Написать главу романа",950)],
        [new("Поддержать короткий разговор",300),new("Успокоить сердитого клиента",500),new("Объяснить сложное ребёнку",700),new("Вести переговоры",960)],
        [new("Дописать строку программы",330),new("Написать функцию",520),new("Починить чужой проект",780),new("Сделать программу с нуля",1_000)],
        [new("Решить задачу для младших классов",380),new("Решить уравнение по шагам",570),new("Решить олимпиадную задачу",820),new("Доказать новую теорему",1_090)],
        [new("Отличить кошку от собаки",280),new("Описать фотографию",440),new("Прочитать график",650),new("Заметить болезнь на снимке",880)],
        [new("Прочитать чек",380),new("Собрать таблицу из скана",560),new("Сверить два договора",760),new("Проверить годовой отчёт",980)],
        [new("Нарисовать простой предмет",360),new("Нарисовать сцену по описанию",520),new("Написать слова без ошибок",700),new("Сделать макет журнала",920)],
        [new("Записать чёткую речь",340),new("Записать спор двух людей",510),new("Говорить без пауз",680),new("Передать иронию голосом",900)],
        [new("Узнать, что происходит в ролике",360),new("Найти нужную минуту",540),new("Пересказать фильм",740),new("Снять сцену без ошибок",960)],
        [new("Найти сведения в интернете",430),new("Заказать билет",640),new("Работать за компьютером час",850),new("Вести проект неделю",1_080)]];
    // Part of such tasks that a model solves.
    public static double Solved(Exam e,double score)=>score<=0?0:1/(1+Math.Exp((e.Level-score)/32));

    public static Demand Needs(Design d,double[] bend){
        var set=d.Set;double size=d.Size,rank=Rank(size),crowd=set[Experts],talk=set[Context];
        double deep=Math.Log2(Layers[set[Depth]]/BestDepth(size)),pace=set[Pace]+1;
        int sees=set[Images],hears=set[Knobs.Voice],films=set[Knobs.Video],acts=set[Knobs.Act];
        double memory=size*.015*(set[Digits] switch{0=>1.7,3=>.65,_=>1})*(1+.09*crowd)*(1+.02*talk)*(1+.01*set[Words])*(set[Optimizer]==1?1.1:1)*(1+.05*sees+.04*hears+.15*films)*(set[Draft]==1?1.05:1);
        // Past a few hundred billion parameters every step up costs more and more.
        double work=.8*Math.Pow(size,1.25)*(1+Math.Pow(size/200,.6))*Math.Pow(Math.Max(1,size/3),.55)*(.15+.85*Knobs.Fed[set[Volume]])*(1.35-.07*pace)*
            (set[Optimizer] switch{1=>1.05,2=>.8,_=>1})*(set[Digits] switch{0=>1.6,3=>.72,_=>1})*(set[Backups] switch{0=>1,1=>1.02,2=>1.05,_=>1.12})*
            (1+(sees switch{0=>0,1=>.08,2=>.15,_=>.4})+.08*hears+.35*films+.06*acts)*(set[Fusion]==1?1.12:1)*(set[Draft]==1?1.04:1)*Math.Pow(.93,crowd);
        double drill=work*(.03*set[Raters]*(set[Method]==2?.4:1)+.06*set[Tasks]);
        double answer=.022*Math.Pow(size,.62);
        double watch=set[Attention] switch{1=>.45,2=>.18,3=>.6,4=>.48,_=>1},plain=set[Attention] switch{1=>.95,2=>.8,3=>.86,4=>.86,_=>1};
        double slow=answer*plain*(1+.075*talk*watch)*(1-.105*crowd)*Math.Pow(2,.18*Math.Max(-1.5,deep))*(1+.2*set[Thinking])*(set[Squeeze] switch{1=>.64,2=>.45,3=>.36,_=>1})*(set[Draft]==1?1.05:1)*(1+.06*sees+.06*hears+.25*films),load=slow*1.2*Math.Pow(size,.12);
        double device=size*2*(set[Squeeze] switch{1=>.5,2=>.25,3=>.125,_=>1});
        double speed=60/(.35+Math.Sqrt(slow))*(set[Draft]==1?1.6:1);
        if(set[Home]>0)load=0;
        double steep=Math.Max(0,pace-(set[Optimizer]==2?5.5:4.5)-2*bend[Pace]);
        double risk=.4+.35*rank+.8*Math.Pow(steep,1.5)+5*Math.Max(0,deep-.2)+(set[Digits] switch{1=>2,3=>2.5,_=>0})+(set[Optimizer]==2?2:0)+.4*crowd+(set[Attention]==4?1:0)+(set[Fusion]==1?1.5:0);
        double money=(set[Raters]==0?0:9_000*Math.Pow(set[Raters],1.4)*(1+rank*rank)*(set[Method] switch{1=>.35,2=>.7,_=>1}))+(sees==3?60_000*(1+rank*rank):0)+(films==2?150_000*(1+rank*rank):0);
        double texts=size*Knobs.Fed[set[Volume]]/(1.35-.07*set[Clean])/(1+1.2*Made[set[Synthetic]]);
        return new(memory,work,drill,load,speed,Math.Min(risk,45),money,device,texts);
    }
    // However many servers there are, a larger model reads longer.
    public static double Reading(double size)=>.4+2.85*Rank(Math.Max(Smallest,size));
    // Engineers that a model of this size keeps busy.
    public static double Team(double size)=>3+Math.Exp(1.25*(Rank(size)-.35));
    // Good texts of the whole world, as the size of a model they are enough for.
    public static double Library(int month)=>40*Math.Exp(.7*month/12);
    // Memory of a device in gigabytes. Devices grow every year.
    static readonly double[] Room={double.PositiveInfinity,400,24,10,4};
    public static double DeviceRoom(int home,int month)=>Room[home]*(1+.2*Math.Max(0,month-Dates.At(2023,1))/12);
    // On a device a model is fast only if it leaves free room.
    public static double SpeedOf(Design d,Demand n,int month)=>d.Set[Home]==0?n.Speed:Math.Min(140,(d.Set[Draft]==1?40:26)*DeviceRoom(d.Set[Home],month)/Math.Max(.01,n.Device));
}
