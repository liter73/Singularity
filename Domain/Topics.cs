using static Singularity.Race.Calendar;
namespace Singularity.Race;

// One study of the research tree. Paper is the month its idea was really published.
// Pull is how much rivals want it. Old names the projects of the first tree it replaces.
public record Topic(string Name,int Paper,int Work,int[] Needs,string Gives,string Story,double Pull,int[] Old=null);
public static class Topics {
    public const int Stable=0,Gated=1,Experts=2,Rotary=3,Flash=4,Grouped=5,Vast=6,
        Clean=7,Laws=8,Corpus=9,Unique=10,CodeBase=11,Volume=12,Synthetic=13,
        Cards=14,Thrift=15,Adapters=16,Transfer=17,Merge=18,Cluster=19,Compact=20,
        People=21,Orders=22,Chain=23,Judge=24,Tools=25,Rules=26,Thinking=27,
        Pupil=28,Search=29,Platform=30,Stream=31,Bits8=32,Draft=33,Bits4=34,Row=7,Ahead=14;
    public static readonly string[] Branches={"Устройство","Данные","Обучение","Доводка","Запуск"};
    // Who moves a branch fastest: researchers, engineers or analysts.
    public static readonly int[] Expert={0,2,1,0,1};
    public static readonly Topic[] All={
        new("Устойчивые слои",At(2019,2,1),8,[],"Все новые модели чуть сильнее, а большие реже ломаются при обучении.","Порядок операций внутри слоя, с которым глубокие сети перестают сбиваться. Так устроена GPT-2.",1),
        new("Слои SwiGLU",At(2020,2,1),12,[0],"Новый вид слоёв в конструкторе: сильнее во всех умениях, обучение на 8 % дороже.","Статья Ноама Шазира «GLU Variants Improve Transformer». Позже такие слои взяли LLaMA и PaLM.",2),
        new("Смесь экспертов",At(2021,1,1),22,[1,14],"Слои, где работает только нужная часть модели: обслуживание на 40 % дешевле, ответы быстрее. Обучать труднее.","Google показала Switch Transformer. На той же идее построена Mixtral.",1.6),
        new("Поворот позиций",At(2021,4,1),14,[1],"Память на 8 тысяч слов. Помогает с документами, кодом и действиями.","RoPE: модель запоминает порядок слов через поворот векторов.",1.2),
        new("Быстрое внимание",At(2022,5,1),18,[3],"Обучение на 15 % дешевле и память на 32 тысячи слов.","FlashAttention считает внимание блоками и не гоняет лишние данные по памяти видеокарты.",1.8,[1]),
        new("Групповое внимание",At(2023,5,1),16,[4],"Обслуживание на 25 % дешевле почти без потери силы.","GQA: головы внимания делят ключи и значения. Так работает Llama 2 70B.",1.2,[2]),
        new("Сверхдлинная память",At(2023,10,1),28,[4],"Память на 200 тысяч слов: целая книга или весь проект с кодом.","Ring Attention раскладывает длинный текст по кольцу видеокарт.",1.1),
        new("Очистка текстов",At(2019,10,1),8,[],"Все новые модели чуть сильнее. Подготовка данных для заказов дешевле.","Для T5 собрали C4: сайты без меню, спама и обрывков.",1.2,[3]),
        new("Законы масштаба",At(2020,1,1),12,[7],"Долгое обучение в конструкторе и более точный прогноз.","OpenAI показала, что ошибка падает предсказуемо, если растить модель и данные вместе.",1.3),
        new("Большой корпус",At(2021,1,1),14,[7],"Разбор текста, тексты и объяснение заметно сильнее.","The Pile: 825 ГБ из книг, статей, форумов и документов в открытом доступе.",1.5,[4]),
        new("Отбор без повторов",At(2021,7,1),14,[9],"Все новые модели сильнее: они учат язык, а не заучивают копии.","Исследователи нашли в популярном наборе одно предложение, повторённое больше 60 тысяч раз.",1.6),
        new("Корпус кода",At(2021,7,1),16,[9],"Код намного сильнее, действия немного сильнее.","Codex научился программировать на открытых репозиториях GitHub.",1.5),
        new("Точный объём данных",At(2022,3,1),20,[8,10],"Маленькие и средние модели намного сильнее, обучение на 10 % дешевле.","Chinchilla: модель в четыре раза меньше, но с большим объёмом текста обошла гигантов.",2.2),
        new("Синтетические учебники",At(2023,6,1),24,[11,12],"Новый источник данных в конструкторе. Помогает коду и объяснению, но в меру.","Phi-1 училась на учебниках, которые написала другая модель.",1.5),
        new("Обучение на многих картах",At(2019,9,1),10,[],"Открывает большие модели.","Megatron-LM делит одну модель между видеокартами.",2.2),
        new("Экономия памяти",At(2019,10,1),12,[14],"Любое обучение на 10 % дешевле.","ZeRO убирает лишние копии параметров на соседних картах.",1.5),
        new("Адаптеры LoRA",At(2021,6,1),14,[14],"Модели на открытой основе сильнее и дешевле.","Вместо всей модели обучается небольшая надстройка.",1,[0,5]),
        new("Перенос настроек",At(2022,3,1),16,[15],"Большие модели ломаются вдвое реже, прогноз почти не ошибается.","Настройки подбирают на маленькой копии и переносят на большую.",1.4),
        new("Слияние моделей",At(2022,3,1),16,[16],"Новая модель перенимает опыт прошлых: сильнее в умениях, которые вы уже обучали.","Model soups: среднее нескольких моделей оказалось лучше каждой из них.",1.4),
        new("Сверхбольшой кластер",At(2022,4,1),40,[17],"Открывает огромные модели. Дорого, но рекорды ставят они.","Google обучила PaLM сразу на 6144 ускорителях.",1.6),
        new("Компактные числа",At(2022,9,1),18,[17],"Любое обучение на 15 % дешевле.","Формат FP8: числа вдвое короче, карта считает вдвое больше.",1.6),
        new("Оценки людей",At(2019,9,1),10,[],"Доводка: люди выбирают лучшие ответы. Общение и тексты сильнее.","OpenAI дообучила языковую модель на оценках людей: они выбирали лучший из ответов.",2),
        new("Обучение на инструкциях",At(2021,9,1),16,[21],"Доводка: вдвое меньше потерь у моделей с несколькими умениями. Плюс одно место для доводки.","FLAN: модель учат выполнять задания, написанные обычными словами.",2),
        new("Цепочка рассуждений",At(2022,1,1),16,[22],"Доводка: модель решает по шагам. Код и объяснение сильнее, ответы дороже.","Оказалось, модель считает точнее, если записывает ход решения.",1.6),
        new("Модель-оценщик",At(2022,3,1),20,[22],"Доводка «Оценки людей» работает вдвое сильнее и помогает объяснять.","InstructGPT: отдельная модель учится предсказывать оценку человека. Из этого вырос ChatGPT.",2.1),
        new("Работа с инструментами",At(2022,10,1),20,[23],"Доводка: модель сама нажимает кнопки и ищет данные. Действия намного сильнее.","ReAct чередует рассуждение и действие.",1.8),
        new("Правила поведения",At(2022,12,1),18,[24],"Доводка: клиенты доверяют быстрее. Плюс одно место для доводки.","Constitutional AI: модель проверяет себя по списку правил.",1.5),
        new("Долгие размышления",At(2024,9,1),40,[23,26],"Доводка: огромный прирост в коде, объяснении и действиях. Отвечает медленно и дорого.","OpenAI o1 думает перед ответом и решает олимпиадные задачи.",2),
        new("Учитель и ученик",At(2019,10,1),10,[],"Лёгкие копии вашей большой модели за полцены.","DistilBERT меньше на 40 % и быстрее на 60 %, а почти всё понимает.",1.4),
        new("Поиск по документам",At(2020,5,1),14,[28],"Доводка: модель сверяется с источниками. Разбор текста сильнее.","RAG: перед ответом модель находит нужные страницы.",1.4),
        new("Платформа для клиентов",At(2020,6,1),14,[],"Отделы продаж в нишах дешевле на четверть. Продукты и договоры запускать дешевле.","OpenAI открыла API: клиенты подключаются сами.",1.7,[6,7,9,10]),
        new("Потоковая обработка",At(2022,7,1),16,[30],"Обслуживание всех ваших моделей сразу дешевле на 15 %.","Orca добавляет новые запросы в пачку, не дожидаясь остальных.",1.7,[8,11]),
        new("Сжатие до 8 бит",At(2022,8,1),16,[28],"Сжатие в конструкторе: обслуживание на 35 % дешевле почти без потерь.","LLM.int8() уместил модель на 175 миллиардов параметров на обычном сервере.",1.4),
        new("Черновик и проверка",At(2022,11,1),18,[31],"Все ваши модели отвечают вдвое быстрее.","Маленькая модель пишет черновик, большая только проверяет.",1.2),
        new("Сжатие до 4 бит",At(2023,5,1),18,[32],"Сильное сжатие: обслуживание на 55 % дешевле, но модель немного слабее.","QLoRA: 4 бита на число, и модель помещается на одну видеокарту.",1)};
}
public sealed class Lab {
    int[] done=new int[Topics.All.Length];
    double[] part=new double[Topics.All.Length];
    // The minute a study was finished, or 0. Part is the finished share of an open study.
    public int[] Done {get=>done;set{done=value??[];Array.Resize(ref done,Topics.All.Length);}}
    public double[] Part {get=>part;set{part=value??[];Array.Resize(ref part,Topics.All.Length);}}
    public List<int> Plan {get;set;}=new(); // the first one is being studied now
    public int Pace {get;set;}=1;
    public int Since {get;set;}
    public int Spent {get;set;}
    public double Fame {get;set;}
    public int Combos {get;set;} // recipes the studio has stumbled upon
    public bool Knows(int id)=>Done[id]>0;
}
// The first studio to finish a study ahead of its paper. Everybody else sees it once it is open.
public record Discovery(int Id,string Firm,int At,int Opened=0);
public sealed partial class Firm {
    public Lab Lab {get;set;}=new();
}
public sealed partial class World {
    // Off in saves made before the laboratory. Those campaigns keep the old tree and the old maker.
    public bool Labs {get;set;}
    public List<Discovery> Found {get;set;}=new();
    public static readonly (string Name,double Speed,double Price)[] Paces={("Спокойно",.6,.85),("Обычно",1,1),("Рывок",1.5,1.5)};
    public Discovery First(int id)=>Found.Find(d=>d.Id==id);
    // When the idea became public: the real paper or a rival's early publication.
    public int OpenSince(int id)=>First(id) is {Opened:>0} d?Math.Min(d.Opened,Topics.All[id].Paper):Topics.All[id].Paper;
    public int Earliest(int id)=>Math.Max(0,(int)(Origin.AddMinutes(Topics.All[id].Paper).AddMonths(-Topics.Ahead)-Origin).TotalMinutes);
    static double MonthsBetween(int from,int to)=>(to-from)/(30.4*Day);
    // Running ahead of science is hard work. A method everybody uses is cheap to repeat.
    public double Effort(int id){
        double age=MonthsBetween(OpenSince(id),Now);
        return 1.7*Topics.All[id].Work*(age<0?1.3+.08*Math.Min(Topics.Ahead,-age):age<12?1:age<30?.75:.55);
    }
    public double Hands(Specialist p,int branch)=>(1.6+.35*p.Years)*(p.Role==Topics.Expert[branch]?1.5:.8);
    // Points of work a month, before the chosen pace.
    public double Speed(Firm f,int branch)=>4+f.Team.Where(c=>!c.Leaving).Sum(c=>Hands(c.Person,branch))+Math.Min(12,f.Overhead/3000d);
    public int PointPrice()=>500+10*Period;
    public int LabCost(Firm f,int id)=>(int)(Speed(f,id/Topics.Row)*Paces[f.Lab.Pace].Speed*PointPrice()*Paces[f.Lab.Pace].Price);
    public int MonthsLeft(Firm f,int id)=>Math.Max(1,(int)Math.Ceiling((1-f.Lab.Part[id])*Effort(id)/(Speed(f,id/Topics.Row)*Paces[f.Lab.Pace].Speed)-.001));
    // Total price of what is left, at today's speed.
    public int StudyCost(Firm f,int id)=>(int)((1-f.Lab.Part[id])*Effort(id)*PointPrice()*Paces[f.Lab.Pace].Price);
    public string StudyBlock(Firm f,int id){
        if(!Labs)return "Лаборатория появилась в новых партиях";
        if(f.Closed||Over||Period>=Months)return "Партия завершена";
        if(id<0||id>=Topics.All.Length)return "Нет такого исследования";
        if(f.Lab.Knows(id))return "Уже изучено";
        foreach(int need in Topics.All[id].Needs)if(!f.Lab.Knows(need)&&!f.Lab.Plan.Contains(need))return "Сначала изучите «"+Topics.All[need].Name+"»";
        return Now<Earliest(id)?"Идея ещё не созрела":"";
    }
    // Puts a study into the plan. Work already done on the current one is kept.
    public bool Research(Firm f,int id,bool now=false){
        if(StudyBlock(f,id)!=""||now&&Topics.All[id].Needs.Any(n=>!f.Lab.Knows(n)))return false;
        var plan=f.Lab.Plan;
        if(!now&&(plan.Contains(id)||plan.Count>=4))return false;
        if(plan.Count>0&&now&&plan[0]!=id)Progress(f);
        if(plan.Count==0||now&&plan[0]!=id)f.Lab.Since=Now;
        plan.Remove(id);
        if(now)plan.Insert(0,id);else plan.Add(id);
        if(plan.Count>4)plan.RemoveAt(4);
        Prune(f);return true;
    }
    public bool Drop(Firm f,int id){
        if(!f.Lab.Plan.Contains(id))return false;
        if(f.Lab.Plan[0]==id){Progress(f);f.Lab.Since=Now;}
        f.Lab.Plan.Remove(id);Prune(f);return true;
    }
    // Later studies leave the plan together with the ones they need.
    static void Prune(Firm f){
        for(int i=0;i<f.Lab.Plan.Count;i++)
            if(Topics.All[f.Lab.Plan[i]].Needs.Any(n=>!f.Lab.Knows(n)&&f.Lab.Plan.IndexOf(n) is var at&&(at<0||at>i))){f.Lab.Plan.RemoveAt(i);i=-1;}
    }
    public bool SetPace(Firm f,int pace){
        if(pace<0||pace>=Paces.Length||pace==f.Lab.Pace)return false;
        Progress(f);f.Lab.Since=Now;f.Lab.Pace=pace;return true;
    }
    // Work and money for the days since the last settlement. A broke studio waits.
    void Progress(Firm f){
        var lab=f.Lab;
        double share=Math.Clamp((Now-Math.Max(lab.Since,Month(Math.Max(0,Period-1))))/(double)(30.4*Day),0,1.02);
        lab.Since=Now;
        while(share>.001&&lab.Plan.Count>0){
            int id=lab.Plan[0];
            if(Now<Earliest(id))break;
            double speed=Speed(f,id/Topics.Row)*Paces[lab.Pace].Speed,left=(1-lab.Part[id])*Effort(id),done=Math.Min(left,speed*share);
            int bill=(int)Math.Ceiling(done*PointPrice()*Paces[lab.Pace].Price);
            if(f.Cash<bill){if(f==Me)Announce("Лаборатория остановилась: не хватает денег на опыты.");break;}
            if(bill>0){Book(f,-bill,"Исследование · "+Topics.All[id].Name);lab.Spent+=bill;}
            lab.Part[id]+=done/Effort(id);share-=done/speed;
            if(lab.Part[id]>=.999)Learn(f,id);
        }
    }
    void Learn(Firm f,int id,bool early=true){
        var lab=f.Lab;lab.Done[id]=Math.Max(1,Now);lab.Part[id]=1;lab.Plan.Remove(id);
        foreach(int old in Topics.All[id].Old??[]){f.Installed[old]=Math.Max(1,Now);if(old<3)f.Hardware.Tools|=1<<old;}
        if(!early)return;
        string name=Topics.All[id].Name;
        if(Now<OpenSince(id)&&First(id)==null){
            Found.Add(new(id,f.Name,Now));
            Record(f,"Открытие · «"+name+"» раньше всех в мире",f==Me);
            if(f!=Me&&(Character(f)?.Open??1)>=1)Reveal(f,id);
        }else Record(f,"Изучено · "+name);
    }
    public bool CanReveal(Firm f,int id)=>Labs&&!Over&&First(id) is {Opened:0} d&&d.Firm==f.Name&&Now<Topics.All[id].Paper;
    // Fame now against a head start. A secret lasts until somebody else publishes the same idea.
    public bool Reveal(Firm f,int id){
        if(!CanReveal(f,id))return false;
        Found[Found.FindIndex(d=>d.Id==id)]=First(id) with{Opened=Now};
        f.Lab.Fame=Math.Min(100,f.Lab.Fame+10);
        Record(f,"Статья · «"+Topics.All[id].Name+"» теперь доступна всем",true);return true;
    }
    void RunLabs(){
        if(!Labs)return;
        foreach(var f in Firms.Where(f=>!f.Closed)){Progress(f);f.Lab.Fame*=.98;}
    }
    // Late studios have read everything that was public before they opened.
    void Read(Firm f){
        for(int i=0;i<Topics.All.Length;i++)if(MonthsBetween(OpenSince(i),Now)>6)Learn(f,i,false);
    }
    // Rivals want useful studies that cost little work. Pioneers mind the extra effort less.
    public void PlanLab(Firm f){
        if(!Labs||!Trading(f))return;
        int due=f.Commitments();
        SetPace(f,f.Cash>10*due?2:f.Cash>4*due?1:0);
        if(f.Lab.Plan.Count>0||f.Cash<3*due)return;
        int me=Firms.IndexOf(f);var habit=Character(f);
        double Wish(int id){
            double want=Topics.All[id].Pull*Mix(unchecked(Seed*733+me*97+id*31),.6,1.5),effort=Effort(id);
            if(Now<OpenSince(id))want*=habit?.Large>=1.5?1.2:.8;
            return want/effort;
        }
        int pick=Enumerable.Range(0,Topics.All.Length).Where(i=>StudyBlock(f,i)=="").OrderByDescending(Wish).FirstOrDefault(-1);
        if(pick>=0)Research(f,pick);
    }
}
