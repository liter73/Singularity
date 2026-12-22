using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int ledgerMode;
    Color Accent=>page switch{5 or 6 or 8 or 10=>new("94b6ff"),_=>cyan};
    void Scorecard(){
        var a=w.Me;
        void Row(int index,string name,string value,int amount,int target){
            int y=229+index*91;
            Box(54,y,435,80,coal,edge);
            T(name,68,y+27,15,dim);Fit(value,68,y+57,405,20,ink);
            Meter(69,y+67,402,amount,Math.Max(1,target),Accent);
        }
        if(page==1){
            var b=a.Books.LastOrDefault();
            int income=b?.Income??0,expense=b?.Expenses??0;
            Row(0,"Продажи за последний закрытый месяц",Cash(income),income,Math.Max(income,expense));
            Row(1,"Операционные расходы",Cash(expense),expense,Math.Max(income,expense));
            Row(2,"Операционный результат",DeltaCash(income-expense),income-expense,income);
            Row(3,"Счета к получению",Cash(a.Pending.Sum(p=>p.Amount)),a.Pending.Count,a.Wins);
        }else if(page==2){
            var bids=w.Results.SelectMany(r=>r.Bids).Where(b=>b.Name==a.Name).ToArray();
            int passed=bids.Count(x=>x.Status=="допуск");
            Row(0,"Участие в завершённых заказах",$"{bids.Length} из {w.Results.Count}",bids.Length,w.Results.Count);
            Row(1,"Подходящие заявки",$"{passed} из {bids.Length}",passed,bids.Length);
            Row(2,"Победы среди допущенных",$"{a.Wins} из {passed}",a.Wins,passed);
            Row(3,"Оплаченные заказы",Cash(a.Mix.Sum(m=>m.Orders)),a.Wins-a.Pending.Count,a.Wins);
        }else{
            Row(0,"Выручка относительно лидера",Cash(a.Revenue),a.Revenue,w.Firms.Max(f=>f.Revenue));
            Row(1,"Выигранные заказы",$"{a.Wins} / 18",a.Wins,18);
            int clients=a.Products.Sum(p=>p.Accounts.Count);
            if(w.Eras)Row(2,"Первое место в нишах",$"{w.Led()} / 2",w.Led(),2);
            else Row(2,"Корпоративные клиенты",$"{clients} / 100",clients,100);
            Row(3,"Стоимость доли основателя",Cash(a.FounderValue()),a.FounderValue(),w.ValueGoal);
        }
    }
    void BalanceSheet(){
        string[] labels={"Все","Ожидаем","Приход","Расход"};
        for(int i=0;i<4;i++){int j=i;Button(labels[i],554+169*i,172,161,39,()=>{ledgerMode=j;scroll=0;},ledgerMode==i);}
        var due=w.Me.Pending.Select(i=>new Line(i.Due,i.Amount,"Ожидается · "+Order(i.Id,w.Seed).Name)).OrderBy(x=>x.At);
        var booked=w.Me.Ledger.AsEnumerable().Reverse();
        var rows=(ledgerMode switch{1=>due,2=>booked.Where(l=>l.Sum>0),3=>booked.Where(l=>l.Sum<0),_=>due.Concat(booked)}).ToArray();
        T("Дата",559,248,14,dim);T("Операция",685,248,14,dim);T("Сумма",1082,248,14,dim);
        Paging(rows.Length,8);
        int y=282;
        foreach(var l in rows.Skip(scroll*8).Take(8)){
            R(555,y+13,663,1,edge);T(Date(l.At),559,y,16,dim);
            Fit(l.Text,685,y,379,16,ink);Fit(DeltaCash(l.Sum),1082,y,141,16,l.Sum>0?cyan:gold);y+=43;
        }
        if(rows.Length==0)T("Здесь пока нет операций.",559,311,18,dim);
    }
}
