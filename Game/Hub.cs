using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int feed,step;
    bool calendarView;
    static readonly string[] Rooms={"Тендеры","Финансы","Итоги торгов","Рынок моделей","Продукты","Конструктор","Серверная","Главная","Исследования","Журнал решений","Технологии","Бизнес"};
    void Frame(){
        overlay=false;
        R(-192,0,1472,768,navy);
        R(-192,0,192,768,coal);R(-1,0,1,768,edge);
        for(int i=0;i<3;i++)R(-172+i*7,41-i*6,5,10+i*6,cyan);
        T("Singularity",-140,47,21,ink);
        void Nav(int id,int y,string caption=null,Action click=null){
            bool active=page==id;
            var rect=new Rect2(-181,y,170,39);
            if(active||rect.HasPoint(pointer))Box(-181,y,170,39,active?new("193a39"):panel,edge);
            if(active)R(-181,y+7,3,25,cyan);
            var tint=active?cyan:dim;
            void Line(int ax,int ay,int bx,int by)=>DrawLine(new(-164+ax,y+20+ay),new(-164+bx,y+20+by),tint,1.7f,true);
            if(id==7){Line(-8,0,0,-7);Line(0,-7,8,0);Line(-6,0,-6,6);Line(6,0,6,6);Line(-6,6,6,6);}
            else if(id==5||id==8){
                Line(-6,5,0,-6);Line(6,5,0,-6);if(id==8)Line(-6,5,6,5);
                foreach(var v in new[]{new Vector2(0,-6),new(-6,5),new(6,5)})DrawCircle(new Vector2(-164,y+20)+v,3,tint);
            }else if(id==3||id==1||id==10){
                for(int k=0;k<3;k++)R(-171+k*5,y+21-(id==1?2-k:k)*4,3,6+(id==1?2-k:k)*4,tint);
            }else if(id==6||id==4||id==11){
                for(int k=0;k<2;k++)DrawRect(new Rect2(-171,y+13+8*k,14,5),tint,false,1.5f);
                if(id==11)Line(-3,-8,3,-8);
            }else{
                for(int k=0;k<3;k++){Line(-2,-5+k*5,7,-5+k*5);DrawCircle(new(-170,y+15+k*5),1.6f,tint);}
            }
            Hint(rect,Rooms[id]);
            Fit(caption??Rooms[id],-150,y+25,135,16,active?cyan:ink);
            hit.Add((rect,click??(()=>Go(id))));
        }
        Nav(7,81);
        T("РАЗРАБОТКА",-169,148,12,dim);
        Nav(5,160);Nav(8,204,"Лаборатория");Nav(6,248);Nav(10,292,"Древо технологий");
        T("ПРОДАЖИ",-169,363,12,dim);
        Nav(0,375);Nav(4,419);Nav(2,463);
        T("КОМПАНИЯ",-169,535,12,dim);
        Nav(11,569);Nav(1,613);Nav(3,657,"Рынок моделей",()=>OpenDemand(demandField,buyerGroup));
        Nav(9,705);
        R(0,0,1280,73,coal);R(0,72,1280,1,edge);
        void Stat(int x,string label,string value,Color color){
            T(label,x,25,12,dim);Fit(value,x,53,171,20,color);
        }
        Stat(33,"НА СЧЁТЕ",Cash(w.Me.Cash),ink);
        int next=w.Period>=w.Months?w.Me.Cash+w.Me.Pending.Sum(i=>i.Amount):w.Me.Forecast(w.Period);
        Stat(221,"К 1-МУ ЧИСЛУ",Cash(next),next<0?gold:cyan);
        Stat(410,"МОДЕЛИ   /   ШТАТ",$"{w.Me.ModelCount()}   /   {w.Me.Team.Count}",ink);
        Stat(598,w.Sandbox?"ПЕСОЧНИЦА":"КАМПАНИЯ",Origin.AddMinutes(w.Now).ToString("dd.MM.yyyy  HH:mm"),ink);
        Button("Пауза",790,16,74,40,()=>pace=0,pace==0);
        Button("1×",870,16,44,40,()=>pace=360,pace==360,!w.Over);
        Button("8×",920,16,44,40,()=>pace=2880,pace==2880,!w.Over);
        Button("К событию",975,16,126,40,()=>Move(-2),false,!w.Over);
        Button("К новостям",1107,16,141,40,()=>Move(-1),false,!w.Over);
        if(page!=7)Window();
        if(page==5&&!history&&!help){
            string[] names={"Корпус","Архитектура","Размер сети","Данные","Обучение"};
            for(int i=0;i<5;i++){
                int k=i;Button($"{i+1}    {names[i]}",32+i*245,89,235,44,()=>step=k,step==i);
            }
        }else{
            T(page==7?"Обзор компании":Rooms[page],32,122,28,ink);
            Department();
            if(page!=7)Button("‹   На главную",1056,90,192,42,()=>Go(7));
            else{
                Button("Создать модель",767,89,210,44,()=>{Go(5);step=0;guided=true;},true,!w.Over);
                Button("Закрыть месяц  ›",989,89,259,44,()=>Move(Month(w.Period+1)),false,!w.Over);
            }
        }
        DrawCircle(new(41,733),5,note==""?cyan:gold);
        Fit(note==""?w.View().Latest:note,57,739,page==5?721:945,16,note==""?dim:gold);
        if(page!=5){
            Button("Помощь  F1",1010,712,116,40,()=>guide=true);
            Button("Новая игра",1132,712,116,40,()=>reset=true);
        }
    }
    void Home(){
        var a=w.Me;
        Panel(32,151,798,201);Panel(32,365,798,332);Panel(851,151,397,546,true);
        T(a.Books.Count==0?"План на первый месяц":"Денежный поток",55,188,21,ink);
        var books=a.Books.TakeLast(12).ToArray();
        int max=books.Select(b=>Math.Max(b.Income,b.Expenses)).Append(1).Max();
        R(55,305,352,1,edge);
        for(int i=0;books.Length>0&&i<12;i++){
            int x=56+i*29;
            if(i>=books.Length){R(x,215,22,89,coal);continue;}
            var b=books[i];
            int h=b.Income*90/max,d=b.Expenses*90/max;
            R(x,305-h,10,h,cyan);R(x+11,305-d,10,d,gold);
            Tip(x,209,29,100,$"{Origin.AddMonths(b.Month):MM.yyyy}    •    Продажи {Cash(b.Income)}    •    Расходы {Cash(b.Expenses)}");
        }
        if(books.Length==0){
            T("После обязательных платежей",55,232,16,dim);
            int balance=a.Forecast(w.Period);
            T(Cash(balance),55,272,26,balance<0?gold:cyan);
            Meter(55,288,351,balance,Math.Max(1,a.Cash),cyan);
            Fit($"Офис и команда   −{Cash(12000+a.Payroll())} в месяц",55,327,351,16,dim);
        }else{
            T("Поступления",55,333,15,cyan);T("Операционные расходы",195,333,15,gold);
        }
        R(424,173,1,155,edge);
        void Row(int y,string label,string value,int dest){
            T(label,447,y,16,dim);Fit(value,652,y,123,17,ink);T("›",789,y,19,cyan);
            hit.Add((new Rect2(442,y-24,367,32),()=>{if(dest==11)OpenBusiness(1);else Go(dest);}));
        }
        Row(191,"Место по продажам",$"{1+w.Firms.Count(x=>x.Revenue>a.Revenue)} из {w.Firms.Count}",3);
        Row(235,"Продажи за всё время",Cash(a.Revenue),1);
        Row(279,"Ожидаем оплату",Cash(a.Pending.Sum(p=>p.Amount)),2);
        Row(323,"ЦОД в работе",$"{a.Sites.Count(s=>s.Ready())} из {a.Sites.Count}",11);
        Button("События",52,382,168,39,()=>{calendarView=false;feed=0;},!calendarView);
        Button("Ближайшие даты",230,382,196,39,()=>{calendarView=true;feed=0;},calendarView);
        var entries=calendarView?w.Market.Where(o=>o.Due>w.Now).Select(o=>(at:o.Due,title:"Приёмка · "+o.Name+"   /   "+Tasks[o.Field],tab:0))
            .Concat(a.Pending.Select(p=>(p.Due,"Платёж · "+Cash(p.Amount),1)))
            .Concat(a.Research.Select(p=>(p.End,"Завершится обучение · "+Areas[p.Field],5)))
            .Concat(a.Jobs.Where(j=>j.Quote.Finish>w.Now).Select(j=>(j.Quote.Finish,"Готовность · "+j.Plan.Spec.Label,0)))
            .Concat(a.Hardware.Orders.Select(d=>(d.Due,"Поставка · "+Hardware.Catalog[d.Model].Name,6)))
            .Append((Month(w.Period+1),"Закрытие месяца",1)).OrderBy(t=>t.Item1).ToArray():
            w.Log.AsEnumerable().Reverse().Select(l=>(l.At,l.Text,l.Text.Contains("договор")?11:l.Text.Contains("Продукт")?4:l.Text.Contains("готов")?5:l.Text.Contains("ЦОД")?11:9)).ToArray();
        feed=Math.Clamp(feed,0,Math.Max(0,(entries.Length-1)/5));
        Button("‹",672,382,45,38,()=>feed--,false,feed>0);
        Button("›",762,382,45,38,()=>feed++,false,feed*5+5<entries.Length);
        T((feed+1).ToString(),728,407,15,ink);
        int y=454;
        foreach(var (at,title,tab) in entries.Skip(5*feed).Take(5)){
            T(Stamp(at),54,y,14,dim);Fit(title,163,y,586,16,ink);
            Button("›",766,y-23,39,31,()=>{
                int idx=w.Results.FindLastIndex(r=>{var o=w.Tender(r.Id);return o.Due==at&&title.StartsWith(o.Name+" · ");});
                if(idx>=0){Go(2);scroll=w.Results.Count-1-idx;}
                else if(News.Any(n=>n.Text==title))Go(10);
                else if(title.Contains("на счёт",StringComparison.OrdinalIgnoreCase))Go(1);
                else if(tab==11)OpenBusiness(title.Contains("ЦОД")?1:3);
                else {Go(tab);if(tab==5&&a.Research.FirstOrDefault(r=>r.End==at&&r.TrialId>0) is {} study)LoadTrial(a.Trials.First(t=>t.Id==study.TrialId));if(tab==0)slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),o=>o.Due==at));}
            });
            Tip(158,y-23,595,33,title);R(54,y+15,750,1,edge);y+=43;
        }
        if(entries.Length==0)T("Записей пока нет.",55,463,17,dim);
        Button("Тендеры   "+w.Market.Count(Open),54,640,172,40,()=>Go(0));
        Button("Договоры   "+a.Clients.Count+"/2",237,640,181,40,()=>OpenBusiness(3));
        Button("Карта ЦОД",429,640,172,40,()=>OpenBusiness(1));
        Button("Спрос на модели",612,640,194,40,()=>OpenDemand(segment));
        Coach();
        R(877,464,344,1,edge);T(w.Sandbox?"ПОКАЗАТЕЛИ":"ЦЕЛИ СЕЗОНА",877,502,14,gold);
        T($"Победы в торгах      {a.Wins} / 18",877,540,18,ink);
        T($"Компании-клиенты     {a.Products.Sum(p=>p.Accounts.Count)} / 100",877,578,18,ink);
        Meter(877,549,344,a.Wins,18,gold);Meter(877,588,344,a.Products.Sum(p=>p.Accounts.Count),100,cyan);
        Button("Все цели",877,618,142,48,()=>Go(3));
        Button("Финансирование",1029,618,192,48,()=>OpenBusiness(0));
    }
}
