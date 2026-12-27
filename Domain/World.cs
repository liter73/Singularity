using System.Text.Json;
using System.Text.Json.Serialization;
namespace Singularity;

public enum Costs{Clients,Investors,Machines,Places,Current,Rent,People,Ads,Spare,Bank,Pacts}
// What a piece of news is about. The player chooses which of them stop the time.
public enum Topic{Other,Model,Niche,Science,Money,Servers,Release}
// Quiet news never stop the time.
public record Note(int Month,string Studio,string Text,bool Quiet=false,Topic About=Topic.Other);
// One line of the books: money by kind for a month.
public record Page(int Month,long Cash,long[] Sums){
    [JsonIgnore] public long Income=>Sums[(int)Costs.Clients];
    [JsonIgnore] public long Running=>-(Sums[(int)Costs.Current]+Sums[(int)Costs.Rent]+Sums[(int)Costs.People]+Sums[(int)Costs.Spare]+Sums[(int)Costs.Bank]);
}
public sealed partial class Studio {
    public const int Kinds=11;
    public string Name {get;set;}
    public long Cash {get;set;}
    public bool Closed {get;set;}
    public bool Human {get;set;} // a person decides here, not the rules of a rival
    public double Owned {get;set;}=1;
    public int LastRound {get;set;}=-9;
    public int Rounds {get;set;}
    public long[] Open {get;set;}=new long[Kinds]; // this month, not yet closed
    public List<Page> Pages {get;set;}=new();
    public long Sales(int months=3)=>Pages.Count==0?0:Pages.TakeLast(months).Sum(p=>p.Income)/Math.Min(months,Pages.Count);
}
// The campaign: studios train their own models and live on them.
public sealed partial class World {
    public int Seed {get;set;}
    public int Month {get;set;}
    public int Edition {get;set;} // rules that wrote the save
    public int Purse {get;set;}=-1; // which purse of its start the campaign began with
    public List<Studio> Studios {get;set;}=new();
    public List<Note> Notes {get;set;}=new();
    [JsonIgnore] public int Left=>Last-Month;
    public bool Trading(Studio s)=>!s.Closed&&Month<Last;
    public const int Now=6; // saves of other rules stay with their version of the game
    public const string NoName="Ваша студия";
    public const int NameLimit=20;
    public static World Create(int seed,string name=NoName,long cash=2_500_000,string home="CA",Mode mode=Mode.Usual){
        var w=new World{Seed=seed,Edition=Now,Mode=mode,Purse=Array.IndexOf(Starts.Of(mode).Purses,cash),Dawns=Opening(mode)};
        w.Bourse=w.Quiet();
        // Whoever comes later finds a world that has lived without him.
        int from=Starts.Of(mode).From;if(from>0){w.Arrive();while(w.Month<from)w.Step();}
        var me=new Studio{Name=name,Human=true,Cash=cash,Sites=[w.Start(States.Get(home))]};
        if(from>0){me.Skilled=w.Learning();w.Study(me);w.Furnish(me,home);w.Debut(me);me.Crew.Engineers=Math.Max(me.Crew.Engineers,Math.Ceiling(Rules.Team(w.Target(me))));}
        // Models without a cloud are the trade of the device studio, the others will learn it years later.
        if(mode==Mode.Devices){foreach(var code in new[]{"distil","llama","pocket"})me.Learn(code,0);me.Ship=false;}
        w.Studios.Insert(0,me);
        w.Tell(me,from>0?"Студия открыта. Первая модель уже готова, её осталось выпустить.":"Студия открыта. Первая задача: собрать свою модель и выпустить её.");
        if(from==0)w.Arrive();w.Suggest(me,null,0);return w;
    }
    public static World Create(Codes.Key key,string name=NoName,string home="CA")=>Create(key.Seed,name,Starts.Of(key.Mode).Purses[key.Purse],home,key.Mode);
    public string Encode()=>JsonSerializer.Serialize(this);
    public static World Decode(string json)=>JsonSerializer.Deserialize<World>(json) is {Studios.Count:>0,Edition:Now} w?Widen(w):throw new FormatException();
    // Older saves have shorter books and fewer niches.
    static World Widen(World w){
        static long[] Full(long[] sums)=>sums.Length>=Studio.Kinds?sums:[..sums,..new long[Studio.Kinds-sums.Length]];
        foreach(var s in w.Studios){s.Open=Full(s.Open);for(int i=0;i<s.Pages.Count;i++)if(s.Pages[i].Sums.Length<Studio.Kinds)s.Pages[i]=s.Pages[i] with{Sums=Full(s.Pages[i].Sums)};}
        if(w.Dawns.Length<Market.Niches.Length)w.Dawns=[..w.Dawns,..Opening(w.Mode)[w.Dawns.Length..]];
        int parts=Market.Niches.Length*Market.Sorts.Length;if(w.FreePart.Length<parts)w.FreePart=[..w.FreePart,..new double[parts-w.FreePart.Length]];
        return w;
    }
    // The world already uses these names for studios and for authors of open models.
    public static string NameBlock(string name)=>string.IsNullOrWhiteSpace(name)?"Введите название":name.Trim().Length>NameLimit?$"Не длиннее {NameLimit} букв":
        Bot.All.Select(p=>p.Name).Concat(Singularity.Commons.Gifts.Select(g=>g.Author)).Any(n=>n.Equals(name.Trim(),StringComparison.OrdinalIgnoreCase))?"Такая студия уже есть":"";
    // News, papers and models keep studios by name, so a new name is written there as well.
    public bool Rename(string name)=>Rename(Me,name);
    public bool Rename(Studio s,string name){
        if(NameBlock(name)!=""||Studios.Any(x=>x!=s&&x.Name.Equals(name.Trim(),StringComparison.OrdinalIgnoreCase)))return false;
        string old=s.Name;s.Name=name=name.Trim();
        for(int i=0;i<Notes.Count;i++)if(Notes[i].Studio==old)Notes[i]=Notes[i] with{Studio=name,Text=Notes[i].Text.StartsWith(old)?name+Notes[i].Text[old.Length..]:Notes[i].Text};
        foreach(var (code,paper) in Papers.ToArray())if(paper.Studio==old)Papers[code]=paper with{Studio=name};
        foreach(var m in Studios.SelectMany(s=>s.Models).Where(m=>m.Owner==old))m.Owner=name;
        foreach(var x in Studios)foreach(var p in new[]{x.Project,x.Side})if(p?.Owner==old)p.Owner=name;
        return true;
    }
    void Tell(Studio s,string text,bool quiet=false,Topic about=Topic.Other)=>Notes.Add(new(Month,s.Name,text,quiet,about));
    void Pay(Studio s,long sum,Costs kind){s.Cash+=sum;s.Open[(int)kind]+=sum;}
    // Investors pay for the sales of a year and love studios that are known for their discoveries. Earlier rounds do not change the price.
    const int Multiple=12;
    public static readonly string[] MeritNames={"Команда и офис","Выручка","Лучшая модель","Разработчики"};
    public static readonly string[] MeritSays={"Столько стоит студия, у которой ещё ничего нет.",$"Средняя выручка последних трёх месяцев, пересчитанная на год и умноженная на {Multiple}.","Чем выше лучшая оценка в тестах, тем дороже студия, даже если модель ещё мало продаётся.","Люди, которые строят на ваших открытых моделях. С каждым годом они ценятся дороже."};
    double[] Parts(Studio s)=>[12_000_000,s.Sales()*12*Multiple,s.Made.Any()?Math.Pow(Math.Max(0,s.Made.Max(m=>m.Scores.Max())-200),2.6)*3:0,s.Fans()*Singularity.Commons.Worth(Month)];
    public double Luster(Studio s)=>1+.03*Math.Min(15,s.Fame);
    public double[] Merits(Studio s)=>[..Parts(s).Select(v=>v*Luster(s))];
    public long Valuation(Studio s)=>(long)(Luster(s)*Parts(s).Sum());
    // The part of a studio that belongs to its founders. The campaign is won by the largest average of the last year.
    public double Stake(Studio s)=>s.Closed?0:Valuation(s)*(Mode==Mode.Alone?1:s.Owned)+Held(s);
    public const int Final=12;
    public double Standing(Studio s)=>s.Closed?0:s.Track.TryGetValue("share",out var past)&&past.Count>0?past.TakeLast(Final).Average():Stake(s);
    public Studio[] Ranking()=>Studios.OrderBy(s=>s.Closed).ThenByDescending(Standing).ToArray();
    public int Place(Studio s)=>1+Array.IndexOf(Ranking(),s);
    // A studio far ahead of the second one alarms the rest: from nothing to one.
    [JsonIgnore] public Studio Leader {get;private set;}
    [JsonIgnore] public double Alarm {get;private set;}
    void Watch(){
        var top=Studios.Where(s=>!s.Closed).Select(s=>(Studio:s,Stake:Stake(s))).OrderByDescending(x=>x.Stake).Take(2).ToArray();
        Leader=top.Length>0?top[0].Studio:null;Alarm=top.Length<2||top[1].Stake<=0?0:Math.Clamp((top[0].Stake/top[1].Stake-1.25)/.75,0,1);
    }
    public string RoundBlock(Studio s)=>!Trading(s)?"Партия завершена":Bound(s,Mode.Alone)?"В этой партии нет инвесторов":s.Models.Count==0?"Инвесторы ждут первую модель":
        Month-s.LastRound<9?$"Следующий раунд через {Span(9-Month+s.LastRound)}":s.Owned<.2?"У основателей осталось слишком мало доли":"";
    // Investors take a fifth of the studio at most.
    public bool Raise(Studio s,double share){
        if(RoundBlock(s)!=""||!(share>0)||share>.2)return false;
        long sum=(long)(Valuation(s)*share/(1-share));
        Dilute(s,1-share);s.LastRound=Month;s.Rounds++;Pay(s,sum,Costs.Investors);
        Tell(s,$"Инвесторы вложили {Dates.Short(sum)} $ за {share:P0} студии.",false,Topic.Money);return true;
    }
    // Cash a month from now if nothing changes.
    public long Forecast(Studio s)=>s.Cash+(long)Outlook(s,OnSale(s)).Sum(l=>l.Soon*l.Pick.Pay*(l.Pick.Way==Way.Deal?1-Market.Staff:1))
        -Payroll(s)-PowerBill(s)-HallBill(s)-WorkBill(s)-(long)((s.Rented+(Lent(s)?s.Boost:0))*Quotes(1)[0])-LeaseBill(s)+(long)Aside(s)+(s.Owes>=0&&s.Cash<0?(long)(s.Cash*Interest):0);
    // News of the whole field have no studio.
    void Report(){
        void News(string text,Topic about)=>Notes.Add(new(Month,"",text,false,about));
        for(int i=0;i<Market.Niches.Length;i++)if(Dawns[i]==Month)News($"Открылась ниша «{Market.Niches[i].Name}». {Market.Niches[i].Buyers}.",Topic.Niche);
        foreach(var m in Power.Machines.Where(m=>m.From==Month))News($"В продаже {m.Name}: {Dates.Short(m.PF)} ПФ за {Dates.Short(m.Price)} $.",Topic.Servers);
        foreach(var p in Power.Standards.Where(p=>p.From==Month&&Month>0))News($"Датацентры теперь можно охлаждать по-новому: {p.Name.ToLower()}. {p.About}",Topic.Servers);
    }
    public void Step(){
        if(Over)return;
        Month++;
        OpenOrders();RunBourse();if(Match!=null)RunMatch();
        // The world publishes first, so that a fresh discovery stays with its studio for a month.
        RunScience();
        foreach(var s in Studios.Where(s=>!s.Closed)){RunPower(s);RunCrew(s);RunTraining(s);RunLab(s);}
        RunCommons();RunMarket();Compare();
        foreach(var s in Studios.Where(s=>!s.Closed).ToArray()){
            Pay(s,-Payroll(s),Costs.People);if(s.Owes>=0&&s.Cash<0)Pay(s,(long)(s.Cash*Interest),Costs.Bank);
            s.Pages.Add(new(Month-1,s.Cash,s.Open));s.Open=new long[Studio.Kinds];
            Settle(s);
        }
        Arrive();Report();
        Watch();
        if(!Over)foreach(var s in Studios.Where(s=>!s.Closed)){if(!s.Human)Bot.Act(this,s);else if(s.Away)Bot.Sit(this,s);Manage(s);}
        Remember();
    }
}
