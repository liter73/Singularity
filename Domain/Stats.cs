namespace Singularity;

// Every figure the statistics show. One line adds it to the rating, to the card of a studio and to the monthly history.
// Unit: "$" money, "%" a share from 0 to 100, "б" points of a test, "парам." billions of parameters, "" a plain number.
public record Measure(string Code,string Group,string Name,string Unit,string About,Func<World,Studio,double> Read){
    public Func<Page,double> Book {get;init;} // the books already hold past months
    public Func<World,bool> When {get;init;}
    public bool Plain {get;init;} // a large value is no merit, so no place is given for it
}
// The same for one model. NaN means that the model has no such figure. Text replaces the number where a word says more.
public record Feature(string Code,string Group,string Name,string Unit,string About,Func<World,Studio,Model,double> Read){
    public Func<double,string> Text {get;init;}
    public bool Good {get;init;} // more is better
}
public static class Measures {
    public const string Tests="Тесты";
    // Niches are listed the way the market shows them.
    public static readonly string[] Shelves={"Тексты и код","Картинки и речь","На устройствах"};
    public static int Shelf(int niche)=>Market.Niches[niche].Home>0?2:Market.Niches[niche].Needs.Skip(Skills.Written).Take(Skills.Act-Skills.Written).Any(v=>v>0)?1:0;
    public static readonly string[] Groups=["Деньги","Рынок",..Shelves,"Модели",Tests,"Открытые модели","Наука","Люди","Мощность","Датацентры"];
    static double Best(Studio s,Func<Model,double> f)=>s.Made.Where(m=>m.Out>=0).Select(f).DefaultIfEmpty(0).Max();
    static bool Leads(World w,Studio s,int niche)=>s.Clients(niche) is >0 and var mine&&w.Studios.All(x=>x==s||x.Clients(niche)<=mine);
    static IEnumerable<int> Fields(Studio s)=>s.Offers.Where(o=>o.Clients>0).Select(o=>o.Niche).Distinct();
    public static readonly Measure[] All=[
        new("share","Деньги","Доля основателей","$","Сколько из стоимости студии принадлежит основателям.",(w,s)=>w.Valuation(s)*s.Owned),
        new("value","Деньги","Стоимость студии","$","Во сколько инвесторы оценивают всю студию.",(w,s)=>w.Valuation(s)),
        new("income","Деньги","Выручка за месяц","$","Все поступления от клиентов.",(w,s)=>s.Sales(1)){Book=p=>p.Income},
        new("running","Деньги","Расходы за месяц","$","Люди, электричество, залы и облако. Серверы и стройки считаются отдельно.",(w,s)=>s.Pages.Count>0?s.Pages[^1].Running:0){Book=p=>p.Running,Plain=true},
        new("profit","Деньги","Прибыль за месяц","$","Выручка минус расходы, без покупки серверов и зданий.",(w,s)=>s.Pages.Count>0?s.Pages[^1].Income-s.Pages[^1].Running:0){Book=p=>p.Income-p.Running},
        new("cash","Деньги","Деньги на счёте","$","Сколько студия может потратить.",(w,s)=>s.Cash){Book=p=>p.Cash},
        new("spent","Деньги","Вложения","$","Новые серверы и стройки за месяц за вычетом проданного.",(w,s)=>s.Pages.Count>0?Spent(s.Pages[^1]):0){Book=Spent,Plain=true},
        new("ads","Деньги","Реклама","$","Сколько ушло на показы и рекламу новых моделей.",(w,s)=>s.Pages.Count>0?-s.Pages[^1].Sums[(int)Costs.Ads]:0){Book=p=>-p.Sums[(int)Costs.Ads],Plain=true},
        new("staff","Деньги","Зарплаты","$","Исследователи, инженеры и все, кто продаёт и помогает.",(w,s)=>w.Payroll(s)){Plain=true},
        new("clients","Рынок","Всего клиентов","","Сколько покупателей платит студии.",(w,s)=>s.Offers.Sum(o=>o.Clients)),
        new("part","Рынок","Доля рынка","%","Часть всех денег, которые покупатели платят студиям.",(w,s)=>w.Studios.Sum(x=>x.Offers.Sum(o=>o.Income)) is var all&&all>0?100*s.Offers.Sum(o=>o.Income)/all:0),
        new("niches","Рынок","Ниш с клиентами","","В скольких нишах студия нашла покупателей.",(w,s)=>Fields(s).Count()),
        new("first","Рынок","Первых мест","","Где у студии больше клиентов, чем у остальных.",(w,s)=>Fields(s).Count(i=>Leads(w,s,i))),
        new("trust","Рынок","Доверие","%","Доверие растёт, когда клиенты не ждут ответов.",(w,s)=>100*s.Trust),
        ..Market.Niches.Select((n,i)=>new Measure("niche"+i,Shelves[Shelf(i)],n.Name,"",n.Buyers+".",(w,s)=>s.Clients(i)){When=w=>w.Dawn(i)<=w.Month}),
        new("models","Модели","Моделей выпущено","","Сколько своих моделей выпустила студия.",(w,s)=>s.Made.Count(m=>m.Out>=0)),
        new("size","Модели","Размер модели","парам.","Число параметров самой большой модели студии.",(w,s)=>Best(s,m=>m.Design.Size)),
        new("records","Модели","Мировые рекорды","","В скольких тестах модель студии сильнее всех.",(w,s)=>Enumerable.Range(0,Skills.Count).Count(i=>Best(s,m=>m.Scores[i]) is var b&&b>0&&w.Studios.All(x=>x==s||Best(x,m=>m.Scores[i])<=b))),
        new("reign","Модели","Месяцев во главе","","Сколько месяцев облачная модель студии была сильнейшей в мире.",(w,s)=>s.Made.Sum(m=>m.Book.Reign)),
        new("halo","Модели","Слава рекордов","%","Насколько дороже покупатели ценят все модели студии, пока она держит мировые рекорды.",(w,s)=>100*w.Halo(s)),
        new("grade","Модели","Оценка поколения","","Насколько удачно последнее поколение: сила, спрос, деньги и линейка. Больше 100 не бывает.",(w,s)=>w.Generations(s).LastOrDefault() is {} g?w.Judge(s,g).Score:0),
        ..Skills.Names.Select((name,i)=>new Measure("test"+i,Tests,name,"б","Лучший результат моделей студии в этом тесте.",(w,s)=>Best(s,m=>m.Scores[i])){When=w=>i<Skills.Written||w.Studios.Any(s=>Best(s,m=>m.Scores[i])>0)}),
        new("tools","Модели","Инструментов у моделей","","Сколько разных инструментов работает у клиентов студии: поиск, голос, видео и другие.",(w,s)=>s.Offers.SelectMany(o=>o.Kit).Distinct().Count()),
        new("opened","Открытые модели","Открыто моделей","","Сколько своих моделей студия разрешила скачивать всем.",(w,s)=>s.Made.Count(m=>m.Open!=Licence.Closed)),
        new("fans","Открытые модели","Разработчиков","","Сколько людей строит что-то своё на открытых моделях студии.",(w,s)=>s.Fans()),
        new("taken","Открытые модели","Взято чужих","","Сколько чужих открытых моделей студия взяла за основу.",(w,s)=>s.Models.Count(m=>!m.Own)){Plain=true},
        new("learned","Наука","Изучено работ","","Сколько исследований освоила лаборатория.",(w,s)=>s.Learned.Count),
        new("firsts","Наука","Первые в мире","","Сколько открытий студия сделала раньше всех.",(w,s)=>s.Firsts.Count),
        new("fame","Наука","Опубликовано","","Каждая публикация добавляет доверия и поднимает оценку студии.",(w,s)=>s.Fame),
        new("minds","Люди","Исследователей","","Сколько людей ведёт исследования и опыты.",(w,s)=>s.Crew.Researchers),
        new("hands","Люди","Инженеров","","Сколько людей строит модели.",(w,s)=>s.Crew.Engineers),
        new("pf","Мощность","Весь пул","ПФ","Вычислительная мощность: свои серверы и облако.",(w,s)=>s.PF()),
        new("own","Мощность","Свои серверы","ПФ","Мощность серверов, которые принадлежат студии.",(w,s)=>s.OwnPF()),
        new("cloud","Мощность","Облако","ПФ","Аренда по месяцам и договоры на срок.",(w,s)=>s.Rented+s.LeasedPF()){Plain=true},
        new("tb","Мощность","Видеопамять","ТБ","От неё зависит, какая модель поместится.",(w,s)=>w.TB(s)),
        new("unit","Мощность","Один ПФ в месяц","$","Во что студии обходится один ПФ: электричество, залы, аренда и цена серверов и зданий, разложенная на годы работы.",(w,s)=>w.UnitCost(s)){Plain=true},
        new("busy","Мощность","Просят клиенты","ПФ","Сколько мощности нужно, чтобы ответить всем клиентам.",(w,s)=>s.Busy){Plain=true},
        new("load","Мощность","Загрузка","%","Какую часть мощности для клиентов занимают ответы. Больше 100 % означает очередь.",(w,s)=>s.PF()*s.Serve>0?100*s.Busy/(s.PF()*s.Serve):0){Plain=true},
        new("learn","Мощность","Отдано обучению","%","Часть пула, на которой учатся новые модели.",(w,s)=>100*s.Train){Plain=true},
        new("mw","Датацентры","Электричество","МВт","Сколько потребляют серверы вместе с заказанными.",(w,s)=>s.Draw()){Plain=true},
        new("room","Датацентры","Построено","МВт","Сколько мощности могут принять площадки студии.",(w,s)=>s.Sites.Sum(x=>x.MW)),
        new("states","Датацентры","Штатов","","В скольких штатах у студии есть площадки.",(w,s)=>s.Sites.Select(x=>x.State).Distinct().Count()),
        new("pue","Датацентры","PUE","","Сколько электричества берёт площадка на каждый ватт, который дошёл до сервера. Меньше значит лучше.",(w,s)=>s.Sites.Sum(x=>x.Racks.Sum(b=>b.Count*Power.Machines[b.Machine].KW)) is var kw&&kw>0?s.Sites.Sum(x=>x.Pue()*x.Racks.Sum(b=>b.Count*Power.Machines[b.Machine].KW))/kw:0){Plain=true},
        new("bill","Датацентры","Счёт за электричество","$","Сколько студия платит за электричество в месяц.",(w,s)=>s.Pages.Count>0?-s.Pages[^1].Sums[(int)Costs.Current]:0){Book=p=>-p.Sums[(int)Costs.Current],Plain=true}];
    static Feature Set(int knob,string group,string name=null)=>new("set"+knob,group,name??Knobs.All[knob].Name,"",Knobs.All[knob].About,(w,s,m)=>m.Design.Set[knob]){Text=v=>Plainly(Knobs.All[knob].Levels[(int)v].Name)};
    // Words start with a small letter in a table, names such as MLA keep theirs.
    static string Plainly(string s)=>s.Length>1&&char.IsLower(s[1])&&s[0]>'z'?char.ToLower(s[0])+s[1..]:s;
    static IEnumerable<Offer> Sold(Studio s,Model m)=>s.Offers.Where(o=>o.Model<s.Models.Count&&s.Models[o.Model]==m);
    static readonly string[] Origins={"новая","ученик","дообучена","новая форма","обновление"};
    public static readonly Feature[] Models=[
        new("made","Выпуск","Выпуск","дата","Когда модель вышла в продажу.",(w,s,m)=>m.Out<0?m.Made:m.Out),
        new("gen","Выпуск","Поколение","","Модели одного номера делают вместе.",(w,s,m)=>m.Gen),
        new("tier","Выпуск","Место","","Место в линейке поколения.",(w,s,m)=>(int)m.Tier){Text=v=>Tiers.Of((Tier)(int)v).Name.ToLower()},
        new("size","Устройство","Размер","парам.","Число параметров.",(w,s,m)=>m.Design.Size),
        new("kind","Устройство","Откуда","","Новая модель, ученик большой модели или потомок готовой.",(w,s,m)=>(int)m.Kind){Text=v=>Origins[(int)v]},
        Set(Knobs.Depth,"Устройство"),Set(Knobs.Attention,"Устройство"),Set(Knobs.Experts,"Устройство"),Set(Knobs.Context,"Устройство","Память"),
        Set(Knobs.Images,"Умения"),Set(Knobs.Voice,"Умения"),Set(Knobs.Video,"Умения"),Set(Knobs.Act,"Умения"),
        new("top","Тексты","Оценка","б","Самый сильный из всех тестов модели.",(w,s,m)=>m.Scores.Max()){Good=true},
        ..Skills.Names.Select((name,i)=>new Feature("test"+i,i<Skills.Written?"Тексты":"Чувства",name,"б","Оценка в этом тесте.",(w,s,m)=>m.Scores[i]>0?m.Scores[i]:double.NaN){Good=true}),
        new("records","Чувства","Рекордов","","В скольких тестах модель сильнее всех в мире.",(w,s,m)=>m.Scores.Where((v,i)=>v>0&&v>=w.Studios.Max(x=>Best(x,y=>y.Scores[i]))).Count()){Good=true},
        new("open","Выпуск","Лицензия","","Кому разрешено пользоваться моделью бесплатно.",(w,s,m)=>(int)m.Open){Text=v=>Commons.Deals[(int)v].Name.ToLower()},
        new("fans","Рынок","Разработчики","","Сколько людей скачало открытую модель и строит на ней своё.",(w,s,m)=>m.Open==Licence.Closed?double.NaN:m.Fans){Good=true},
        new("tools","Работа","Инструменты","","Сколько разных инструментов модель использует у клиентов.",(w,s,m)=>Sold(s,m).SelectMany(o=>o.Kit).Distinct().Count()){Good=true},
        new("speed","Работа","Скорость","","Слов в секунду. Медленные ответы раздражают собеседников и программистов.",(w,s,m)=>m.Speed){Good=true},
        new("load","Работа","Мощность","ПФ","Сколько мощности занимает тысяча клиентов.",(w,s,m)=>m.Load),
        Set(Knobs.Home,"Работа"),Set(Knobs.Squeeze,"Работа"),
        new("done","Работа","Обучена","%","Меньше 100 %, если обучение остановили раньше.",(w,s,m)=>100*m.Done),
        new("niches","Рынок","Ниш","","В скольких нишах у модели есть покупатели.",(w,s,m)=>Sold(s,m).Where(o=>o.Clients>0).Select(o=>o.Niche).Distinct().Count()){Good=true},
        new("clients","Рынок","Клиенты","","Сколько покупателей пользуется моделью.",(w,s,m)=>Sold(s,m).Sum(o=>o.Clients)){Good=true},
        new("income","Рынок","Доход","$","Сколько модель приносит в месяц до расходов.",(w,s,m)=>Sold(s,m).Sum(o=>o.Income)){Good=true},
        new("score","Деньги","Оценка","","Насколько удачен выпуск: сила, спрос и деньги, до 100.",(w,s,m)=>m.Out<0||m.Book.Income.Count==0?double.NaN:w.Judge(s,m).Score){Good=true},
        new("cost","Деньги","Создание","$","Сколько ушло на модель до продаж: мощность, инженеры, оценщики и реклама.",(w,s,m)=>m.Own?m.Book.Made:double.NaN),
        new("gain","Деньги","Прибыль за месяц","$","Доход прошлого месяца за вычетом мощности для ответов и людей.",(w,s,m)=>m.Live&&m.Book.Income.Count>0?m.Book.Income[^1]-m.Book.Costs[^1]:double.NaN){Good=true},
        new("total","Деньги","Прибыль всего","$","Всё, что модель принесла, за вычетом всех затрат на неё.",(w,s,m)=>m.Out<0?double.NaN:m.Book.Profit){Good=true},
        new("back","Деньги","Окупилась за","мес.","За сколько месяцев продаж модель вернула всё, что на неё потратили.",(w,s,m)=>m.Book.Back>0?m.Book.Back:double.NaN),
        new("reign","Деньги","Во главе","мес.","Сколько месяцев модель была сильнейшей в мире.",(w,s,m)=>m.Home>0?double.NaN:m.Book.Reign){Good=true},
        new("price","Рынок","Средняя цена","$","Сколько в среднем платит один клиент в месяц.",(w,s,m)=>Sold(s,m).Sum(o=>o.Clients) is var n&&n>0?Sold(s,m).Sum(o=>o.Income)/n:double.NaN)];
    public static Feature Of(string code)=>Array.Find(Models,f=>f.Code==code);
    public static string Say(Feature f,double v)=>double.IsNaN(v)?"—":f.Text?.Invoke(v)??(f.Unit=="дата"?$"{(int)v%12+1:00}.{Dates.Year((int)v)}":Say(f.Unit,v));
    static double Spent(Page p)=>-(p.Sums[(int)Costs.Machines]+p.Sums[(int)Costs.Places]);
    public static Measure Find(string code)=>Array.Find(All,m=>m.Code==code);
    public static bool Shown(this World w,Measure m)=>m.When?.Invoke(w)!=false;
    public static string Say(string unit,double v)=>unit switch{"$"=>Dates.Short(v)+" $","%"=>Math.Round(v)+" %","б"=>v==0?"нет":Math.Round(v).ToString(),"парам."=>v==0?"нет":Dates.Short(v*1e9),""=>Dates.Short(v),_=>Dates.Short(v)+" "+unit};
    // Closed months, oldest first.
    public static (int Month,double Value)[] History(this Studio s,Measure m){
        if(m.Book!=null)return s.Pages.Select(p=>(p.Month,m.Book(p))).ToArray();
        if(!s.Track.TryGetValue(m.Code,out var list))return [];
        int first=s.Tracked-list.Count+1;return list.Select((v,i)=>(first+i,v)).ToArray();
    }
}
public sealed partial class Studio {
    // What the books do not hold. Each list ends with the month Tracked.
    public Dictionary<string,List<double>> Track {get;set;}=new();
    public int Tracked {get;set;}=-1;
}
public sealed partial class World {
    // Four digits are enough for a chart and keep the save small.
    static double Digits4(double v)=>double.IsFinite(v)&&v!=0?Math.Round(v/Math.Pow(10,Math.Floor(Math.Log10(Math.Abs(v)))-3))*Math.Pow(10,Math.Floor(Math.Log10(Math.Abs(v)))-3):0;
    void Remember(){
        foreach(var s in Studios.Where(s=>!s.Closed)){
            if(s.Tracked>=0&&s.Tracked!=Month-2)s.Track.Clear(); // a save from before the history
            foreach(var m in Measures.All.Where(m=>m.Book==null)){
                double v=Math.Round(Digits4(m.Read(this,s)),6);
                if(!s.Track.TryGetValue(m.Code,out var list)){if(v==0)continue;s.Track[m.Code]=list=new();}
                list.Add(v);
            }
            s.Tracked=Month-1;
        }
    }
}
