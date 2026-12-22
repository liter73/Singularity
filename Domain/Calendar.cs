using Machines=Singularity.Race.Hardware;

namespace Singularity.Race;

public record Request(int Id,string Name,int Field,int Due,int Pay,int Limit,int ErrorCost,int Pass,int MaxSize,int Context=1024);
public sealed record TextMix(int Dialogue,int Articles){
    public int Reviews=>100-Dialogue-Articles;
    public bool Valid()=>Dialogue is >=0 and <=100&&Articles is >=0 and <=100&&Reviews>=0;
    public string Label=>$"{Dialogue}/{Articles}/{Reviews}";
}
public record Spec(int Layers,int Width,int Tokens,bool Public=false,string Graph=null,int Context=1024,TextMix Corpus=null){
    public int Size=>this==Calendar.Qwen?490:this==Calendar.XL?1558:CellGraph.Parameters(this);
    public string Label=>(Graph==null?"":"◆ ")+Size+"M · "+(Public?this==Calendar.Qwen?"Qwen 2.5":"GPT-2":Tokens+"B")+(Corpus!=null?" · "+Corpus.Label:"")+(Context>1024?" · "+Context/1024+"K":"");
}
public record Proposal(int RequestId,Spec Spec,int Node,int Price);
public record Estimate(int Start,int Finish,int Cost,int Compute,double Forecast,bool Reuse,int FreeCash,string Block);
public record Job(Proposal Plan,Estimate Quote,double Quality,int Vintage=0);
public record Weights(Spec Spec,int Field,double Quality,int Vintage=0){
    public double AtMonth(int period)=>Quality-Math.Max(0,period-Vintage)/18d;
}
public record Line(int At,int Sum,string Text,string Kind="ops");
public record Invoice(int Id,int Due,int Amount);
public record Offer(string Name,int Bid,int Loss,double Quality,string Status){
    public int Total=>Bid+Loss;
}
public record Result(int Id,string Winner,Offer[] Bids);
public sealed partial class Firm {
    // Each projection shares the same immutable design, paid once and indexed by market.
    public int ModelCount()=>Models.Count(m=>m.Spec.Corpus==null||m.Field==0);
    public int Joined {get;set;}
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
        if(Build!=null&&Machines.Conflicts(Build.Node,node)&&free+duration>Build.Start)return Math.Max(free,Build.End);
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
    static readonly System.Globalization.NumberFormatInfo Digits=new(){NumberGroupSeparator="\u00a0"};
    public static string Sum(int amount)=>amount.ToString("#,0",Digits)+" $";
    public static string Date(int time)=>Origin.AddMinutes(time).ToString("dd.MM.yy");
    public static readonly string[] Areas={"Одинаковые вопросы","Проверка утверждений","Тон отзывов"};
    public static readonly string[] Tasks={"Находить одинаковые вопросы","Проверять утверждения по документу","Определять тон отзыва"};
    public static readonly Spec[] Presets={new(12,768,10),new(24,1024,22),new(36,1280,32)};
    public static readonly Spec XL=new(48,1600,40,true);
    public static readonly Spec Qwen=new(24,896,40,true,null,8192);
    public static readonly (Spec Model,int Date)[] Weights={
        (Presets[0] with{Public=true},At(2019,2,14)),(Presets[1] with{Public=true},At(2019,5,31)),
        (Presets[2] with{Public=true},At(2019,8,20)),(XL,At(2019,11,5)),(Qwen,At(2024,9,19))
    };
    public static bool Available(Spec s,int now)=>!s.Public||Weights.Any(x=>x.Model==s&&x.Date<=now);
    public static readonly (int Time,string Text,string Entry)[] News={
        (At(2019,2,14),"OpenAI представила GPT-2. Начат поэтапный выпуск.",""),
        (At(2019,5,31),"Май · GPT-2 Medium теперь доступна для адаптации.",""),
        (At(2019,8,20),"Открыты веса GPT-2 Large · адаптация в заказах и продуктах.",""),
        (At(2019,11,5),"Опубликованы веса GPT-2 на 1,5 млрд параметров.",""),
        (At(2020,5,14),"DGX A100 в продаже · 40 ГБ на карту. Первые поставки замедлены.",""),
        (At(2020,5,28),"Опубликована работа о GPT-3 · 175 млрд параметров.",""),
        (At(2020,6,11),"OpenAI запускает API. С июля доступны заказы на API.",""),
        (At(2020,11,2),"В облаке открыт P4d · 8 × A100 за 32,77 $/ч.",""),
        (At(2021,4,12),"Поставщик предлагает DGX Station A100 с четырьмя GPU.",""),
        (At(2021,6,17),"Опубликована LoRA · можно адаптировать веса без полного оптимизатора.",""),
        (At(2021,8,4),"AI21 Studio и Jurassic-1 вышли на рынок.","AI21"),
        (At(2021,11,15),"Открыт общий доступ к платформе Cohere.","Cohere"),
        (At(2021,12,10),"Память внимания · опубликован алгоритм Рабе и Стаатса.",""),
        (At(2022,1,1),"Новые заказы на документы длиной 4 096 токенов.",""),
        (At(2022,5,27),"FlashAttention · опубликован метод блочного вычисления внимания.",""),
        (At(2022,11,30),"Открыт исследовательский доступ к ChatGPT. Веса закрыты.",""),
        (At(2023,3,14),"Представлен Claude · на рынок выходит Anthropic.","Anthropic"),
        (At(2023,3,15),"PyTorch 2.0 · ускоренное внимание доступно в библиотеке.",""),
        (At(2023,5,1),"Начались поставки DGX H100 · 80 ГБ на GPU.",""),
        (At(2023,5,22),"Опубликован GQA · группировка голов ключей и значений.",""),
        (At(2023,7,26),"AWS P5 · можно арендовать восемь H100.",""),
        (At(2023,9,27),"Вышла Mistral 7B · новый участник рынка Mistral AI.","Mistral AI"),
        (At(2023,12,13),"Открыт Gemini API · Google выходит на рынок кампании.","Google"),
        (At(2024,1,1),"Появились заказы на анализ документов до 8 192 токенов.",""),
        (At(2024,7,23),"Meta открывает семейство Llama 3.1.",""),
        (At(2024,9,19),"Вышла Qwen2.5 · доступна адаптация версии 0.5B.","")};
    public static Request Order(int id,int seed){
        int month=id/3,i=id%3,year=month/12;
        var rng=new Random(unchecked(seed*997+id*137));
        int area=(month+i+month/4)%3;
        int due=Month(month)+Day*(month==0?9+i:rng.Next(6,24));
        string[] names={"Вектор","Север","Атлас","Маяк","Кварц","Сфера","Орион","Мост","Волна","Индекс"};
        int limit=i==2?400:month==0?400:month>=2&&rng.Next(5)==0?150:900;
        int context=month>=36&&i==1?(month>=60&&month%2==0?8192:4096):1024;
        if(context>1024)limit=1600;
        return new(id,(i==2?"API · ":context>1024?"Архив · ":"")+names[(id+seed%10)%10],area,due,due+Day*rng.Next(8,25),
            (i==2?42000:34000)+year*5000+rng.Next(9)*2000+(context>1024?16000:0),650+rng.Next(6)*120,
            (limit==150?76:month==0?81:78+year+rng.Next(7)),limit,context);
    }
}
