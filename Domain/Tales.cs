using System.Text.RegularExpressions;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

// A line of the log in plain words. Weight: 2 deserves attention, 1 is routine, 0 is a note a studio leaves for itself.
// Topic follows the menu: 0 the studio and the world, 1 market, 2 orders, 3 models, 4 science, 5 servers, 6 money, 7 people, 8 rivals.
public record Tale(string Text,int Weight,int Topic,bool Mine);
// Saves keep the short lines, because screens find orders and payments by them. Only the wording for the player lives here.
public static class Tales {
    const string Gap=" · ";
    static readonly string[] MonthNames={"января","февраля","марта","апреля","мая","июня","июля","августа","сентября","октября","ноября","декабря"};
    public static string Many(int n,string one,string few,string many)=>Sum(n)[..^2]+" "+(n%100 is >10 and <15?many:(n%10) switch{1=>one,2 or 3 or 4=>few,_=>many});
    internal static int Whole(string s)=>int.TryParse(Regex.Replace(s,@"[^\d\-]",""),out int n)?n:0;
    internal static string Money(string s)=>Sum(Whole(s));
    internal static string Percent(string s)=>s.Replace('.',',').Replace("%","").Trim()+" %";
    public static string Capital(string s)=>s==""?s:char.ToUpper(s[0])+s[1..];
    // "API · Вектор" and "Сигнал №66" are the companies «Вектор» and «Сигнал».
    internal static string Customer(string name)=>"«"+name[(name.LastIndexOf('·')+1)..].Split('№')[0].Trim()+"»";
    internal static string Day(string date)=>DateTime.TryParseExact(date.Trim(),"dd.MM.yy",null,default,out var d)?d.Day+" "+MonthNames[d.Month-1]:date;
    // News of the field: the part after the dot becomes a sentence of its own.
    public static string News(string s){
        if(s.StartsWith("Май · "))s=s[6..];
        var parts=s.Split(Gap);return (parts[0]+string.Concat(parts.Skip(1).Select(p=>". "+Capital(p)))).Replace("рынок кампании","рынок");
    }
    internal static string Plain(string s){int at=s.IndexOf(Gap);return at<0?s:s[..at]+": "+s[(at+3)..].Replace(Gap,", ");}
    static readonly string[] Ways={"за объём","подписка","лицензия"};
    static string Product(string tail){
        var p=tail.Split(" / ");int way=Array.IndexOf(Products.Names,p[0]);
        return p.Length<2||way<0?tail:$"{p[1].ToLower()}, {Ways[way]}";
    }
    // Sounds of the events, the most important last.
    public static readonly string[] Signals={"","month","money","ready","bad","win","record","era"};
    static bool Has(string s,params string[] words)=>Array.Exists(words,s.Contains);
    public static string Signal(Tale t){
        if(t.Text.Contains(" эпоха"))return "era";
        if(!t.Mine)return "";
        string s=t.Text;
        if(Has(s,"мировой рекорд","Мировое открытие","Реванш"," снова впереди "))return "record";
        if(Has(s,"» ваш","Инвестор заплатил"))return "win";
        if(Has(s," обошла вас"," не хват","недоволен","ушёл из-за","уходит в конце"," отозвано","закрылась","не смогла вернуть","всё же попала","узнали все","показали не всё"))return "bad";
        if(Has(s,"На счёт поступило","Банк дал кредит","Продан сервер","вернула долг","Студия продана"))return "money";
        return t.Weight==2&&Has(s,"готов","закончено","привезли","построен","теперь","новый зал","Внедрён","Решить нужно")?"ready":"";
    }
    // Names of incomes and expenses in the book of operations.
    public static string Entry(string s){
        int at=s.IndexOf(Gap);string head=at<0?s:s[..at],tail=at<0?"":s[(at+3)..];
        bool product=tail.Contains(" / "),niche=Array.Exists(Niches.All,n=>n.Name==tail);
        return head switch{
            "Продажи"=>(niche?"Продажи в нише: ":"Продажи: ")+(product?Product(tail):tail),
            "GPU"=>"Видеокарты: "+Product(tail),"Проверка"=>"Проверка людьми: "+Product(tail),"Поддержка"=>"Поддержка клиентов: "+Product(tail),"Запуск"=>"Запуск продукта: "+Product(tail),
            "Серверы"=>"Серверы для ниши: "+tail,"Отдел"=>"Отдел продаж: "+tail,
            "Энергия"=>"Электричество: заказ "+Customer(tail.Split(" / ")[^1]),"Аренда"=>$"Аренда сервера {tail.Split(Gap)[0]}: заказ "+Customer(tail.Split(" / ")[^1]),
            "Подготовка данных"=>"Подготовка данных: заказ "+Customer(tail),"Внедрение API"=>"Запуск у клиента: заказ "+Customer(tail),"Оплата"=>"Оплата заказа "+Customer(tail),
            "Договор"=>"Оплата договора "+Customer(tail),"Обслуживание"=>"Работа по договору "+Customer(tail),
            "Подписка"=>"Приложение: подписки","Поддержка и эквайринг"=>"Приложение: поддержка и комиссия банка","Обработка в облаке"=>"Приложение: аренда серверов","Продвижение"=>"Приложение: реклама",
            "Зарплаты"=>"Зарплата основателей","Офис и обслуживание"=>"Аренда офиса","Штат"=>"Зарплата сотрудников","Оклад"=>"Зарплата: "+tail,
            "Арендаторы"=>"Дата-центр: арендаторы, "+tail,"Питание и эксплуатация"=>"Дата-центр: расходы, "+tail,"Монтаж"=>"Дата-центр: стройка, "+tail,"Новый зал"=>"Дата-центр: новый зал, "+tail,
            "Охлаждение"=>"Дата-центр: охлаждение, "+tail,"Замена сервера"=>"Дата-центр: замена сервера, "+tail,"Продажа сервера"=>"Дата-центр: продажа сервера, "+tail,"Ликвидация ЦОД"=>"Дата-центр: закрытие, "+tail,"ЦОД"=>"Дата-центр: сервер "+tail,
            "Поставка"=>"Покупка сервера "+tail,"Продажа"=>"Продажа сервера "+tail,"Межузловая сеть 100 Гбит/с"=>"Быстрая сеть","Электропитание 14 кВт"=>"Питание 14 кВт",
            "Тело кредита"=>"Возврат кредита","Проценты"=>"Проценты по кредиту","Досрочное погашение"=>"Кредит погашен раньше срока",
            "Разработка"=>"Обучение модели: "+tail.ToLower(),_ when head.StartsWith("Раунд")=>"Деньги инвестора за "+Percent(tail.Split(' ')[^2]),
            _=>Plain(s)};
    }
}
public sealed partial class World {
    Tale Rival(string name,string verb,int weight,int topic)=>new(name+" "+verb+".",weight,topic,false);
    // A line of the common log.
    public Tale Tell(Line line){
        string text=line.Text;int at=text.IndexOf(" · ");
        if(at>0){
            string head=text[..at],rest=text[(at+3)..];var f=Firms.Skip(1).FirstOrDefault(f=>f.Name==head);
            if(f!=null){var (_,theirs,_,weight,topic)=Speak(f,rest);return Rival(f.Name,theirs,weight,topic);}
            // The studio could have had another name when the line was written.
            if(head==Me.Name||Me.Diary.Exists(l=>l.At==line.At&&l.Text==rest)){var (mine,_,weight,_,topic)=Speak(Me,rest);return new(mine+".",weight,topic,true);}
        }
        return Common(line);
    }
    // A line of a studio's own diary or of its book of operations.
    public Tale Tell(Firm f,Line line){
        if(line.Sum!=0)return new(Tales.Entry(line.Text),1,6,f==Me);
        var (mine,theirs,own,other,topic)=Speak(f,line.Text);
        return f==Me?new(mine,own,topic,true):new(Tales.Capital(theirs),other,topic,false);
    }
    Tale Common(Line line){
        string s=line.Text;var p=s.Split(" · ");
        Tale Own(string text,int weight,int topic)=>new(text,weight,topic,true);
        if(s.StartsWith('«')&&s.IndexOf("» ") is >0 and var end){
            string name=s[1..end],who=Tales.Customer(name),fate=s[(end+2)..];
            if(fate.StartsWith("выбрал вас"))return Own($"Заказ {who} ваш. Клиент заплатит {p[^1]}.",2,2);
            bool tried=Results.Exists(r=>Tender(r.Id) is var o&&o.Due==line.At&&o.Name==name&&r.Bids.Any(b=>b.Name==Me.Name));
            string told=fate.StartsWith("отклонил")?$"Клиент {who} отклонил все заявки.":$"Заказ {who} получает {fate[7..].Split(" · ")[0]} за {p[^1]}.";
            return new(told,tried?2:0,2,tried);
        }
        if(s.StartsWith("На счёт поступило"))return Own(s+".",1,6);
        if(s.StartsWith("Продукты · ")){
            var m=Regex.Match(p[1],@"^([\d\s]+) клиентов, прибыль за месяц (.+)$");int gain=Tales.Whole(m.Groups[2].Value);
            return Own($"Продукты за месяц: {Tales.Many(Tales.Whole(m.Groups[1].Value),"клиент","клиента","клиентов")}, {(gain<0?"убыток":"прибыль")} {Sum(Math.Abs(gain))}.",1,2);
        }
        if(p[^1].StartsWith("заявка принята"))return Own($"Заявка для {Tales.Customer(p[^2])} отправлена. Модель будет готова {Tales.Day(p[^1].Split(' ')[^1])}.",1,2);
        if(p[^1].StartsWith("модель готова, точность"))return Own($"Модель для {Tales.Customer(p[^2])} готова, верных ответов {Tales.Percent(p[^1].Split(' ')[^1])}.",1,2);
        if(p[0].EndsWith(" доставлен"))return Own($"Сервер {p[0][..^10]} привезли. Он готов к работе.",2,5);
        if(p[0]=="Сеть готова")return Own($"Модель для задачи «{p[1]}» готова. Её можно продавать в разделе «Продукты».",2,3);
        if(p[0]=="Рекорд"){
            var m=Regex.Match(p[1],@"^(.+) \((.+)\) сильнее всех в умениях: (.+)\.$");bool mine=Firms.Skip(1).All(f=>f.Name!=m.Groups[2].Value);
            return new(mine?$"Ваш мировой рекорд. {m.Groups[1].Value} сильнее всех: {m.Groups[3].Value}.":$"{m.Groups[2].Value} ставит рекорд. {m.Groups[1].Value} сильнее всех: {m.Groups[3].Value}.",mine?2:1,3,mine);
        }
        if(s.Contains(" обошла вас: ")||s.StartsWith("Реванш")||s.Contains(" снова впереди "))return Own(s,2,3);
        if(s.Contains(" закрывается: закончились деньги"))return new(s,2,8,false);
        if(s.StartsWith("Главный соперник"))return Own(s,1,8);
        if(s.StartsWith("Начало гонки"))return new("Начало гонки. Ваш первый соперник: OpenAI.",1,8,false);
        if(s.Contains(" эпоха"))return new(s,2,1,false);
        if(s.StartsWith("Большая модель"))return Own(s,2,3);
        if(s.StartsWith("Лаборатория"))return Own(s,2,4);
        if(s.StartsWith("Последние платежи"))return Own(s,2,6);
        // Events with a choice and what came of them, then crises of rivals.
        if(Affairs.Titles.Any(t=>s.StartsWith(t+". "))||s.StartsWith("Студия продана"))return Own(s,2,0);
        if(Affairs.Echoes.Contains(s))return Own(s,2,1);
        if(s.EndsWith(" не смогла вернуть долг.")||s.Contains(" вернула долг: "))return Own(s,2,6);
        if(s.StartsWith("У студии ")&&s.Contains(" сорвалось большое обучение"))return new(s,2,8,false);
        if(Calendar.News.FirstOrDefault(n=>n.Text==s) is {Text:not null} news)return new(Tales.News(s),2,news.Entry==""?4:8,false);
        return Own(Tales.Plain(s)+(s.EndsWith('.')||s.EndsWith('!')?"":"."),1,p[0].StartsWith("Опыт")||p[0].StartsWith("Сер")||p[0].StartsWith("Срав")?4:0);
    }
    // The same decision said by the player's studio and about a rival, without the full stop.
    (string Mine,string Theirs,int Own,int Other,int Topic) Speak(Firm f,string s){
        var p=s.Split(" · ");string a=p[0],b=p.Length>1?p[1]:"",last=p[^1];
        bool Is(string start)=>a.StartsWith(start);
        if(a=="Обучение"){
            string net=Regex.Match(b,@"^(.+), \S+ модель, умений").Groups[1].Value;
            return net==""?("Началось обучение модели","учит новую модель",1,1,3):($"Началось обучение: {net}",$"учит модель {net}",1,1,3);
        }
        if(a.StartsWith("Обучение остановлено"))return("Обучение модели остановлено","бросает обучение модели",1,0,3);
        if(a=="Модель готова"){
            if(b.StartsWith("куплена у "))return($"Модель студии {b[10..]} теперь ваша",$"покупает модель студии {b[10..]}",2,1,3);
            string find=last.StartsWith("находка: ")?last[9..]:"",net=Regex.IsMatch(b,", умений \\d+$")?"":b;
            return("Новая модель готова"+(net==""?"":": "+net)+(find==""?"":". Найдено сочетание "+find),net==""?"выпускает новую модель":"выпускает модель "+net,2,Nemesis==f.Name?2:1,3);
        }
        if(a=="Новая ниша"){
            string price=Tales.Money(last.Split('$')[0]);bool here=Me.Listings.Exists(l=>Niches.All[l.Niche].Name==b);
            return($"Студия продаёт в нише «{b}» за {price}",$"приходит в нишу «{b}» с ценой {price}",1,here?2:1,1);
        }
        if(a=="Изучено")return($"Исследование закончено: «{b}»",$"заканчивает исследование «{b}»",2,1,4);
        if(a=="Открытие")return("Мировое открытие: "+b.Replace(" раньше"," у вас раньше"),"первой открывает "+b.Split(" раньше")[0],2,1,4);
        if(a=="Статья")return($"Ваша статья {b}",$"публикует статью {b.Split(" теперь")[0]}",1,1,4);
        if(a=="Найм")return($"{b} теперь в команде. {p[2]}, {Tales.Money(last.Split('$')[0])} в месяц",$"нанимает специалиста: {b}, {p[2].ToLower()}",2,1,7);
        if(a=="Предложение")return($"{b} получает предложение: {Tales.Money(last.Split('$')[0])} в месяц",$"зовёт на работу: {b}",0,0,7);
        if(a=="Отзыв из-за нехватки денег")return($"Предложение отозвано, не хватило денег: {b}",$"отзывает предложение: {b}",2,0,7);
        if(a.Contains(" выбирает "))return(Tales.Plain(s).Replace(": ",". Причина: "),"теряет кандидата: "+a.Split(" выбирает")[0],1,0,7);
        if(last=="уходит в конце месяца")return($"{a} уходит в конце месяца",$"прощается с сотрудником: {a}",2,0,7);
        if(last=="контракт продлён")return($"{a} остаётся в команде",$"оставляет сотрудника: {a}",1,0,7);
        if(Is("Стартовый капитал"))return($"Студия открыта. На счёте {a[18..]} и один сервер DGX-1","выходит на рынок",1,1,8);
        if(Is("Раунд")){string share=Tales.Percent(b.Split(' ')[^2]);return($"Инвестор заплатил {Tales.Money(last)} за {share} студии",$"получает {Tales.Money(last)} от инвестора за {share} компании",2,1,6);}
        if(Is("Кредит"))return($"Банк дал кредит {Tales.Money(last)} на два года",$"берёт кредит {Tales.Money(last)}",2,1,6);
        if(Is("Заказ ")&&last.StartsWith("место"))return($"Заказан сервер {a[6..]} за {Tales.Money(b)}",$"покупает сервер {a[6..]}",1,1,5);
        if(Is("Продажа "))return($"Продан сервер {a[8..]} за {Tales.Money(b)}",$"продаёт сервер {a[8..]}",1,1,5);
        if(a=="Расширение питания")return($"Подключено питание 14 кВт за {Tales.Money(b)}","усиливает питание серверной",1,1,5);
        if(a=="Сеть 100 Гбит/с")return($"Подключена быстрая сеть за {Tales.Money(b)}","подключает быструю сеть",1,1,5);
        switch(a){
            case "Стройка ЦОД":return($"Началась стройка дата-центра: {b}",$"строит дата-центр: {b}",1,1,5);
            case "Площадка готова":return($"Дата-центр построен: {b}",$"открывает дата-центр: {b}",2,1,5);
            case "Стройка приостановлена":return($"Стройка дата-центра стоит, не хватает денег: {b}",$"останавливает стройку дата-центра: {b}",2,0,5);
            case "Закрытие ЦОД":return($"Дата-центр закрыт: {b}",$"закрывает дата-центр: {b}",1,1,5);
            case "Расширение ЦОД":return($"Началось расширение дата-центра: {b}",$"расширяет дата-центр: {b}",1,1,5);
            case "Состав серверов изменён":return($"В дата-центре новые серверы: {b}",$"меняет серверы в дата-центре: {b}",1,0,5);
            case "Не хватает денег на новый зал":return($"Не хватает денег на новый зал: {b}",$"откладывает новый зал: {b}",2,0,5);
            case "Подключено ещё 16 кВт":return($"В дата-центре открыт новый зал: {b}",$"открывает новый зал дата-центра: {b}",2,1,5);
            case "Отдел продаж":return($"Отдел продаж поменял цены: {Tales.Many(Tales.Whole(b),"продукт","продукта","продуктов")}","меняет цены на продукты",1,0,2);
            case "Свободный спрос":return($"Началось обучение модели для задачи «{b}»",$"учит модель для задачи «{b}»",0,0,3);
            case "Убыточное приложение":return("Приложение приносит убыток и меняет задачу: "+b[(b.IndexOf(" на ")+4)..].ToLower(),"меняет задачу приложения: "+b[(b.IndexOf(" на ")+4)..].ToLower(),1,0,1);
            case "Выбор метода":return($"Лаборатория выбрала метод {b}",$"выбирает метод {b}",0,0,4);
            case "Внедрено":return($"Внедрён метод {b}",$"внедряет метод {b}",2,1,4);
        }
        if(Is("Ожидаемый запас"))return($"Место для дата-центра выбрано: {last}",$"выбирает место для дата-центра: {last}",0,0,5);
        if(last.Contains(", оценка после возврата"))return($"Сервер {last.Split(", оценка")[0]} выбран для дата-центра: {a}",$"выбирает сервер {last.Split(", оценка")[0]} для дата-центра: {a}",0,0,5);
        if(Is("Оценка аренды до финала"))return("Своя очередь дата-центра выгоднее аренды","решает расширить дата-центр",0,0,5);
        if(Is("Оценка аренды"))return($"Аренда обошлась бы в {Tales.Money(a.Split('$')[0])}, свой сервер выгоднее","считает, что свой сервер выгоднее аренды",0,0,5);
        if(last.StartsWith("договор на ")){
            string term=Tales.Many(Tales.Whole(last.Split(" мес.")[0]),"месяц","месяца","месяцев"),fee=Tales.Money(last.Split(" по ")[^1]);
            return($"Договор с {Tales.Customer(a)} ваш: {term} по {fee}",$"получает договор с {Tales.Customer(a)}: {term} по {fee}",2,1,2);
        }
        if(last.Contains("скидка")&&last.StartsWith("точность"))return($"Клиент {Tales.Customer(a)} недоволен: верных ответов {Tales.Percent(last.Split('%')[0].Split(' ')[^1])}, скидка {Tales.Money(last.Split("скидка")[1].Split('$')[0])}",$"платит клиенту {Tales.Customer(a)} за ошибки",2,0,2);
        if(last.StartsWith("клиент ушёл"))return($"Клиент {Tales.Customer(a)} ушёл из-за ошибок",$"теряет клиента {Tales.Customer(a)}",2,1,2);
        if(last=="договор завершён")return($"Договор с {Tales.Customer(a)} закончился",$"заканчивает договор с {Tales.Customer(a)}",1,0,2);
        if(last.StartsWith("пересмотр обработки"))return($"Договор с {Tales.Customer(a)}: новая модель или проверка",$"меняет работу по договору с {Tales.Customer(a)}",0,0,2);
        if(last.StartsWith("предложение "))return($"Заявка на договор с {Tales.Customer(a)}: {Tales.Money(last.Split('$')[0])} в месяц",$"предлагает {Tales.Customer(a)} {Tales.Money(last.Split('$')[0])} в месяц",0,0,2);
        if(a=="Банкротство"){string lack=b.Split(" после")[0].Replace("дефицит ","");return($"На обязательные выплаты не хватило {lack}. Студия закрылась",$"не может заплатить {lack} и закрывается",2,Living?1:2,8);}
        if(last.StartsWith("пробный месяц")){
            var n=Regex.Matches(last,@"[+\-]?\d+").Select(m=>int.Parse(m.Value)).ToArray();
            return($"Скидка на продукт «{a}»: новых клиентов {n[1]}, {(n[2]<0?"убыток":"прибыль")} {Sum(Math.Abs(n[2]))}",$"даёт скидку на продукт «{a}»",1,0,2);
        }
        if(last.StartsWith("прогноз прироста"))return($"Новый продукт: {a.ToLower()}",$"готовит продукт: {a.ToLower()}",0,0,2);
        if(last.StartsWith("по итогам "))return($"Заявка для {Tales.Customer(p.Length>1&&a is "API" or "Архив"?b:a)}: цена посчитана по прошлым заказам",$"готовит заявку для {Tales.Customer(a is "API" or "Архив"?b:a)}",0,0,2);
        string plain=Tales.Plain(s).TrimEnd('.');
        return(plain,"сообщает: "+plain,1,0,Is("Сер")||Is("Преп")||Is("Прот")||Is("Инт")?4:0);
    }
}
