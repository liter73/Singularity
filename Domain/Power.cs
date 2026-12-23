namespace Singularity;

// PF is computing power, TB is video memory, KW is what one unit draws from the wall.
// The first five are real servers with rounded figures. The rest are invented for the years ahead.
public record Machine(string Name,int From,double PF,double TB,double KW,long Price);
public record Batch(int Machine,int Count,int Since,long Paid);
public record Shipment(int Machine,int Count,int Due,long Paid);
public record Place(string Name,string About,int From,double MW,long Price,int Months);
public record Works(int Place,int Due);
// Power promised by a cloud for years ahead. It is paid for even when it stands idle.
public record Lease(double PF,double TB,long Monthly,int Until);

public static class Power {
    public static readonly Machine[] Machines={
        new("DGX-1",Dates.At(2017,10),1,.128,3.5,149_000),
        new("DGX A100",Dates.At(2020,6),2.5,.32,6.5,199_000),
        new("DGX H100",Dates.At(2023,5),8,.64,10.2,400_000),
        new("DGX B200",Dates.At(2025,2),20,1.44,14.3,515_000),
        new("Vera Rubin NVL72",Dates.At(2026,9),500,20.7,190,7_500_000),
        new("Стойка 2028",Dates.At(2028,3),1_300,60,260,14_000_000),
        new("Стойка 2030",Dates.At(2030,1),3_200,160,340,24_000_000)};
    public static readonly Place[] Places={
        new("Офис","Несколько серверов в подсобке",0,.03,0,0),
        new("Серверный зал","Первое отдельное помещение для серверов",0,.4,600_000,3),
        new("Дата-центр","Свой корпус и своя подстанция",0,12,60_000_000,9),
        new("Кампус","Несколько корпусов рядом с электростанцией",Dates.At(2022,1),250,1_100_000_000,12),
        new("Энергокампус","Свои электростанции на гигаватты",Dates.At(2025,6),3_000,12_000_000_000,16)};
    public const double Current=95; // dollars for a kilowatt a month, cooling included
    public const int LeaseMonths=24;
    public static int Newest(int month)=>Array.FindLastIndex(Machines,m=>m.From<=month);
    // A server gets cheaper as it ages, and faster once the next generation is out.
    public static long Price(int machine,int month){
        var m=Machines[machine];double age=Math.Max(0,month-Math.Max(0,m.From))/12d;
        double next=machine+1<Machines.Length?Math.Max(0,month-Machines[machine+1].From)/12d:0;
        return (long)(m.Price*Math.Pow(.88,age)*Math.Pow(.72,next)/1000)*1000;
    }
    public static long Resale(Batch b,int month)=>(long)(Math.Min(b.Paid/Math.Max(1,b.Count),Price(b.Machine,month))*.62*Math.Pow(.85,(month-b.Since)/12d))*b.Count;
    // PF of new servers that all makers together deliver in a month. One studio gets a sixth of it at most.
    public const double Rise=.5,Part=1d/6;
    public static double Output(int month)=>4*(3+Math.Exp(1.07*month/12));
    public static int Lead(int count)=>count<20?1:count<400?2:3;
    // What clouds own in total: the servers of the last months and a little more. One studio gets a sixth here as well.
    public static double Supply(int month)=>60+2.5*Output(month);
}
public sealed partial class Studio {
    public List<Batch> Machines {get;set;}=new(){new(0,1,0,149_000)};
    public List<Shipment> Coming {get;set;}=new();
    public double Taken {get;set;} // PF of new servers ordered this month
    public List<int> Places {get;set;}=new(){0};
    public List<Works> Building {get;set;}=new();
    public double Rented {get;set;} // PF taken from month to month
    public List<Lease> Leases {get;set;}=new();
    // Shares of the pool. What is left after training and clients belongs to trials.
    public double Train {get;set;} // only while something is learning
    public double Serve {get;set;}=.3;

    public double Site()=>Places.Sum(p=>Power.Places[p].MW);
    public double Draw()=>(Machines.Sum(b=>b.Count*Power.Machines[b.Machine].KW)+Coming.Sum(b=>b.Count*Power.Machines[b.Machine].KW))/1000;
    public double OwnPF()=>Machines.Sum(b=>b.Count*Power.Machines[b.Machine].PF);
    public double OwnTB()=>Machines.Sum(b=>b.Count*Power.Machines[b.Machine].TB);
    public double LeasedPF()=>Leases.Sum(l=>l.PF);
    public double PF()=>OwnPF()+Rented+LeasedPF();
    public double Trials()=>Math.Max(0,1-Train-Serve);
}
public sealed partial class World {
    public List<double> Orders {get;set;}=new(); // PF ordered by all studios in the last three months, this one is the last
    // The queue for servers: everybody buys from the same makers, so a rush makes them dearer for all.
    public double Output()=>Power.Output(Month)/Shortage();
    public double Rush()=>Orders.Count==0?0:Math.Clamp(Orders.Sum()/Orders.Count/Output(),0,1);
    public long Price(int machine)=>(long)(Power.Price(machine,Month)*(1+Power.Rise*Rush())/1000)*1000;
    public double Quota(Studio s)=>Math.Max(0,Output()*Power.Part-s.Taken);
    // Even a small queue leaves one server a month for everybody.
    public int Allowed(Studio s,int machine)=>Math.Max(s.Taken<=0?1:0,(int)Math.Min(1e9,Quota(s)/Power.Machines[machine].PF+1e-6));
    void Order(Studio s,double pf){s.Taken+=pf;if(Orders.Count==0)Orders.Add(0);Orders[^1]+=pf;}
    void OpenOrders(){Orders.Add(0);if(Orders.Count>3)Orders.RemoveAt(0);foreach(var s in Studios)s.Taken=0;}
    static double Density(int month){var m=Power.Machines[Power.Newest(month)];return m.TB/m.PF;}
    public double CloudTB()=>Density(Month); // video memory that comes with one PF of the cloud
    public double TB(Studio s)=>s.OwnTB()+s.Rented*Density(Month)+s.Leases.Sum(l=>l.TB);
    public double Crowding()=>Math.Clamp(Studios.Where(s=>!s.Closed).Sum(Hired)/Power.Supply(Month),0,1);
    // Dollars for one PF a month. Shortage years and crowded clouds make it dearer.
    public double RentPrice(){
        int id=Power.Newest(Month);var m=Power.Machines[id];
        double fresh=Math.Clamp((Month-m.From)/9d,0,1); // clouds change generations slowly
        double old=id==0?0:Power.Machines[id-1].Price/Power.Machines[id-1].PF,now=Power.Price(id,Month)/m.PF;
        double unit=id==0?now:old+(now-old)*fresh;
        return unit/13*Shortage()*(1+.8*Crowding());
    }
    // The run for video cards after the first chat assistants.
    public double Shortage()=>Month<Dates.At(2022,12)||Month>=Dates.At(2024,9)?1:1.6;
    static double Hired(Studio s)=>s.Rented+s.Boost+s.LeasedPF();
    // What the clouds still give to this studio, in rent and in contracts together.
    public double Vacant(Studio s)=>Math.Max(0,Power.Supply(Month)*Power.Part-Hired(s));
    public long LeasePrice(double pf)=>(long)(pf*RentPrice()*.7);
    public string BuyBlock(Studio s,int machine,int count){
        if(!Trading(s))return "Партия завершена";
        if(machine<0||machine>=Power.Machines.Length||count<1)return "Выберите серверы";
        var m=Power.Machines[machine];
        if(m.From>Month)return "В продаже с "+Dates.Name(m.From);
        if(s.Draw()+count*m.KW/1000>s.Site()+1e-9)return "Не хватает электричества, нужно новое место";
        int allowed=Allowed(s,machine);if(count>allowed)return allowed==0?"В этом месяце вам больше не продадут":$"В этом месяце вам продадут не больше {allowed} шт.";
        return s.Cash<Price(machine)*count?"Не хватает денег":"";
    }
    public bool Buy(Studio s,int machine,int count){
        if(BuyBlock(s,machine,count)!="")return false;
        long cost=Price(machine)*count;Order(s,count*Power.Machines[machine].PF);
        s.Coming.Add(new(machine,count,Month+Power.Lead(count),cost));Pay(s,-cost,Costs.Machines);return true;
    }
    public int Fits(Studio s,int machine)=>(int)Math.Max(0,Math.Min(Allowed(s,machine),Math.Min((s.Site()-s.Draw())*1000/Power.Machines[machine].KW+1e-6,s.Cash/(double)Price(machine))));
    public bool Sell(Studio s,int batch){
        if(!Trading(s)||batch<0||batch>=s.Machines.Count||s.Machines.Count==1&&s.Rented+s.LeasedPF()==0)return false;
        Pay(s,Power.Resale(s.Machines[batch],Month),Costs.Machines);s.Machines.RemoveAt(batch);return true;
    }
    // One button for a new generation: everything older is sold and the money goes into new servers.
    public (int Count,long Cost) RenewPlan(Studio s){
        int best=Power.Newest(Month);var old=s.Machines.Where(b=>b.Machine<best).ToArray();
        if(old.Length==0)return default;
        double free=s.Site()-s.Draw()+old.Sum(b=>b.Count*Power.Machines[b.Machine].KW)/1000;
        long back=old.Sum(b=>Power.Resale(b,Month)),price=Price(best);
        double wanted=Math.Ceiling(old.Sum(b=>b.Count*Power.Machines[b.Machine].PF)/Power.Machines[best].PF);
        int count=(int)Math.Min(Math.Min(wanted,free*1000/Power.Machines[best].KW+1e-6),(s.Cash+back)/(double)price);
        return (count,count*price-back);
    }
    public bool Renew(Studio s){
        var (count,cost)=RenewPlan(s);
        if(!Trading(s)||count<1)return false;
        int best=Power.Newest(Month);s.Machines.RemoveAll(b=>b.Machine<best);
        s.Coming.Add(new(best,count,Month+Power.Lead(count),count*Price(best)));Pay(s,-cost,Costs.Machines);return true;
    }
    public string BuildBlock(Studio s,int place)=>!Trading(s)?"Партия завершена":place<1||place>=Power.Places.Length?"Выберите место":
        Power.Places[place].From>Month?"Доступно с "+Dates.Name(Power.Places[place].From):s.Building.Count>0?"Дождитесь конца стройки":
        s.Cash<Power.Places[place].Price?"Не хватает денег":"";
    public bool Build(Studio s,int place){
        if(BuildBlock(s,place)!="")return false;
        var p=Power.Places[place];s.Building.Add(new(place,Month+p.Months));Pay(s,-p.Price,Costs.Places);return true;
    }
    public bool Rent(Studio s,double pf){
        if(!Trading(s)||!(pf>=0)||pf>Vacant(s)+s.Rented+1e-6)return false;
        s.Rented=pf;return true;
    }
    // Cloud power for one training. It is given back when the training ends.
    public bool Lend(Studio s,double pf){
        if(!Trading(s)||!(pf>=0)||pf>Vacant(s)+s.Boost+1e-6)return false;
        s.Boost=pf;return true;
    }
    public bool Sign(Studio s,double pf){
        if(!Trading(s)||!(pf>0)||pf>Vacant(s)+1e-6)return false;
        s.Leases.Add(new(pf,pf*Density(Month),LeasePrice(pf),Month+Power.LeaseMonths));
        Tell(s,$"Договор с облаком: {Dates.Short(pf)} ПФ на два года.",false,Topic.Servers);return true;
    }
    public bool Divide(Studio s,double train,double serve){
        if(!(train>=0)||!(serve>=0)||train+serve>1+1e-9)return false;
        s.Serve=serve;if(train>0)s.Plan=train;s.Train=s.Project==null?0:train;return true;
    }
    long PowerBill(Studio s)=>(long)(s.Machines.Sum(b=>b.Count*Power.Machines[b.Machine].KW)*Power.Current);
    void RunPower(Studio s){
        foreach(var c in s.Coming.Where(c=>c.Due<=Month).ToArray()){
            s.Coming.Remove(c);s.Machines.Add(new(c.Machine,c.Count,Month,c.Paid));
            Tell(s,$"Серверы доставлены: {c.Count} × {Power.Machines[c.Machine].Name}.",false,Topic.Servers);
        }
        foreach(var w in s.Building.Where(w=>w.Due<=Month).ToArray()){
            s.Building.Remove(w);s.Places.Add(w.Place);Tell(s,$"Готово новое место: {Power.Places[w.Place].Name.ToLower()}.",false,Topic.Servers);
        }
        Pay(s,-PowerBill(s),Costs.Current);
        Pay(s,-(long)((s.Rented+(s.Project==null?0:s.Boost))*RentPrice()),Costs.Rent);
        Pay(s,-s.Leases.Sum(l=>l.Monthly),Costs.Rent);
        s.Leases.RemoveAll(l=>l.Until<=Month);
    }
}
