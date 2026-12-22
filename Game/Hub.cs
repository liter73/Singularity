using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int feed,step;
    bool calendarView;
    void Home(){
        Panel(32,97,1216,238);
        T("Следующий шаг",57,132,15,dim);
        Coach();
        var a=w.Me;
        if(Opened==0){
            if(a.Jobs.Count==0&&a.Pending.Count==0)T($"Офис стоит {Cash(Upkeep())} в месяц. Денег хватит {Runway()}.",34,374,17,dim);
            return;
        }
        Goal();Feed();
    }
    void Goal(){
        var a=w.Me;
        Panel(32,352,568,345);
        T("Ваша цель",57,396,24,ink);
        int clients=a.Products.Sum(p=>p.Accounts.Count);
        var (text,value,total,state)=a.Goal switch{
            1 when w.Eras=>("Стать первым по клиентам в двух нишах и зарабатывать в каждой",w.Led(),2,w.Era()==0?"Ниши откроются летом 2020 года":$"{w.Led()} из 2"),
            1=>("Собрать 100 клиентов среди компаний и заработать на них больше соперников",clients,100,$"{clients} из 100"),
            2=>($"Довести стоимость своей доли до {(w.Eras?"3":"1,5")} млн $ и обогнать соперников",a.FounderValue(),w.ValueGoal,Cash(a.FounderValue())),
            3=>("Удерживать три мировых рекорда из шести в конце партии",w.Records(a),3,$"{w.Records(a)} из 3"),
            _=>("Выиграть 18 заказов и стать первым по продажам",a.Wins,18,$"{a.Wins} из 18")};
        int y=Para(text,57,437,515,18,ink);
        T(state,57,y+12,22,cyan);
        Meter(57,y+28,518,value,total,cyan);
        T($"По продажам вы {1+w.Firms.Count(x=>x.Revenue>a.Revenue)}-й из {w.Firms.Count}",57,y+66,16,dim);
        int x=Second("Другая цель",57,628,()=>a.Goal=(a.Goal+1)%(w.Labs?4:3));
        if(w.Labs&&a.Goal==3)Second("Гонка моделей",x,628,ShowRace);
        else if(Opened==2)Second("Рейтинг и цели",x,628,()=>Go(3));
    }
    void Feed(){
        var a=w.Me;
        Panel(616,352,632,345);
        if(Opened<2){T("Что произошло",641,396,24,ink);calendarView=false;}
        else{
            Tab("Что произошло",641,368,170,!calendarView,()=>{calendarView=false;feed=0;});
            Tab("Что впереди",821,368,150,calendarView,()=>{calendarView=true;feed=0;});
            Button("Журнал решений",1066,368,157,42,()=>Go(9));
        }
        var entries=calendarView?w.Market.Where(o=>o.Due>w.Now).Select(o=>(at:o.Due,title:Client(o)+" выберет победителя",tab:0))
            .Concat(a.Pending.Select(p=>(p.Due,"Придёт оплата "+Cash(p.Amount),1)))
            .Concat(a.Research.Select(p=>(p.End,"Модель закончит обучение",5)))
            .Concat(a.Jobs.Where(j=>j.Quote.Finish>w.Now).Select(j=>(j.Quote.Finish,"Модель для заказа будет готова",0)))
            .Concat(a.Hardware.Orders.Select(d=>(d.Due,"Привезут "+Hardware.Catalog[d.Model].Name,6)))
            .Append((Month(w.Period+1),"Начало месяца: доходы и расходы",1)).OrderBy(t=>t.Item1).ToArray():
            w.Log.AsEnumerable().Reverse().Where(Mine).Select(l=>(l.At,l.Text,Target(l.Text))).ToArray();
        feed=Math.Clamp(feed,0,Math.Max(0,(entries.Length-1)/5));
        int y=444;
        foreach(var (at,title,tab) in entries.Skip(5*feed).Take(5)){
            var row=new Rect2(633,y-26,598,38);
            if(row.HasPoint(pointer))Box(633,y-26,598,38,coal,edge);
            T(DayOf(at),643,y,15,dim);Fit(Short(title,440,15),775,y,445,16,title.Contains("на счёт",StringComparison.OrdinalIgnoreCase)?cyan:ink);
            R(643,y+13,578,1,edge);
            Tip(633,y-26,598,38,title);
            hit.Add((row,()=>Open(at,title,tab)));y+=40;
        }
        if(entries.Length>5){
            Button("‹",641,644,45,38,()=>feed--,false,feed>0);
            Button("›",694,644,45,38,()=>feed++,false,feed*5+5<entries.Length);
        }
    }
    // Decisions on orders the player skipped are noise on the home screen.
    bool Mine(Line l){
        var o=w.Results.Where(r=>w.Tender(r.Id).Due==l.At&&Chosen(l.Text,w.Tender(r.Id))).FirstOrDefault();
        return o==null||o.Bids.Any(b=>b.Name==w.Me.Name);
    }
    static bool Chosen(string text,Request o)=>text.StartsWith("«"+o.Name+"» ")||text.StartsWith(o.Name+" · ")&&!text.Contains("заявка принята")&&!text.Contains("готово");
    static int Target(string text)=>text.Contains("Изучено ·")||text.Contains("Открытие ·")||text.StartsWith("Лаборатория")?10:text.StartsWith("Рекорд")||text.Contains("обошла вас")||text.StartsWith("Реванш")||text.Contains("снова впереди")?-12:text.Contains("эпоха")||text.Contains("иша ·")?3:text.Contains("Модель готова ·")||text.Contains("Большая модель")||text.Contains("Обучение ·")?12:text.Contains("договор")||text.Contains("ЦОД")?11:text.Contains("Продукт")?4:text.Contains("готов")?5:9;
    void Open(int at,string title,int tab){
        var a=w.Me;
        int idx=w.Results.FindLastIndex(r=>w.Tender(r.Id).Due==at&&Chosen(title,w.Tender(r.Id)));
        if(idx>=0){Go(2);scroll=w.Results.Count-1-idx;return;}
        if(Opened<2&&tab is not (0 or 4))return;
        if(News.Any(n=>n.Text==title)){Go(10);return;}
        if(title.Contains("на счёт",StringComparison.OrdinalIgnoreCase)){Go(1);ledger=true;return;}
        if(tab==11){OpenBusiness(title.Contains("ЦОД")?1:3);return;}
        if(tab==3){ShowNiches();return;}
        if(tab==-12){ShowRace();return;}
        Go(tab);
        if(tab==1)ledger=true;
        if(tab==5&&a.Research.FirstOrDefault(r=>r.End==at&&r.TrialId>0) is {} study)LoadTrial(a.Trials.First(t=>t.Id==study.TrialId));
        if(tab==0)slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),o=>o.Due==at));
    }
}
