namespace Singularity;

// A studio without money does not close at once: the bank lends to it for half a year, and this time is there to put things right.
public sealed partial class Studio {
    public int Owes {get;set;}=-1; // the month when the money ended
    public long Limit {get;set;} // the most the bank lends this time
    public bool Warned {get;set;} // the player has read that the money is running out
    [System.Text.Json.Serialization.JsonIgnore] public long Purse=>Math.Max(0,Cash);
}
public sealed partial class World {
    public const int Grace=6;
    public const double Interest=.02;
    // Months of life at which the player hears about money, and at which the worry is over.
    public const int Worry=6,Relief=9;
    // The bank covers a few months of the expenses the studio has on the day it asks.
    public long Credit(Studio s)=>Math.Max(400_000,4*Running(s));
    public int GraceLeft(Studio s)=>s.Owes<0?Grace:Math.Max(0,s.Owes+Grace-Month);
    // What a studio that loses this much now will lose in one of the next months: a building is paid for only until it is ready.
    double Loss(Studio s,double now,int later)=>Math.Max(0,now-s.Sites.Sum(x=>x.Work is {} w&&w.Due-Month<=later?w.Monthly:0));
    // Months until the money ends if sales and all other expenses stay as they are, and what is left after some months. More is an expense that is still being thought about.
    public double Lasts(Studio s,double more=0){
        double now=s.Cash-Forecast(s)+more,left=s.Purse;int ready=s.Sites.Max(x=>x.Work?.Due-Month)??0;
        for(int i=0;;i++){double loss=Loss(s,now,i);if(i>=ready||left<loss)return loss>0?i+left/loss:double.PositiveInfinity;left-=loss;}
    }
    public double CashIn(Studio s,double months){
        double now=s.Cash-Forecast(s),left=s.Cash;for(int i=0;i<Math.Min(99,months);i++)left-=Loss(s,now,i)*Math.Min(1,months-i);return left;
    }
    void Settle(Studio s){
        void Say(string text)=>Tell(s,text,false,Topic.Money);
        if(s.Cash<0){
            if(s.Owes<0){s.Owes=Month;s.Limit=Credit(s);if(s.Human)Say($"Деньги закончились. Банк даёт в долг до {Dates.Short(s.Limit)} $ на полгода. Если не вернуть долг, студия закроется.");}
            else if(Month-s.Owes>=Grace||s.Cash<-s.Limit){
                if(Spare(s))return;
                s.Closed=true;Mourn(s);s.Offers.Clear();s.Project=null;s.Side=null;
                Tell(s,s.Human?s.Cash<-s.Limit?"Долг банку стал слишком большим. Студия закрыта.":"Долг банку не вернули за полгода. Студия закрыта.":$"{s.Name} закрывается: закончились деньги.",false,s.Human?Topic.Money:Topic.Release);
            }
            else if(s.Human&&GraceLeft(s) is 3 or 1)Say($"До возврата долга банку осталось {(GraceLeft(s)==1?"месяц":"три месяца")}. Не хватает {Dates.Short(-s.Cash)} $.");
            return;
        }
        if(s.Owes>=0){s.Owes=-1;s.Limit=0;if(s.Human)Say("Долг банку возвращён.");}
        if(!s.Human)return;
        double left=Lasts(s);
        if(left>=Relief)s.Warned=false;
        else if(left<Worry&&!s.Warned){s.Warned=true;Say(left<1?"Денег не хватит и на месяц.":$"Денег хватит примерно на {Math.Floor(left):0} мес. В «Финансах» показано, что поможет продержаться.");}
    }
}
