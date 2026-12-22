using static Singularity.Race.Calendar;
namespace Singularity.Race;

public record Turnover(int Month,int Orders,int Products,int Subscribers,int Rent,int Services){
    public int[] Parts()=>new[]{Orders,Products,Subscribers,Rent,Services};
}
public record Funding(int Amount,int Payment,double Rate,double Share,int Valuation,string Block);
public record CashMonth(int Month,int Income,int Expenses,int Capex,int Funding,int DebtService,int Cash){
    public int Operating=>Income-Expenses;
}
public sealed partial class Firm {
    public List<CashMonth> Books {get;set;}=new();
    public int Loan {get;set;}
    public int Instalment {get;set;}
    public int Term {get;set;}
    public double Apr {get;set;}
    public int Rounds {get;set;}
    public double Ownership {get;set;}=1;
    public int Raised {get;set;}
    public int LastRound {get;set;}=-12;
    public int CapitalIn {get;set;}
    public int Capex {get;set;}
    public int DebtPaid {get;set;}
    public int Receipts {get;set;}
    public int Opening {get;set;}=300000;
    public List<Turnover> Mix {get;set;}=new();
    public bool Tutorial {get;set;}=true;
    public bool Sound {get;set;}
    public int Goal {get;set;}
    public int MonthlySales()=>Books.TakeLast(3).Sum(x=>x.Income)/3;
    // Investors count what is left of niche sales after servers.
    public int NetSales()=>Math.Max(0,MonthlySales()-Listings.Sum(l=>l.Last?.Serving??0));
    public int PreMoney()=>Math.Max(0,600000+NetSales()*36-Loan);
    public int DebtDue()=>Term==0?0:Math.Min(Instalment,Loan+(int)Math.Round(Loan*Apr/12));
    public int FounderValue()=>Closed?0:(int)Math.Round(Ownership*Math.Max(0,Cash+Pending.Sum(i=>i.Amount)-Loan+
        NetSales()*24+Sites.Sum(x=>x.Invested/2)));
}
public sealed partial class World {
    public bool Sandbox {get;set;}
    public static World FreePlay(int seed){
        var w=Start(seed);w.Sandbox=true;
        w.Book(w.Me,1200000,"Капитал песочницы","capital");
        w.Announce("Песочница · 1 500 000 $ · свободная игра до конца 2024 года без условий победы");
        return w;
    }
    public Funding Quote(Firm f,bool equity,int size){
        bool large=size==1;
        int value=f.PreMoney(),amount=equity?(int)(value*(large?1/3d:.2)/1000)*1000:large?250000:100000;
        double rate=(Period>=48?.115:Period>=36?.095:.08)+(large?.015:0);
        int pay=(int)Math.Ceiling(amount*(rate/12)/(1-Math.Pow(1+rate/12,-24)));
        string reason=!Firms.Contains(f)||Over||f.Closed||Period>=Months-1||size is <0 or >1?"Сделка закрыта":
            equity?f.Rounds>=3?"Все три раунда закрыты":Period-f.LastRound<6?"Следующий раунд через "+(6-Period+f.LastRound)+" мес.":
            f.MonthlySales()<(f.Rounds+1)*4500?"Нужны средние продажи от "+(f.Rounds+1)*4500+" $/мес.":
            f.Ownership*value/(value+amount)<.35?"Слишком мало доли у основателей":"":
            f.Loan>0?"Сначала погасите долг":Months-Period<24?"До финала меньше 24 месяцев":
            f.MonthlySales()<pay*1.5?"Нужны средние продажи от "+(int)Math.Ceiling(pay*1.5)+" $/мес.":"";
        return new(amount,equity?0:pay,equity?0:rate,equity?amount/(double)(value+amount):0,value,reason);
    }
    public bool Finance(Firm f,bool equity,int size){
        var q=Quote(f,equity,size);if(q.Block!="")return false;
        if(equity){f.Rounds++;f.LastRound=Period;f.Ownership*=1-q.Share;f.Raised+=q.Amount;}
        else{f.Loan=q.Amount;f.Term=24;f.Apr=q.Rate;f.Instalment=q.Payment;}
        string title=equity?$"Раунд {f.Rounds} · доля инвестора {q.Share:P1}":"Кредит на 24 месяца";
        Book(f,q.Amount,title,"capital");Record(f,title+" · "+q.Amount+" $",true);return true;
    }
    public bool Repay(Firm f){
        if(!Firms.Contains(f)||Over||f.Closed||f.Loan==0||f.Cash<f.Loan)return false;
        Book(f,-f.Loan,"Досрочное погашение","debt");f.Term=f.Instalment=f.Loan=0;f.Apr=0;return true;
    }
    void SnapshotIncome(Firm f){
        int products=f.Products.Sum(p=>p.Bill?.Sales??0)+f.Listings.Sum(l=>l.Bill?.Sales??0),app=f.Usage?.Sales??0;
        int rent=f.Sites.Sum(s=>s.Bill?.Sales??0),services=f.Clients.Sum(c=>c.Bill.Paid);
        f.Mix.Add(new(Period-1,f.Receipts,products,app,rent,services));
    }
    void CloseBooks(Firm f){
        if(f.Term>0){
            int interest=(int)Math.Round(f.Loan*f.Apr/12);
            int principal=f.Term==1?f.Loan:Math.Min(f.Loan,f.Instalment-interest);
            Book(f,-interest,"Проценты","debt");Book(f,-principal,"Тело кредита","debt");
            f.Loan-=principal;f.Term--;
        }
        int spent=f.Opening+f.CapitalIn+f.Receipts-f.Capex-f.DebtPaid-f.Cash;
        f.Books.Add(new(Period-1,f.Receipts,spent,f.Capex,f.CapitalIn,f.DebtPaid,f.Cash));
        f.Opening=f.Cash;f.CapitalIn=f.Receipts=f.Capex=f.DebtPaid=0;
    }
}
