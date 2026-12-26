namespace Singularity;

// PF is computing power, TB is video memory, KW is what one unit draws, Cooling is the standard it needs.
// The first five are real servers with rounded figures. The rest are invented for the years ahead.
public record Machine(string Name,int From,double PF,double TB,double KW,long Price,int Cooling);
public record Batch(int Machine,int Count,int Since,long Paid);
public record Shipment(int Machine,int Count,int Due,long Paid);
// How a site carries the heat away. Base and Slope make the PUE: all the electricity of a site against what reaches the servers.
public record Standard(string Name,string About,int From,double Rack,double Base,double Slope,double Extra,double Refit);
// Power taken from a cloud, or given to a stranger, for a term at a price that does not change.
public record Lease(double PF,double TB,long Monthly,int Until,int Since=0,bool Out=false,int Pact=0);

public static class Power {
    public static readonly Machine[] Machines={
        new("DGX-1",Dates.At(2017,10),1,.128,3.5,149_000,0),
        new("DGX A100",Dates.At(2020,6),2.5,.32,6.5,199_000,0),
        new("DGX H100",Dates.At(2023,5),8,.64,10.2,400_000,0),
        new("DGX B200",Dates.At(2025,2),20,1.44,14.3,515_000,0),
        new("Vera Rubin NVL72",Dates.At(2026,9),500,20.7,190,7_500_000,1),
        new("Стойка 2028",Dates.At(2028,3),1_300,60,260,22_000_000,1),
        new("Стойка 2030",Dates.At(2030,1),3_200,160,340,45_000_000,2)};
    public static readonly Standard[] Standards={
        new("Воздух","Вентиляторы гонят холодный воздух между рядами. Дёшево, но плотные стойки перегреваются.",0,60,1.18,.013,0,0),
        new("Вода к процессору","Трубки с водой подходят к каждому процессору. Без них не работают стойки Vera Rubin.",Dates.At(2022,1),280,1.07,.006,900_000,1_600_000),
        new("Тёплая вода","Вода с температурой 45 градусов остывает без холодильных машин. Нужна самым плотным стойкам.",Dates.At(2027,1),1_000,1.04,.003,1_600_000,2_400_000)};
    public static double Pue(State s,int cooling)=>Standards[cooling].Base+Standards[cooling].Slope*Math.Max(0,s.Mean-4);
    public const double Hours=730; // in a month
    public static int Newest(int month)=>Array.FindLastIndex(Machines,m=>m.From<=month);
    public static int Newest(int month,int cooling)=>Array.FindLastIndex(Machines,m=>m.From<=month&&m.Cooling<=cooling);
    // A server gets cheaper as it ages, and faster once the next generation is out.
    public static long Price(int machine,int month){
        var m=Machines[machine];double age=Math.Max(0,month-Math.Max(0,m.From))/12d;
        double next=machine+1<Machines.Length?Math.Max(0,month-Machines[machine+1].From)/12d:0;
        return (long)(m.Price*Math.Pow(.88,age)*Math.Pow(.72,next)/1000)*1000;
    }
    public static long Resale(Batch b,int month)=>(long)(Math.Min(b.Paid/Math.Max(1,b.Count),Price(b.Machine,month))*.62*Math.Pow(.85,(month-b.Since)/12d))*b.Count;
    // PF of new servers that all makers together deliver in a month. One studio gets a sixth of it at most.
    public const double Rise=.5,Part=1d/6;
    public static double Output(int month)=>14*(2+Math.Exp(1.2*month/12));
    public static int Lead(int count)=>count<20?1:count<400?2:3;
}
public sealed partial class Studio {
    public double Taken {get;set;} // PF of new servers ordered this month
    public double Rented {get;set;} // PF taken from month to month
    public List<Lease> Leases {get;set;}=new();
    // Shares of the pool. The rest of the pool is sold to strangers by the hour.
    public double Train {get;set;} // only while something is learning
    public double Serve {get;set;}=1;
    public double Keep {get;set;}=.6; // the part of the pool that training gets when the studio divides it by hand
    public bool Balance {get;set;}=true; // clients get as much as they ask for, training gets the rest

    public double Draw()=>Sites.Sum(x=>x.Draw());
    public double OwnPF()=>Sites.Sum(x=>x.PF());
    public double OwnTB()=>Sites.Sum(x=>x.TB());
    public double LeasedPF()=>Leases.Where(l=>!l.Out).Sum(l=>l.PF);
    public double PF()=>Math.Max(0,OwnPF()+Rented+LeasedPF()-Given());
}
public sealed partial class World {
    public List<double> Orders {get;set;}=new(); // PF ordered by all studios in the last three months, this one is the last
    // The queue for servers: everybody buys from the same makers, so a rush makes them dearer for all.
    public double Output()=>Power.Output(Month)/Shortage();
    public double Rush()=>Orders.Count==0?0:Math.Clamp(Orders.Sum()/Orders.Count/Output(),0,1);
    public long Price(int machine)=>(long)(Power.Price(machine,Month)*(1+Power.Rise*Rush())*Math.Clamp(Math.Pow(RentPrice()/Fair(),.25),.9,1.35)/1000)*1000;
    // Used servers follow the price of power: in a shortage people pay for old ones as well.
    public long Resale(Batch b)=>(long)(Power.Resale(b,Month)*Math.Clamp(Math.Pow(RentPrice()/Fair(),.5),.7,1.6));
    public double Quota(Studio s)=>Math.Max(0,Output()*Power.Part*Cut(s)-s.Taken);
    // Even a small queue leaves one server a month for everybody.
    public int Allowed(Studio s,int machine)=>Math.Max(s.Taken<=0?1:0,(int)Math.Min(1e9,Quota(s)/Power.Machines[machine].PF+1e-6));
    void Order(Studio s,double pf){s.Taken+=pf;if(Orders.Count==0)Orders.Add(0);Orders[^1]+=pf;}
    void OpenOrders(){Orders.Add(0);if(Orders.Count>3)Orders.RemoveAt(0);foreach(var s in Studios)s.Taken=0;}
    static double Density(int month){var m=Power.Machines[Power.Newest(month)];return m.TB/m.PF;}
    public double CloudTB()=>Density(Month); // video memory that comes with one PF of the cloud
    public double TB(Studio s)=>Math.Max(0,s.OwnTB()+s.Rented*Density(Month)+s.Leases.Sum(l=>l.Out?-l.TB:l.TB));
    // Makers of servers cannot keep up when everybody needs power at once.
    public double Shortage()=>Math.Clamp(RentPrice()/Fair(),1,1.6);
    public bool Rent(Studio s,double pf){
        if(!Trading(s)||!(pf>=0)||pf>Vacant(s)+s.Rented+1e-6)return false;
        s.Rented=pf;return true;
    }
    // Cloud power for one training. It is given back when the training ends.
    public bool Lend(Studio s,double pf){
        if(!Trading(s)||!(pf>=0)||pf>Vacant(s)+s.Boost+1e-6)return false;
        s.Boost=pf;return true;
    }

    // Clients and training share the pool. Some spare power is kept for busy hours.
    public const double Buffer=1.15,Most=.75;
    public bool Divide(Studio s,double keep,bool balance){
        if(!(keep>=0&&keep<=1))return false;
        s.Keep=keep;s.Balance=balance;Balance(s);return true;
    }
    // The part of the pool that training will have, if it starts now.
    public double Share(Studio s){
        if(!s.Balance)return s.Keep;
        double pf=s.PF();return pf<=0?0:1-Math.Clamp(s.Busy*Buffer/pf,0,Most);
    }
    void Balance(Studio s){
        double share=Share(s),pf=Math.Max(1e-9,s.PF());
        s.Train=Math.Min(share,Asked(s)/pf);
        s.Serve=s.Balance?1-s.Train:1-share;
    }
    // PF that a training can still take this month.
    double Asked(Studio s)=>new[]{s.Project,s.Side}.Sum(p=>{
        if(p?.Now is not {} t)return 0;double ask=t.Work/t.Months;
        // A stage that ends within a month hands the power over to the next one.
        return (1-t.Done)*t.Months<1&&p.Stages.IndexOf(t)+1 is var k&&k<p.Stages.Count?Math.Max(ask,p.Stages[k].Work/p.Stages[k].Months):ask;});
    public double Idle(Studio s)=>Math.Max(0,s.PF()*(1-s.Train)-s.Busy*Buffer);
}
