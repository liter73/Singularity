namespace Singularity;

// Budget is dollars a client is ready to pay a month for a model that does everything needed.
// Haste says how much slow answers annoy, Home is the place where the model has to work.
// Buyers get used to good models, so the floor rises by Rise points a year.
// Floor is the score from which a model is useful at all, Span is how many points make it perfect.
public record Niche(string Name,string Buyers,int From,double[] Needs,double Floor,double Span,double Budget,double Crowd,double Peak,double Usage,double Rise,double Haste=.12,int Home=0);
// Ways to be paid. People like a subscription, programmers pay for words, companies sign contracts, devices need a copy.
public enum Way{Plan,Api,Deal,Copy}
// What a studio sells in a niche this month. Buyers choose the model and the way themselves.
public sealed partial class Offer {
    public int Niche {get;set;}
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
    public List<string> Barred {get;set;}=new(); // tools it is released without
    public double Buzz {get;set;} // how much people talk about it, from nothing to one
    public int Star {get;set;} // the test it was presented with
    public double[] Hoped {get;set;} // clients and income that the studio expected some months after the release
    public double[] Came {get;set;} // and what the books said then
    public string Verdict {get;set;}
    public double Repute {get;set;} // how much buyers trust the name of its family
    [System.Text.Json.Serialization.JsonIgnore] public bool Live=>Out>=0&&!Off;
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
        new("Чат-помощник","Все, у кого есть телефон",Dates.At(2022,12),Need(facts:.3,text:.2,talk:.3,reason:.2),487,190,14,4_000_000,1_500_000_000,.5,30),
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
        new("Управление городом","Города: транспорт, свет и вода",Dates.At(2029,8),Need(act:.4,reason:.35,sight:.25),916,200,60_000,1_500,60_000,900,16)};
    public static readonly string[] Where={"в облаке","на сервере компании","на рабочей станции","на ноутбуке","на телефоне"};
    // Slow answers scare people away, care brings a little trust.
    public static double Ease(Niche n,double speed,int care)=>(1-n.Haste*Math.Max(0,1-speed/45))*(1.1-.0042*(care-6)*(care-6));
    public static double Points(Niche n,double[] scores){double sum=0;for(int i=0;i<scores.Length;i++)sum+=n.Needs[i]*scores[i];return sum;}
    public static readonly (string Name,string About,string Unit)[] Ways={
        ("Подписка",$"Одна цена в месяц для одного человека. В неё входит до {Included} млн слов.","$ в месяц"),
        ("API","Плата за миллион слов. Удобно программам и сайтам: сколько спросили, столько и заплатили.","$ за млн слов"),
        ("Договор","Компания отдаёт часть своей выгоды. Нужны доверие и люди, которые ведут договоры.","% выгоды"),
        ("Копия на устройство","Плата за каждое устройство, на котором стоит модель.","$ в месяц")};
    // Usage of a niche is counted in millions of words a month. Heavy users do not fit into a subscription.
    public const double Included=2,Eager=1.2,Staff=.12;
    // How well every way suits the buyers: subscription, API, contract. Devices have only their copy.
    static readonly double[][] taste=[[.5,1,.9],[.7,1,.3],[.8,1,.6],[1,.8,.5],[.3,1,1],[1,.9,.5],[1,.25,0],[1,.4,.4],[.8,1,.9],[.5,.9,1],[.3,.9,1],[.4,1,.8],[1,.8,.4],[.6,1,.7],[.3,.8,1],[.3,.8,1],[1,.5,.2],[.9,1,.6],
        [],[],[],[],[.5,1,.8],[1,.5,.1],[1,.6,.2],[1,.3,0],[],[],[.2,.8,1],[.8,1,.7],[0,.6,1]];
    public static double Suit(int niche,Way way,double trust){
        var n=Niches[niche];if(n.Home>0||way==Way.Copy)return n.Home>0&&way==Way.Copy?1:0;
        double t=taste[niche][(int)way];return way switch{Way.Plan=>t*Math.Min(1,Included/n.Usage),Way.Deal=>t*Math.Clamp(.5+.7*trust,0,1.1),_=>t};
    }
    // What a client pays in a month. Worth is what the model is worth to this client.
    public static double Pay(int niche,Way way,double price,double worth)=>way switch{Way.Api=>price*Niches[niche].Usage,Way.Deal=>price*worth,_=>price};
    // Niches that wait for an ability or a device open earlier when somebody builds the right model.
    public static bool Waits(int niche)=>Niches[niche].Home>0||Niches[niche].Needs.Skip(Skills.Written).Any(v=>v>0);
}
public sealed partial class Studio {
    public List<Offer> Offers {get;set;}=new();
    public double Trust {get;set;}=.3;
    public int Late {get;set;}=-1; // the last month when clients waited for answers
    public double Busy {get;set;} // PF that clients asked for last month
}
public sealed partial class World {
    // The month when every niche opens in this campaign.
    public int[] Dawns {get;set;}=Market.Niches.Select(n=>n.From).ToArray();
    public const int Hurry=12;
    public int Dawn(int niche)=>Dawns[niche];
    // Clients of a niche: a slow start, fast growth and a calm end.
    public double Size(int niche,int month){
        var n=Market.Niches[niche];if(month<Dawns[niche])return 0;
        double years=(month-Dawns[niche])/12d;
        return n.Crowd*n.Peak/(n.Crowd+(n.Peak-n.Crowd)*Math.Exp(-1.15*years));
    }
    public double Floor(int niche,int month)=>Market.Niches[niche].Floor+Market.Niches[niche].Rise*Math.Max(0,month-Dawns[niche])/12;
    public double Fit(int niche,double[] scores,int month)=>Math.Clamp((Market.Points(Market.Niches[niche],scores)-Floor(niche,month))/Market.Niches[niche].Span,0,1.5);
    // Points that make buyers come before their time.
    public static double Wake(int niche)=>Market.Niches[niche].Floor+.2*Market.Niches[niche].Span;
    // A niche worth preparing for: it opens soon, or the studio knows enough to open it.
    public bool Near(Studio s,int niche)=>Dawns[niche]<=Month+6||Early(niche)&&s.Can(Knobs.Home,Market.Niches[niche].Home)&&Engineer.Abilities.All(a=>Market.Niches[niche].Needs[a.Skill]<=0||s.Can(a.Knob,a.Level));
    bool Early(int niche)=>Market.Waits(niche)&&Market.Niches[niche].From-Hurry<=Month+2;
    void Awaken(Studio s,Model m){
        for(int i=0;i<Market.Niches.Length;i++){
            var n=Market.Niches[i];if(Dawns[i]<=Month+2||!Early(i)||m.Home!=n.Home||Market.Points(n,m.Scores)<Wake(i)||n.Needs.Where((v,k)=>v>0&&m.Scores[k]<=0).Any())continue;
            Notes.Add(new(Month,"",$"Модель «{m.Name}» удивила мир. Ниша «{n.Name}» откроется раньше: {Dates.Name(Month+2)}.",false,Topic.Niche));Dawns[i]=Month+2;
        }
    }
    // A good name of a family is worth up to a tenth.
    public const double Name=.1;
    // What a model is worth to a buyer in a month.
    public double Worth(int niche,Model m,double trust,int later=0,List<string> kit=null){
        var n=Market.Niches[niche];if(m.Home!=n.Home)return 0;
        return n.Budget*Fit(niche,m.Scores,Month+later)*Market.Ease(n,m.Speed*Tools.Drag(kit?.Count??0),m.Design.Set[Knobs.Care])*(.8+.4*trust)*(1+Name*m.Repute)*Borrowed(m)*(kit==null?1:KitWorth(niche,m,kit));
    }
    // The best thing a studio can offer to a niche: a model, the way to pay and what the buyer gets.
    public sealed record Pick(Model Model,Way Way,double Pay,double Worth,double Gain,List<string> Kit);
    public Pick Choose(Studio s,int niche,IEnumerable<Model> mine,int later=0){
        Pick best=null;var n=Market.Niches[niche];double trust=Math.Min(1,s.Trust+.01*later); // trust grows while clients are served
        foreach(var m in mine){
            if(m.Home!=n.Home)continue;
            var kit=BestKit(niche,m);double all=Worth(niche,m,trust,later,kit);if(all<=0)continue;
            foreach(var way in Enum.GetValues<Way>()){
                double price=m.Price[(int)way],suit=price>0?Market.Suit(niche,way,trust):0;if(suit<=0)continue;
                double worth=all*suit,pay=Market.Pay(niche,way,price,worth),gain=worth-pay;if(best==null||gain>best.Gain)best=new(m,way,pay,worth,gain,kit);
            }
        }
        return best;
    }
    // Words that people hear about a fresh model draw them in for some months.
    static double Talk(int niche,Model m)=>m.Buzz*Market.Niches[niche].Budget*(.05+.2*Market.Niches[niche].Needs[m.Star]);
    static double Heat(int niche)=>.16*Market.Niches[niche].Budget;
    // Weight of everybody else in a niche: rivals and those who buy nothing. Rival prices are public.
    // Pull is what a fresh model of the studio has there: a rival who releases one by then will be as good.
    public double Rest(Studio s,int niche,int later=0,double pull=0){
        var n=Market.Niches[niche];double fade=n.Budget*n.Rise*later/12/n.Span,sum=Aside(niche);
        foreach(var x in Studios)if(x!=s&&!x.Closed){
            double held=0;foreach(var o in x.Offers)if(o.Niche==niche)held+=Math.Exp((o.Gain-fade)/Heat(niche));
            sum+=pull>0&&n.Home==0&&Due(x)<=later?Math.Max(held,Equal*pull):held;
        }
        // Studios that are only being founded need most of a year for their first model.
        if(pull>0&&n.Home==0)sum+=Equal*pull*Bot.All.Count(p=>p.From>Month&&p.From+8<=Month+later);
        return sum;
    }
    // Months until a rival has a new large model on sale. Everybody in the field knows who is training.
    // Its buyers will keep the usual part of what it is worth to them, whatever the price of ours.
    public const double Equal=1,Kept=.65;
    double Due(Studio s)=>s.Models.Any(m=>m.Out<0&&m.Kind==Origin.New)?0:s.Project is {Kind:Origin.New} p?Math.Min(Ahead(s,p).Sum(),Year):Year;
    const int Year=10; // in this time everybody has something new, and people change their habits about two months late
    // What the models of a studio would sell: clients after a month and after a year, niche by niche.
    public sealed record Look(int Niche,Pick Pick,double Soon,double Third,double Later);
    // Lead is the number of months until the release. By then the buyers want more, and the rivals have more to offer.
    public List<Look> Outlook(Studio s,IReadOnlyCollection<Model> mine,int lead=0){
        var list=new List<Look>();
        for(int i=0;i<Market.Niches.Length;i++){
            if(Dawns[i]>Month||Choose(s,i,mine,1+lead) is not {} now)continue;
            double held=lead>0?0:s.Offers.Find(o=>o.Niche==i)?.Share??0,talk=Talk(i,now.Model),habit=Habit+.35*now.Model.Buzz;
            double fresh=Math.Exp(Kept*now.Worth/Heat(i)),pull=Math.Exp((now.Gain+talk)/Heat(i)),part=pull/(pull+Rest(s,i,lead,lead>0?fresh:0)),soon=held+habit*(part-held);
            double calm=Math.Exp((now.Gain+talk*.55)/Heat(i)),third=calm/(calm+Rest(s,i,lead+Check,fresh));third+=(held-third)*Math.Pow(1-habit,Check);
            var then=Choose(s,i,mine,lead+Year);double last=0;
            if(then!=null){last=Math.Exp(then.Gain/Heat(i));last/=last+Rest(s,i,lead+Year,fresh);}
            list.Add(new(i,now,Math.Floor(Size(i,Month+lead+1)*soon),Math.Floor(Size(i,Month+lead+Check)*third),Math.Floor(Size(i,Month+lead+12)*last)));
        }
        return list;
    }
    // Some months after a release the forecast meets the books, and the player reads what made the difference.
    public const int Check=3;
    void Compare(){
        var s=Me;
        for(int at=0;at<s.Models.Count;at++){
            var m=s.Models[at];if(m.Hoped==null||m.Came!=null||Month<m.Out+Check)continue;
            var sold=s.Offers.Where(o=>o.Model==at).ToArray();m.Came=[sold.Sum(o=>o.Clients),sold.Sum(o=>o.Income)];
            double part=m.Hoped[1]<=0?1:m.Came[1]/m.Hoped[1];var heir=s.Offers.Where(o=>o.Model!=at&&s.Models[o.Model].Out>m.Out).Select(o=>s.Models[o.Model]).FirstOrDefault();
            var fresh=Studios.Where(x=>x!=s).SelectMany(x=>x.Models).Where(x=>x.Out>m.Out&&x.Home==m.Home).ToArray();
            m.Verdict=m.Off?"Вы сняли модель с продажи.":part>=1.15?"Вышло лучше прогноза: соперники оказались слабее, чем ожидалось.":part>=.85?"Прогноз сбылся.":
                s.Late>=m.Out?"Не хватило мощности: клиенты ждали ответов, и часть из них ушла.":heir!=null?$"Часть её покупателей забрала ваша «{heir.Name}».":
                fresh.Length>0?$"За это время вышли новые модели соперников ({fresh.Length}), и часть покупателей ушла к ним.":"Соперники снизили цены или рынок рос медленнее.";
            Tell(s,part<.5&&!m.Off&&s.Late<m.Out&&heir!=null?$"Итог релиза «{m.Name}»: почти всех её покупателей забрала ваша «{heir.Name}».":$"Итог релиза «{m.Name}»: {Dates.Short(m.Came[1])} $ в месяц вместо {Dates.Short(m.Hoped[1])} $ по прогнозу.",true,Topic.Release);
        }
    }
    public Model[] OnSale(Studio s)=>s.Models.Where(m=>m.Live).ToArray();
    // Power that a thousand clients of a niche take, tools and heavy users included.
    public double Weight(int niche,Pick p)=>p.Model.Load*Market.Niches[niche].Usage*KitLoad(p.Kit)*(p.Way==Way.Plan?Market.Eager:1);
    // Prices that bring the most money while nobody answers them. Closed ways stay closed.
    public double[] Prices(Studio s,Model m,bool[] open){
        var rows=new List<(int Niche,double Worth,double Others,double Cost,double Size)>();double rent=RentPrice()*.6;
        for(int i=0;i<Market.Niches.Length;i++){
            if(Dawns[i]>Month+2||m.Home!=Market.Niches[i].Home)continue;
            var kit=BestKit(i,m);double worth=Worth(i,m,s.Trust,3,kit);if(worth<=0)continue;
            rows.Add((i,worth,Rest(s,i,3),m.Load*Market.Niches[i].Usage*KitLoad(kit)/1000*rent,Size(i,Math.Max(Month,Dawns[i])+6)));
        }
        double[] price=[12,18,.4,rows.Count==0?1:.45*rows.Max(r=>r.Worth)];for(int k=0;k<4;k++)if(!open[k]||(k==(int)Way.Copy)!=(m.Home>0))price[k]=0;
        if(rows.Count==0)return price;
        double Profit(){
            double sum=0;
            foreach(var r in rows){
                double best=double.NegativeInfinity,earn=0;
                for(int k=0;k<4;k++){
                    double suit=price[k]>0?Market.Suit(r.Niche,(Way)k,s.Trust):0;if(suit<=0)continue;
                    double worth=r.Worth*suit,pay=Market.Pay(r.Niche,(Way)k,price[k],worth);if(worth-pay<=best)continue;
                    best=worth-pay;earn=pay*(k==2?1-Market.Staff:1)-r.Cost*(k==0?Market.Eager:1);
                }
                if(double.IsNegativeInfinity(best))continue;
                double e=Math.Exp(best/Heat(r.Niche));sum+=r.Size*e/(e+r.Others)*earn;
            }
            return sum;
        }
        for(int pass=0;pass<2;pass++)for(int k=0;k<4;k++){
            if(price[k]<=0)continue;
            double top=double.NegativeInfinity,pick=price[k];
            foreach(double v in Steps[k]){price[k]=v;double p=Profit();if(p>top){top=p;pick=v;}}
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
        m.Price=(double[])price.Clone();m.Auto=auto;return true;
    }
    public bool Withdraw(Studio s,Model m,bool off){if(!Trading(s)||m.Out<0)return false;m.Off=off;return true;}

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
    public string LaunchBlock(Studio s,Model m,long spend,int star)=>!Trading(s)?"Партия завершена":m.Out>=0?"Модель уже вышла":spend<0||spend>s.Purse?"Не хватает денег":star<0||star>=Skills.Count||m.Scores[star]<=0?"Модель этого не умеет":PriceBlock(s,m,m.Price);
    public bool Launch(Studio s,Model m,long spend=0,int star=0){
        if(m.Scores[star]<=0)star=Array.IndexOf(m.Scores,m.Scores.Max());
        if(LaunchBlock(s,m,spend,star)!="")return false;
        var (buzz,trust,gap)=Promise(s,m,spend,star);m.Out=Month;m.Buzz=buzz;m.Star=star;s.Trust=Math.Clamp(s.Trust+trust,0,1);if(spend>0)Pay(s,-spend,Costs.Ads);
        Tell(s,$"{s.Name} выпускает модель «{m.Name}»."+(spend<=0?"":gap>=0?$" На показе она побила рекорд в тесте «{Skills.Names[star]}».":gap>-40?" О ней много говорят.":$" Показ разочаровал: в тесте «{Skills.Names[star]}» есть модели сильнее."),s==Me,Topic.Release);
        if(m.Wish!=Licence.Closed)Release(s,m,m.Wish);
        Awaken(s,m);
        if(s==Me){var look=Outlook(s,OnSale(s)).Where(l=>l.Pick.Model==m).ToArray();m.Hoped=[look.Sum(l=>l.Third),look.Sum(l=>l.Third*l.Pick.Pay)];}
        Display(s);return true;
    }
    // Every model on sale goes to every niche where it is good enough. In each of them buyers take the best of the studio.
    void Display(Studio s){
        var mine=OnSale(s);
        for(int i=0;i<Market.Niches.Length;i++){
            var o=s.Offers.Find(x=>x.Niche==i);var p=Dawns[i]>Month||mine.Length==0?null:Choose(s,i,mine);
            if(p==null){if(o!=null)s.Offers.Remove(o);continue;}
            if(o==null)s.Offers.Add(o=new(){Niche=i});
            o.Model=s.Models.IndexOf(p.Model);o.Way=p.Way;o.Price=p.Pay;o.Kit=p.Kit;o.Gain=p.Gain+Talk(i,p.Model);o.Mate=BestMate(s,i,p.Model);
        }
    }
    // This part of the buyers reconsiders every month.
    const double Habit=.3;
    public double LoadOf(Studio s,Offer o)=>o.Clients/1000*s.Models[o.Model].Load*Market.Niches[o.Niche].Usage*(1-Spared(s,o))*KitLoad(o.Kit)*(o.Way==Way.Plan?Market.Eager:1);
    // People who look after contracts.
    static double Clerks(Studio s)=>s.Offers.Where(o=>o.Way==Way.Deal).Sum(o=>o.Income)*Market.Staff;
    // Below one, some clients wait for answers and part of them leaves.
    public static double Service(double have,double need)=>need<=0?1:Math.Min(1,have/need);
    void RunMarket(){
        var live=Studios.Where(s=>!s.Closed).ToArray();
        foreach(var s in live){
            if(Month%3==0)foreach(var m in s.Models.Where(m=>m.Live&&m.Auto))m.Price=Prices(s,m,m.Price.Select(v=>v>0).ToArray());
            Display(s);
        }
        for(int i=0;i<Market.Niches.Length;i++){
            double crowd=Size(i,Month);if(crowd<=0)continue;
            var offers=live.SelectMany(s=>s.Offers.Where(o=>o.Niche==i).Select(o=>(Studio:s,Offer:o))).ToArray();double aside=Aside(i);
            var pull=offers.Select(x=>Math.Exp(x.Offer.Gain/Heat(i))).ToArray();double all=pull.Sum()+aside;
            FreePart[i]=FreeAt(i).Gain>0?aside/all*(1-Math.Exp(.22/.16)/aside):0;
            for(int k=0;k<offers.Length;k++){
                var o=offers[k].Offer;o.Share+=(Habit+.35*offers[k].Studio.Models[o.Model].Buzz)*(pull[k]/all-o.Share);o.Clients=Math.Floor(crowd*o.Share);
            }
        }
        foreach(var s in live){
            s.Busy=s.Offers.Sum(o=>LoadOf(s,o));
            double service=Service(s.PF()*s.Serve,s.Busy);long income=0;
            foreach(var o in s.Offers){
                if(service<1){o.Clients=Math.Floor(o.Clients*service);o.Share*=.5+.5*service;}
                o.Income=o.Clients*o.Price;income+=(long)o.Income;
            }
            foreach(var o in s.Offers)income-=(long)FeeOf(s,o);
            income+=(long)Royalty(s);
            Pay(s,income,Costs.Clients);Pay(s,-(long)Clerks(s),Costs.People);foreach(var m in s.Models)m.Buzz=m.Buzz<.02?0:m.Buzz*.82;
            if(service<.97)s.Late=Month;
            s.Trust=Math.Clamp(s.Trust+(s.Offers.Count==0?0:service<.9?-.04:.01),0,1);
            foreach(var f in s.Families){
                // A name grows with paying clients and suffers when they wait.
                bool sold=s.Offers.Any(o=>o.Clients>0&&s.Models[o.Model].Family==f.Name);f.Repute=Math.Clamp(f.Repute+(!sold?-.01:service<.9?-.06:.02*(1-f.Repute)),0,1);
                foreach(var m in s.Models)if(m.Family==f.Name)m.Repute=f.Repute;
            }
        }
    }
}
