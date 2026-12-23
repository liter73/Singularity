namespace Singularity.Next;

// What a model can do for people besides talking. A tool rests on one test of the model and is worth something only to some buyers.
public record Tool(string Code,string Name,string About,string Real,int From,int Skill,double Level,double Load,int Memory,(int Knob,int Level)[] Set,(int Niche,double Worth)[] For);
public static class Tools {
    const int Find=0,Typing=1,Translate=2,Copy=3,Support=4,Coder=5,Chat=6,School=7,Agents=8,Labs=9,Office=10,Shops=11,Design=12,Calls=13,Banks=14,Scans=15,Aloud=16,Cinema=17,Secret=18,Offline=19,Laptop=20,Phone=21,Watch=22,Answers=23,Ear=24,Butler=25,Glasses=26,Robots=27,Cures=28,Story=29,City=30;
    static (int,int)[] On(int knob,int level)=>[(knob,level)];
    // Names and dates are real until the end of 2026, worth and load are the rules of a game.
    public static readonly Tool[] All=[
        new("files","Поиск по файлам клиента","Перед ответом модель находит нужное место в документах покупателя.","Метод RAG, Facebook, 2020 год.",Dates.At(2020,6),Skills.Facts,380,.12,2,[],[(Find,.14),(Support,.14),(Banks,.12),(Secret,.18),(Office,.08),(Laptop,.12),(Labs,.06)]),
        new("listen","Расшифровка записей","Превращает разговор, лекцию или звонок в текст.","OpenAI, модель Whisper, 2022 год.",Dates.At(2022,9),Skills.Voice,380,.1,0,On(Knobs.Voice,1),[(Calls,.16),(Support,.1),(School,.06),(Office,.05),(Watch,.06)]),
        new("search","Поиск в интернете","Ищет свежие сведения и показывает, откуда они.","Microsoft, Bing Chat, 2023 год.",Dates.At(2023,2),Skills.Act,420,.2,2,On(Knobs.Act,1),[(Answers,.22),(Chat,.14),(School,.08),(Copy,.08),(Find,.08),(Labs,.06),(Aloud,.08)]),
        new("run","Запуск программ","Пишет программу, запускает её и считает по таблицам точно.","OpenAI, Code Interpreter, 2023 год.",Dates.At(2023,7),Skills.Code,560,.25,3,On(Knobs.Act,1),[(Coder,.16),(Agents,.16),(Labs,.14),(Banks,.08),(Chat,.06),(School,.08),(Offline,.12)]),
        new("eyes","Разбор фотографий","Отвечает на вопросы о снимке: что на нём, что сломано, что написано.","OpenAI, GPT-4 с картинками, 2023 год.",Dates.At(2023,3),Skills.Sight,430,.12,0,On(Knobs.Images,1),[(Chat,.1),(School,.1),(Shops,.12),(Scans,.1),(Support,.08),(Phone,.08),(Aloud,.05),(Glasses,.16)]),
        new("scans","Чтение документов","Читает сканы, таблицы, чертежи и длинные отчёты.","Anthropic, Claude 2 с файлами, 2023 год.",Dates.At(2023,7),Skills.Docs,470,.18,5,On(Knobs.Images,2),[(Banks,.16),(Secret,.12),(Office,.1),(Labs,.08),(Chat,.05),(Laptop,.08)]),
        new("draw","Создание картинок","Рисует по описанию.","OpenAI, DALL·E 2 для всех, 2022 год.",Dates.At(2022,9),Skills.Draw,430,.25,0,On(Knobs.Images,3),[(Design,.14),(Copy,.14),(Chat,.09),(Shops,.1),(School,.03),(Phone,.05)]),
        new("edit","Правка картинок словами","Меняет готовую картинку: фон, предметы, надписи.","OpenAI, картинки GPT-4o, 2025 год.",Dates.At(2025,3),Skills.Draw,620,.3,3,On(Knobs.Images,3),[(Design,.2),(Shops,.12),(Copy,.08),(Chat,.06),(Phone,.05)]),
        new("watch","Просмотр видео","Смотрит запись целиком и находит нужную минуту.","Google, Gemini 1.5, 2024 год.",Dates.At(2024,2),Skills.Video,470,.3,7,On(Knobs.Video,1),[(Watch,.2),(Cinema,.08),(School,.08),(Calls,.05),(Chat,.04),(Shops,.04)]),
        new("film","Создание роликов","Снимает короткий ролик по описанию.","OpenAI, модель Sora, 2024 год.",Dates.At(2024,12),Skills.Video,580,.45,5,On(Knobs.Video,2),[(Cinema,.24),(Design,.14),(Copy,.1),(Chat,.04),(Story,.24)]),
        new("speak","Живой разговор голосом","Говорит без пауз, слышит интонацию, и её можно перебить.","OpenAI, голосовой режим GPT-4o, 2024 год.",Dates.At(2024,7),Skills.Voice,560,.22,2,On(Knobs.Voice,2),[(Aloud,.22),(Support,.14),(Chat,.1),(School,.09),(Phone,.14),(Ear,.06),(Glasses,.16),(Butler,.08)]),
        new("dub","Перевод речи на лету","Переводит собеседника его же голосом.","Google Meet, 2025 год.",Dates.At(2025,5),Skills.Voice,640,.25,2,On(Knobs.Voice,2),[(Ear,.24),(Translate,.18),(Calls,.12),(Cinema,.05),(Phone,.08)]),
        new("recall","Память о собеседнике","Помнит прошлые разговоры и просьбы человека.","OpenAI, память ChatGPT, 2024 год.",Dates.At(2024,2),Skills.Talk,600,.08,4,[],[(Chat,.1),(School,.12),(Aloud,.1),(Support,.06),(Laptop,.1),(Phone,.1),(Butler,.16)]),
        new("plugs","Чужие программы","Подключается к почте, календарю и базам данных покупателя.","Anthropic, протокол MCP, 2024 год.",Dates.At(2024,11),Skills.Act,620,.15,5,On(Knobs.Act,1),[(Office,.16),(Agents,.12),(Support,.12),(Coder,.08),(Banks,.08),(Laptop,.08),(Aloud,.06)]),
        new("screen","Работа за компьютером","Видит экран, нажимает кнопки и заполняет формы.","Anthropic, Claude 3.5, 2024 год.",Dates.At(2024,10),Skills.Act,680,.4,6,On(Knobs.Act,2),[(Office,.22),(Agents,.08),(Chat,.05),(Laptop,.1),(Support,.05),(Butler,.08)]),
        new("dig","Глубокое исследование","Полчаса читает источники и приносит отчёт со ссылками.","Google и OpenAI, Deep Research, 2024–2025 годы.",Dates.At(2024,12),Skills.Reason,820,.5,7,On(Knobs.Act,1),[(Answers,.16),(Labs,.2),(Banks,.12),(Chat,.07),(School,.06),(Copy,.06)]),
        new("team","Команда помощников","Делит большую задачу между несколькими копиями модели.","Anthropic, 2025 год.",Dates.At(2025,6),Skills.Act,860,.7,7,On(Knobs.Act,1),[(Agents,.24),(Office,.18),(Labs,.14),(Coder,.08),(Answers,.05),(Cures,.1),(City,.1)]),
        new("bargain","Переговоры помощников","Договаривается о цене и сроках с помощниками других людей и компаний.","Догадка игры: сегодня помощники так ещё не умеют.",Dates.At(2027,6),Skills.Act,900,.4,7,On(Knobs.Act,2),[(Office,.18),(Butler,.2),(Shops,.12),(Phone,.05)]),
        new("grow","Учёба на ходу","Запоминает ошибки у покупателя и больше их не повторяет.","Догадка игры: сегодняшние модели после выпуска не учатся.",Dates.At(2027,11),Skills.Reason,900,.35,8,[],[(Support,.16),(School,.12),(Office,.12),(Agents,.1),(Coder,.12),(Butler,.16),(Secret,.08)]),
        new("hands","Управление роботом","Ведёт руки и колёса робота по приказу словами.","Догадка игры: в 2026 году такие роботы только учатся.",Dates.At(2028,2),Skills.Act,680,.3,5,On(Knobs.Act,1),[(Robots,.3),(City,.08)]),
        new("trial","Свои опыты","Придумывает опыт, ставит его и читает результат.","Догадка игры: полностью без людей так ещё не работают.",Dates.At(2028,9),Skills.Reason,1_000,.8,9,On(Knobs.Act,2),[(Cures,.28),(Labs,.2)]),
        new("rehearse","Проба в выдуманном мире","Сначала проверяет решение в выдуманном мире и только потом действует.","Догадка игры: такие миры пока слишком просты.",Dates.At(2029,3),Skills.Act,1_020,.7,9,On(Knobs.Act,2),[(City,.26),(Cures,.1),(Office,.12),(Robots,.1),(Agents,.12)])];
    static readonly Dictionary<string,Tool> codes=All.ToDictionary(t=>t.Code);
    public static Tool Get(string code)=>codes[code];
    // The better a model acts, the more tools it can keep in mind.
    public static int Room(Design d)=>2+2*d.Set[Knobs.Act];
    // From nothing to one and a bit: how well a model uses the tool.
    public static double Skill(Tool t,double[] scores)=>Math.Clamp((scores[t.Skill]-t.Level)/220+.35,0,1.2);
    public static double Worth(Tool t,int niche){foreach(var (n,v) in t.For)if(n==niche)return v;return 0;}
    public static double Drag(int count)=>1-.04*count;
    // The best set: what it adds to the worth, what it adds to the load.
    public static List<Tool> Best(int niche,Design d,double[] scores,int month,double loadCost){
        var good=new List<(double Gain,Tool Tool)>();
        foreach(var t in All){
            double worth=Worth(t,niche);if(worth<=0||Block(d,t,month)!="")continue;
            double gain=worth*Skill(t,scores)-t.Load*loadCost-.004;if(gain>0)good.Add((gain,t));
        }
        return good.OrderByDescending(g=>g.Gain).Take(Room(d)).Select(g=>g.Tool).ToList();
    }
    public static string Block(Design d,Tool t,int month){
        if(month<t.From)return "Появится в "+Dates.Year(t.From)+" году";
        foreach(var (knob,level) in t.Set)if(d.Set[knob]<level)return $"Модели нужно умение «{Knobs.All[knob].Name}: {Knobs.All[knob].Levels[level].Name.ToLower()}»";
        return d.Set[Knobs.Context]<t.Memory?$"Нужна память разговора от {Knobs.All[Knobs.Context].Levels[t.Memory].Name}":"";
    }
}
public sealed partial class Offer {
    public List<string> Kit {get;set;}=new();
    public bool Hand {get;set;} // the player has chosen the tools
}
public sealed partial class World {
    // Part of the budget that one more unit of load would eat.
    double LoadCost(int niche,Model m)=>m.Load*Market.Niches[niche].Usage/1000*RentPrice()*.6/Market.Niches[niche].Budget;
    public List<string> BestKit(int niche,Model m)=>Tools.Best(niche,m.Design,m.Scores,Month,LoadCost(niche,m)).Select(t=>t.Code).ToList();
    public static double KitWorth(int niche,Model m,IEnumerable<string> kit){double sum=1;foreach(var c in kit){var t=Tools.Get(c);sum+=Tools.Worth(t,niche)*Tools.Skill(t,m.Scores);}return sum;}
    public static double KitLoad(IEnumerable<string> kit){double sum=1;foreach(var c in kit)sum+=Tools.Get(c).Load;return sum;}
    public string ToolBlock(Studio s,Offer o,string code)=>!Trading(s)?"Партия завершена":o.Kit.Contains(code)?"":Tools.Block(s.Models[o.Model].Design,Tools.Get(code),Month) is {Length:>0} why?why:
        o.Kit.Count>=Tools.Room(s.Models[o.Model].Design)?"Модель не удержит больше инструментов":"";
    public bool Equip(Studio s,int niche,string code,bool on){
        var o=s.Offers.Find(x=>x.Niche==niche);if(o==null||on&&ToolBlock(s,o,code)!="")return false;
        if(!on)o.Kit.Remove(code);else if(!o.Kit.Contains(code))o.Kit.Add(code);
        o.Hand=true;return true;
    }
    public void Refit(Studio s,int niche){var o=s.Offers.Find(x=>x.Niche==niche);if(o==null)return;o.Kit=BestKit(niche,s.Models[o.Model]);o.Hand=false;}
    // Tools that the model of an offer can no longer hold are dropped, the rest is chosen anew unless the player has chosen it.
    void Check(Studio s,Offer o){
        var m=s.Models[o.Model];if(!o.Hand){o.Kit=BestKit(o.Niche,m);return;}
        o.Kit.RemoveAll(c=>Tools.Block(m.Design,Tools.Get(c),Month)!="");int room=Tools.Room(m.Design);if(o.Kit.Count>room)o.Kit.RemoveRange(room,o.Kit.Count-room);
    }
}
