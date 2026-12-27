namespace Singularity;

// Budget is dollars a client is ready to pay a month for a model that does everything needed.
// Haste says how much slow answers annoy, Home is the place where the model has to work.
// Buyers get used to good models, so the floor rises by Rise points a year.
// Floor is the score from which a model is useful at all, Span is how many points make it perfect.
public record Niche(string Name,string Buyers,int From,double[] Needs,double Floor,double Span,double Budget,double Crowd,double Peak,double Usage,double Rise,double Haste=.12,int Home=0,Mode? Only=null);
// Buyers of a niche are not alike: some count every cent, others pay for the best answer there is.
// Heads is their part of the niche. Budget and Usage are next to the average buyer, Shift and Span move the marks they look at,
// Cap is how much more than enough they still notice, Heat how loosely they compare, Habit how many of them look around in a month.
public record Sort(string Name,string About,double Heads,double Budget,double Usage,double Shift,double Span,double Cap,double Heat,double Habit);
// Ways to be paid. People like a subscription, programmers pay for words, companies sign contracts, devices need a copy.
public enum Way{Plan,Api,Deal,Copy}
// What a studio sells to one sort of buyers in a niche this month. Buyers choose the model and the way themselves.
public sealed partial class Offer {
    public int Niche {get;set;}
    public int Sort {get;set;}
    public int Model {get;set;}
    public Way Way {get;set;}
    public double Price {get;set;} // dollars a client pays in a month
    public double Gain {get;set;} // what is left to the client after paying
    public double Share {get;set;}
    public double Clients {get;set;}
    public double Income {get;set;}
    public List<string> Kit {get;set;}=new();
    public int Mate {get;set;}=-1; // a small model on the device of the client
}
public sealed partial class Model {
    public double[] Price {get;set;}=new double[4]; // for every way, nothing means that the way is closed
    public bool Auto {get;set;}=true; // the engineer keeps the prices
    public int Out {get;set;}=-1; // the month of the release
    public bool Off {get;set;} // no longer on sale
    public bool Kept {get;set;} // the player has put it back on sale
    public List<string> Barred {get;set;}=new(); // tools it is released without
    public double Buzz {get;set;} // how much people talk about it, from nothing to one
    public int Star {get;set;} // the test it was presented with
    public double[] Hoped {get;set;} // clients and income that the studio expected some months after the release
    public double[] Came {get;set;} // and what the books said then
    public string Verdict {get;set;}
    public double Repute {get;set;} // how much buyers trust the name of its family
    [System.Text.Json.Serialization.JsonIgnore] public bool Live=>Out>=0&&!Off;
    // Ready for its release. A mentor will never be sold: it has been made to teach the smaller ones.
    [System.Text.Json.Serialization.JsonIgnore] public bool Fresh=>Out<0&&!Off;
    [System.Text.Json.Serialization.JsonIgnore] public bool Mentor=>Out<0&&Off;
}
public static class Market {
    static double[] Need(double facts=0,double text=0,double talk=0,double code=0,double reason=0,double sight=0,double docs=0,double draw=0,double voice=0,double video=0,double act=0)=>[facts,text,talk,code,reason,sight,docs,draw,voice,video,act];
    public static readonly Niche[] Niches={
        new("Поиск и разбор","Компании, которым нужно находить нужное в текстах",0,Need(facts:1),230,190,26,35_000,900_000,.7,37),
        new("Подсказки при наборе","Почта, клавиатуры и редакторы",0,Need(text:.8,talk:.2),210,190,6,150_000,60_000_000,.3,37),
        new("Перевод","Магазины, издательства и путешественники",Dates.At(2019,9),Need(text:.5,facts:.5),240,190,11,100_000,20_000_000,.4,37),
        new("Реклама и статьи","Маркетинг и редакции",Dates.At(2020,8),Need(text:1),340,190,32,30_000,6_000_000,.8,36),
        new("Поддержка клиентов","Банки, связь и магазины",Dates.At(2021,3),Need(talk:.6,facts:.4),360,190,60,20_000,4_000_000,1.4,35),
        new("Помощник программиста","Разработчики",Dates.At(2021,7),Need(code:1),420,200,42,30_000,30_000_000,1.8,38),
        new("Чат-помощник","Все, у кого есть телефон",Dates.At(2022,12),Need(facts:.3,text:.2,talk:.3,reason:.2),487,190,11,4_000_000,1_500_000_000,.5,30),
        new("Учёба","Школьники, студенты и учителя",Dates.At(2023,3),Need(reason:.5,talk:.3,facts:.2),494,190,12,1_000_000,300_000_000,.6,31),
        new("Агенты в разработке","Команды, которые отдают задачи целиком",Dates.At(2024,10),Need(code:.45,act:.3,reason:.25),701,200,260,150_000,40_000_000,14,25),
        new("Наука и медицина","Лаборатории и клиники",Dates.At(2025,3),Need(reason:.7,facts:.3),708,200,500,60_000,6_000_000,18,22),
        new("Автопилот компании","Отделы, которые работают без людей",Dates.At(2027,1),Need(act:.5,reason:.3,facts:.2),762,220,1_400,80_000,30_000_000,45,19),
        new("Каталоги магазинов","Магазины и площадки объявлений",Dates.At(2021,6),Need(sight:.6,text:.4),350,190,30,30_000,3_000_000,.8,33),
        new("Реклама и дизайн","Дизайнеры, издательства и рекламные студии",Dates.At(2022,9),Need(draw:.8,text:.2),407,190,24,200_000,40_000_000,1.6,32),
        new("Субтитры и звонки","Колл-центры, радио и онлайн-курсы",Dates.At(2022,11),Need(voice:.7,text:.3),447,190,26,60_000,12_000_000,.7,31,.3),
        new("Банки и архивы","Банки, юристы и архивы",Dates.At(2023,6),Need(docs:.7,facts:.3),464,190,140,30_000,4_000_000,3,30),
        new("Медицинские снимки","Клиники и лаборатории",Dates.At(2023,10),Need(sight:.5,facts:.3,reason:.2),504,190,260,15_000,1_200_000,3,27),
        new("Голосовой помощник","Водители, пожилые люди и все, у кого заняты руки",Dates.At(2024,6),Need(voice:.6,talk:.4),611,190,13,1_500_000,400_000_000,.9,20,.9),
        new("Кино и ролики","Студии, блогеры и охрана",Dates.At(2025,1),Need(video:.8,draw:.2),488,200,140,100_000,20_000_000,9,26),
        new("Закрытые данные","Компании, которым нельзя отдавать данные наружу",Dates.At(2023,7),Need(docs:.4,facts:.3,text:.3),444,190,110,15_000,2_500_000,0,21,.4,1),
        new("Код без сети","Разработчики со своей видеокартой",Dates.At(2023,9),Need(code:.8,reason:.2),454,190,18,60_000,8_000_000,0,17,.6,2),
        new("Ноутбук с помощником","Производители ноутбуков",Dates.At(2024,2),Need(text:.5,talk:.3,facts:.2),391,180,3.2,2_000_000,250_000_000,0,6,.7,3),
        new("Телефон с помощником","Производители телефонов",Dates.At(2024,6),Need(talk:.5,voice:.3,text:.2),361,180,1.6,5_000_000,1_200_000_000,0,6,.8,4),
        new("Разбор видео","Охрана, спорт и учебные курсы",Dates.At(2024,4),Need(video:.7,sight:.3),411,190,120,60_000,9_000_000,2.5,27),
        new("Ответы вместо поиска","Все, кто ищет в интернете",Dates.At(2023,5),Need(facts:.4,act:.35,text:.25),474,190,9,2_000_000,900_000_000,.4,29),
        new("Переводчик в наушнике","Путешественники и международные команды",Dates.At(2025,5),Need(voice:.6,text:.4),588,190,11,800_000,250_000_000,.6,21,.9),
        // From here on everything is a guess of the game.
        new("Домашний помощник","Семьи, которым нужен один помощник для всех дел",Dates.At(2027,9),Need(talk:.35,act:.35,facts:.3),782,210,30,1_000_000,400_000_000,2,19),
        new("Очки с помощником","Производители умных очков",Dates.At(2027,4),Need(sight:.5,voice:.3,talk:.2),442,180,4,1_000_000,300_000_000,0,10,.8,4),
        new("Мозг для роботов","Склады и заводы: компьютер стоит рядом с роботом",Dates.At(2028,2),Need(act:.5,sight:.35,reason:.15),549,190,420,20_000,6_000_000,0,14,.6,2),
        new("Новые лекарства","Институты и фармкомпании",Dates.At(2028,9),Need(reason:.6,facts:.25,act:.15),909,200,9_000,3_000,400_000,160,19),
        new("Кино по сценарию","Киностудии и писатели",Dates.At(2029,1),Need(video:.55,voice:.25,text:.2),756,200,90,200_000,60_000_000,9,21),
        new("Управление городом","Города: транспорт, свет и вода",Dates.At(2029,8),Need(act:.4,reason:.35,sight:.25),916,200,60_000,1_500,60_000,900,16),
        // Work for models without a cloud long before everybody else has them. Only the campaign of the device studio begins so early.
        new("Клавиатура телефона","Производители телефонов и клавиатур",0,Need(text:.7,talk:.3),205,190,.4,900_000,900_000_000,0,20,.5,4,Mode.Devices),
        new("Поиск по своим бумагам","Юристы, архивы и заводы, которым нельзя отдавать бумаги",0,Need(facts:.7,text:.3),225,190,75,9_000,700_000,0,30,.3,1,Mode.Devices),
        new("Перевод без сети","Туристы, моряки и военные",Dates.At(2019,6),Need(text:.5,facts:.5),225,190,4,60_000,40_000_000,0,20,.5,4,Mode.Devices),
        new("Подсказки кода на ноутбуке","Разработчики, которым запретили показывать код чужим",Dates.At(2019,7),Need(code:.9,text:.1),260,190,14,20_000,12_000_000,0,28,.6,3,Mode.Devices),
        new("Диктовка без сети","Врачи, журналисты и люди, которым трудно печатать",Dates.At(2022,11),Need(voice:.8,text:.2),340,180,3,600_000,150_000_000,0,8,.7,4,Mode.Devices),
        new("Помощник в машине","Производители автомобилей",Dates.At(2024,3),Need(talk:.5,voice:.5),400,180,7,500_000,120_000_000,0,8,.8,3,Mode.Devices),
        new("Персонажи в играх","Студии, которые делают игры для мощных видеокарт",Dates.At(2024,11),Need(talk:.7,reason:.3),470,190,5,1_000_000,200_000_000,0,12,.7,2,Mode.Devices)};
    public const int Thrifty=0,Plain=1,Keen=2;
    public static readonly Sort[] Sorts={
        new("Экономные","Им хватает простых ответов, и они ищут, где дешевле.",.53,.41,.6,-.5,.5,1,.25,.25),
        new("Обычные","Смотрят и на качество, и на цену.",.35,.92,1,-.05,.9,1.25,.28,.16),
        new("Требовательные","Платят в несколько раз больше за лучший ответ и неохотно меняют то, к чему привыкли.",.12,3.85,2.2,.05,1.2,1.6,.2,.1)};
    // Money of one sort next to the whole niche.
    public static readonly double[] Money=Sorts.Select(b=>b.Heads*b.Budget/Sorts.Sum(x=>x.Heads*x.Budget)).ToArray();
    // People get used to models and ask more of them every year: longer texts, more steps, whole projects.
    public static double Habit(int month)=>Math.Pow(1+.25,Math.Max(0,month-Dates.At(2023,1))/12d);
    public static double Usage(int niche,int sort,int month=0)=>Niches[niche].Usage*Sorts[sort].Usage*Habit(month);
    public static double Budget(int niche,int sort)=>Niches[niche].Budget*Sorts[sort].Budget;
    public static readonly string[] Where={"в облаке","на сервере компании","на рабочей станции","на ноутбуке","на телефоне"};
    // Slow answers scare people away, care brings a little trust.
    public static double Ease(Niche n,double speed,int care)=>(1-n.Haste*Math.Max(0,1-speed/45))*(1.1-.0042*(care-6)*(care-6));
    public static double Points(Niche n,double[] scores){double sum=0;for(int i=0;i<scores.Length;i++)sum+=n.Needs[i]*scores[i];return sum;}
    public static readonly (string Name,string About,string Unit)[] Ways={
        ("Подписка",$"Одна цена в месяц для одного человека. В неё входит до {Included} млн слов.","$ в месяц"),
        ("API","Плата за миллион слов. Удобно программам и сайтам: сколько спросили, столько и заплатили.","$ за млн слов"),
        ("Договор","Компания отдаёт часть своей выгоды. Нужны доверие и люди, которые ведут договоры. В убыток договор не подпишут.","% выгоды"),
        ("Копия на устройство","Плата за каждое устройство, на котором стоит модель.","$ в месяц")};
    // Usage of a niche is counted in millions of words a month. Heavy users do not fit into a subscription.
    public const double Included=2,Eager=1.2,Staff=.12;
    // How well every way suits the buyers: subscription, API, contract. Devices have only their copy.
    static readonly double[][] taste=[[.5,1,.9],[.7,1,.3],[.8,1,.6],[1,.8,.5],[.3,1,1],[1,.9,.5],[1,.25,0],[1,.4,.4],[.8,1,.9],[.5,.9,1],[.3,.9,1],[.4,1,.8],[1,.8,.4],[.6,1,.7],[.3,.8,1],[.3,.8,1],[1,.5,.2],[.9,1,.6],
        [],[],[],[],[.5,1,.8],[1,.5,.1],[1,.6,.2],[1,.3,0],[],[],[.2,.8,1],[.8,1,.7],[0,.6,1]];
    public static double Preference(int niche,Way way)=>Niches[niche].Home>0||way==Way.Copy?
        (Niches[niche].Home>0&&way==Way.Copy?1:0):taste[niche][(int)way];
    public static double Suit(int niche,int sort,Way way,double trust,int month=0){
        var n=Niches[niche];if(n.Home>0||way==Way.Copy)return n.Home>0&&way==Way.Copy?1:0;
        double t=Preference(niche,way);return way switch{Way.Plan=>t*Math.Min(1,Included/Usage(niche,sort,month)),Way.Deal=>t*Math.Clamp(.5+.7*trust,0,1.1),_=>t};
    }
    // What a client pays in a month. Worth is what the model is worth to this client.
    public static double Pay(int niche,int sort,Way way,double price,double worth,int month=0)=>way switch{Way.Api=>price*Usage(niche,sort,month),Way.Deal=>price*worth,_=>price};
    // Niches that wait for an ability or a device open earlier when somebody builds the right model.
    public static bool Waits(int niche)=>Niches[niche].Home>0||Niches[niche].Needs.Skip(Skills.Written).Any(v=>v>0);
}
public sealed partial class Studio {
    public List<Offer> Offers {get;set;}=new();
    public double Trust {get;set;}=.3;
    public int Late {get;set;}=-1; // the last month when clients waited for answers
    public double Busy {get;set;} // PF that clients asked for last month
    public double Unit {get;set;} // dollars that one PF cost last month, whoever used it
    public double Wish {get;set;} // dollars that all of them would have paid, had there been enough power
    // The model that most of these buyers have, the part of the market that all models of the studio hold, and the best thing the studio offers.
    public Offer At(int niche,int sort){Offer best=null;foreach(var o in Offers)if(o.Niche==niche&&o.Sort==sort&&(best==null||o.Share>best.Share))best=o;return best;}
    public double Share(int niche,int sort){double sum=0;foreach(var o in Offers)if(o.Niche==niche&&o.Sort==sort)sum+=o.Share;return sum;}
    public double Lure(int niche,int sort){double best=double.NegativeInfinity;foreach(var o in Offers)if(o.Niche==niche&&o.Sort==sort&&o.Gain>best)best=o.Gain;return best;}
    public double Clients(int niche){double sum=0;foreach(var o in Offers)if(o.Niche==niche)sum+=o.Clients;return sum;}
    public double Income(int niche){double sum=0;foreach(var o in Offers)if(o.Niche==niche)sum+=o.Income;return sum;}
}
public sealed partial class World {
    // The month when every niche opens in this campaign.
    public int[] Dawns {get;set;}=Opening(Mode.Usual);
    // Some niches belong to one start only, in the others they never open.
    public const int Never=9_999;
    static int[] Opening(Mode mode)=>Market.Niches.Select(n=>n.Only is {} only&&only!=mode?Never:n.From).ToArray();
    public bool Exists(int niche)=>Dawns[niche]<Never;
    public const int Hurry=12;
    public int Dawn(int niche)=>Dawns[niche];
    // Clients of a niche: a slow start, fast growth and a calm end.
    public double Size(int niche,int month){
        var n=Market.Niches[niche];if(month<Dawns[niche])return 0;
        double years=(month-Dawns[niche])/12d;
        return n.Crowd*n.Peak/(n.Crowd+(n.Peak-n.Crowd)*Math.Exp(-1.15*years))*(Match?.Scale??Math.Max(1,Fill(Studios.Count)))*(n.Home>0?Crave(month):1);
    }
    // In the campaign of the device studio people trust their own devices more than somebody's cloud, every year more of them.
    double Crave(int month)=>Mode==Mode.Devices?1+(Dear-1)*Math.Clamp((month-Dates.At(2026,1))/60.0,0,1):1;
    const double Dear=5;
    public double Floor(int niche,int month)=>Market.Niches[niche].Floor+Market.Niches[niche].Rise*Math.Max(0,month-Dawns[niche])/12;
    public double Size(int niche,int sort,int month)=>Size(niche,month)*Market.Sorts[sort].Heads;
    public double Floor(int niche,int sort,int month)=>Floor(niche,month)+Market.Sorts[sort].Shift*Market.Niches[niche].Span;
    public double Fit(int niche,int sort,double[] scores,int month)=>Math.Clamp((Market.Points(Market.Niches[niche],scores)-Floor(niche,sort,month))/(Market.Niches[niche].Span*Market.Sorts[sort].Span),0,Market.Sorts[sort].Cap);
    // The same for the niche as a whole: every sort counts as much as it pays.
    public double Fit(int niche,double[] scores,int month){double sum=0;for(int k=0;k<Market.Sorts.Length;k++)sum+=Market.Money[k]*Fit(niche,k,scores,month);return sum;}
    // Points that make buyers come before their time.
    public static double Wake(int niche)=>Market.Niches[niche].Floor+.2*Market.Niches[niche].Span;
    // A niche worth preparing for: it opens soon, or the studio knows enough to open it.
    public bool Near(Studio s,int niche)=>Dawns[niche]<=Month+6||Early(niche)&&s.Can(Knobs.Home,Market.Niches[niche].Home)&&Engineer.Abilities.All(a=>Market.Niches[niche].Needs[a.Skill]<=0||s.Can(a.Knob,a.Level));
    bool Early(int niche)=>Exists(niche)&&Market.Waits(niche)&&Market.Niches[niche].From-Hurry<=Month+2;
    void Awaken(Studio s,Model m){
        for(int i=0;i<Market.Niches.Length;i++){
            var n=Market.Niches[i];if(Dawns[i]<=Month+2||!Early(i)||m.Home!=n.Home||Market.Points(n,m.Scores)<Wake(i)||n.Needs.Where((v,k)=>v>0&&m.Scores[k]<=0).Any())continue;
            Notes.Add(new(Month,"",$"Модель «{m.Name}» удивила мир. Ниша «{n.Name}» откроется раньше: {Dates.Name(Month+2)}.",false,Topic.Niche));Dawns[i]=Month+2;
        }
    }
    // A good name of a family is worth up to a tenth.
    public const double Name=.1;
    // What a model is worth to a buyer in a month.
    public double Worth(int niche,int sort,Model m,double trust,int later=0,List<string> kit=null){
        var n=Market.Niches[niche];if(m.Home!=n.Home)return 0;double fit=Fit(niche,sort,m.Scores,Month+later);if(fit<=0)return 0;
        return Market.Budget(niche,sort)*fit*Market.Ease(n,m.Speed*Tools.Drag(kit?.Count??0),m.Design.Set[Knobs.Care])*(.8+.4*trust)*(1+Name*m.Repute+m.Glow)*Borrowed(m)*(kit==null?1:KitWorth(niche,m,kit));
    }
    public double Worth(int niche,Model m,double trust)=>Enumerable.Range(0,Market.Sorts.Length).Max(k=>Worth(niche,k,m,trust));
    // What a studio can offer to one sort of buyers: a model, the way to pay and what the buyer gets.
    public sealed record Pick(Model Model,Way Way,double Pay,double Worth,double Gain,List<string> Kit);
    static readonly Way[] every=Enum.GetValues<Way>();
    // Every model that suits them, each with the way to pay that they like most.
    public List<Pick> Picks(Studio s,int niche,int sort,IEnumerable<Model> mine,int later=0){
        var list=new List<Pick>();var n=Market.Niches[niche];double trust=Math.Min(1,s.Trust+.01*later); // trust grows while clients are served
        foreach(var m in mine){
            Pick best=null;double fit=m.Home!=n.Home?0:Fit(niche,sort,m.Scores,Month+later);if(fit<=0)continue;
            double shy=Shy(fit)*Heat(niche,sort);var kit=BestKit(niche,sort,m,later);double all=Worth(niche,sort,m,trust,later,kit);if(all<=0)continue;
            double least=Least(s,m.Load*Market.Usage(niche,sort,Month)*KitLoad(kit)/1000);
            foreach(var way in every){
                double price=m.Price[(int)way],suit=price>0?Market.Suit(niche,sort,way,trust,Month):0;if(suit<=0)continue;
                double worth=all*suit,pay=Market.Pay(niche,sort,way,price,worth,Month),gain=worth-pay+shy;if(way==Way.Deal&&pay<least)continue;
                if(best==null||gain>best.Gain)best=new(m,way,pay,worth,gain,kit);
            }
            if(best!=null)list.Add(best);
        }
        return list;
    }
    // A contract is signed only when it pays for its answers and for the people who look after it. Load is the PF that one client takes.
    static double Least(Studio s,double load)=>load*s.Unit/(1-Market.Staff-Support);
    public Pick Choose(Studio s,int niche,int sort,IEnumerable<Model> mine,int later=0)=>Picks(s,niche,sort,mine,later).MaxBy(p=>p.Gain);
    // Models of one studio are close to each other, so a small difference decides between them: equal ones share the buyers, a clearly better one has almost all.
    const double Nest=.15;
    static double[] Split(IReadOnlyList<double> gains,double heat){
        if(gains.Count==1)return [1];
        double top=gains.Max();var part=gains.Select(g=>Math.Exp((g-top)/(Nest*heat))).ToArray();double all=part.Sum();for(int i=0;i<part.Length;i++)part[i]/=all;return part;
    }
    // An answer that is almost useless is hardly bought by anybody, however cheap it is.
    static double Shy(double fit)=>fit>=.3?0:Math.Log(Math.Max(.001,fit/.3));
    // How many of the buyers look around this month: more of them when everybody talks about the model and all of them when it is not worth its price.
    static double Stir(int niche,int sort,double gain,double buzz)=>Math.Min(1,Market.Sorts[sort].Habit+.35*buzz+2*Math.Max(0,-gain/Market.Budget(niche,sort)-.1));
    // Words that people hear about a fresh model draw them in for some months, a little less every month.
    const double Fade=.82;
    static double Talk(int niche,int sort,Model m)=>m.Buzz*Market.Budget(niche,sort)*(.05+.2*Market.Niches[niche].Needs[m.Star]);
    static double Heat(int niche,int sort)=>Market.Sorts[sort].Heat*Market.Budget(niche,sort);
    // Weight of everybody else in a niche: rivals and those who buy nothing. Rival prices are public.
    // With a field the rivals move on as well: whoever releases a model by then has a better one. Fresh is the weight of a model as good as ours.
    double Rest(Studio s,int niche,int sort,int later=0,List<Racer> field=null,double fresh=0){
        var n=Market.Niches[niche];double heat=Heat(niche,sort),fade=Market.Budget(niche,sort)*n.Rise*later/12/(n.Span*Market.Sorts[sort].Span),rivals=0;
        double Held(Studio x)=>Math.Exp((x.Lure(niche,sort)-fade)/heat);
        if(field==null){foreach(var x in Studios)if(x!=s&&!x.Closed)rivals+=Held(x);return Aside(niche,sort)+rivals;}
        int seen=0;foreach(var r in field){rivals+=Math.Max(Held(r.Who),Soon(r,niche,sort,later,fresh));seen++;}
        int born=Bot.All.Count(p=>Plays(p)&&p.From>Month&&p.From+First<=Month+later);
        // Beyond a year and a quarter somebody always does better than anybody has expected.
        return Aside(niche,sort)+rivals*(1+.5*born/Math.Max(1,seen))*Math.Exp(.04*Math.Max(0,later-15));
    }
    // A rival as everybody in the field knows it: months until its next large model, the month of the last one, and what every sort of its buyers keeps of the worth of a model.
    // Its prices are public: what they keep today they will keep next time.
    sealed record Racer(Studio Who,double Due,int Last,double[] Keep);
    List<Racer> Field(Studio s)=>Studios.Where(x=>x!=s&&!x.Closed).Select(x=>new Racer(x,Due(x),x.Made.Where(m=>m.Kind==Origin.New).Select(m=>m.Made).DefaultIfEmpty(-1).Max(),Keep(x))).ToList();
    double Due(Studio s)=>s.Models.Any(m=>m.Fresh&&m.Kind==Origin.New)?0:s.Project is {Kind:Origin.New} p?Math.Min(Road(s,p).Sum(),Far):s.Made.Any()?Turn(Month):First;
    // What people say about the next large model of a studio: the first and the last month when it may come. The talk is vague while the work has only begun.
    public (int From,int To)? Rumour(Studio s){
        if(s.Closed)return null;double due=Due(s);int since=s.Project is {Kind:Origin.New} p?p.Started:s.Made.Where(m=>m.Kind==Origin.New).Select(m=>m.Made).DefaultIfEmpty(0).Max();
        double about=due*(1+.12*(2*new Random(unchecked(Seed*47+Luck(s)*13+since*7)).NextDouble()-1));
        return (Month+(int)Math.Floor(about*.8),Month+(int)Math.Ceiling(about*1.2));
    }
    double[] Keep(Studio s){
        int n=Market.Sorts.Length;var all=new double[Market.Niches.Length*n];
        foreach(var o in s.Offers){
            double fit=Fit(o.Niche,o.Sort,s.Models[o.Model].Scores,Month);if(fit>=.3&&o.Gain>=s.Lure(o.Niche,o.Sort))all[o.Niche*n+o.Sort]=Math.Clamp(o.Gain/(Market.Budget(o.Niche,o.Sort)*fit*(.8+.4*s.Trust)),.4,2);
        }
        // Where a rival does not sell yet, it will do as well as elsewhere.
        var mean=Enumerable.Range(0,n).Select(k=>all.Where((v,i)=>i%n==k&&v>0).DefaultIfEmpty(Kept).Average()).ToArray();return all.Select((v,i)=>v>0?v:mean[i%n]).ToArray();
    }
    // Points that the next large model of a studio adds for every month since its last one, year by year, and the months between the two. Buyers usually keep this part of what a model is worth to them.
    static readonly double[] Paces=[6.5,5,5.2,4.4,2.9,2.6,3.9,3.6,3.4,3.4,3.4,3.4];
    static double Pace(int month)=>Paces[Math.Clamp(month/12,0,Paces.Length-1)];
    static double Turn(int month)=>15+1.7*month/12;
    public const double Kept=.8;
    // Studios that are only being founded need most of a year for their first model.
    public const int First=11,Far=36;
    double Soon(Racer r,int niche,int sort,int later,double fresh){
        var n=Market.Niches[niche];var b=Market.Sorts[sort];double best=0;
        foreach(var m in r.Who.Models){
            if(!m.Live||m.Home!=n.Home)continue;bool able=true;for(int i=0;i<Skills.Count;i++)if(n.Needs[i]>0&&m.Scores[i]<=0){able=false;break;}
            if(able)best=Math.Max(best,Market.Points(n,m.Scores));
        }
        // Nobody knows whether the next model of a rival will see, speak or act: about every fifth one learns it.
        if(best<=0)return n.Home>0||r.Due>later||Bound(r.Who,Mode.Devices)?0:r.Last<0?fresh:.2*fresh;
        if(r.Due<=later&&r.Last>=0){int next=Month+(int)r.Due;double turn=Turn(next);best+=Pace(r.Last)*(next-r.Last)+Pace(next)*turn*Math.Floor((later-r.Due)/turn);}
        double fit=Math.Clamp((best-Floor(niche,sort,Month+later))/(n.Span*b.Span),0,b.Cap);
        return fit<=0?0:Math.Exp(r.Keep[niche*Market.Sorts.Length+sort]*Market.Budget(niche,sort)*fit*(.8+.4*r.Who.Trust)/Heat(niche,sort)+Shy(fit));
    }
    const int Year=10; // in this time everybody has something new, and people change their habits about two months late
    // What every model of a studio would sell to every sort of buyers: clients after a month, after some months and after a year.
    public sealed record Look(int Niche,int Sort,Pick Pick,double Soon,double Third,double Later);
    // Lead is the number of months until the release. By then the buyers want more, and the rivals have more to offer.
    public List<Look> Outlook(Studio s,IReadOnlyCollection<Model> mine,int lead=0){
        var list=new List<Look>();var field=Field(s);
        for(int i=0;i<Market.Niches.Length;i++)if(Dawns[i]<=Month+lead+Check)for(int k=0;k<Market.Sorts.Length;k++){
            var picks=Picks(s,i,k,mine,1+lead);if(picks.Count==0)continue;
            double heat=Heat(i,k),fresh=Math.Exp(Kept*picks.MaxBy(p=>p.Gain).Worth/heat),rest=Rest(s,i,k,lead,lead>0?field:null,fresh),more=Rest(s,i,k,lead+Check,field,fresh)-rest;
            // Nobody knows the month when a rival brings its next model, so its weight comes step by step.
            double[] own=picks.Select(p=>lead>0?0:s.Offers.Find(o=>o.Niche==i&&o.Sort==k&&s.Models[o.Model]==p.Model)?.Share??0).ToArray(),one=null;
            for(int t=0;t<Check;t++){
                double calm=Math.Pow(Fade,t);own=Settle(i,k,own,picks.Select(p=>p.Gain+calm*Talk(i,k,p.Model)).ToArray(),picks.Select(p=>calm*p.Model.Buzz).ToArray(),rest+more*t/(Check-1));one??=own;
            }
            // Later on only the habits count.
            var then=Picks(s,i,k,mine,lead+Year);var last=new double[picks.Count];
            if(then.Count>0){
                double pull=Math.Exp(then.Max(p=>p.Gain)/heat),stay=Math.Pow(1-Market.Sorts[k].Habit,Year-Check),part=pull/(pull+Rest(s,i,k,lead+Year,field,fresh));var parts=Split(then.Select(p=>p.Gain).ToArray(),heat);
                for(int j=0;j<last.Length;j++)last[j]=own[j]*stay+(then.FindIndex(p=>p.Model==picks[j].Model) is >=0 and var at?parts[at]*part*(1-stay):0);
            }
            for(int j=0;j<picks.Count;j++)if(one[j]+own[j]+last[j]>1e-4)
                list.Add(new(i,k,picks[j],Math.Floor(Size(i,k,Month+lead+1)*one[j]),Math.Floor(Size(i,k,Month+lead+Check)*own[j]),Math.Floor(Size(i,k,Month+lead+12)*last[j])));
        }
        return list;
    }
    // One month of habits. The studio as a whole moves towards its part of the market, and everybody who looks around chooses among its models.
    // Own is what every model holds, gains is what it gives, and rest is the weight of everybody else.
    static double[] Settle(int niche,int sort,double[] own,double[] gains,double[] buzz,double rest){
        int top=0;for(int j=1;j<gains.Length;j++)if(gains[j]>gains[top])top=j;
        double heat=Heat(niche,sort),pull=Math.Exp(gains[top]/heat),stir=Stir(niche,sort,gains[top],buzz[top]),sum=own.Sum(),next=sum+stir*(pull/(pull+rest)-sum);
        var stay=own.Select((v,j)=>v*(1-Math.Max(stir,Stir(niche,sort,gains[j],0)))).ToArray();double free=next-stay.Sum();var part=Split(gains,heat);for(int j=0;j<stay.Length;j++)stay[j]+=part[j]*free;return stay;
    }
    public static string Newcomers(Model[] fresh){
        string top=fresh.MaxBy(x=>x.Scores.Max()).Name;
        return fresh.Length==1?$"За это время вышла «{top}», и часть покупателей ушла к ней.":$"За это время вышли «{top}» и другие модели соперников, часть покупателей ушла к ним.";
    }
    // Some months after a release the forecast meets the books, and the player reads what made the difference.
    public const int Check=3;
    void Compare(){
        foreach(var s in Studios.Where(s=>s.Human&&!s.Closed))for(int at=0;at<s.Models.Count;at++){
            var m=s.Models[at];if(m.Own&&m.Kind==Origin.New&&m.Out>=0&&Month==m.Out+12)
                Tell(s,$"Год «{m.Name}» на рынке: доход {Dates.Short(m.Book.Income.Sum())} $, затраты {Dates.Short(m.Book.Made+m.Book.Costs.Sum())} $. {(m.Book.Back>0?$"Модель окупилась за {m.Book.Back} мес.":"Модель ещё не окупилась.")}",true,Topic.Release);
            if(m.Hoped==null||m.Came!=null||Month<m.Out+Check)continue;
            // Versions made from a model work for it: their buyers came for what it can do.
            var heirs=s.Models.Where(x=>x.Parent==m.Name&&x.Live&&x.Out>m.Out&&x.Kind is Origin.Tuned or Origin.Update&&s.Offers.Any(o=>s.Models[o.Model]==x)).ToArray();
            var sold=s.Offers.Where(o=>o.Model==at||heirs.Contains(s.Models[o.Model])).ToArray();m.Came=[sold.Sum(o=>o.Clients),sold.Sum(o=>o.Income)];
            double part=m.Hoped[1]<=0?1:m.Came[1]/m.Hoped[1];var heir=s.Offers.Where(o=>o.Model!=at&&s.Models[o.Model].Out>m.Out&&s.Models[o.Model].Home==m.Home&&!heirs.Contains(s.Models[o.Model])).Select(o=>s.Models[o.Model]).FirstOrDefault();
            var fresh=Studios.Where(x=>x!=s).SelectMany(x=>x.Models).Where(x=>x.Out>m.Out&&x.Home==m.Home).ToArray();
            m.Verdict=m.Off?"Вы сняли модель с продажи.":part>=1.15?"Вышло лучше прогноза: соперники оказались слабее, чем ожидалось.":part>=.85?"Прогноз сбылся.":
                s.Late>=m.Out?"Не хватило мощности: клиенты ждали ответов, и часть из них ушла.":heir!=null?$"Часть её покупателей забрала ваша «{heir.Name}».":
                fresh.Length>0?Newcomers(fresh):"Соперники снизили цены или рынок рос медленнее.";
            if(heirs.Length>0&&!m.Off)m.Verdict+=$" В счёт идёт и то, что сделано из неё: {string.Join(", ",heirs.Select(x=>$"«{x.Name}»"))}.";
            var g=Judge(s,m);Tell(s,$"Итог релиза «{m.Name}»: {g.Word.ToLower()}, {g.Score} из 100. Приносит {Dates.Short(m.Came[1])} $ в месяц. {m.Verdict}",true,Topic.Release);
        }
    }
    public Model[] OnSale(Studio s)=>s.Models.Where(m=>m.Live).ToArray();
    // Power that a thousand clients of a niche take, tools and heavy users included.
    public double Weight(int niche,int sort,Pick p)=>p.Model.Load*Market.Usage(niche,sort,Month)*KitLoad(p.Kit)*(p.Way==Way.Plan?Market.Eager:1);
    // What is left of a payment after the power for the answers and the people who look after contracts.
    double Earn(int niche,int sort,Pick p,double rent)=>p.Pay*(p.Way==Way.Deal?1-Market.Staff:1)-Weight(niche,sort,p)/1000*rent;
    // One sort of buyers of one niche: what this model is worth to them, what one of them takes from the servers, and what the best other model of the studio gives them.
    sealed class Row{public int Niche,Sort;public double[] Worth;public double Others,Take,Least,Size,Heat,Shy,Gain,Paid,Took;}
    // PF that clients can have: the servers of the studio without the part of a training, and what the clouds still sell. A studio grows as fast as everybody.
    (double Own,double Cloud) Room(Studio s,int lead){
        double grown=Power.Output(Month+lead)/Power.Output(Month),own=s.OwnPF()+s.Sites.Sum(x=>x.Coming.Sum(c=>c.Count*Power.Machines[c.Machine].PF))+s.LeasedPF()-s.Given();
        return (own*Most*grown,s.Policy.On&&s.Policy.Cloud?(Vacant(s)+s.Rented)*grown:s.Rented);
    }
    // Prices that bring the studio the most money while nobody answers them. Closed ways stay closed.
    // The other models of the studio keep their prices, and the buyers divide between them and this one.
    public double[] Prices(Studio s,Model m,bool[] open,Model but=null,IEnumerable<Model> shelf=null,int lead=0){
        var rows=new List<Row>();var field=lead>0?Field(s):null;var mates=(shelf??s.Models.Where(x=>x.Live)).Where(x=>x!=m&&x!=but&&x.Home==m.Home).ToArray();
        for(int i=0;i<Market.Niches.Length;i++){
            if(Dawns[i]>Month+2+lead||m.Home!=Market.Niches[i].Home)continue;
            for(int b=0;b<Market.Sorts.Length;b++){
                if(Fit(i,b,m.Scores,Month+3+lead)<=0)continue;
                var kit=BestKit(i,b,m,lead);double worth=Worth(i,b,m,s.Trust,3+lead,kit);if(worth<=0)continue;double take=m.Load*Market.Usage(i,b,Month)*KitLoad(kit)/1000;var mate=mates.Length==0?null:Choose(s,i,b,mates,3+lead);
                rows.Add(new(){Niche=i,Sort=b,Worth=[..every.Select(w=>worth*Market.Suit(i,b,w,s.Trust,Month))],Others=Rest(s,i,b,3+lead,field,field==null?0:Math.Exp(Kept*worth/Heat(i,b))),Take=take,Least=Least(s,take),Size=Size(i,b,Math.Max(Month+lead,Dawns[i])+6),Heat=Heat(i,b),Shy=Shy(Fit(i,b,m.Scores,Month+3+lead))*Heat(i,b),
                    Gain=mate==null?double.NegativeInfinity:mate.Gain,Paid=mate==null?0:Earn(i,b,mate,0),Took=mate==null?0:Weight(i,b,mate)/1000});
            }
        }
        double[] price=[12,18,.4,rows.Count==0?1:.45*rows.Max(r=>r.Worth[3])];for(int k=0;k<4;k++)if(!open[k]||(k==(int)Way.Copy)!=(m.Home>0))price[k]=0;
        if(rows.Count==0)return price;
        var first=(double[])price.Clone();if(m.Home>0)return Best(rows,first,0);
        // While servers stand idle, an answer costs little. When the crowd needs the cloud, it costs the rent. When there is not enough anywhere, prices go up until the crowd fits.
        var (own,cloud)=Room(s,lead);double rent=RentPrice(),rest=s.Offers.Where(o=>s.Models[o.Model]!=m&&s.Models[o.Model]!=but&&!rows.Any(r=>r.Niche==o.Niche&&r.Sort==o.Sort)).Sum(o=>LoadOf(s,o));
        price=Best(rows,first,rent*.6);if(Crowd(rows,price)+rest<=own)return price;
        price=Best(rows,first,rent);if(Crowd(rows,price)+rest<=own+cloud)return price;
        double low=1,high=8;price=Best(rows,first,rent*high);
        for(int i=0;i<5;i++){double mid=Math.Sqrt(low*high);var x=Best(rows,first,rent*mid);if(Crowd(rows,x)+rest<=own+cloud){high=mid;price=x;}else low=mid;}
        return price;
    }
    // A buyer of a row who takes this way at this price: how much it is liked, what it pays and what it takes from the servers.
    (double Gain,double Paid,double Take) Sale(Row r,int k,double v){
        double worth=r.Worth[k],pay=Market.Pay(r.Niche,r.Sort,(Way)k,v,worth,Month);if(k==(int)Way.Deal&&pay<r.Least)return (double.NegativeInfinity,0,0);return (worth-pay+r.Shy,pay*(k==(int)Way.Deal?1-Market.Staff:1),r.Take*(k==(int)Way.Plan?Market.Eager:1));
    }
    // Everybody who comes to the studio when this model gives them so much, and the part of them that takes it instead of the best other model.
    static (double Come,double Part) Drawn(Row r,double gain){
        double top=Math.Max(gain,r.Gain);if(double.IsNegativeInfinity(top))return (0,0);double e=Math.Exp(top/r.Heat);
        return (r.Size*e/(e+r.Others),double.IsNegativeInfinity(r.Gain)?1:double.IsNegativeInfinity(gain)?0:1/(1+Math.Exp((r.Gain-gain)/(Nest*r.Heat))));
    }
    // PF of everybody who comes at these prices.
    double Crowd(List<Row> rows,double[] price){
        double sum=0;
        foreach(var r in rows){
            var best=(Gain:double.NegativeInfinity,Paid:0d,Take:0d);for(int j=0;j<4;j++)if(price[j]>0&&r.Worth[j]>0){var x=Sale(r,j,price[j]);if(x.Gain>best.Gain)best=x;}
            var (come,part)=Drawn(r,best.Gain);sum+=come*(part*best.Take+(1-part)*r.Took);
        }
        return sum;
    }
    // The best prices when a PF costs so much.
    double[] Best(List<Row> rows,double[] first,double rent){
        var price=(double[])first.Clone();
        (double Gain,double Earn) Sold(Row r,int k,double v){var x=Sale(r,k,v);return (x.Gain,x.Paid-x.Take*rent);}
        double Money(Row r,(double Gain,double Earn) own){var (come,part)=Drawn(r,own.Gain);return come*(part*own.Earn+(1-part)*(r.Paid-r.Took*rent));}
        var held=new (double Gain,double Earn,double Sum)[rows.Count];
        for(int pass=0;pass<2;pass++)for(int k=0;k<4;k++){
            if(price[k]<=0)continue;
            // What the buyers do while this way is closed.
            for(int at=0;at<rows.Count;at++){
                var r=rows[at];var best=(Gain:double.NegativeInfinity,Earn:0d);
                for(int j=0;j<4;j++)if(j!=k&&price[j]>0&&r.Worth[j]>0){var x=Sold(r,j,price[j]);if(x.Gain>best.Gain)best=x;}
                held[at]=(best.Gain,best.Earn,Money(r,best));
            }
            double top=double.NegativeInfinity,pick=price[k];
            foreach(double v in Steps[k]){
                double sum=0;
                for(int at=0;at<rows.Count;at++){
                    var r=rows[at];if(r.Worth[k]<=0){sum+=held[at].Sum;continue;}
                    var x=Sold(r,k,v);sum+=x.Gain<=held[at].Gain?held[at].Sum:Money(r,x);
                }
                if(sum>top){top=sum;pick=v;}
            }
            price[k]=pick;
        }
        return price;
    }
    // The prices a player can set, one step after another.
    static double[] Ladder(double from,double to,int count)=>Enumerable.Range(0,count).Select(i=>Neat(from*Math.Pow(to/from,i/(count-1d)))).Distinct().ToArray();
    static double Neat(double v){double p=Math.Pow(10,Math.Floor(Math.Log10(v))-1);return Math.Round(Math.Round(v/p)*p,2);}
    public static readonly double[][] Steps=[Ladder(1,400,40),Ladder(1,150,40),Enumerable.Range(1,18).Select(i=>i*.05).ToArray(),Ladder(.2,2_000,56)];
    public string PriceBlock(Studio s,Model m,double[] price)=>!Trading(s)?"Партия завершена":price.Length!=4||price.Any(v=>!(v>=0)||v>1e6)||price[2]>.95?"Проверьте цены":
        price.Where((v,k)=>v>0&&(k==(int)Way.Copy)==(m.Home>0)).Any()?"":"Выберите хотя бы один способ продажи";
    public bool Charge(Studio s,Model m,double[] price,bool auto=false){
        if(PriceBlock(s,m,price)!="")return false;
        m.Price=auto?(double[])price.Clone():NoGift(m,price);m.Auto=auto;return true;
    }
    public bool Withdraw(Studio s,Model m,bool off){if(!Trading(s)||m.Out<0)return false;m.Off=off;m.Kept=!off;return true;}
    // Whatever has earned nothing for a year leaves the shelf when there is something newer, unless the player sets its prices or has put it back.
    void Retire(Studio s){
        foreach(var m in s.Models)if(m.Live&&m.Auto&&!m.Kept&&m.Book.Income.Count>=12&&m.Book.Income.TakeLast(12).Sum()<=0&&s.Models.Any(x=>x.Live&&x.Home==m.Home&&x.Out>m.Out)){
            m.Off=true;Tell(s,$"«{m.Name}» снята с продажи: за год её никто не купил.",true,Topic.Release);
        }
    }

    // A release: quiet, or with money for advertising and one test in the spotlight.
    // Attention costs more for a large studio: about half of its monthly income.
    public double AdScale(Studio s)=>25_000*Math.Exp(.3*Month/12)+.5*s.Sales();
    // The best mark of the models that people can already buy or take.
    public double Record(int skill,Studio but=null)=>Studios.Where(s=>s!=but).SelectMany(s=>s.Models).Where(m=>m.Out>=0&&m.Own).Concat(Commons).Select(m=>m.Scores[skill]).DefaultIfEmpty(0).Max();
    public (double Buzz,double Trust,double Gap) Promise(Studio s,Model m,long spend,int star){
        double gap=m.Scores[star]-Record(star,s);if(spend<=0)return (0,0,gap);
        double heard=spend/(spend+AdScale(s));
        return gap>=0?(Math.Min(1,heard*1.25),.05*heard,gap):gap>-40?(heard*.8,0,gap):(heard*.4,-.08*heard,gap);
    }
    public string LaunchBlock(Studio s,Model m,long spend,int star)=>!Trading(s)?"Партия завершена":m.Out>=0?"Модель уже вышла":m.Mentor?"Эту модель не продают: она учит маленькие":Waits(s,m)?"Поколение открывает флагман, остальные модели выходят вместе с ним":spend<0||spend>s.Purse?"Не хватает денег":star<0||star>=Skills.Count||m.Scores[star]<=0?"Модель этого не умеет":PriceBlock(s,m,m.Price);
    public bool Launch(Studio s,Model m,long spend=0,int star=0){
        if(m.Scores[star]<=0)star=Array.IndexOf(m.Scores,m.Scores.Max());
        if(LaunchBlock(s,m,spend,star)!="")return false;
        var (buzz,trust,gap)=Promise(s,m,spend,star);m.Out=Month;m.Buzz=buzz;m.Star=star;s.Trust=Math.Clamp(s.Trust+trust,0,1);if(spend>0)Pay(s,-spend,Costs.Ads);m.Book.Spent[Book.Ads]+=spend;Enroll(s,m);foreach(var x in Studios)Shine(x);
        Tell(s,$"{s.Name} выпускает модель «{m.Name}»."+(spend<=0?"":gap>=0?$" На показе она побила рекорд в тесте «{Skills.Names[star]}».":gap>-40?" О ней много говорят.":$" Показ разочаровал: в тесте «{Skills.Names[star]}» есть модели сильнее."),s.Human,Topic.Release);
        var wish=Bound(s,Mode.Open)&&m.Wish<Licence.Terms?Licence.Terms:m.Wish;if(wish!=Licence.Closed)Release(s,m,wish);
        Awaken(s,m);
        // The smaller ones of the generation that are ready come out with it.
        foreach(var x in Crew(s,m))Launch(s,x);
        // What the studio expects is counted when the whole generation stands on the shelf.
        if(s.Human){Reprice(s);Reprice(s);var look=Outlook(s,OnSale(s)).ToLookup(l=>l.Pick.Model);foreach(var x in s.Models.Where(x=>x.Out==Month))x.Hoped=[look[x].Sum(l=>l.Third),look[x].Sum(l=>l.Third*l.Pick.Pay)];}
        Display(s);return true;
    }
    // The engineer sets the prices of the whole shelf, one model after another, so that they do not take buyers from each other.
    void Reprice(Studio s){foreach(var m in s.Models.Where(m=>m.Live&&m.Auto))m.Price=Prices(s,m,m.Price.Select(v=>v>0).ToArray());}
    // Every model on sale goes to every niche where it is good enough, unless a better one of the same studio leaves it no buyers.
    void Display(Studio s){
        var mine=OnSale(s);var was=s.Offers.ToLookup(o=>(o.Niche,o.Sort));s.Offers=new();
        for(int i=0;i<Market.Niches.Length;i++)for(int k=0;k<Market.Sorts.Length;k++){
            var picks=Dawns[i]>Month||mine.Length==0?[]:Picks(s,i,k,mine);if(picks.Count==0)continue;
            var gains=picks.Select(p=>p.Gain+Talk(i,k,p.Model)+Pressed(s,i,k)).ToArray();var parts=Split(gains,Heat(i,k));var old=was[(i,k)].ToList();Offer top=null;
            for(int j=0;j<picks.Count;j++){
                var p=picks[j];int at=s.Models.IndexOf(p.Model);var o=old.Find(x=>x.Model==at);if(parts[j]<Few&&!(o?.Share>Few/10))continue;
                if(o==null)o=new(){Niche=i,Sort=k,Model=at};else old.Remove(o);
                o.Way=p.Way;o.Price=p.Pay;o.Kit=p.Kit;o.Gain=gains[j];o.Mate=BestMate(s,i,p.Model);s.Offers.Add(o);if(top==null||o.Gain>top.Gain)top=o;
            }
            // Buyers of a model that has left the shelf take the best of the others.
            top.Share+=old.Sum(o=>o.Share);
        }
    }
    const double Few=.01;
    public double LoadOf(Studio s,Offer o)=>o.Clients/1000*s.Models[o.Model].Load*Market.Usage(o.Niche,o.Sort,Month)*(1-Spared(s,o))*KitLoad(o.Kit)*(o.Way==Way.Plan?Market.Eager:1)*(s.Guard?Watching:1);
    // People who look after contracts.
    static double Clerks(Studio s)=>s.Offers.Where(o=>o.Way==Way.Deal).Sum(o=>o.Income)*Market.Staff;
    // Below one, some clients wait for answers and part of them leaves.
    public static double Service(double have,double need)=>need<=0?1:Math.Min(1,have/need);
    void RunMarket(){
        var live=Studios.Where(s=>!s.Closed).ToArray();
        foreach(var s in live){
            s.Unit=UnitCost(s);Shine(s);if(Month%3==0){if(s.Human)Retire(s);Reprice(s);}
            Display(s);
        }
        var fees=live.ToDictionary(s=>s,Royalties);
        for(int i=0;i<Market.Niches.Length;i++)if(Dawns[i]<=Month)for(int b=0;b<Market.Sorts.Length;b++){
            double crowd=Size(i,b,Month),aside=Aside(i,b),heat=Heat(i,b),none=Nothing(b);
            var shops=live.Select(s=>(Studio:s,Offers:s.Offers.Where(o=>o.Niche==i&&o.Sort==b).ToArray())).Where(x=>x.Offers.Length>0).ToArray();
            var pull=shops.Select(x=>Math.Exp(x.Offers.Max(o=>o.Gain)/heat)).ToArray();double all=pull.Sum()+aside;
            FreePart[i*Market.Sorts.Length+b]=FreeAt(i,b).Gain>0?(aside-none)/all:0;
            for(int k=0;k<shops.Length;k++){
                var (s,mine)=shops[k];var share=Settle(i,b,mine.Select(o=>o.Share).ToArray(),mine.Select(o=>o.Gain).ToArray(),mine.Select(o=>s.Models[o.Model].Buzz).ToArray(),all-pull[k]);
                for(int j=0;j<mine.Length;j++){mine[j].Share=share[j];mine[j].Clients=Math.Floor(crowd*share[j]);}
            }
        }
        foreach(var s in live){
            s.Busy=s.Offers.Sum(o=>LoadOf(s,o));s.Wish=s.Offers.Sum(o=>o.Clients*o.Price);Cover(s);
            double service=Service(s.PF()*s.Serve,s.Busy);long income=0;
            foreach(var o in s.Offers){
                if(service<1){o.Clients=Math.Floor(o.Clients*service);o.Share*=.5+.5*service;}
                o.Income=o.Clients*o.Price;income+=(long)o.Income;
            }
            foreach(var o in s.Offers)income-=(long)FeeOf(s,o);
            income+=(long)fees[s].Values.Sum();
            Pay(s,income,Costs.Clients);Pay(s,-(long)Clerks(s),Costs.People);foreach(var m in s.Models)m.Buzz=m.Buzz<.02?0:m.Buzz*Fade;
            if(service<.97)s.Late=Month;
            s.Trust=Math.Clamp(s.Trust+(s.Offers.Count==0?0:service<.9?-.04:.01),0,1);
            foreach(var f in s.Families){
                // A name grows with paying clients and suffers when they wait.
                bool sold=s.Offers.Any(o=>o.Clients>0&&s.Models[o.Model].Family==f.Name);f.Repute=Math.Clamp(f.Repute+(!sold?-.01:service<.9?-.06:.02*(1-f.Repute)),0,1);
                foreach(var m in s.Models)if(m.Family==f.Name)m.Repute=f.Repute;
            }
        }
        foreach(var s in live)Enter(s,fees[s]);Rule();
    }
}
