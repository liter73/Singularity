using Machines=Singularity.Race.Hardware;

namespace Singularity.Race;

public record Request(int Id,string Name,int Field,int Due,int Pay,int Limit,int ErrorCost,int Pass,int MaxSize);
public record Spec(int Layers,int Width,int Tokens,bool Public=false,string Graph=null){
    public int Size=>CellGraph.Parameters(this);
    public string Label=>(Graph==null?"":"◆ ")+Size+"M · "+(Public?"GPT-2":Tokens+"B");
}
public record Proposal(int RequestId,Spec Spec,int Node,int Price);
public record Estimate(int Start,int Finish,int Cost,int Compute,double Forecast,bool Reuse,int FreeCash,string Block);
public record Job(Proposal Plan,Estimate Quote,double Quality);
public record Weights(Spec Spec,int Field,double Quality);
public record Line(int At,int Sum,string Text);
public record Invoice(int Id,int Due,int Amount);
public record Offer(string Name,int Bid,int Loss,double Quality,string Status){
    public int Total=>Bid+Loss;
}
public record Result(int Id,string Winner,Offer[] Bids);
public sealed partial class Firm {
    public string Name {get;set;}
    public Fleet Hardware {get;set;}=new();
    public int Cash {get;set;}=300000;
    public int Wins {get;set;}
    public int Revenue {get;set;}
    public double Ask {get;set;}=.68;
    public List<Job> Jobs {get;set;}=new();
    public List<Weights> Models {get;set;}=new();
    public List<Invoice> Pending {get;set;}=new();
    public List<Line> Ledger {get;set;}=new();
    public List<Product> Products {get;set;}=new();
    public List<Statement> Reports {get;set;}=new();
    public Draft Blueprint {get;set;}=new();
    public List<Match> Matches {get;set;}=new();
    public List<Trial> Trials {get;set;}=new();
    public List<Study> Research {get;set;}=new();
    public int ProductSales {get;set;}
    public int BestAudience {get;set;}
    public bool Closed {get;set;}
    // A short job can fit before a reserved series. A future tenancy cannot be sold.
    public int StartFor(int node,int now,int duration){
        var study=Active();
        int free=RegularFree(node,now);
        return study!=null&&Machines.Conflicts(study.Node,node)&&free+duration>study.Plan.Start?Math.Max(free,study.Plan.ComputeEnd):free;
    }
    public int Available(int node,int now)=>StartFor(node,now,10000000);
    int RegularFree(int node,int now)=>Jobs.Where(x=>Machines.Conflicts(x.Plan.Node,node)).Select(x=>x.Quote.Finish).Concat(Research.Where(x=>Machines.Conflicts(x.Node,node)).Select(x=>x.End)).Append(now).Max();
}
public static class Calendar {
    public const int Day=1440;
    public static readonly DateTime Origin=new(2019,1,1);
    public static int At(int year,int month,int day)=>(int)(new DateTime(year,month,day)-Origin).TotalMinutes;
    public static int Month(int i)=>(int)(Origin.AddMonths(i)-Origin).TotalMinutes;
    public static string Date(int time)=>Origin.AddMinutes(time).ToString("dd.MM.yy");
    public static readonly string[] Areas={"Поддержка","Новости","Каталог"};
    public static readonly string[] Tasks={"Маршрутизация обращений","Рубрикация новостей","Классификация товаров"};
    public static readonly Spec[] Presets={new(12,768,10),new(24,1024,22),new(36,1280,32)};
    public static bool Available(Spec s,int now)=>!s.Public||s==Presets[0] with{Public=true}&&now>=At(2019,2,14)||s==Presets[1] with{Public=true}&&now>=At(2019,5,31); 
    public static readonly (int Time,string Text,string Entry)[] News={
        (At(2019,2,14),"OpenAI представила GPT-2. Начат поэтапный выпуск.",""),
        (At(2019,5,31),"Май · GPT-2 Medium теперь доступна для адаптации.",""),
        (At(2019,11,5),"Опубликованы веса GPT-2 на 1,5 млрд параметров.",""),
        (At(2020,5,14),"DGX A100 в продаже · 40 ГБ на карту. Первые поставки замедлены.",""),
        (At(2020,5,28),"Опубликована работа о GPT-3 · 175 млрд параметров.",""),
        (At(2020,6,11),"OpenAI запускает API. С июля доступны заказы на API.",""),
        (At(2020,11,2),"В облаке открыт P4d · 8 × A100 за 32,77 $/ч.",""),
        (At(2021,4,12),"Поставщик предлагает DGX Station A100 с четырьмя GPU.",""),
        (At(2021,8,4),"AI21 Studio и Jurassic-1 вышли на рынок.","AI21"),
        (At(2021,11,15),"Открыт общий доступ к платформе Cohere.","Cohere")};
    public static Request Order(int id,int seed){
        int month=id/3,i=id%3,year=month/12;
        var rng=new Random(unchecked(seed*997+id*137));
        int area=(month+i+month/4)%3;
        int due=Month(month)+Day*(month==0?9+i:rng.Next(6,24));
        string[] names={"Вектор","Север","Атлас","Маяк","Кварц","Сфера","Орион","Мост","Волна","Индекс"};
        int limit=i==2?400:month==0?400:month>=2&&rng.Next(5)==0?150:900;
        return new(id,(i==2?"API · ":"")+names[(id+seed%10)%10],area,due,due+Day*rng.Next(8,25),
            (i==2?42000:34000)+year*5000+rng.Next(9)*2000,650+rng.Next(6)*120,
            (limit==150?76:month==0?81:78+year+rng.Next(7)),limit);
    }
}
