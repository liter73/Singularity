using static Singularity.Race.Calendar;
namespace Singularity.Race;
public record Study(Spec Model,int Field,int Node,int Start,int End,int Cost,double Skill,int TrialId=0);
public record Plan(int Field,int Channel,Spec Model,int Price,int Review,int Capacity){
    public int Key=>Field*3+Channel;
}
public sealed class Product {
    public Plan Live {get;set;}
    public Plan Draft {get;set;}
    public bool AutoPrice {get;set;}
    public bool Retire {get;set;}
    public Statement Bill {get;set;}
    public List<int> Accounts {get;set;}=new();
    public int Key=>(Live??Draft).Key;
}
public record Statement(int Month,int Key,int Clients,int Joined,int Lost,int Refused,int Volume,int Sales,int Inference,int Labor,int Service){
    public int Profit=>Sales-Inference-Labor-Service;
}
public record Metrics(double Miss,double FalseAlarm,double Checked){
    public double Risk(double weight)=>Miss*weight+FalseAlarm*(1-weight);
}
public record Customer(int Id,int Units,bool Private,double Sensitivity,double Manual,double Stakes,double Migration);
public static class Products {
    public static readonly string[] Names={"API","Подписка","Лицензия"};
    public static readonly int[] Step={1,10,100}, DefaultPrice={6,80,600}, Setup={2400,1600,4500};
    public static readonly int[] Length={240,512,96};
    public static int Launch(int channel)=>Setup[channel];
    public static int Charge(Plan p,int units)=>p.Channel==0?p.Price*units:p.Price;
    public static int MaxUnits(Plan p)=>p.Channel==2?int.MaxValue:
        (int)(p.Capacity*720*3600*.22*4e12/(2*CellGraph.Work(p.Model,Length[p.Field])*Length[p.Field]*1000));
    // Units are thousands of documents. Human review catches a disproportionate
    // share of mistakes, bounded by the number of items actually inspected.
    public static Metrics Audit(Weights m,int period,int review){
        double err=Math.Clamp((100-m.AtMonth(period))/100,.02,.40);
        double skew=Math.Clamp((m.Spec.Width-1024)/1150d+(m.Spec.Layers-20)/100d,-.34,.34);
        double checkedPart=review/100d;
        double correction=Math.Min(.85,Math.Min(checkedPart*4,checkedPart/(err*(1+Math.Abs(skew)))));
        return new(err*(1-skew)*(1-correction),err*(1+skew)*(1-correction),checkedPart);
    }
    public static Customer[] Audience(int seed,int period,int field){
        // Stable profiles, changing workload. One buyer may use exactly one supplier.
        var list=new Customer[100+period*3+Math.Max(0,period-18)*4];
        for(int i=0;i<list.Length;i++){
            int id=field*10000+i;
            var rng=new Random(unchecked(seed*9973+id*761));
            bool local=rng.Next(12)==0;
            int volume=local?rng.Next(70,301):rng.Next(2,33);
            double market=new Random(unchecked(seed+id*701+period*173)).NextDouble();
            if(market>.92)volume*=3;
            list[i]=new(id,volume,local,rng.NextDouble(),7+rng.NextDouble()*16,
                22+rng.NextDouble()*52,volume*(.5+rng.NextDouble()*2));
        }
        return list;
    }
    // Different input formats require different amounts of customer-side conversion.
    // Stable per account and vendor, independent of price or company identity.
    public static double Integration(int seed,int firm,Customer c){
        uint v=unchecked((uint)(seed*4111+c.Id*809+firm*1733));
        v=unchecked((v^(v>>16))*0x7feb352du);v=unchecked((v^(v>>15))*0x846ca68bu);
        return (v%6)*c.Units;
    }
    public static double BuyerCost(Plan p,Metrics q,Customer c){
        if(c.Private!=(p.Channel==2))return double.PositiveInfinity;
        double infra=c.Private?c.Units*(.5+p.Model.Size/500d):0;
        return Charge(p,c.Units)+infra+c.Units*c.Stakes*q.Risk(c.Sensitivity);
    }
    public static Statement Report(Plan p,int period,int clients,int units,int joined=0,int lost=0,int refused=0,Firm owner=null){
        int sales=p.Price*(p.Channel==0?units:clients);
        double seconds=2*CellGraph.Work(p.Model,Length[p.Field])*Length[p.Field]*units*1000/4e12;
        int inference=p.Channel==2?0:(int)Math.Ceiling(3.06*(seconds/3600+(owner?.Knows(11)==true?6:12)*p.Capacity));
        int labor=units*p.Review*10*6/100;
        int support=(p.Channel==2?400:180)+clients*(p.Channel==2?105:p.Channel==1?9:owner?.Knows(7)==true?2:4);
        return new(period,p.Key,clients,joined,lost,refused,units,sales,inference,labor,support);
    }
}
