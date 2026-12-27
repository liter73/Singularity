namespace Singularity;
using static Dates;
using static Knobs;

// Levels of a setting that a study makes available.
public record Opening(int Knob,int From,int To);
// One piece of research. The world publishes it in the month From unless a studio is faster.
// Dream marks works that nobody has done yet: they are guesses of the game.
public record Study(string Code,int Branch,int From,double Cost,string Name,string About,string Real){
    public string[] After {get;init;}=[];
    public Opening[] Opens {get;init;}=[];
    // How well the peaks of these settings are known afterwards.
    public (int Knob,double Known)[] Sharp {get;init;}=[];
    public (int Trait,double Points)[] Gain {get;init;}=[];
    // Factors: less memory, faster training, cheaper answers, fewer texts, calmer training, more texts in the world, cheaper trials, faster lab, cheaper lessons.
    public double Memory {get;init;}=1;
    public double Work {get;init;}=1;
    public double Load {get;init;}=1;
    public double Texts {get;init;}=1;
    public double Risk {get;init;}=1;
    public double Library {get;init;}=1;
    public double Trial {get;init;}=1;
    public double Lab {get;init;}=1;
    public double Tune {get;init;}=1;
    public double Trust {get;init;}
    public bool Dream {get;init;}
    // Tests that profit most, for a studio that has a taste.
    public int[] For {get;init;}=[];
    public double Use {get;init;}=1;
}
// Names and dates of the works are real, prices and effects are the rules of a game.
public static class Science {
    public static readonly string[] Notes={"Как устроена модель","Что она видит, слышит и делает","На чём она учится","Как её обучают","Чему учат после чтения","Как она работает у людей"};
    static Opening[] Open(int knob,int from,int to=-1)=>[new(knob,from,to<0?from:to)];
    static (int,double)[] All(double points)=>Enumerable.Range(0,Traits.Count).Select(i=>(i,points)).ToArray();
    public static readonly Study[] Studies=[
        // Build.
        new("prenorm",0,At(2020,2),.35,"Глубокие сети без срывов","Числа внутри сети выравнивают перед каждым слоем. Модель можно делать глубже.","Исследователи из Китая, 2020 год. Так устроены почти все крупные модели."){Opens=Open(Depth,9,16),Risk=.85,For=[Skills.Reason,Skills.Code],Use=1.2},
        new("window",0,At(2020,4),.3,"Скользящее окно","Слово смотрит только на соседей, поэтому длинный текст обходится дешевле.","Институт Аллена, модель Longformer, 2020 год."){Opens=[new(Attention,1,1),new(Context,2,2)],For=[Skills.Text,Skills.Facts],Use=.9},
        new("switch",0,At(2021,1),.6,"Группы экспертов","Модель делят на группы, и на вопрос отвечают только нужные.","Google, Switch Transformer, 2021 год."){Opens=Open(Experts,1,3),After=["prenorm"],Use=1.1},
        new("rope",0,At(2021,4),.4,"Поворотные позиции","Модель запоминает не место слова, а расстояние между словами. Память разговора растёт.","Китайская компания Zhuiyi, метод RoPE, 2021 год."){Opens=Open(Context,3,4),After=["window"],For=[Skills.Code,Skills.Docs,Skills.Talk],Use=1.3},
        new("flash",0,At(2022,5),.5,"Быстрое внимание","Внимание считают кусками, которые помещаются в быструю память видеокарты.","Стэнфорд, FlashAttention, 2022 год."){Opens=Open(Context,5,6),After=["rope"],Work=.9,For=[Skills.Code,Skills.Docs],Use=1.4},
        new("gqa",0,At(2023,5),.35,"Общая память взглядов","Несколько взглядов делят одну память. Ответы дешевеют почти без потерь.","Google, метод GQA, 2023 год."){Opens=Open(Attention,3),After=["window"],Use=1.2},
        new("yarn",0,At(2023,8),.4,"Растянутая память","Готовую модель учат держать в голове целую книгу.","Nous Research, метод YaRN, 2023 год."){Opens=Open(Context,7,8),After=["flash"],For=[Skills.Docs,Skills.Code,Skills.Act]},
        new("ring",0,At(2023,10),.7,"Память по кругу","Длинный текст делят между серверами, и они передают его по кругу. Помещаются миллионы слов.","Беркли, Ring Attention, 2023 год."){Opens=Open(Context,9,12),After=["yarn"],For=[Skills.Docs,Skills.Video,Skills.Act],Use=1.2},
        new("mamba",0,At(2023,12),.6,"Текущая память","Память течёт сквозь текст и почти не растёт с его длиной.","Университет Карнеги и Принстон, модель Mamba, 2023 год."){Opens=Open(Attention,2),After=["rope"],For=[Skills.Docs,Skills.Video],Use=.7},
        new("mixtral",0,At(2023,12),.6,"Много экспертов","Больше групп, и они не мешают друг другу.","Mistral AI, модель Mixtral, 2023 год."){Opens=Open(Experts,4,5),After=["switch"],Use=1.2},
        new("mla",0,At(2024,5),.6,"Сжатая память","Память разговора хранится сжатой. Дёшево и точно.","DeepSeek, вторая версия модели, 2024 год."){Opens=Open(Attention,4),After=["gqa"],Use=1.2},
        new("fine",0,At(2024,12),.7,"Мелкие эксперты","Десятки маленьких групп вместо нескольких больших.","DeepSeek, третья версия модели, 2024 год."){Opens=Open(Experts,6,7),After=["mixtral"]},
        new("shape",0,At(2027,6),1,"Сеть, которая растёт сама","Модель добавляет себе слои там, где ей не хватает сил.","Догадка игры: такой работы ещё нет."){After=["fine"],Gain=All(18),Dream=true},
        new("silent",0,At(2028,8),1.1,"Мысли без слов","Модель думает числами, а не словами. Размышления занимают меньше места и времени.","Догадка игры: первые опыты идут, но надёжно так думать ещё не научили."){After=["shape"],Load=.88,Gain=[(Traits.Logic,25),(Traits.Coding,15)],Dream=true},
        // Senses.
        new("clip",1,At(2021,1),.5,"Слова и картинки вместе","Модель учится на картинках с подписями и начинает понимать фотографии.","OpenAI, модель CLIP, 2021 год."){Opens=Open(Images,1),For=[Skills.Sight],Use=1.3},
        new("diffusion",1,At(2022,8),.7,"Рисование из шума","Модель убирает шум, пока не проступит картина.","Мюнхенский университет, Runway и Stability AI, Stable Diffusion, 2022 год."){Opens=Open(Images,3),After=["clip"],For=[Skills.Draw],Use=1.3},
        new("whisper",1,At(2022,9),.5,"Понимание речи","Сотни тысяч часов записей учат модель слышать людей.","OpenAI, модель Whisper, 2022 год."){Opens=Open(Knobs.Voice,1),For=[Skills.Voice],Use=1.3},
        new("tools",1,At(2023,2),.4,"Вызов программ","Модель сама решает, когда открыть поиск, калькулятор или запустить код.","Meta, модель Toolformer, 2023 год."){Opens=Open(Knobs.Act,1),After=["raters"],For=[Skills.Act],Use=1.4},
        new("paper",1,At(2023,3),.5,"Чтение документов","Модель разбирает сканы, таблицы и чертежи.","OpenAI, GPT-4 с картинками, 2023 год."){Opens=Open(Images,2),After=["clip"],For=[Skills.Docs],Use=1.4},
        new("film",1,At(2024,2),.6,"Понимание видео","Модель смотрит запись целиком и находит нужную минуту.","Google, Gemini 1.5, 2024 год."){Opens=Open(Knobs.Video,1),After=["paper"],For=[Skills.Video]},
        new("omni",1,At(2024,5),.8,"Одна сеть для всех чувств","Картинки, звук и слова читает одна и та же сеть.","Meta, модель Chameleon, 2024 год."){Opens=Open(Fusion,1),After=["clip","whisper"],For=[Skills.Sight,Skills.Voice,Skills.Draw]},
        new("speech",1,At(2024,5),.6,"Живой голос","Модель отвечает голосом сразу, без перевода речи в текст.","OpenAI, GPT-4o, 2024 год."){Opens=Open(Knobs.Voice,2),After=["whisper"],For=[Skills.Voice],Use=1.3},
        new("screen",1,At(2024,10),.7,"Работа за компьютером","Модель видит экран и сама нажимает кнопки.","Anthropic, Claude 3.5, 2024 год."){Opens=Open(Knobs.Act,2),After=["tools","paper"],For=[Skills.Act],Use=1.5},
        new("cinema",1,At(2024,12),1,"Создание видео","Модель снимает ролик по описанию.","OpenAI, модель Sora, 2024 год."){Opens=Open(Knobs.Video,2),After=["film","diffusion"],For=[Skills.Video]},
        new("world",1,At(2027,3),1.2,"Модель мира","Модель представляет, что случится дальше, и поэтому реже ошибается в действиях.","Догадка игры: первые опыты уже есть, готовой модели нет."){After=["cinema","omni"],Gain=[(Traits.Eyes,40),(Traits.Hold,20),(Traits.Fancy,30),(Traits.Ears,20),(Traits.Self,30)],Dream=true},
        new("touch",1,At(2028,5),1.1,"Осязание","Модель чувствует, что держит робот, и не ломает хрупкое.","Догадка игры: сегодня роботы почти ничего не чувствуют."){After=["world"],Gain=[(Traits.Self,30),(Traits.Eyes,20)],Dream=true},
        // Texts.
        new("filter",2,At(2019,10),.3,"Отбор страниц","Из интернета выбрасывают рекламу, меню и обрывки. Тексты можно чистить строже.","Google, набор C4 и модель T5, 2019 год."){Opens=Open(Clean,7,10),For=[Skills.Facts,Skills.Reason],Use=1.2},
        new("tongues",2,At(2019,11),.3,"Словарь ста языков","Один словарь подходит ста языкам и крупным моделям.","Facebook, модель XLM-R, 2019 год."){Opens=Open(Words,4,6),For=[Skills.Text,Skills.Talk]},
        new("scaling",2,At(2020,1),.4,"Размер против текстов","Серия маленьких моделей показывает, как связаны глубина, размер и количество чтения.","OpenAI, «Законы масштаба», 2020 год."){Sharp=[(Volume,.6),(Depth,.6)],Use=1.2},
        new("pile",2,At(2020,12),.4,"Большая библиотека","Книги, статьи, код и форумы собраны в один открытый набор.","EleutherAI, набор The Pile, 2020 год."){Library=1.25,For=[Skills.Facts],Use=.8},
        new("copies",2,At(2021,7),.35,"Тексты без повторов","Одинаковые страницы убирают, и модели нужно читать меньше.","Google, 2021 год."){After=["filter"],Texts=.88,Sharp=[(Clean,.7)],Use=.9},
        new("chinchilla",2,At(2022,3),.5,"Сколько нужно читать","Небольшая модель, которая прочитала больше, обходит огромную.","DeepMind, модель Chinchilla, 2022 год."){After=["scaling"],Opens=Open(Volume,7,9),Sharp=[(Volume,.97)],Use=1.4},
        new("self",2,At(2022,12),.4,"Модель пишет задания","Готовая модель придумывает примеры для следующей.","Вашингтонский университет, Self-Instruct, 2022 год."){After=["raters"],Opens=Open(Synthetic,1,3),Use=1.1},
        new("textbooks",2,At(2023,6),.5,"Учебники от модели","Модель пишет для другой модели целые учебники.","Microsoft, модель Phi-1, 2023 год."){After=["self"],Opens=Open(Synthetic,4,8),Sharp=[(Synthetic,.6)],For=[Skills.Code,Skills.Reason],Use=1.1},
        new("fineweb",2,At(2024,6),.5,"Лучшие страницы мира","Отбор страниц проверяют на сотнях маленьких моделей.","Hugging Face, набор FineWeb, 2024 год."){After=["copies"],Library=1.3,Gain=[(Traits.Know,8),(Traits.Tongue,6),(Traits.Tact,4),(Traits.Coding,4),(Traits.Logic,6),(Traits.Exact,8)]},
        new("life",2,At(2027,9),1,"Учёба на собственном опыте","Модель учится на своих удачах и ошибках. Тексты людей больше не предел.","Догадка игры: такой модели ещё нет."){After=["textbooks","tasks"],Library=2.5,Gain=[(Traits.Logic,15),(Traits.Coding,15),(Traits.Self,25)],Dream=true},
        new("worlds",2,At(2029,2),1,"Выдуманные миры","Модель учится в мирах, которые сама построила. Чужих текстов ей нужно меньше.","Догадка игры: такие миры пока слишком просты."){After=["life"],Library=1.8,Texts=.85,Dream=true},
        // Training.
        new("megatron",3,At(2019,9),.3,"Модель на многих серверах","Каждый слой делят между видеокартами, и они меньше ждут друг друга.","NVIDIA, Megatron, 2019 год."){Work=.92,Use=1.1},
        new("zero",3,At(2019,10),.35,"Память без повторов","Серверы перестают хранить одно и то же. Помещаются модели крупнее.","Microsoft, метод ZeRO, 2019 год."){Memory=.75,Use=1.3},
        new("bf16",3,At(2020,5),.3,"Числа BF16","Короткие числа, с которыми обучение не срывается.","NVIDIA, видеокарта A100, 2020 год. Сам формат придумали в Google."){Opens=Open(Digits,2),Use=1.2},
        new("mup",3,At(2022,3),.5,"Опыты на малых копиях","Настройки, найденные на маленькой модели, подходят большой. Пробные запуски дешевле и точнее.","Microsoft и OpenAI, метод μP, 2022 год."){After=["megatron"],Trial=.45,Sharp=[(Pace,.7)],Use=1.2},
        new("logbook",3,At(2022,5),.35,"Журнал срывов","Инженеры записали каждый сбой большой модели и научились их предупреждать.","Meta, журнал обучения OPT, 2022 год."){After=["megatron"],Risk=.65},
        new("diloco",3,At(2023,11),.6,"Один урок в разных городах","Далёкие друг от друга серверы учат одну модель и редко переписываются.","DeepMind, метод DiLoCo, 2023 год."){After=["zero"],Memory=.8,Work=.95},
        new("muon",3,At(2024,10),.6,"Способ Muon","Модель исправляет ошибки сразу целыми таблицами чисел и учится быстрее.","Келлер Джордан, 2024 год."){After=["mup"],Opens=Open(Optimizer,2),Use=1.2},
        new("fp8",3,At(2024,12),.6,"Числа FP8","Совсем короткие числа, с которыми всё ещё можно учить.","DeepSeek, третья версия модели, 2024 год."){After=["bf16"],Opens=Open(Digits,3)},
        new("light",3,At(2026,9),.9,"Свет вместо проводов","Серверы соединяют лучами света, и пул работает как одна машина.","Догадка игры: первые такие соединения уже делают."){After=["diloco"],Work=.82,Memory=.85,Dream=true},
        new("robolab",3,At(2028,1),1.2,"Лаборатория без людей","Модели сами ставят опыты и читают результаты. Исследования идут вдвое быстрее.","Догадка игры: полностью заменить людей ещё никто не смог."){After=["screen","tasks"],Lab=2,Dream=true},
        new("heal",3,At(2029,1),1,"Обучение без срывов","Модель сама замечает сбой и чинит себя на ходу.","Догадка игры: сегодня за обучением день и ночь следят инженеры."){After=["robolab"],Risk=.4,Work=.88,Dream=true},
        // Lessons.
        new("lora",4,At(2021,6),.35,"Лёгкое дообучение","Вместо всей модели учат маленькую надстройку.","Microsoft, метод LoRA, 2021 год."){Tune=.35,Use=.8},
        new("chain",4,At(2022,1),.35,"Мысли по шагам","Модель просят расписать решение, и она реже ошибается.","Google, 2022 год."){Gain=[(Traits.Logic,14),(Traits.Coding,6)],For=[Skills.Reason],Use=1.1},
        new("raters",4,At(2022,1),.6,"Оценки людей","Люди сравнивают ответы, и модель учится отвечать так, как им нравится.","OpenAI, модель InstructGPT, 2022 год."){Opens=Open(Raters,1,10),For=[Skills.Talk,Skills.Voice],Use=1.8},
        new("redteam",4,At(2022,8),.35,"Проверка на прочность","Специальная команда пытается обмануть модель раньше, чем это сделают чужие.","Anthropic, 2022 год."){After=["raters"],Sharp=[(Care,.9)],Trust=.08,Use=.8},
        new("rules",4,At(2022,12),.45,"Конституция","Модель проверяет свои ответы по списку правил. Людей нужно меньше.","Anthropic, 2022 год."){After=["redteam"],Opens=Open(Method,1),For=[Skills.Talk],Use=.9},
        new("dpo",4,At(2023,5),.35,"Доводка без судьи","Оценки людей учат модель напрямую, без отдельной модели-судьи.","Стэнфорд, метод DPO, 2023 год."){After=["raters"],Opens=Open(Method,2),Sharp=[(Raters,.7)],Use=.9},
        new("steps",4,At(2023,5),.4,"Проверка каждого шага","Учитель смотрит не на ответ, а на ход решения.","OpenAI, 2023 год."){After=["chain"],Sharp=[(Tasks,.7)],Gain=[(Traits.Logic,8),(Traits.Exact,8)],For=[Skills.Reason]},
        new("inside",4,At(2024,5),.6,"Взгляд внутрь модели","Исследователи находят, за что отвечают части сети.","Anthropic, 2024 год."){After=["redteam"],Sharp=[(Care,.97),(Depth,.8)],Trust=.1,Use=.7},
        new("thinking",4,At(2024,8),.7,"Время на размышления","Чем дольше модель думает, тем лучше ответ.","Google DeepMind и Беркли, 2024 год."){After=["steps"],Opens=Open(Thinking,1,10),For=[Skills.Reason,Skills.Code,Skills.Act],Use=1.8},
        new("tasks",4,At(2024,9),.8,"Задачи с проверкой","Модель решает миллионы задач, где ответ можно проверить, и учится рассуждать.","OpenAI, модель o1, 2024 год."){After=["steps","raters"],Opens=Open(Tasks,1,10),For=[Skills.Reason,Skills.Code,Skills.Act],Use=2},
        new("memory",4,At(2027,1),.9,"Память о человеке","Модель годами помнит собеседника и меняется вместе с ним.","Догадка игры: сегодняшние модели помнят лишь заметки."){After=["thinking","inside"],Gain=[(Traits.Tact,30),(Traits.Tongue,15),(Traits.Ears,20)],Trust=.06,Dream=true},
        new("why",4,At(2028,4),1,"Честное объяснение","Модель показывает, почему ответила именно так, и это можно проверить.","Догадка игры: сегодняшние объяснения моделей не всегда правдивы."){After=["memory"],Gain=[(Traits.Exact,28),(Traits.Hold,15)],Trust=.12,Dream=true},
        // Release.
        new("distil",5,At(2019,10),.35,"Большая учит маленькую","Маленькая модель повторяет ответы большой и получается сильнее, чем если бы училась сама.","Hugging Face, модель DistilBERT, 2019 год."){Use=1.1},
        new("int8",5,At(2022,8),.35,"Сжатие до 8 бит","Числа модели укорачивают вдвое, и ответы дешевеют.","Тим Деттмерс и коллеги, 2022 год."){Opens=Open(Squeeze,1),Use=1.3},
        new("draft",5,At(2023,2),.4,"Помощник для скорости","Маленькая модель угадывает ответ, большая только проверяет.","DeepMind, 2023 год."){After=["distil"],Opens=Open(Draft,1),For=[Skills.Voice,Skills.Talk],Use=1.2},
        new("llama",5,At(2023,3),.4,"Модель без облака","Большая модель запускается на обычном компьютере.","Георгий Герганов, программа llama.cpp, 2023 год."){Opens=Open(Home,1,3),Use=1.2},
        new("int4",5,At(2023,5),.35,"Сжатие до 4 бит","Модель помещается в домашнюю видеокарту.","Вашингтонский университет, метод QLoRA, 2023 год."){After=["int8"],Opens=Open(Squeeze,2)},
        new("pages",5,At(2023,6),.45,"Память страницами","Сервер раздаёт память ответам по кусочкам и обслуживает больше людей.","Беркли, программа vLLM, 2023 год."){Load=.84,Use=1.4},
        new("pocket",5,At(2023,12),.4,"Модель в телефоне","Модель работает от батареи и без сети.","Google, Gemini Nano, 2023 год."){After=["llama","distil"],Opens=Open(Home,4),Use=.9},
        new("bitnet",5,At(2024,2),.5,"Сжатие до 2 бит","Почти каждое число модели становится нулём или единицей.","Microsoft, BitNet, 2024 год."){After=["int4"],Opens=Open(Squeeze,3),Use=.7},
        new("cache",5,At(2024,8),.45,"Память о вопросах","Одинаковое начало разговора считают один раз.","Anthropic и DeepSeek, 2024 год."){After=["pages"],Load=.87,Use=1.2},
        new("chip",5,At(2027,1),1,"Чип под одну модель","Модель вырезают прямо в кремнии. Ответы почти ничего не стоят.","Догадка игры: первые такие чипы уже пробуют делать."){After=["cache","bitnet"],Load=.65,Dream=true},
        new("dust",5,At(2029,4),1,"Модель в каждой вещи","Модель помещается в часы, лампу и игрушку.","Догадка игры: пока таким моделям не хватает памяти."){After=["chip","pocket"],Memory=.85,Load=.85,Dream=true}];
    static readonly Dictionary<string,int> codes=Studies.Select((s,i)=>(s.Code,i)).ToDictionary(p=>p.Code,p=>p.i);
    public static int Of(string code)=>codes[code];
    public static Study Get(string code)=>Studies[codes[code]];
    // The study behind every level of every setting, -1 when the level needs none.
    static readonly int[][] gates=Gates();
    static int[][] Gates(){
        var g=Knobs.All.Select(k=>Enumerable.Repeat(-1,k.Levels.Length).ToArray()).ToArray();
        for(int i=0;i<Studies.Length;i++)foreach(var o in Studies[i].Opens)for(int v=o.From;v<=o.To;v++)g[o.Knob][v]=i;
        return g;
    }
    public static int Gate(int knob,int level)=>gates[knob][level];
    // The first study that gives this setting a new level.
    public static Study Next(int knob,Func<string,bool> has)=>gates[knob].Where(i=>i>=0&&!has(Studies[i].Code)).Select(i=>Studies[i]).OrderBy(s=>s.From).FirstOrDefault();
}
// What a studio has made of its studies.
public sealed class Craft {
    public double Memory=1,Work=1,Load=1,Texts=1,Risk=1,Library=1,Trial=1,Lab=1,Tune=1;
    public double[] Points=new double[Traits.Count];
    public int[][] Choices;
    public Craft(Func<string,bool> has){
        foreach(var s in Science.Studies.Where(s=>has(s.Code))){
            Memory*=s.Memory;Work*=s.Work;Load*=s.Load;Texts*=s.Texts;Risk*=s.Risk;Library*=s.Library;Trial*=s.Trial;Lab*=s.Lab;Tune*=s.Tune;
            foreach(var (trait,points) in s.Gain)Points[trait]+=points;
        }
        Choices=Knobs.All.Select((k,i)=>Enumerable.Range(0,k.Levels.Length).Where(v=>Science.Gate(i,v)<0||has(Science.Studies[Science.Gate(i,v)].Code)).ToArray()).ToArray();
    }
}
// Who published a study and when. An empty name is the rest of the world.
public record Paper(int Month,string Studio);
public sealed partial class Studio {
    public List<string> Learned {get;set;}=new();
    public SortedDictionary<string,int> LearnedAt {get;set;}=new(); // unknown for studies from an older save
    public List<string> Queue {get;set;}=new();
    public SortedDictionary<string,double> Reached {get;set;}=new(); // from nothing to one
    public List<string> Secrets {get;set;}=new();
    public List<string> Firsts {get;set;}=new(); // discovered before everybody else
    public int Fame {get;set;}
    public bool Helper {get;set;}=true; // the lab chooses published works itself
    public bool Hide {get;set;} // new discoveries stay secret
    [System.Text.Json.Serialization.JsonIgnore] public Craft Craft=>craft??=new(Learned.Contains);
    Craft craft;
    public bool Has(string code)=>Learned.Contains(code);
    public void Learn(string code,int month=-1){if(!Learned.Contains(code)){Learned.Add(code);if(month>=0)LearnedAt[code]=month;}craft=null;Queue.Remove(code);Reached.Remove(code);}
    public bool Can(int knob,int level)=>level>=0&&level<Knobs.All[knob].Levels.Length&&(Science.Gate(knob,level)<0||Has(Science.Studies[Science.Gate(knob,level)].Code));
    public int[] Choices(int knob)=>Craft.Choices[knob];
}
public sealed partial class World {
    public SortedDictionary<string,Paper> Papers {get;set;}=new();
    // After two years a published work is in every textbook.
    public const int Common=24;
    // To repeat a published work is four times cheaper than to be the first.
    public const double Repeat=.3;
    // Months that an ordinary laboratory spends on a study of the price one.
    public const double Effort=10;
    public bool Published(string code)=>Papers.ContainsKey(code);
    public double StudyNeed(Study x)=>x.Cost*Effort*People.Folk(x.From)*(Published(x.Code)?Repeat:1);
    // However many people there are, thoughts need time.
    public int Shortest(Study x)=>Published(x.Code)?3:8;
    public string StudyBlock(Studio s,Study x)=>!Trading(s)?"Партия завершена":s.Has(x.Code)?"Уже изучено":
        x.After.Where(a=>!s.Has(a)).Select(a=>Science.Get(a).Name).FirstOrDefault() is {} lack?$"Сначала изучите «{lack}»":"";
    // The month when the world opens it by itself.
    public double StudyMonths(Studio s,Study x){
        double rate=s.Crew.Researchers*s.Craft.Lab/StudyNeed(x);
        return rate<=0?double.PositiveInfinity:(1-s.Reached.GetValueOrDefault(x.Code))/Math.Min(rate,1.0/Shortest(x));
    }
    // The first study of the queue gets people before the others.
    public bool Pursue(Studio s,string code,bool first=true){
        if(StudyBlock(s,Science.Get(code))!="")return false;
        s.Queue.Remove(code);if(first)s.Queue.Insert(0,code);else s.Queue.Add(code);return true;
    }
    public bool Drop(Studio s,string code)=>s.Queue.Remove(code);
    void RunLab(Studio s){
        double have=s.Crew.Researchers*s.Craft.Lab;
        have=RunTrials(s,have);
        if(s.Helper&&s.Human)Suggest(s,null,0);
        foreach(string code in s.Queue.ToArray()){
            if(have<=1e-9)break;
            var x=Science.Get(code);if(StudyBlock(s,x)!=""){s.Queue.Remove(code);continue;}
            double need=StudyNeed(x),done=s.Reached.GetValueOrDefault(code),use=Math.Min(have,need*Math.Min(1.0/Shortest(x),1-done));
            have-=use;s.Reached[code]=done+=use/need;
            if(done>=1-1e-6)Discover(s,x);
        }
    }
    // Fills the queue: published works first, the daring ones look ahead of the world.
    public void Suggest(Studio s,double[] taste,double dare){
        if(s.Queue.Count>=(taste==null?2:3))return;
        double Worth(Study x)=>x.Use*(taste==null||x.For.Length==0?1:x.For.Average(i=>taste[i]))/Math.Sqrt(x.Cost)*(1+s.Reached.GetValueOrDefault(x.Code));
        var open=Science.Studies.Where(x=>StudyBlock(s,x)==""&&!s.Queue.Contains(x.Code)).ToArray();
        var known=open.Where(x=>Published(x.Code)).OrderByDescending(Worth).ToArray();
        var ahead=open.Where(x=>!Published(x.Code)&&x.From-Month<=6+18*dare).OrderByDescending(x=>Worth(x)/(1+(x.From-Month)/12.0)).ToArray();
        var pick=ahead.Length>0&&(known.Length==0||Dice(s,41)<dare)?ahead[0]:known.FirstOrDefault();
        if(pick!=null)s.Queue.Add(pick.Code);
    }
    // The luck of a player depends on the world and not on the name of the studio, so two friends have the same.
    int Luck(Studio s)=>s.Human?1+Studios.IndexOf(s):s.Name.Sum(c=>c);
    double Dice(Studio s,int salt)=>new Random(unchecked(Seed*613+Month*911+Luck(s)*29+salt)).NextDouble();
    void Discover(Studio s,Study x){
        bool known=Published(x.Code),first=!known&&Studios.All(o=>!o.Has(x.Code));
        s.Learn(x.Code,Month);
        foreach(var (knob,level) in x.Sharp)s.Known[knob]=Math.Max(s.Known[knob],level);
        if(x.Trust>0)s.Trust=Math.Min(1,s.Trust+x.Trust);
        if(known){Tell(s,$"Исследователи освоили: «{x.Name}».",s.Helper,Topic.Science);return;}
        if(first)s.Firsts.Add(x.Code);
        s.Secrets.Add(x.Code);
        if(s.Human){Tell(s,(first?$"Первое в мире открытие: «{x.Name}».":$"Вы открыли «{x.Name}» сами.")+(s.Hide||Discreet(s,x.Code)?" Оно остаётся вашим секретом.":" Оно опубликовано."),true,Topic.Science);if(!s.Hide&&!Discreet(s,x.Code))Publish(s,x.Code);}
        else if(Dice(s,77)<(Bot.Of(s)?.Open??1))Publish(s,x.Code);
    }
    // Fame for a studio, a cheap study for everybody else.
    public bool Publish(Studio s,string code){
        if(Published(code)||!s.Secrets.Contains(code))return false;
        var x=Science.Get(code);Papers[code]=new(Month,s.Name);s.Fame++;s.Trust=Math.Min(1,s.Trust+.05);
        foreach(var o in Studios.Where(o=>o.Secrets.Remove(code)&&o!=s)){if(o.Human)Tell(o,$"{s.Name} публикует «{x.Name}». Ваш секрет больше не секрет.",false,Topic.Science);}
        int early=x.From-Month;Tell(s,$"{s.Name} публикует «{x.Name}»"+(early>1?$". Мир узнал об этом раньше на {early} мес.":"."),true,Topic.Science);return true;
    }
    // Chance that a secret gets out this month. A model on sale tells attentive people a lot.
    public double Leak(Studio s,string code){
        var x=Science.Get(code);bool seen=s.Offers.Any(o=>x.Opens.Any(p=>s.Models[o.Model].Design.Set[p.Knob] is var v&&v>=p.From&&v<=p.To));
        return seen?.07:.02;
    }
    void RunScience(){
        foreach(var x in Science.Studies.Where(x=>x.From<=Month&&!Published(x.Code)))Reveal(x,null);
        foreach(var s in Studios.Where(s=>!s.Closed))foreach(string code in s.Secrets.ToArray())
            if(Dice(s,Science.Of(code)*7+3)<Leak(s,code))Reveal(Science.Get(code),s);
        foreach(var s in Studios.Where(s=>!s.Closed)){
            var old=Science.Studies.Where(x=>Papers.TryGetValue(x.Code,out var p)&&p.Month+Common<=Month&&!s.Has(x.Code)).ToArray();
            foreach(var x in old)s.Learn(x.Code,Month);
            if(s.Human&&old.Length>0)Tell(s,"Теперь это знает каждый: "+string.Join(", ",old.Select(x=>$"«{x.Name}»"))+".",true,Topic.Science);
        }
    }
    void Reveal(Study x,Studio from){
        Papers[x.Code]=new(Month,from?.Name??"");
        foreach(var o in Studios.Where(o=>o.Secrets.Remove(x.Code))){
            if(o.Human)Tell(o,o==from?$"Секрет утёк: «{x.Name}» теперь знают все.":$"Мир догнал вас: «{x.Name}» больше не секрет.",false,Topic.Science);
        }
        if(from is not {Human:true})Notes.Add(new(Month,"",from==null?$"Опубликована работа «{x.Name}».":$"Секрет студии {from.Name} раскрыт: «{x.Name}».",true,Topic.Science));
    }
    // A studio that starts late has read everything that is published.
    void Study(Studio s){foreach(string code in Papers.Keys)s.Learn(code,Month);}
}
