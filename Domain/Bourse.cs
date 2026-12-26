namespace Singularity;

// One month of the market of computing power, in PF: what is for sale, what the studios have taken and what the rest of the world has.
public record Quote(double Price,double Fair,double Supply,double Studios,double Others);
// Servers that a cloud has ordered.
public record Hall(double PF,int Due);
// Clouds and studios sell computing power, studios and the rest of the world buy it, and the price moves until both sides meet.
public sealed class Bourse {
    public double Price {get;set;} // dollars for one PF a month
    public double Clouds {get;set;} // PF that the clouds own
    public List<Hall> Coming {get;set;}=new();
    public List<Quote> Past {get;set;}=new();
    // Contracts are signed for so many months.
    public static readonly int[] Terms={6,12,24};
    // Part is what the clouds sell to one studio, Free the servers that always stand ready, Elastic says how fast others leave when power gets dear.
    public const double Part=.1,Free=.08,Elastic=.9;
    // Old servers of the clouds go to scrap, new ones are ordered a year ahead.
    public const double Wear=.985;
    public const int Order=12;
    // What the clouds would own in a calm world.
    public static double Path(int month)=>2.2*(60+2*Power.Output(month));
    // The part of it that everybody except the studios takes at a fair price. In the first years almost nobody trains models.
    public static double Rest(int month)=>.55+.33*Math.Exp(-month/22d);
}
public sealed partial class Studio {
    public double Given()=>Leases.Where(l=>l.Out).Sum(l=>l.PF);
}
public sealed partial class World {
    public Bourse Bourse {get;set;}
    // The price at which servers pay for themselves in thirteen months. Clouds change generations slowly.
    public static double Fair(int month){
        int id=Power.Newest(month);var m=Power.Machines[id];
        double fresh=Math.Clamp((month-m.From)/9d,0,1),old=id==0?0:Power.Machines[id-1].Price/Power.Machines[id-1].PF,now=Power.Price(id,month)/m.PF;
        return (id==0?now:old+(now-old)*fresh)/13;
    }
    public double Fair()=>Fair(Month);
    public double RentPrice()=>Bourse.Price;
    // How hungry the rest of the world is: slow waves of its own in every campaign and the run after the first chat assistants.
    public double Mood(int month){
        var dice=new Random(unchecked(Seed*4099+77));double a=dice.NextDouble(),b=dice.NextDouble();
        double wave=.13*Math.Sin(2*Math.PI*(month/27d+a))+.07*Math.Sin(2*Math.PI*(month/11d+b)),since=(month-Dates.At(2022,12))/7d,over=(month-Dates.At(2024,3))/8d;
        return 1+wave+.95*Math.Clamp(since,0,1)*(1-Math.Clamp(over,0,1));
    }
    static double Hired(Studio s)=>s.Rented+s.Boost+s.LeasedPF();
    double Others(double price,int month,double mood)=>Bourse.Rest(month)*Bourse.Path(month)*mood*Math.Pow(price/Fair(month),-Bourse.Elastic);
    // What everybody offers: the clouds and the studios that do not need all of their servers.
    public double Offered()=>Bourse.Clouds+Studios.Where(s=>!s.Closed).Sum(s=>s.Given()+(s.Policy.Sell?Idle(s):0));
    public double Taken()=>Studios.Where(s=>!s.Closed).Sum(Hired);
    public double Crowding()=>Math.Clamp((Taken()+Others(Bourse.Price,Month,Mood(Month)))/Math.Max(1e-9,Offered()),0,1);
    // One month of the price: it goes a part of the way to the point where everything ready for sale is sold.
    static double Move(double price,double fair,double supply,double studios,double hunger){
        double left=Math.Max(.03*supply,(1-Bourse.Free)*supply-studios),goal=fair*Math.Pow(hunger/left,1/Bourse.Elastic);
        return Math.Clamp(price*Math.Exp(.28*Math.Clamp(Math.Log(goal/price),-.5,.6)),fair*.45,fair*4);
    }
    // The clouds look a year ahead and order more when power is dear.
    static double Ordered(double clouds,double coming,int month,double dear)=>.45*Math.Max(0,Bourse.Path(month+Bourse.Order)*Math.Clamp(Math.Pow(dear,.45),.75,1.45)-clouds*Math.Pow(Bourse.Wear,Bourse.Order)-coming);
    public Bourse Quiet(){
        var b=new Bourse{Clouds=Bourse.Path(Month),Price=Fair()};
        for(int i=1;i<=Bourse.Order;i++)b.Coming.Add(new(Bourse.Path(Month+i)-Bourse.Path(Month+i-1)*Bourse.Wear,Month+i));
        return b;
    }
    void RunBourse(){
        var b=Bourse;double studios=Taken(),supply=Offered(),mood=Mood(Month);
        b.Clouds=b.Clouds*Bourse.Wear+b.Coming.Where(h=>h.Due<=Month).Sum(h=>h.PF);b.Coming.RemoveAll(h=>h.Due<=Month);
        double noise=new Random(unchecked(Seed*7577+Month*131)).NextDouble()*2-1;
        b.Price=Move(b.Price,Fair(),supply,studios,Others(Fair(),Month,mood))*(1+.02*noise);
        b.Past.Add(new(Math.Round(b.Price,2),Math.Round(Fair(),2),Math.Round(supply,1),Math.Round(studios,1),Math.Round(Math.Min(Others(b.Price,Month,mood),Math.Max(0,supply-studios)),1)));
        double dear=b.Past.TakeLast(6).Average(q=>q.Price/q.Fair),more=Ordered(b.Clouds,b.Coming.Sum(h=>h.PF),Month,dear);
        if(more>0)b.Coming.Add(new(more,Month+Bourse.Order-2+Math.Abs(Seed+Month)%4));
        double was=b.Past.Count>1?b.Past[^2].Price/b.Past[^2].Fair:1,now=b.Price/Fair();
        void News(string text)=>Notes.Add(new(Month,"",text,false,Topic.Servers));
        if(was<1.6&&now>=1.6)News("Мощности не хватает на всех: аренда намного дороже обычного.");else if(was>1.15&&now<=1.15&&b.Past.TakeLast(18).Max(q=>q.Price/q.Fair)>=1.6)News("Мощности снова хватает, аренда подешевела.");
    }
    // What the analysts expect: the studios keep their part of the market, the mood of the world calms down.
    public double[] Quotes(int months){
        var b=Bourse;double price=b.Price,clouds=b.Clouds,part=Taken()/Math.Max(1e-9,Offered()),extra=Offered()/Math.Max(1e-9,b.Clouds),mood=Mood(Month)-1;var coming=b.Coming.ToList();var dear=b.Past.TakeLast(6).Select(q=>q.Price/q.Fair).ToList();var list=new double[months];
        for(int i=0;i<months;i++){
            int month=Month+i+1;double fair=Fair(month),supply=clouds*extra;clouds=clouds*Bourse.Wear+coming.Where(h=>h.Due<=month).Sum(h=>h.PF);coming.RemoveAll(h=>h.Due<=month);mood*=.93;
            price=Move(price,fair,supply,part*supply,Bourse.Rest(month)*Bourse.Path(month)*(1+mood));dear.Add(price/fair);
            double more=Ordered(clouds,coming.Sum(h=>h.PF),month,dear.TakeLast(6).Average());if(more>0)coming.Add(new(more,month+Bourse.Order));
            list[i]=price;
        }
        return list;
    }
    // The price of a contract. The cloud knows that servers get cheaper and that a shortage passes.
    public double Forward(int months){
        double years=months/12d,calm=Fair()*(1-Math.Exp(-.25*years))/(.25*years);int k=Math.Max(0,Array.IndexOf(Bourse.Terms,months));
        return (calm+(RentPrice()-calm)*new[]{.8,.6,.35}[k])*(1-new[]{.04,.1,.2}[k]);
    }
    // What the clouds still sell to this studio, by the month and in contracts together.
    public double Vacant(Studio s)=>Math.Max(0,Bourse.Clouds*Bourse.Part*Cut(s)-Hired(s));
    public string SignBlock(Studio s,double pf,int months)=>!Trading(s)?"Партия завершена":!(pf>0)||Array.IndexOf(Bourse.Terms,months)<0?"Выберите мощность и срок":pf>Vacant(s)+1e-6?"Облака столько не продадут одной студии":"";
    // A contract: the price of today for all the months, whatever happens to the market. It is paid for even when the servers stand idle.
    public bool Sign(Studio s,double pf,int months){
        if(SignBlock(s,pf,months)!="")return false;
        s.Leases.Add(new(pf,pf*Density(Month),(long)(pf*Forward(months)),Month+months,Month));
        Tell(s,$"Договор с облаком: {Dates.Short(pf)} ПФ на {months} мес.",false,Topic.Servers);return true;
    }
    // Buyers take a studio for less than a cloud: nobody will come at night to repair the servers.
    public const double Private=.85,Hourly=.55;
    public string GiveBlock(Studio s,double pf,int months)=>!Trading(s)?"Партия завершена":!(pf>0)||Array.IndexOf(Bourse.Terms,months)<0?"Выберите мощность и срок":pf>Lendable(s)+1e-6?"Эта мощность нужна вашим клиентам":"";
    // Own servers that the clients do not need now.
    public double Lendable(Studio s)=>Math.Max(0,Math.Min(s.OwnPF()-s.Given(),s.PF()-s.Busy*Buffer)*(s.Busy>0?1:.9));
    public bool Give(Studio s,double pf,int months){
        if(GiveBlock(s,pf,months)!="")return false;
        s.Leases.Add(new(pf,pf*Density(Month),(long)(pf*Forward(months)*Private),Month+months,Month,true));
        Tell(s,$"Вы сдали {Dates.Short(pf)} ПФ на {months} мес.",true,Topic.Servers);return true;
    }
    // What a contract saves in a month against the price of today. Below nothing it was signed too early.
    public double Saves(Lease l)=>l.Out?l.Monthly-l.PF*RentPrice()*Private:l.PF*RentPrice()-l.Monthly;
}
