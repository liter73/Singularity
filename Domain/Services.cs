using static Singularity.Race.Calendar;
namespace Singularity.Race;

public record ServiceOrder(int Id,string Client,int Field,int Months,int Volume,int Target,int Budget,int ErrorPrice);
public record ServiceBid(int Id,int Model,int Fee,bool Review);
public record ServiceScore(string Company,int Fee,double Quality,int Evaluated);
public record Award(ServiceOrder Order,ServiceScore[] Scores);
public record ServiceMonth(int Month,int Order,int Volume,double Quality,int Paid,int Credit,int Labor,int Compute,int Support){
    public int Net=>Paid-Labor-Compute-Support;
}
public class Agreement {
    public ServiceOrder Order {get;set;}
    public ServiceBid Plan {get;set;}
    public ServiceMonth Bill {get;set;}
    public int Misses {get;set;}
    public int End()=>Order.Id+Order.Months;
    public bool Leaving()=>Misses>0&&Bill?.Credit>0;
}
public sealed partial class Firm {
    public ServiceBid Offer {get;set;}
    public List<Agreement> Clients {get;set;}=new();
    public List<ServiceMonth> ServiceHistory {get;set;}=new();
    public int ServiceCash()=>Clients.Sum(c=>c.Bill?.Net??0);
}
public sealed partial class World {
    public List<Award> Awards {get;set;}=new();
    public ServiceOrder Contract(){
        if(Period+3>=Months||Over)return null;
        var rng=new Random(unchecked(Seed*577+Period*2999));
        string[] names={"Спектр","Горизонт","Сигнал","Океан","Контур","Полюс","Альфа","Панорама","Восток","Линия","Меридиан","Союз"};
        int field=(Period+Period/5)%3,volume=500+rng.Next(9)*125;
        return new(Period,names[(Period+Math.Abs(Seed%12))%12]+" №"+(Period+1),field,
            Math.Min(Months-Period-1,rng.Next(3,7)),volume,80+Period/18+rng.Next(3),
            7500+volume*6+Period/12*500,350+rng.Next(4)*100);
    }
    public static double Accuracy(Weights m,int period,bool review){
        var errors=Products.Audit(m,period,review?5:0);
        return Math.Round(100*(1-errors.Risk(.5)),2);
    }
    public static ServiceScore Score(Firm f,ServiceOrder o,ServiceBid bid){
        double q=Accuracy(f.Models[bid.Model],o.Id+1,bid.Review);
        return new(f.Name,bid.Fee,q,bid.Fee+(int)Math.Round((100-q)*o.ErrorPrice));
    }
    public Award[] RecentAwards(int field)=>Awards.Where(a=>a.Order.Field==field&&a.Scores.Length>0).TakeLast(5).ToArray();
    public static double PriceRatio(Award[] recent)=>recent.Length==0?.93:recent.Average(a=>(double)a.Scores[0].Evaluated/a.Order.Budget);
    public string ServiceBlock(Firm f,ServiceBid b){
        var o=Contract();
        if(o==null||!Firms.Contains(f)||f.Closed||b==null||b.Id!=Period)return "Приём заявок завершён";
        if(f.Clients.Count(c=>c.End()>Period&&!c.Leaving())>=2)return "Оба места заняты действующими договорами";
        if(b.Model<0||b.Model>=f.Models.Count||f.Models[b.Model].Field!=o.Field)return "Обучите модель для этой задачи";
        if(b.Fee<500||b.Fee>o.Budget)return "Цена вне бюджета";
        var score=Score(f,o,b);
        return score.Quality<o.Target?"Точность ниже порога. Включите проверку.":score.Evaluated>o.Budget?"Снизьте цену или сократите ошибки":"";
    }
    public bool BidService(Firm f,ServiceBid b){
        if(ServiceBlock(f,b)!="")return false;
        f.Offer=b;return true;
    }
    public bool WithdrawService(Firm f){
        if(!Firms.Contains(f)||f.Closed||Over||f.Offer==null)return false;
        f.Offer=null;return true;
    }
    public bool ChangeService(Firm f,Agreement c,int index,bool review){
        if(Over||f.Closed||!Firms.Contains(f)||!f.Clients.Contains(c)||c.End()<=Period||c.Leaving()||
            index<0||index>=f.Models.Count||f.Models[index].Field!=c.Order.Field)return false;
        c.Plan=c.Plan with{Model=index,Review=review};return true;
    }
    // A public sample is used at bidding. Monthly workloads and quality shocks
    // are the same for any winner and never supplied to bidding agents.
    public static ServiceMonth ServiceEstimate(Firm f,ServiceOrder o,ServiceBid b,int month,int volume,double shock=0){
        var m=f.Models[b.Model];
        double quality=Math.Clamp(Accuracy(m,month,b.Review)+shock,0,100);
        int credit=(int)Math.Round(b.Fee*Math.Clamp((o.Target-quality)*.20,0,.5));
        int length=Products.Length[o.Field];
        double hours=2*CellGraph.Work(m.Spec,length)*length*volume*1000/4e12/3600;
        return new(month,o.Id,volume,quality,b.Fee-credit,credit,b.Review?volume*3:0,
            (int)Math.Ceiling(3.06*(hours+(f.Knows(8)?12:24))),1200+volume+(month==o.Id+1?f.Onboarding():0));
    }
    void AwardService(ServiceOrder o){
        if(o==null)return;
        var ranked=Firms.Where(f=>!f.Closed&&f.Offer?.Id==o.Id&&f.Clients.Count<2)
            .Select(f=>(Owner:f,Score:Score(f,o,f.Offer))).OrderBy(x=>x.Score.Evaluated)
            .ThenByDescending(x=>x.Score.Quality).ThenBy(x=>(Firms.IndexOf(x.Owner)+Period)%Firms.Count).ToArray();
        Awards.Add(new(o,ranked.Select(x=>x.Score).ToArray()));
        if(ranked.Length>0){
            var best=ranked[0].Owner;
            best.Clients.Add(new(){Order=o,Plan=best.Offer});
            Record(best,$"{o.Client} · договор на {o.Months} мес. по {Sum(best.Offer.Fee)}",true);
        }
        foreach(var f in Firms)f.Offer=null;
    }
    void AllocateServices(Firm f,Func<int,int> local){
        foreach(var c in f.Clients){
            var r=new Random(unchecked(Seed*113+c.Order.Id*719+Period*491));
            int volume=(int)Math.Round(c.Order.Volume*(.8+r.NextDouble()*.5));
            var bill=ServiceEstimate(f,c.Order,c.Plan,Period,volume,r.Next(-16,17)/10d);
            int hours=(int)Math.Ceiling(bill.Compute/3.06);
            c.Bill=bill with{Compute=(int)Math.Ceiling(bill.Compute*(double)local(hours)/hours)};
            if(c.Bill.Credit>0)Record(f,$"{c.Order.Client} · точность {c.Bill.Quality:F1}%, скидка {c.Bill.Credit} $. Проверьте договор.");
        }
    }
    void PayServices(Firm f){
        foreach(var c in f.Clients.ToArray()){
            var b=c.Bill;
            Book(f,b.Paid,"Договор · "+c.Order.Client);
            Book(f,-(b.Compute+b.Labor+b.Support),"Обслуживание · "+c.Order.Client);
            f.ServiceHistory.Add(b);f.Revenue+=b.Paid;c.Bill=null;
            c.Misses=b.Credit>0?c.Misses+1:0;
            if(c.Misses>=2||Period>c.End()){
                Record(f,c.Order.Client+(c.Misses>=2?" · клиент ушёл после двух нарушений подряд":" · договор завершён"));
                f.Clients.Remove(c);
            }
        }
    }
}
