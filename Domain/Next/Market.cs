namespace Singularity.Next;

// Budget is dollars a client is ready to pay a month for a model that does everything needed.
// Haste says how much slow answers annoy, Home is the place where the model has to work.
// Buyers get used to good models, so the floor rises by Rise points a year.
// Floor is the score from which a model is useful at all, Span is how many points make it perfect.
public record Niche(string Name,string Buyers,int From,double[] Needs,double Floor,double Span,double Budget,double Crowd,double Peak,double Usage,double Rise,double Haste=.12,int Home=0);
public sealed class Offer {
    public int Niche {get;set;}
    public int Model {get;set;}
    public double Price {get;set;}
    public double Share {get;set;}
    public double Clients {get;set;}
    public double Income {get;set;}
}
public static class Market {
    static double[] Need(double facts=0,double text=0,double talk=0,double code=0,double reason=0,double sight=0,double docs=0,double draw=0,double voice=0,double video=0,double act=0)=>[facts,text,talk,code,reason,sight,docs,draw,voice,video,act];
    public static readonly Niche[] Niches={
        new("Поиск и разбор","Компании, которым нужно находить нужное в текстах",0,Need(facts:1),230,190,26,14_000,900_000,.7,60),
        new("Подсказки при наборе","Почта, клавиатуры и редакторы",0,Need(text:.8,talk:.2),210,190,6,60_000,60_000_000,.3,60),
        new("Перевод","Магазины, издательства и путешественники",Dates.At(2019,9),Need(text:.5,facts:.5),240,190,11,40_000,20_000_000,.4,60),
        new("Реклама и статьи","Маркетинг и редакции",Dates.At(2020,8),Need(text:1),340,190,32,30_000,6_000_000,.8,58),
        new("Поддержка клиентов","Банки, связь и магазины",Dates.At(2021,3),Need(talk:.6,facts:.4),360,190,60,20_000,4_000_000,1.4,56),
        new("Помощник программиста","Разработчики",Dates.At(2021,7),Need(code:1),420,200,42,30_000,30_000_000,1.8,62),
        new("Чат-помощник","Все, у кого есть телефон",Dates.At(2022,12),Need(facts:.3,text:.2,talk:.3,reason:.2),500,190,14,4_000_000,1_500_000_000,.5,48),
        new("Учёба","Школьники, студенты и учителя",Dates.At(2023,3),Need(reason:.5,talk:.3,facts:.2),520,190,12,1_000_000,300_000_000,.6,50),
        new("Агенты в разработке","Команды, которые отдают задачи целиком",Dates.At(2024,10),Need(code:.45,act:.3,reason:.25),740,200,260,150_000,40_000_000,14,40),
        new("Наука и медицина","Лаборатории и клиники",Dates.At(2025,3),Need(reason:.7,facts:.3),760,200,500,60_000,6_000_000,18,36),
        new("Автопилот компании","Отделы, которые работают без людей",Dates.At(2027,1),Need(act:.5,reason:.3,facts:.2),840,220,1_400,80_000,30_000_000,45,30),
        new("Каталоги магазинов","Магазины и площадки объявлений",Dates.At(2021,6),Need(sight:.6,text:.4),350,190,30,30_000,3_000_000,.8,54),
        new("Реклама и дизайн","Дизайнеры, издательства и рекламные студии",Dates.At(2022,9),Need(draw:.8,text:.2),420,190,24,200_000,40_000_000,1.6,52),
        new("Субтитры и звонки","Колл-центры, радио и онлайн-курсы",Dates.At(2022,11),Need(voice:.7,text:.3),460,190,26,60_000,12_000_000,.7,50,.3),
        new("Банки и архивы","Банки, юристы и архивы",Dates.At(2023,6),Need(docs:.7,facts:.3),490,190,140,30_000,4_000_000,3,48),
        new("Медицинские снимки","Клиники и лаборатории",Dates.At(2023,10),Need(sight:.5,facts:.3,reason:.2),530,190,260,15_000,1_200_000,3,44),
        new("Голосовой помощник","Водители, пожилые люди и все, у кого заняты руки",Dates.At(2024,6),Need(voice:.6,talk:.4),650,190,13,1_500_000,400_000_000,.9,32,.9),
        new("Кино и ролики","Студии, блогеры и охрана",Dates.At(2025,1),Need(video:.8,draw:.2),560,200,90,100_000,20_000_000,9,42),
        new("Закрытые данные","Компании, которым нельзя отдавать данные наружу",Dates.At(2023,7),Need(docs:.4,facts:.3,text:.3),470,190,110,15_000,2_500_000,0,34,.4,1),
        new("Код без сети","Разработчики со своей видеокартой",Dates.At(2023,9),Need(code:.8,reason:.2),480,190,18,60_000,8_000_000,0,28,.6,2),
        new("Ноутбук с помощником","Производители ноутбуков",Dates.At(2024,2),Need(text:.5,talk:.3,facts:.2),430,180,3.2,2_000_000,250_000_000,0,10,.7,3),
        new("Телефон с помощником","Производители телефонов",Dates.At(2024,6),Need(talk:.5,voice:.3,text:.2),400,180,1.6,5_000_000,1_200_000_000,0,10,.8,4)};
    public static readonly string[] Where={"в облаке","на сервере компании","на рабочей станции","на ноутбуке","на телефоне"};
    // Clients of a niche: a slow start, fast growth and a calm end.
    public static double Size(int niche,int month){
        var n=Niches[niche];if(month<n.From)return 0;
        double years=(month-n.From)/12d;
        return n.Crowd*n.Peak/(n.Crowd+(n.Peak-n.Crowd)*Math.Exp(-1.15*years));
    }
    // Slow answers scare people away, care brings a little trust.
    public static double Ease(Niche n,double speed,int care)=>(1-n.Haste*Math.Max(0,1-speed/45))*(1.1-.0042*(care-6)*(care-6));
    public static double Floor(Niche n,int month)=>n.Floor+n.Rise*Math.Max(0,month-n.From)/12;
    public static double Points(Niche n,double[] scores){double sum=0;for(int i=0;i<scores.Length;i++)sum+=n.Needs[i]*scores[i];return sum;}
    public static double Fit(Niche n,double[] scores,int month)=>Math.Clamp((Points(n,scores)-Floor(n,month))/n.Span,0,1.5);
}
public sealed partial class Studio {
    public List<Offer> Offers {get;set;}=new();
    public double Trust {get;set;}=.3;
    public double Busy {get;set;} // PF that clients asked for last month
}
public sealed partial class World {
    public double Worth(int niche,Model m,double trust,int later=0){
        var n=Market.Niches[niche];if(m.Home!=n.Home)return 0;
        return n.Budget*Market.Fit(n,m.Scores,Month+later)*Market.Ease(n,m.Speed,m.Design.Set[Knobs.Care])*(.8+.4*trust);
    }
    public string OfferBlock(Studio s,int niche,int model,double price)=>!Trading(s)?"Партия завершена":
        niche<0||niche>=Market.Niches.Length||Market.Niches[niche].From>Month?"Ниша ещё не открылась":
        model<0||model>=s.Models.Count?"Выберите модель":s.Models[model].Home!=Market.Niches[niche].Home?"Этой нише нужна модель, которая работает "+Market.Where[Market.Niches[niche].Home]:!(price>0)?"Назначьте цену":
        Market.Fit(Market.Niches[niche],s.Models[model].Scores,Month)<=0?"Модель слишком слаба для этой ниши":"";
    public bool Offer(Studio s,int niche,int model,double price){
        if(OfferBlock(s,niche,model,price)!="")return false;
        var o=s.Offers.Find(x=>x.Niche==niche);
        if(o==null)s.Offers.Add(o=new(){Niche=niche});
        o.Model=model;o.Price=price;return true;
    }
    public bool Leave(Studio s,int niche)=>s.Offers.RemoveAll(o=>o.Niche==niche)>0;
    // How buyers would split between offers, with the choice to buy nothing.
    static double[] Split(double[] gains,double budget){
        double heat=.16*budget;var e=gains.Select(g=>double.IsNegativeInfinity(g)?0:Math.Exp(g/heat)).ToArray();
        double all=e.Sum()+Math.Exp(.22*budget/heat);
        return e.Select(x=>x/all).ToArray();
    }
    // What an offer would bring: clients after a month and after the habit has settled. Rival prices are public.
    public (double Soon,double Later) Outlook(Studio s,int niche,Model m,double price){
        var n=Market.Niches[niche];var mine=s.Offers.Find(o=>o.Niche==niche);
        double Part(int later){
            double Gain(Studio x,Model y,double p){double worth=Worth(niche,y,x.Trust,later);return worth<=0?double.NegativeInfinity:worth-p;}
            var rivals=Studios.Where(x=>x!=s&&!x.Closed).SelectMany(x=>x.Offers.Where(o=>o.Niche==niche).Select(o=>Gain(x,x.Models[o.Model],o.Price)));
            return Split(rivals.Prepend(Gain(s,m,price)).ToArray(),n.Budget)[0];
        }
        double held=mine?.Share??0,soon=0;
        for(int k=1;k<=12;k++){held+=Habit*(Part(k)-held);if(k==1)soon=held;}
        return (Math.Floor(Market.Size(niche,Month+1)*soon),Math.Floor(Market.Size(niche,Month+12)*held));
    }
    // This part of the buyers reconsiders every month.
    const double Habit=.3;
    public double LoadOf(Studio s,Offer o)=>o.Clients/1000*s.Models[o.Model].Load*Market.Niches[o.Niche].Usage;
    // Below one, some clients wait for answers and part of them leaves.
    public static double Service(double have,double need)=>need<=0?1:Math.Min(1,have/need);
    void RunMarket(){
        var live=Studios.Where(s=>!s.Closed).ToArray();
        for(int i=0;i<Market.Niches.Length;i++){
            double crowd=Market.Size(i,Month);if(crowd<=0)continue;
            var offers=live.SelectMany(s=>s.Offers.Where(o=>o.Niche==i).Select(o=>(Studio:s,Offer:o))).ToArray();
            var target=Split(offers.Select(x=>{
                double worth=Worth(i,x.Studio.Models[x.Offer.Model],x.Studio.Trust);
                return worth<=0?double.NegativeInfinity:worth-x.Offer.Price;}).ToArray(),Market.Niches[i].Budget);
            for(int k=0;k<offers.Length;k++){
                var o=offers[k].Offer;o.Share+=Habit*(target[k]-o.Share);o.Clients=Math.Floor(crowd*o.Share);
            }
        }
        foreach(var s in live){
            s.Busy=s.Offers.Sum(o=>LoadOf(s,o));
            double service=Service(s.PF()*s.Serve,s.Busy);long income=0;
            foreach(var o in s.Offers){
                if(service<1){o.Clients=Math.Floor(o.Clients*service);o.Share*=.5+.5*service;}
                o.Income=o.Clients*o.Price;income+=(long)o.Income;
            }
            Pay(s,income,Costs.Clients);
            s.Trust=Math.Clamp(s.Trust+(s.Offers.Count==0?0:service<.9?-.04:.01),0,1);
        }
    }
}
