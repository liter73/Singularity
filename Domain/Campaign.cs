namespace Singularity;

public record Order(string Client,string Goal,int Hours,int Limit,int ErrorCost,int Minimum,int MaxMac=500);
public record Entry(string Code,int Epoch);
public sealed class Studio {
    public int Cash {get;set;}=550;
    public int Wins {get;set;}
    public int Minutes {get;set;}
    public List<Entry> Models {get;set;}=new();
    public int Epoch(string code)=>Models.FirstOrDefault(x=>x.Code==code)?.Epoch??0;
}
public record Quote(Run Model,int Minutes,int Cost);
public record Result(string Name,int Bid,int Loss,int Total,bool Valid,double Accuracy);
public record Round(Result Player,Result Rival,bool Won,string Reason,int Delta);
public sealed class Campaign {
    public static readonly string[] Kits={"2211210","3311310","3311313","3333330","1300210"};
    public static readonly Order[] Orders={
        new("Лотос","Разнести фото каталога по 10 категориям",4,480,9,70),
        new("Маяк","Отобрать транспорт на уличных снимках",2,580,18,80,65),
        new("Контур","Разметить архив изображений для поиска",6,780,32,84),
        new("Полюс","Отсортировать срочную партию снимков",1,480,12,76,30),
        new("Атлас","Проверить автоматическую сортировку фото",7,980,48,86)};
    static readonly Library Data=Library.Default();
    public int Seed {get;set;}=73;
    public Studio You {get;set;}=new(); public Studio Nova {get;set;}=new();
    public int Index {get;set;}
    public int Target {get;set;}=260;
    public List<Round> History {get;set;}=new();
    public bool Finished=>Index>=Orders.Length||You.Cash<100;
    public bool Victory=>Finished&&You.Wins>=3&&You.Cash>=550;
    public Order Job=>Orders[Math.Min(Index,Orders.Length-1)];
    readonly Dictionary<(string,int,int,int), Quote> estimates=new();
    public Quote Plan(Studio s,string code,int epoch=200){
        var id=(code,Seed,s.Epoch(code),epoch);
        if(estimates.TryGetValue(id,out var saved))return saved;
        var run=new Run(Data,code,Seed);
        int old=s.Epoch(code);
        run.Advance(old);
        int time(int e)=>(int)Math.Ceiling(run.Hours*60*e/200);
        int bill(int e)=>(int)Math.Ceiling(Math.Ceiling(run.Hours*e/200)*2.10+time(e)*0.6);
        int next=Math.Max(old,epoch);
        return estimates[id]=new Quote(run,time(next)-time(old),bill(next)-bill(old));
    }
    public bool Train(Studio s,string code,int epoch){
        if(Finished||epoch is not (20 or 200)||epoch<=s.Epoch(code))return false;
        var q=Plan(s,code,epoch);
        if(s.Cash<q.Cost+100||s.Minutes+q.Minutes>Job.Hours*60)return false;
        s.Models.RemoveAll(m=>m.Code==code);
        s.Models.Add(new(code,epoch)); s.Minutes+=q.Minutes; s.Cash-=q.Cost;
        return true;
    }
    Result Offer(Studio s,string code,int price,string name){
        double a=code==null?0:Plan(s,code).Model.Score;
        int loss=(int)Math.Round((100-a)*Job.ErrorCost);
        return new(name,price,loss,price+loss,code!=null&&s.Epoch(code)==200&&a>=Job.Minimum&&new Cell(code).Macs<=Job.MaxMac*1e6&&price+loss<=Job.Limit,a);
    }
    Result Rival(){
        string best=null; int bid=0; double value=0;
        foreach(string code in Kits.Concat(Nova.Models.Select(x=>x.Code)).Distinct()){
            var q=Plan(Nova,code);
            if(q.Minutes>Job.Hours*60||q.Cost+100>Nova.Cash)continue;
            double a=Nova.Epoch(code)==200?q.Model.Score:q.Model.Prediction.Mean;
            if(q.Model.Graph.Macs>Job.MaxMac*1e6||a<Job.Minimum)continue;
            for(int b=100;b<=Job.Limit;b+=20){
                double total=b+(100-a)*Job.ErrorCost;
                if(total>Job.Limit)continue;
                double chance=1/(1+Math.Exp((total-Math.Min(Job.Limit,Target+(100-89)*Job.ErrorCost))/48));
                double profit=b*chance-q.Cost;
                if(profit>value){value=profit;best=code;bid=b;}
            }
        }
        if(best!=null&&Nova.Epoch(best)<200)Train(Nova,best,200);
        return Offer(Nova,best,bid,"Nova");
    }
    public Round Submit(string code,int price){
        if(Finished||price<100||price>1000||code!=null&&You.Epoch(code)!=200)throw new InvalidOperationException();
        var rival=Rival(); var player=Offer(You,code,price,"Вы");
        bool won=player.Valid&&(!rival.Valid||player.Total<rival.Total||player.Total==rival.Total&&Index%2==0);
        string reason=code==null?"Вы пропустили тендер":new Cell(code).Macs>Job.MaxMac*1e6?"Сеть слишком тяжёлая":player.Accuracy<Job.Minimum?"Качество ниже минимума":!player.Valid?"Превышен бюджет клиента":won?"Контракт ваш":player.Total==rival.Total?"Равная стоимость • очередь Nova":"Nova выгоднее клиенту";
        if(won){You.Wins++;You.Cash+=price;}
        if(!won&&rival.Valid){Nova.Wins++;Nova.Cash+=rival.Bid;Target=Math.Min(450,Target+25);}
        if(won)Target=(Target+price)/2;
        You.Cash-=100;Nova.Cash-=100;
        You.Minutes=Nova.Minutes=0;
        var r=new Round(player,rival,won,reason,You.Cash-550-History.Sum(x=>x.Delta));
        History.Add(r);Index++;return r;
    }
}



