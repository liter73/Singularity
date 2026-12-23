namespace Singularity.Next;

// Budget is dollars a client is ready to pay a month for a model that does everything needed.
// Floor is the score from which a model is useful at all, Span is how many points make it perfect.
public record Niche(string Name,string Buyers,int From,double[] Needs,double Floor,double Span,double Budget,double Crowd,double Peak,double Usage);
public sealed class Offer {
    public int Niche {get;set;}
    public int Model {get;set;}
    public double Price {get;set;}
    public double Share {get;set;}
    public double Clients {get;set;}
    public double Income {get;set;}
}
public static class Market {
    static double[] Need(double facts=0,double text=0,double talk=0,double code=0,double reason=0)=>[facts,text,talk,code,reason];
    public static readonly Niche[] Niches={
        new("Поиск и разбор","Компании, которым нужно находить нужное в текстах",0,Need(facts:1),130,190,26,14_000,900_000,.7),
        new("Подсказки при наборе","Почта, клавиатуры и редакторы",0,Need(text:.8,talk:.2),140,190,6,60_000,60_000_000,.3),
        new("Перевод","Магазины, издательства и путешественники",Dates.At(2019,9),Need(text:.5,facts:.5),190,190,11,40_000,20_000_000,.4),
        new("Реклама и статьи","Маркетинг и редакции",Dates.At(2020,8),Need(text:1),300,190,32,30_000,6_000_000,.8),
        new("Поддержка клиентов","Банки, связь и магазины",Dates.At(2021,3),Need(talk:.6,facts:.4),340,190,60,20_000,4_000_000,1.4),
        new("Помощник программиста","Разработчики",Dates.At(2021,7),Need(code:1),380,200,42,30_000,30_000_000,1.8),
        new("Чат-помощник","Все, у кого есть телефон",Dates.At(2022,12),Need(facts:.3,text:.2,talk:.3,reason:.2),430,190,14,4_000_000,1_500_000_000,.5),
        new("Учёба","Школьники, студенты и учителя",Dates.At(2023,3),Need(reason:.5,talk:.3,facts:.2),440,190,12,1_000_000,300_000_000,.6),
        new("Агенты в разработке","Команды, которые отдают задачи целиком",Dates.At(2024,10),Need(code:.6,reason:.4),540,200,260,150_000,40_000_000,14),
        new("Наука и медицина","Лаборатории и клиники",Dates.At(2025,3),Need(reason:.7,facts:.3),570,200,500,60_000,6_000_000,18),
        new("Автопилот компании","Отделы, которые работают без людей",Dates.At(2027,1),Need(reason:.4,code:.2,talk:.2,facts:.2),660,220,1_400,80_000,30_000_000,45)};
    // Clients of a niche: a slow start, fast growth and a calm end.
    public static double Size(int niche,int month){
        var n=Niches[niche];if(month<n.From)return 0;
        double years=(month-n.From)/12d;
        return n.Crowd*n.Peak/(n.Crowd+(n.Peak-n.Crowd)*Math.Exp(-1.15*years));
    }
    public static double Fit(Niche n,double[] scores)=>Math.Clamp((n.Needs.Select((w,i)=>w*scores[i]).Sum()-n.Floor)/n.Span,0,1.5);
}
public sealed partial class Studio {
    public List<Offer> Offers {get;set;}=new();
    public double Trust {get;set;}=.3;
    public double Busy {get;set;} // PF that clients asked for last month
}
public sealed partial class World {
    public double Worth(int niche,Model m,double trust)=>Market.Niches[niche].Budget*Market.Fit(Market.Niches[niche],m.Scores)*(.8+.4*trust);
    public string OfferBlock(Studio s,int niche,int model,double price)=>!Trading(s)?"Партия завершена":
        niche<0||niche>=Market.Niches.Length||Market.Niches[niche].From>Month?"Ниша ещё не открылась":
        model<0||model>=s.Models.Count?"Выберите модель":!(price>0)?"Назначьте цену":
        Market.Fit(Market.Niches[niche],s.Models[model].Scores)<=0?"Модель слишком слаба для этой ниши":"";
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
        double Gain(Studio x,Model y,double p){double worth=Worth(niche,y,x.Trust);return worth<=0?double.NegativeInfinity:worth-p;}
        var rivals=Studios.Where(x=>x!=s&&!x.Closed).SelectMany(x=>x.Offers.Where(o=>o.Niche==niche).Select(o=>Gain(x,x.Models[o.Model],o.Price)));
        double share=Split(rivals.Prepend(Gain(s,m,price)).ToArray(),n.Budget)[0],now=mine?.Share??0;
        return (Math.Floor(Market.Size(niche,Month+1)*(now+Habit*(share-now))),Math.Floor(Market.Size(niche,Month+12)*share));
    }
    // This part of the buyers reconsiders every month.
    const double Habit=.3;
    public double LoadOf(Studio s,Offer o)=>o.Clients/1000*Rules.Load(s.Models[o.Model].Design)*Market.Niches[o.Niche].Usage;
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
