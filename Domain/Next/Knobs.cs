namespace Singularity.Next;

public static class Skills {
    public const int Facts=0,Text=1,Talk=2,Code=3,Reason=4,Sight=5,Docs=6,Draw=7,Voice=8,Video=9,Act=10,Count=11;
    // The first five come from texts, every other one needs an ability of its own.
    public const int Written=5;
    public static readonly string[] Names={"Знания","Тексты","Общение","Код","Рассуждения","Картинки","Документы","Рисование","Речь","Видео","Действия"};
}
// A level of a setting: what the player reads, when the world learns it and what it means.
public record Level(string Name,int From=0,string About="");
// Every decision of the maker is one setting with a row of levels. A smooth one has a best point somewhere in the middle.
public record Knob(string Name,int Group,string About,Level[] Levels,int Start,bool Smooth=true);

// Names of the technologies are real. Points, peaks and penalties are the rules of a game.
public static class Knobs {
    public const int Size=0,Depth=1,Attention=2,Experts=3,Context=4,Words=5,
        Images=6,Voice=7,Video=8,Act=9,Fusion=10,
        Volume=11,Web=12,Books=13,Talks=14,Code=15,Science=16,Clean=17,Synthetic=18,
        Pace=19,Optimizer=20,Digits=21,Backups=22,
        Raters=23,Method=24,Tasks=25,Thinking=26,Care=27,
        Squeeze=28,Draft=29,Home=30,Count=31;
    public static readonly string[] Groups={"Устройство","Чувства","Тексты","Обучение","Доводка","Выпуск"};
    public static readonly string[] GroupNotes={"Размер и строение модели","Что она видит, слышит и делает","На чём она учится","Как проходит обучение","Чему учат после чтения","В каком виде её получат люди"};
    public const int SizeSteps=240;
    public static double SizeOf(int level)=>Rules.Smallest*Math.Pow(Rules.Largest/Rules.Smallest,level/(double)SizeSteps);
    public static readonly double[] Layers={6,8,12,16,20,24,32,40,48,56,64,72,80,96,112,128,160};
    public static readonly double[] Memory={.5,1,2,4,8,16,32,64,128,256,512,1000,2000};
    public static readonly double[] Fed={.25,.5,.75,1,1.25,1.5,2,2.5,3,4};
    public static readonly double[] Made={0,.05,.1,.2,.3,.4,.5,.6,.7};
    static readonly int[] MemoryFrom={0,0,Dates.At(2020,6),Dates.At(2022,3),Dates.At(2022,11),Dates.At(2023,3),Dates.At(2023,3),Dates.At(2023,8),Dates.At(2023,11),Dates.At(2024,3),Dates.At(2024,6),Dates.At(2024,9),Dates.At(2025,6)};
    static Level[] Steps(int from=0,string none="нет",int first=0)=>Enumerable.Range(0,11).Select(i=>new Level(i==0?none:i.ToString(),i==0?0:from)).ToArray();
    static Level[] Parts()=>Enumerable.Range(0,11).Select(i=>new Level(i==0?"нет":i.ToString())).ToArray();

    public static readonly Knob[] All={
        new("Размер",0,"Сколько параметров у модели. Больше параметров дают больше сил, но их дольше учить и дороже держать.",
            Enumerable.Range(0,SizeSteps+1).Select(i=>new Level(Dates.Short(SizeOf(i)*1e9))).ToArray(),40),
        new("Глубина",0,"Через сколько слоёв проходит мысль. Глубокая модель лучше рассуждает, но отвечает медленнее и чаще срывается в обучении.",
            Layers.Select(l=>new Level(l+" "+(l%100 is >10 and <15?"слоёв":(l%10) switch{1=>"слой",2 or 3 or 4=>"слоя",_=>"слоёв"}))).ToArray(),5),
        new("Внимание",0,"Как модель следит за тем, что было сказано раньше. От этого зависит цена длинного разговора.",[
            new("Полное",0,"Каждое слово смотрит на каждое. Точно, но длинный разговор стоит дорого."),
            new("Скользящее окно",Dates.At(2020,4),"Слово видит только соседей. Дёшево, но длинные документы страдают."),
            new("Mamba с вниманием",Dates.At(2023,12),"Память течёт сквозь текст. Самый дешёвый длинный разговор, рассуждения слабее."),
            new("GQA",Dates.At(2023,5),"Несколько взглядов делят одну память. Дешевле полного, почти без потерь."),
            new("MLA",Dates.At(2024,5),"Память хранится сжатой. Дёшево и точно, но обучение капризнее.")],0,false),
        new("Эксперты",0,"Модель делится на группы, и на вопрос отвечают только нужные. Ответ дешевеет, но группам нужны размер, память и много текстов.",
            Enumerable.Range(0,8).Select(i=>new Level(i==0?"нет":(1<<i)+(i==1||i==2?" группы":" групп"),i==0?0:i<4?Dates.At(2021,1):i<6?Dates.At(2023,12):Dates.At(2024,12))).ToArray(),0),
        new("Память разговора",0,"Сколько слов модель держит в голове. Нужна для документов, кода и действий. Без книг в текстах почти не работает.",
            Memory.Select((m,i)=>new Level(m<1?"500 слов":m>=1000?m/1000+" млн слов":m+" тыс. слов",MemoryFrom[i])).ToArray(),1),
        new("Словарь",0,"Из скольких кусочков модель складывает слова. Большой словарь нужен для языков и крупных моделей, маленькой он мешает.",
            new[]{8,16,32,50,100,200,300}.Select(v=>new Level(v+" тыс.")).ToArray(),2),

        new("Картинки",1,"Что модель делает с изображениями. Каждое умение забирает часть силы у остальных.",[
            new("нет"),new("Понимает",Dates.At(2021,1),"Описывает и сравнивает фотографии."),
            new("Читает документы",Dates.At(2023,3),"Разбирает сканы, таблицы и чертежи. Любит длинную память."),
            new("Ещё и рисует",Dates.At(2022,8),"Создаёт изображения. Нужны права на картинки и намного больше обучения.")],0,false),
        new("Речь",1,"Понимать голос и отвечать голосом. Собеседники ценят скорость.",[
            new("нет"),new("Понимает",Dates.At(2022,9),"Превращает речь в текст: субтитры и звонки."),new("Говорит",Dates.At(2024,5),"Ведёт живой разговор голосом.")],0,false),
        new("Видео",1,"Самое дорогое умение: нужны большой пул и длинная память.",[
            new("нет"),new("Понимает",Dates.At(2024,2),"Пересказывает и ищет по записи."),new("Создаёт",Dates.At(2024,12),"Снимает ролики по описанию.")],0,false),
        new("Действия",1,"Модель сама пользуется программами. Помогают размышления, задачи с проверкой и осторожность.",[
            new("нет"),new("Вызывает программы",Dates.At(2023,3),"Ищет, считает и запускает код."),new("Работает за компьютером",Dates.At(2024,10),"Видит экран и нажимает кнопки.")],0,false),
        new("Соединение",1,"Как зрение и слух связаны с языком.",[
            new("Отдельные части",0,"Готовые глаза и уши пристёгнуты к языковой модели. Просто и дёшево."),
            new("Единая модель",Dates.At(2024,5),"Одна сеть учится всему сразу. Чувства сильнее, но небольшой модели тяжело.")],0,false),

        new("Объём текстов",2,"Сколько прочитает модель по сравнению с привычным для её размера. Мало текстов оставят её недоученной, лишние тратят мощность.",
            Fed.Select(v=>new Level(v*100+" % нормы")).ToArray(),3),
        new("Сайты",2,"Доля страниц из интернета. Дают знания обо всём понемногу.",Parts(),5),
        new("Книги",2,"Доля книг. Учат писать и держать длинную мысль.",Parts(),5),
        new("Разговоры",2,"Доля форумов и переписки. Учат общаться, но вместе с ошибками людей.",Parts(),5),
        new("Программы",2,"Доля кода. Учат программировать и немного рассуждать.",Parts(),5),
        new("Наука и задачи",2,"Доля статей, учебников и задач. Учат рассуждать.",Parts(),5),
        new("Очистка",2,"Насколько строго отбирать тексты. Чистые тексты полезнее, но их остаётся меньше.",Steps(),4),
        new("Искусственные тексты",2,"Доля текстов, которые написала другая модель. Они спасают, когда настоящих не хватает, но модель начинает повторять сама себя.",
            Made.Select((v,i)=>new Level(i==0?"нет":v*100+" %",i==0?0:Dates.At(2022,12))).ToArray(),0),

        new("Темп",3,"Насколько большими шагами учиться. Быстрый темп экономит месяцы, но обучение может сорваться.",Enumerable.Range(1,10).Select(i=>new Level(i.ToString())).ToArray(),4),
        new("Способ обучения",3,"Правило, по которому модель исправляет свои ошибки.",[
            new("Adam",0,"Проверенный и спокойный."),new("AdamW",0,"Чуть дольше, зато модель меньше зубрит."),
            new("Muon",Dates.At(2024,10),"Заметно быстрее, но чаще срывается.")],0,false),
        new("Точность чисел",3,"Сколько знаков хранит компьютер. Короткие числа экономят память и время.",[
            new("FP32",0,"Полные числа. Надёжно, но медленно и нужно много памяти."),new("FP16",0,"Половина длины. Быстро, иногда обучение срывается."),
            new("BF16",Dates.At(2020,6),"Та же длина, но без срывов."),new("FP8",Dates.At(2024,12),"Совсем короткие числа. Очень быстро, немного хуже качество.")],1,false),
        new("Запасные копии",3,"Как часто сохранять модель во время обучения. Копии занимают время, зато при срыве пропадёт меньше.",[
            new("Раз в месяц",0,"Срыв отнимет больше половины работы."),new("Раз в неделю",0,"Срыв отнимет треть работы."),
            new("Каждый день",0,"Срыв отнимет седьмую часть работы."),new("Каждый час",0,"Срыв почти незаметен, но обучение дольше.")],1,false),

        new("Оценки людей",4,"Люди сравнивают ответы, и модель учится быть приятной. Если перестараться, она начнёт поддакивать.",Steps(Dates.At(2022,1)),0),
        new("Способ доводки",4,"Как оценки людей превращаются в поведение.",[
            new("RLHF",0,"Самый сильный способ. Людям нужно платить."),new("Конституция",Dates.At(2022,12),"Модель проверяет себя по списку правил. Дешевле, растёт доверие."),
            new("DPO",Dates.At(2023,5),"Простой и быстрый способ, чуть слабее.")],0,false),
        new("Задачи с проверкой",4,"Модель решает задачи, где ответ можно проверить. Сильно учит рассуждать, но она становится суше.",Steps(Dates.At(2024,9)),0),
        new("Размышления",4,"Сколько модель думает перед ответом. Ответы умнее, дольше и дороже.",Steps(Dates.At(2024,9)),0),
        new("Осторожность",4,"Насколько строго модель соблюдает правила. Повышает доверие и помогает действовать, но слишком осторожная модель отказывает по пустякам.",Steps(),2),

        new("Сжатие",5,"Модель хранят короткими числами. Ответы дешевеют, оценки немного падают. Большие модели переносят сжатие легче.",[
            new("Без сжатия"),new("8 бит",Dates.At(2022,8),"Почти незаметно."),new("4 бита",Dates.At(2023,5),"Заметно маленьким моделям."),new("2 бита",Dates.At(2024,2),"Только если нужно втиснуть модель в устройство.")],0,false),
        new("Помощник для скорости",5,"Маленькая модель угадывает ответ, а большая проверяет.",[
            new("нет"),new("есть",Dates.At(2023,2),"Ответы намного быстрее, чуть больше памяти и мощности.")],0,false),
        new("Где работает",5,"В облаке модель занимает ваш пул. На устройстве покупателя она ничего вам не стоит, но должна туда поместиться.",[
            new("Облако",0,"Отвечают ваши серверы."),new("Сервер компании",Dates.At(2023,2),"Стоит у покупателя, данные никуда не уходят."),
            new("Рабочая станция",Dates.At(2023,3),"Одна мощная видеокарта."),new("Ноутбук",Dates.At(2023,9),"Память ноутбука и работа без сети."),new("Телефон",Dates.At(2023,12),"Совсем мало памяти и батарея.")],0,false)};

    public static bool Known(int knob,int level,int month)=>level>=0&&level<All[knob].Levels.Length&&All[knob].Levels[level].From<=month;
    // Settings that offer a choice today.
    public static bool Open(int knob,int month)=>All[knob].Levels.Skip(1).Any(l=>l.From<=month)&&All[knob].Levels.Count(l=>l.From<=month)>1;
    public static int OpensAt(int knob)=>All[knob].Levels.Skip(1).Min(l=>l.From);
    public static int[] Choices(int knob,int month)=>Enumerable.Range(0,All[knob].Levels.Length).Where(i=>All[knob].Levels[i].From<=month).ToArray();
    public static readonly int[] Sources={Web,Books,Talks,Code,Science};
}
// A design is one level for every setting.
public record Design(int[] Set) {
    [System.Text.Json.Serialization.JsonIgnore] public double Size=>Knobs.SizeOf(Set[Knobs.Size]);
    public Design With(int knob,int level){var set=(int[])Set.Clone();set[knob]=level;return new(set);}
    public bool Same(Design other)=>other!=null&&Set.AsSpan().SequenceEqual(other.Set);
    public double Share(int source){double all=0;foreach(int k in Knobs.Sources)all+=Set[k];return all<=0?0:Set[source]/all;}
    public static Design Basic(int size=40){var set=Knobs.All.Select(k=>k.Start).ToArray();set[Knobs.Size]=size;return new(set);}
}
