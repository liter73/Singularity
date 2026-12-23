using static Singularity.Race.Calendar;
namespace Singularity.Race;

// A character is a set of preferences. Rules, prices of training and the market are the same for everyone.
// Likes follow the order of Niches.All: texts, support, chat, study, code, all in one, automation.
public record Persona(string Name,string Title,string Habit,int Own,int Debt,int Staff,double Margin,double Appetite,int Reserve,double Floor,double[] Likes,double Large=1,double Open=1);
public static class Rivals {
    public static readonly Persona[] All={
        new("OpenAI","Первопроходец","Рано вкладывается в большие модели, хочет быть и в общении, и во «всё в одном». Со временем бросает мелкие заказы.",
            0,0,11000,1,.8,2,.86,new[]{.8,.7,1.5,1,.8,1.6,.9},Large:1.6,Open:.2),
        new("AI21","Мастер текстов","Держится за тексты, бережёт деньги и редко рискует.",
            250000,0,11000,1.05,.35,5,0,new[]{2,.8,.4,1.1,.4,.6,.5},Large:.5),
        new("Cohere","Партнёр для бизнеса","Работает с поддержкой и автоматизацией, просит дороже других и ставит на доверие.",
            350000,0,16000,1.15,.5,4,0,new[]{.7,1.9,.3,.4,.8,.5,1.9}),
        new("Anthropic","За качество","Делает сильные модели для кода и учёбы и не гонится за низкой ценой.",
            900000,300000,38000,1.2,.75,2,0,new[]{.8,.8,.9,1.7,1.9,1,1.1},Large:1.5,Open:.1),
        new("Mistral AI","Быстрая и дешёвая","Открытые модели и низкие цены, почти без запаса денег.",
            300000,600000,52000,.7,.95,1,0,new[]{1.2,1,1.2,1,1.4,.8,.8},Large:.6,Open:2.2),
        new("Google","Поздний гигант","Приходит последним, но с большими деньгами и универсальной моделью.",
            1700000,0,125000,.95,.8,2,0,new[]{.9,1.1,1.1,1.1,1,1.8,1.2},Large:1.7,Open:.1)};
    public static Persona Find(string name)=>Array.Find(All,p=>p.Name==name);
}
public sealed partial class Firm {
    // Monthly pay of a rival's own staff. The player hires people one by one instead.
    public int Overhead {get;set;}
}
public record Lot(string Seller,Net Net,int Price,int Until);
public sealed partial class World {
    // Off in saves made before characters. Those campaigns finish under their own rules.
    public bool Living {get;set;}
    public List<Lot> Lots {get;set;}=new();
    public Persona Character(Firm f)=>Living&&f!=Me?Rivals.Find(f.Name):null;
    // Late studios bring what they raised elsewhere. The borrowed part is repaid like any loan.
    void Endow(Firm f){
        if(Character(f) is not {} p)return;
        if(Labs)Read(f);
        if(p.Own>0)Book(f,p.Own,"Капитал основателей","capital");
        if(p.Name=="Google"){
            var plan=Advise(f,new NetPlan(2,Niches.Writing|Niches.Talk|Niches.Teaching|Niches.Code),2);
            Book(f,-TrainingCost(plan,f),"Обучение · модель, готовая к выходу");
            if(Labs)Unveil(f,new(){Plan=plan,Era=Era(),Power=Predict(f,plan).Power,Name=NewName(f,plan)});
            else f.Nets.Add(new(){Plan=plan,Era=Era()});
        }
        if(p.Debt==0)return;
        const double rate=.115;
        f.Loan=p.Debt;f.Term=24;f.Apr=rate;f.Instalment=(int)Math.Ceiling(p.Debt*(rate/12)/(1-Math.Pow(1+rate/12,-24)));
        Book(f,p.Debt,"Кредит на 24 месяца","capital");
    }
    // Staff grows over the first year. How large it gets differs from campaign to campaign.
    void PayStaff(Firm f){
        if(Character(f) is not {} p)return;
        double size=.3+2.7*Math.Pow(Mix(unchecked(Seed*577+Firms.IndexOf(f)*101),0,1),2);
        f.Overhead=(int)(p.Staff*size*Math.Min(1,(Now-f.Joined)/(365d*Day)));
        Book(f,-f.Overhead,"Штат");
    }
    // The two newest models of a closed studio are offered to the player for three months.
    void Liquidate(Firm f){
        if(!Living||f==Me)return;
        var nets=f.Nets.TakeLast(2).ToArray();
        foreach(var n in nets)Lots.Add(new(f.Name,n,TrainingCost(n.Plan with{Kind=0},Labs?f:null)/2,Period+3));
        Announce(f.Name+" закрывается: закончились деньги."+(nets.Length>0?" Её модели продаются за полцены.":""));
    }
    public string LotBlock(Firm f,int id)=>id<0||id>=Lots.Count||Period>=Lots[id].Until?"Продажа закончилась":!Trading(f)?"До финала не хватит времени":f.Cash<Lots[id].Price?"Не хватает средств":"";
    public bool BuyLot(Firm f,int id){
        if(LotBlock(f,id)!="")return false;
        var lot=Lots[id];Lots.RemoveAt(id);
        Book(f,-lot.Price,"Покупка модели · "+lot.Seller);f.Nets.Add(lot.Net);Employ(f,lot.Net);
        Record(f,"Модель готова · куплена у "+lot.Seller);return true;
    }
}
