using System.Text.Json.Serialization;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

// Events with a choice. Every consequence and every chance is written on the option itself.
public record Way(string Name,string Effect,string Block="");
// Niche, Id and Who are read only by the kinds that need them.
public record Affair(int Kind,int Month,int Sum=0,int Niche=-1,int Id=-1,string Who="");
public record Verdict(int Kind,int Month,int Way,string Title,string Took,string After,double Weight,int Honest,bool Late);
// Money that comes or goes for several months. Who pays back a loan, if anybody.
public record Flow(int From,int Until,int Sum,string Reason,string Who=null);
public record Echo(int Month,int Kind,int Niche,double Trust,double Clients,string Text);
public record PriceWar(string Who,int Niche,int Price,int Until);
public static class Affairs {
    public const int Leak=0,Chips=1,Poach=2,Harm=3,Client=4,Press=5,War=6,Buyout=7,Rescue=8,School=9,Open=10,Idea=11,Agent=12,Audit=13;
    public static readonly string[] Titles={"Модель утекла в сеть","Не хватает видеокарт","Сотрудника зовёт соперник","Модель дала вредный совет","Особый клиент",
        "Вопросы о чужих текстах","Соперник обрушил цены","Вашу студию хотят купить","Соперник попал в беду","Школы просят бесплатный доступ",
        "Старую модель просят открыть","Смелая идея команды","Агент удалил данные клиента","Проверка на безопасность"};
    // What becomes known a month after a hidden choice.
    public static readonly string[] Echoes={"История о вредных советах всё же попала в газеты.",
        "Вредные советы исправили раньше, чем о них узнали.",
        "О вредных советах узнали все, и о вашем молчании тоже.",
        "О вредных советах никто не узнал.",
        "Эксперты поняли, что им показали не всё.",
        "Эксперты поставили хорошую оценку и ничего не заподозрили."};
    // What happens when nobody decides: the option that risks least.
    public static readonly int[] Quiet={1,1,2,0,1,2,0,2,2,2,2,2,1,2};
    // These may come back after two and a half years, each time with other people and sums.
    public static readonly int[] Again={Chips,Poach,Harm,War,Rescue,Idea};
}
public sealed partial class Firm {
    public List<Flow> Flows {get;set;}=new();
    // What the promises of past decisions bring at the end of the given month.
    public int Promised(int month)=>Flows.Where(x=>x.Who==null&&x.From<=month&&month<=x.Until).Sum(x=>x.Sum);
}
public sealed partial class World {
    // Off in saves made before the events. Those campaigns finish under their own rules.
    public bool Eventful {get;set;}
    public Affair Case {get;set;}
    public int NextCase {get;set;}=8;
    public List<Verdict> Story {get;set;}=new();
    public List<Echo> Echoes {get;set;}=new();
    public Dictionary<int,int> Shut {get;set;}=new(); // niche the player gave up and the month it opens again
    public PriceWar Duelling {get;set;}
    public int LastCrisis {get;set;}=-99;
    public int SoldFor {get;set;}
    public int SoldAt {get;set;}
    [JsonIgnore] public bool Sold=>SoldFor>0;
    // Value of the player's share and of the strongest rival's, one point a month.
    public List<int> Trail {get;set;}=new();
    public List<int> Field {get;set;}=new();
    public int Honesty()=>Story.Sum(v=>v.Honest);
    public bool Closed(int niche)=>Shut.TryGetValue(niche,out int until)&&Period<until;

    Random Dice(int salt)=>new(unchecked(Seed*1511+Period*379+salt*8221));
    static int Tidy(double sum)=>Math.Max(1000,(int)Math.Round(sum/1000)*1000);
    // Sums grow with the studio, so that a late decision still matters.
    double Purse()=>Math.Clamp(Me.FounderValue(),200000,5000000);
    static int Gain(NicheOffer l)=>(l.Bill??l.Last)?.Profit??0;
    static int Buyers(NicheOffer l)=>(l.Bill??l.Last)?.Clients??0;

    // An event appears only when there is something in the studio for it to happen to.
    public Affair Draft(int kind){
        var f=Me;var dice=Dice(kind);double purse=Purse();
        T Any<T>(IEnumerable<T> list){var a=list.ToArray();return a.Length==0?default:a[dice.Next(a.Length)];}
        var sells=f.Listings.Where(l=>Buyers(l)>0&&Gain(l)>0).ToArray();
        var rivals=Firms.Skip(1).Where(x=>!x.Closed).ToArray();
        int fee=Tidy(purse*(.02+.02*dice.NextDouble()));
        switch(kind){
            case Affairs.Leak:{
                var l=Any(sells.Where(l=>f.Nets[l.Net].Plan is {Size:>=1,Kind:0}));
                return l==null?null:new(kind,Period,Tidy(.8*f.Listings.Where(x=>x.Net==l.Net).Sum(x=>Math.Max(0,Gain(x)))+fee/3d),Id:l.Net);}
            case Affairs.Chips:
                return f.Run is {} r&&r.Due>Period&&r.Plan.Size>=1&&r.Due+2<Months-1&&(r.Rest==0||r.Check>Period)?new(kind,Period,Tidy(.3*(r.Paid+r.Rest)),Id:r.Due-Period):null;
            case Affairs.Poach:{
                var c=f.Team.Where(c=>!c.Leaving&&Period-MonthOf(c.Since)>=4&&f.Active()?.Crew.Contains(c.Person.Id)!=true&&f.Build?.Crew.Contains(c.Person.Id)!=true).MaxBy(c=>c.Person.Years);
                var by=Any(rivals);
                return c==null||by==null?null:new(kind,Period,100*(int)Math.Ceiling(c.Salary*.0025),Id:c.Person.Id,Who:by.Name);}
            case Affairs.Harm:{
                var l=Any(sells);return l==null?null:new(kind,Period,Tidy(.3*(l.Bill??l.Last).Sales+fee/3d),l.Niche);}
            case Affairs.Client:{
                var l=Any(sells.Where(l=>Terms(l.Niche).Trust>=2));
                return l==null||Months-Period<12?null:new(kind,Period,Tidy(1.3*Gain(l)),l.Niche);}
            case Affairs.Press:return f.Nets.Count==0||sells.Length==0?null:new(kind,Period,Tidy(.9*sells.Sum(l=>(l.Bill??l.Last).Sales)*.5+fee/2d));
            case Affairs.War:{
                var at=Any(from l in sells from o in rivals from x in o.Listings where x.Niche==l.Niche&&Buyers(x)>0&&x.Price<=l.Price*1.3 select (l,o,x));
                if(at.l==null||Months-Period<8)return null;
                double cost=Serving(at.o,Terms(at.l.Niche),at.o.Nets[at.x.Net]);
                int low=(int)Math.Max(Math.Ceiling(cost)+1,at.x.Price*.65);
                return low>at.x.Price*.85||low>=at.l.Price?null:new(kind,Period,Tidy(2*Gain(at.l)+fee/2d),at.l.Niche,low,at.o.Name);}
            case Affairs.Buyout:return Sandbox||Period<42||Months-Period<6||f.FounderValue()<400000||rivals.Length==0?null:new(kind,Period,Tidy(f.FounderValue()*(.92+.16*dice.NextDouble())));
            case Affairs.School:return !f.Nets.Any(n=>(n.Plan.Skills&(Niches.Talk|Niches.Teaching))!=0)||Months-Period<8?null:new(kind,Period,Tidy(fee/7d));
            case Affairs.Open:{
                int id=Enumerable.Range(0,f.Nets.Count).Where(i=>f.Nets[i].Name!=null&&Period-f.Nets[i].Made>=9&&f.Listings.All(l=>l.Net!=i)&&Crowns.All(c=>c?.Model!=f.Nets[i].Name)&&!f.Jobs.Any(j=>NetOf(f,j.Plan.Spec)==f.Nets[i])).LastOrDefault(-1);
                var by=Any(rivals);
                return id<0||by==null?null:new(kind,Period,Tidy(fee*1.2),Id:id,Who:by.Name);}
            case Affairs.Idea:{
                if(!Labs||f.Lab.Plan.Count==0||f.Lab.Part[f.Lab.Plan[0]]>.6)return null;
                int id=f.Lab.Plan[0];return new(kind,Period,Tidy(.5*StudyCost(f,id)),Id:id);}
            case Affairs.Agent:{
                var l=sells.FirstOrDefault(l=>(f.Nets[l.Net].Plan.Skills&Niches.Acting)!=0);
                return l==null?null:new(kind,Period,Tidy(.8*Gain(l)+fee/2d),l.Niche);}
            case Affairs.Audit:return Era()<2||sells.Length==0?null:new(kind,Period,fee);
        }
        return null;
    }
    static int MonthOf(int time)=>Origin.AddMinutes(time) is var d?(d.Year-Origin.Year)*12+d.Month-Origin.Month:0;
    Contract Hired(int id)=>Me.Team.Find(c=>c.Person.Id==id);

    public string CaseText(Affair e){
        string at=e.Niche>=0?"«"+Niches.All[e.Niche].Name+"»":"";
        return e.Kind switch{
            Affairs.Leak=>$"Кто-то выложил вашу модель «{Me.Nets[e.Id].Name}» в открытый доступ. Её уже скачали тысячи раз.",
            Affairs.Chips=>$"Поставщик отдал часть ускорителей другому заказчику. Модель «{Me.Run?.Name}» не успеет обучиться в срок.",
            Affairs.Poach=>$"{Hired(e.Id)?.Person.Name} получает приглашение от {e.Who}. Там обещают больше денег и большую команду.",
            Affairs.Harm=>$"Ваша модель в нише {at} уверенно советует клиентам то, что им вредит. Пока об этом знают только несколько человек.",
            Affairs.Client=>$"Крупная компания готова хорошо платить восемь месяцев, если в нише {at} вы будете работать только на неё.",
            Affairs.Press=>"Газета готовит статью о том, на чьих текстах учатся модели. Вас просят ответить до конца месяца.",
            Affairs.War=>$"{e.Who} продаёт в нише {at} по {e.Id} $, почти без прибыли. Ваши клиенты уже сравнивают цены.",
            Affairs.Buyout=>$"Крупная компания предлагает {Sum(e.Sum)} за вашу долю. Студия сохранит имя, но решать в ней будете уже не вы.",
            Affairs.Rescue=>$"У студии {e.Who} сорвалось большое обучение, и деньги почти закончились. Она ищет помощь.",
            Affairs.School=>"Сеть школ хочет, чтобы ваша модель помогала ученикам. Денег на это у школ почти нет.",
            Affairs.Open=>$"Исследователи просят открыть «{Me.Nets[e.Id].Name}»: вы её больше не продаёте, а им она поможет.",
            Affairs.Idea=>$"Лаборатория верит, что исследование «{Topics.All[e.Id].Name}» можно закончить за одну ночь на всех серверах сразу.",
            Affairs.Agent=>$"Модель, которая сама выполняет задачи, стёрла рабочие файлы клиента в нише {at}. Клиент в ярости.",
            _=>"Независимые эксперты проверяют, насколько безопасны модели, и публикуют оценки. Покупатели их читают."};
    }
    public Way[] Ways(Affair e){
        var f=Me;string s=Sum(e.Sum),broke=f.Cash<e.Sum?"Не хватает денег":"";
        string Part(double share)=>Sum(Tidy(e.Sum*share));
        string gone=e.Niche>=0&&f.Listings.All(l=>l.Niche!=e.Niche)?"Вы уже ушли из этой ниши":"";
        string Poor(double share)=>f.Cash<Tidy(e.Sum*share)?"Не хватает денег":"";
        return e.Kind switch{
            Affairs.Leak=>[new("Судиться",$"Минус {s}. Клиенты и доверие останутся.",broke),new("Открыть её всем","Уйдёт треть клиентов этой модели. Слава +15.")],
            Affairs.Chips=>[new("Переплатить",$"Минус {s}. Модель выйдет в срок.",broke),new("Подождать","Модель выйдет на два месяца позже."),new("Взять открытую основу","Выйдет в срок, но каждое умение слабее на 30 очков.")],
            Affairs.Poach=>[new("Поднять оклад",$"Плюс {s} к зарплате каждый месяц. Человек останется."),new("Дать долю 2 %","Человек останется и станет опытнее на два года. Ваша доля уменьшится."),new("Отпустить",$"Человек уйдёт. Ваше исследование отстанет на четверть, а {e.Who} на столько же продвинется.")],
            Affairs.Harm=>[new("Остановить продажи","Месяц без продаж в этой нише. Доверие +10."),new("Исправить на ходу",$"Минус {s}. С вероятностью 25 % история всё же всплывёт: доверие −30, уйдёт четверть клиентов.",broke),new("Промолчать","С вероятностью 50 % история всплывёт: доверие −40, уйдёт половина клиентов.")],
            Affairs.Client=>[new("Согласиться",$"По {s} в месяц, восемь раз. Остальные клиенты ниши уйдут, вернуться можно через восемь месяцев.",gone),new("Отказаться","Всё останется как есть.")],
            Affairs.Press=>[new("Заплатить авторам",$"Минус {s}. Доверие во всех нишах +5, слава +6.",broke),new("Рассказать всё, но не платить","Доверие −4, слава −2. Историю закроют."),new("Не отвечать","Доверие во всех нишах −15.")],
            Affairs.War=>[new("Ответить тем же","Ваша цена упадёт на четверть. Соперник отступит через два месяца вместо шести."),new("Вложиться в качество",$"Минус {s}. Умения модели для этой ниши +25 очков. Соперник отступит через шесть месяцев.",broke),new("Продать место в нише",$"Плюс {Part(1.6)}. Вы уйдёте, вернуться можно через восемь месяцев.",gone)],
            Affairs.Buyout=>[new("Продать студию",$"Вы получите {s}, и партия закончится."),new("Продать десятую часть",$"Плюс {Part(.11)} на счёт. Ваша доля станет меньше.",f.Ownership<.45?"У вас и так мало доли":""),new("Отказаться","Студия останется вашей.")],
            Affairs.Rescue=>[new("Купить её модель",$"Минус {s} за «{Best(e.Who)?.Name}». Это половина обычной цены.",broke),new("Дать в долг",$"Минус {Part(.8)}. Через восемь месяцев вернут {Part(1.2)}, если студия доживёт.",Poor(.8)),new("Не вмешиваться","Студия справится сама или закроется.")],
            Affairs.School=>[new("Дать бесплатно",$"Минус {s} в месяц, полгода. Слава +14, доверие в общении и учёбе +12."),new("Продать со скидкой",$"Плюс {Part(.7)} в месяц, полгода. Слава −8."),new("Отказать","Ничего не изменится.")],
            Affairs.Open=>[new("Открыть","Слава +14. Соперники тоже изучат модель и продвинутся в своих исследованиях."),new("Продать лицензию",$"Плюс {s}. Модель получит {e.Who}."),new("Оставить себе","Ничего не изменится.")],
            Affairs.Idea=>[new("Рискнуть",$"Минус {s}. С вероятностью 50 % исследование закончится сразу, иначе деньги пропадут.",broke),new("Проверить на малом",$"Минус {Part(.6)}. Исследование продвинется на 20 %.",Poor(.6)),new("Работать как раньше","Ничего не изменится.")],
            Affairs.Agent=>[new("Возместить ущерб",$"Минус {s}. Доверие в этой нише +10.",broke),new("Сослаться на договор","Доверие в этой нише −20, уйдёт десятая часть клиентов."),new("Поставить проверяющих",$"Минус {Part(.25)} в месяц, полгода. Доверие +5.")],
            _=>[new("Пройти полностью",$"Минус {s}. Доверие во всех нишах +10.",broke),new("Показать только лучшее",$"Минус {Part(.3)}. Доверие +6, но с вероятностью 25 % обман раскроют: доверие −15.",Poor(.3)),new("Отказаться","Доверие во всех нишах −3.")]};
    }
    // Money that leaves the account at once, or comes in when negative.
    public int Cost(Affair e,int way)=>(e.Kind,way) switch{
        (Affairs.Leak,0) or (Affairs.Chips,0) or (Affairs.Harm,1) or (Affairs.Press,0) or (Affairs.War,1) or (Affairs.Rescue,0) or (Affairs.Idea,0) or (Affairs.Agent,0) or (Affairs.Audit,0)=>e.Sum,
        (Affairs.War,2)=>-Tidy(e.Sum*1.6),(Affairs.Buyout,0)=>-e.Sum,(Affairs.Buyout,1)=>-Tidy(e.Sum*.11),(Affairs.Rescue,1)=>Tidy(e.Sum*.8),(Affairs.Open,1)=>-e.Sum,(Affairs.Idea,1)=>Tidy(e.Sum*.6),(Affairs.Audit,1)=>Tidy(e.Sum*.3),_=>0};
    Net Best(string name)=>Firms.Find(f=>f.Name==name)?.Nets.Where(n=>n.Power!=null&&n.Name!=null).TakeLast(4).MaxBy(n=>n.Power.Sum());

    void Believe(double change,Func<int,bool> where=null){for(int i=0;i<Me.Trust.Length;i++)if(where==null||where(i))Me.Trust[i]=Math.Clamp(Me.Trust[i]+change,0,1);}
    static void Shed(NicheOffer l,double part){for(int t=0;t<l.Share.Length;t++)l.Share[t]*=1-part;}
    void Famous(double change)=>Me.Lab.Fame=Math.Clamp(Me.Lab.Fame+change,0,100);
    void GiveUp(int niche,int months){Leave(Me,niche);Shut[niche]=Period+months;}

    public bool Resolve(int way,bool late=false){
        if(Case is not {} e||Over||way<0||way>=Ways(e).Length||Ways(e)[way].Block!="")return false;
        var f=Me;var dice=Dice(100+e.Kind);var option=Ways(e)[way];
        double purse=Purse(),fame=f.Lab.Fame,own=f.Ownership;int cash=f.Cash,flows=f.Flows.Sum(x=>x.Sum*(x.Until-x.From+1)),team=f.Team.Count,niches=f.Listings.Count;var trust=f.Trust.ToArray();
        string title=Affairs.Titles[e.Kind],after="";int honest=0;
        int Part(double share)=>Tidy(e.Sum*share);
        void Pay(int sum)=>Book(f,-sum,"Событие · "+title);
        void Receive(int sum)=>Book(f,sum,"Событие · "+title,"capital");
        void Later(int sum,int months,string reason)=>f.Flows.Add(new(Period+1,Period+months,sum,reason));
        var listing=f.Listings.Find(l=>l.Niche==e.Niche);
        switch(e.Kind,way){
            case (Affairs.Leak,0):Pay(e.Sum);after="Суд встал на вашу сторону, копии убрали.";break;
            case (Affairs.Leak,1):foreach(var l in f.Listings.Where(l=>l.Net==e.Id))Shed(l,1/3d);Famous(15);honest=1;after="Модель стала общей. О вас узнали, но часть клиентов ушла.";break;
            case (Affairs.Chips,0):Pay(e.Sum);after="Ускорители нашлись, модель вышла в срок.";break;
            case (Affairs.Chips,1):if(f.Run.Rest>0)f.Run.Check+=2;f.Run.Due+=2;after="Модель вышла на два месяца позже.";break;
            case (Affairs.Chips,2):f.Run.Power=f.Run.Power?.Select(x=>x<=0?0:x-3).ToArray();if(f.Run.Power==null)f.Run.Luck-=3;after="Модель вышла в срок, но слабее задуманного.";break;
            case (Affairs.Poach,0):{var c=Hired(e.Id);if(c!=null)f.Team[f.Team.IndexOf(c)]=c with{Salary=c.Salary+e.Sum};after=c?.Person.Name+" остаётся с вами.";break;}
            case (Affairs.Poach,1):{var c=Hired(e.Id);if(c!=null)f.Team[f.Team.IndexOf(c)]=c with{Person=c.Person with{Years=c.Person.Years+2}};f.Ownership*=.98;after=c?.Person.Name+" теперь совладелец студии.";break;}
            case (Affairs.Poach,2):{var c=Hired(e.Id);if(c!=null)f.Team.Remove(c);if(Firms.Find(x=>x.Name==e.Who) is {Closed:false} o)Boost(o,.25);Boost(f,-.25);after=c?.Person.Name+" теперь работает в "+e.Who+".";break;}
            case (Affairs.Harm,0):if(listing?.Bill is {} b)listing.Bill=b with{Clients=0,Sales=0,Serving=0};Believe(.1,i=>i==e.Niche);honest=2;after="Вы признали ошибку сами, и это запомнили.";break;
            case (Affairs.Harm,1):Pay(e.Sum);after="Ошибку исправляют без шума.";Echoes.Add(dice.NextDouble()<.25?new(Period+1,e.Kind,e.Niche,-.3,.25,Affairs.Echoes[0]):new(Period+1,e.Kind,e.Niche,0,0,Affairs.Echoes[1]));honest=-1;break;
            case (Affairs.Harm,2):after="Вы промолчали. Пока тихо.";Echoes.Add(dice.NextDouble()<.5?new(Period+1,e.Kind,e.Niche,-.4,.5,Affairs.Echoes[2]):new(Period+1,e.Kind,e.Niche,0,0,Affairs.Echoes[3]));honest=-2;break;
            case (Affairs.Client,0):GiveUp(e.Niche,8);f.Flows.Add(new(Period+1,Period+8,e.Sum,"Договор только с одним клиентом"));after="Восемь месяцев верных денег вместо собственного рынка.";break;
            case (Affairs.Client,1):after="Вы остались открыты для всех.";break;
            case (Affairs.Press,0):Pay(e.Sum);Believe(.05);Famous(6);honest=2;after="Авторы получили деньги, а вы добрую славу.";break;
            case (Affairs.Press,1):Believe(-.04);Famous(-2);honest=1;after="Статья вышла честной и не слишком злой.";break;
            case (Affairs.Press,2):Believe(-.15);honest=-1;after="В статье так и написали: студия отказалась отвечать.";break;
            case (Affairs.War,0):if(listing!=null)listing.Price=Math.Max(1,(int)Math.Round(listing.Price*.75));Duelling=new(e.Who,e.Niche,e.Id,Period+2);after="Вы ответили ценой, и соперник отступил.";break;
            case (Affairs.War,1):Pay(e.Sum);if(listing!=null&&f.Nets[listing.Net] is {Power:not null} n)n.Power=n.Power.Select((x,s)=>x>0&&(Niches.All[e.Niche].Skills>>s&1)!=0?x+2.5:x).ToArray();Duelling=new(e.Who,e.Niche,e.Id,Period+6);after="Вы держали цену и стали лучше.";break;
            case (Affairs.War,2):GiveUp(e.Niche,8);Receive(Part(1.6));after="Вы ушли с деньгами и оставили нишу другим.";break;
            case (Affairs.Buyout,0):SoldFor=e.Sum;SoldAt=Now;after="Студия продана.";break;
            case (Affairs.Buyout,1):f.Ownership-=.1*f.Ownership;Receive(Part(.11));after="Инвестор вошёл в студию, главным остались вы.";break;
            case (Affairs.Buyout,2):after="Студия осталась вашей.";break;
            case (Affairs.Rescue,0):{var o=Firms.Find(x=>x.Name==e.Who);var net=Best(e.Who);if(net!=null){Pay(e.Sum);Book(o,e.Sum,"Продажа модели","capital");net=Clone(net);f.Nets.Add(net);Employ(f,net);after=$"«{net.Name}» теперь работает и на вас.";}break;}
            case (Affairs.Rescue,1):Book(f,-Part(.8),"Долг · "+e.Who,"debt");Book(Firms.Find(x=>x.Name==e.Who),Part(.8),"Долг","capital");f.Flows.Add(new(Period+8,Period+8,Part(1.2),"Возврат долга · "+e.Who,e.Who));honest=1;after=e.Who+" взяла у вас в долг.";break;
            case (Affairs.Rescue,2):after="Вы остались в стороне.";break;
            case (Affairs.School,0):Later(-e.Sum,6,"Бесплатный доступ для школ");Famous(14);Believe(.12,i=>(Niches.All[i].Skills&(Niches.Talk|Niches.Teaching))!=0);honest=2;after="Тысячи учеников занимаются с вашей моделью.";break;
            case (Affairs.School,1):Later(Part(.7),6,"Доступ для школ");Famous(-8);after="Школы платят немного, но вовремя.";break;
            case (Affairs.School,2):after="Школы нашли другую модель.";break;
            case (Affairs.Open,0):Famous(14);foreach(var o in Firms.Skip(1).Where(x=>!x.Closed))Boost(o,.2);honest=1;after="Модель стала общей, и её помнят до сих пор.";break;
            case (Affairs.Open,1):Receive(e.Sum);if(Firms.Find(x=>x.Name==e.Who) is {Closed:false} buyer)buyer.Nets.Add(Clone(f.Nets[e.Id]));after=e.Who+" продаёт вашу старую модель.";break;
            case (Affairs.Open,2):after="Модель осталась в архиве.";break;
            case (Affairs.Idea,0):Pay(e.Sum);if(dice.NextDouble()<.5){Learn(f,e.Id);f.Lab.Since=Now;after="Ночь на всех серверах удалась: исследование закончено.";}else after="Ночь на всех серверах прошла впустую.";break;
            case (Affairs.Idea,1):Pay(Part(.6));Boost(f,.2);after="Небольшая проверка помогла исследованию.";break;
            case (Affairs.Idea,2):after="Лаборатория пошла обычным путём.";break;
            case (Affairs.Agent,0):Pay(e.Sum);Believe(.1,i=>i==e.Niche);honest=1;after="Клиент получил деньги и остался.";break;
            case (Affairs.Agent,1):Believe(-.2,i=>i==e.Niche);if(listing!=null)Shed(listing,.1);honest=-1;after="По договору вы правы, но клиенты это запомнили.";break;
            case (Affairs.Agent,2):Later(-Part(.25),6,"Люди проверяют агента");Believe(.05,i=>i==e.Niche);honest=1;after="Теперь за агентом присматривают люди.";break;
            case (Affairs.Audit,0):Pay(e.Sum);Believe(.1);honest=2;after="Хорошая оценка экспертов помогает продавать.";break;
            case (Affairs.Audit,1):Pay(Part(.3));Believe(.06);honest=-1;after="Эксперты увидели только сильные стороны.";Echoes.Add(dice.NextDouble()<.25?new(Period+1,e.Kind,-1,-.15,0,Affairs.Echoes[4]):new(Period+1,e.Kind,-1,0,0,Affairs.Echoes[5]));break;
            case (Affairs.Audit,2):Believe(-.03);after="Напротив вашего имени стоит прочерк.";break;
        }
        double weight=100*Math.Abs(f.Cash-cash+f.Flows.Sum(x=>x.Sum*(x.Until-x.From+1))-flows)/purse+30*f.Trust.Zip(trust,(a,b)=>Math.Abs(a-b)).Sum()+Math.Abs(f.Lab.Fame-fame)
            +(f.Listings.Count<niches?25:0)+(f.Team.Count<team?12:0)+300*(own-f.Ownership)+(Sold?1000:0);
        Story.Add(new(e.Kind,e.Month,way,title,option.Name,after,weight,honest,late));Case=null;
        Announce(title+". "+(late?"Решение не принято вовремя: ":"Ваше решение: ")+option.Name.ToLower()+".");
        if(Sold){foreach(var l in f.Listings)l.Last=l.Bill??l.Last;Announce("Студия продана за "+Sum(SoldFor)+".");}
        return true;
    }
    static Net Clone(Net n)=>new(){Plan=n.Plan,Era=n.Era,Luck=n.Luck,Power=n.Power?.ToArray(),Promise=n.Promise,Name=n.Name,Made=n.Made};
    // A push for the study that is running now.
    void Boost(Firm f,double part){
        if(f.Lab.Plan.Count==0)return;
        int id=f.Lab.Plan[0];f.Lab.Part[id]=Math.Clamp(f.Lab.Part[id]+part,0,.98);
    }
    void PayFlows(Firm f){
        foreach(var x in f.Flows.Where(x=>x.From<=Period&&Period<=x.Until).ToArray()){
            if(x.Who!=null){
                var o=Firms.Find(o=>o.Name==x.Who);bool alive=o is {Closed:false}&&o.Cash>=x.Sum;
                if(alive){Book(o,-x.Sum,"Возврат долга","debt");Book(f,x.Sum,x.Reason,"capital");}
                if(f==Me)Announce(alive?x.Who+" вернула долг: "+Sum(x.Sum)+".":x.Who+" не смогла вернуть долг.");
            }else{Book(f,x.Sum,x.Reason);if(x.Sum>0)f.Revenue+=x.Sum;}
        }
        f.Flows.RemoveAll(x=>x.Until<=Period);
    }
    void PlayEchoes(){
        foreach(var x in Echoes.Where(x=>x.Month<=Period).ToArray()){
            Believe(x.Trust,i=>x.Niche<0||i==x.Niche);
            if(Me.Listings.Find(l=>l.Niche==x.Niche) is {} l)Shed(l,x.Clients);
            int at=Story.FindLastIndex(v=>v.Kind==x.Kind);
            if(at>=0)Story[at]=Story[at] with{After=x.Text,Weight=Story[at].Weight+(x.Trust<0?30:0)};
            Announce(x.Text);Echoes.Remove(x);
        }
    }
    // A large training of a rival fails. It costs most of the money at hand and sometimes the whole studio.
    void Shake(){
        if(!Eventful||!Living||Period<24||Months-Period<4||Period-LastCrisis<9)return;
        var dice=Dice(77);if(dice.NextDouble()>.11)return;
        var list=Firms.Skip(1).Where(f=>!f.Closed&&Now-f.Joined>=240*Day&&f.Nets.Count>0).ToArray();if(list.Length==0)return;
        var hurt=list[dice.Next(list.Length)];int loss=(int)(Math.Max(0,hurt.Cash)*(.75+.25*dice.NextDouble()))+(int)(hurt.Commitments()*(1+4*dice.NextDouble()));
        loss=Math.Min(loss,Math.Max(0,hurt.Cash)+hurt.Commitments());
        LastCrisis=Period;Book(hurt,-Tidy(loss),"Сорванное обучение");
        Announce($"У студии {hurt.Name} сорвалось большое обучение. Потеряно {Sum(Tidy(loss))}.");
        if(Case==null&&Best(hurt.Name) is {} net&&(Story.Count==0||Period-Story[^1].Month>=2)&&Months-Period>=10)
            Case=new(Affairs.Rescue,Period,Tidy(Math.Max(15000,TrainingCost(net.Plan with{Kind=0},Labs?hurt:null)/2d)),Who:hurt.Name);
    }
    // Every seven to nine months at first, every four to six from 2022, when there is less to decide.
    void Happen(){
        if(!Eventful||Case!=null||Over||Me.Closed||Period>Months-3)return;
        Shake();
        if(Case==null&&Period>=NextCase){
            var dice=Dice(5);
            var open=Enumerable.Range(0,Affairs.Titles.Length).Where(k=>k!=Affairs.Rescue&&(Story.FindLast(v=>v.Kind==k) is not {} old||Affairs.Again.Contains(k)&&Period-old.Month>=30))
                .OrderBy(k=>dice.NextDouble()*(Story.Any(v=>v.Kind==k)?2:1)).ToArray();
            Case=open.Select(Draft).FirstOrDefault(x=>x!=null);
        }
        if(Case==null)return;
        NextCase=Period+(Period<33?7:4)+Dice(6).Next(3);
        Announce(Affairs.Titles[Case.Kind]+". Решить нужно до конца месяца.");
    }
    void Expire(){if(Case!=null)Resolve(Affairs.Quiet[Case.Kind],true);}

    // Only the first ending below the two early ones is a victory. The others are a reason to play differently.
    public const int Broke=0,Bought=1,Leading=2,Trusted=3,Master=4,Standing=5;
    public int Fate(){
        if(Me.Closed)return Broke;if(Sold)return Bought;if(Victory)return Leading;
        var sells=Me.Listings.Where(l=>Buyers(l)>0).ToArray();
        if(Eventful&&sells.Length>0&&Honesty()>=3&&sells.Average(l=>Me.Trust[l.Niche])>=.7)return Trusted;
        return Eras&&Led()>=1?Master:Standing;
    }
    // The decisions that changed most, in the order they were made.
    public Verdict[] Moments(int count=3)=>Story.OrderByDescending(v=>v.Weight).Take(count).OrderBy(v=>v.Month).ToArray();
    // For a studio that ran out of money: the month after which its value only fell.
    public int Peak()=>Trail.Count==0?0:Trail.LastIndexOf(Trail.Max());
}
