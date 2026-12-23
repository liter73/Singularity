using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class Main {
    int feed,step,goalView=-1;
    (string Title,string Body,string Next,Action Act) advice;
    void Home(){Coach();if(homeTab==1)Events();else if(homeTab==2)Goals();else if(w.Over)Finale();else if(told&&w.Story.Count>0)Outcome();else if(w.Case!=null&&!putOff)Decision();else Overview();}
    // Everything that waits for a decision, most urgent first. The first one is the advice of the day.
    List<(string Title,string Sub,string Next,Action Act)> Waiting(){
        var a=w.Me;var list=new List<(string,string,string,Action)>();
        if(w.Over||w.Period>=w.Months)return list;
        void Add(string title,string sub,string next,Action act){if(next!=advice.Next)list.Add((title,sub,next,act));}
        if(a.Fresh>=0&&a.Fresh<a.Nets.Count){int id=a.Fresh;Add("Модель готова",$"«{a.Nets[id].Name}» ждёт вас","Открыть итоги",()=>OpenReport(id));}
        if(a.Listings.Where(l=>l.Bill?.Profit<0).MinBy(l=>l.Bill.Profit) is {} bad)Add("Ниша в убытке",$"«{Niches.All[bad.Niche].Name}», {DeltaCash(bad.Bill.Profit)}","Изменить условия",()=>ShowNiches(bad.Niche));
        if(Enumerable.Range(0,w.Lots.Count).Any(i=>w.LotBlock(a,i)==""&&w.Serves(w.Lots[i].Net).Length>0))Add("Распродажа модели",$"До {DayOf(Month(w.Lots[^1].Until))}","Посмотреть модели",()=>{Go(12);bargains=true;});
        if(a.Sites.FirstOrDefault(s=>!s.Closing&&(s.Paused||s.Ready()&&s.Servers.Count==0)) is {} site)Add("Дата-центр ждёт",site.Zone().Name+(site.Paused?", стройка стоит":", нужен сервер"),"Открыть дата-центр",()=>{OpenBusiness(1);SelectState(site.Region);});
        if(alerts[4])Add("Лаборатория свободна","Можно начать исследование","Выбрать исследование",()=>{Go(10);topic=-1;});
        if(alerts[1]&&Idle()>=0)Add("Модель без дела","Её ждут в одной из ниш","Открыть нишу",()=>ShowNiches(w.Serves(a.Nets[Idle()]).First(k=>a.Listings.All(l=>l.Niche!=k))));
        var orders=w.Market.Where(Open).ToArray();
        if(orders.Length>0)Add(Count(orders.Length,"новый заказ","новых заказа","новых заказов"),"Первый ждёт до "+DayOf(orders.Min(o=>o.Due)),"Посмотреть заказ",()=>Go(0));
        if(w.Contract()!=null&&a.Offer==null&&a.Models.Count>0&&Opened==2&&a.Clients.Count<2)Add("Конкурс на договор",w.Contract().Client,"Открыть конкурс",()=>OpenBusiness(3));
        return list;
    }
    (int At,string Title,int Tab)[] Ahead()=>w.Market.Where(o=>o.Due>w.Now).Select(o=>(at:o.Due,title:"Решение "+Client(o),tab:0))
        .Concat(w.Me.Pending.Select(p=>(p.Due,"Оплата "+Cash(p.Amount),1)))
        .Concat(w.Me.Research.Select(p=>(p.End,"Модель обучится",5)))
        .Concat(w.Me.Run is {} run?[(Month(run.Rest>0&&w.Period<run.Check?run.Check:run.Due),run.Rest>0?"Прогноз модели":"Модель готова",12)]:Array.Empty<(int,string,int)>())
        .Concat(w.Me.Jobs.Where(j=>j.Quote.Finish>w.Now).Select(j=>(j.Quote.Finish,"Модель для заказа",0)))
        .Concat(w.Me.Hardware.Orders.Select(d=>(d.Due,"Привезут "+Hardware.Catalog[d.Model].Name,6)))
        .Append((Month(w.Period+1),"Счета за месяц",1)).Where(x=>x.Item1>w.Now).OrderBy(x=>x.Item1).ToArray();
    void Overview(){
        var a=w.Me;var ahead=Ahead();bool fresh=a.Books.Count<2;
        List(Opened==0?"С чего начать":"Требует внимания");
        // The advice takes a taller card with its reason.
        int x=ListX+14,width=ListW-28,lines=0;string probe="";
        foreach(var word in advice.Body.Split(' ')){if(probe!=""&&Wide(probe+" "+word,14)>width-28){lines++;probe=word;}else probe=probe==""?word:probe+" "+word;}
        int head=Wide(advice.Title,16)>width-28?2:1,h=22+head*22+(lines+1)*21;
        var box=new Rect2(x,listY,width,h);Box(x,listY,width,h,pick,copper,12);
        int y=listY+26;string line="";
        foreach(var word in advice.Title.Split(' ')){if(line!=""&&Len(bold,line+" "+word,16)>width-28){Put(bold,line,x+14,y,16,ink);y+=22;line=word;}else line=line==""?word:line+" "+word;}
        Put(bold,line,x+14,y,16,ink);Para(advice.Body,x+14,y+22,width-28,14,dim);
        hit.Add((box,advice.Act));listY+=Math.Max(h,y+22+lines*21+12-listY)+8;
        if(w.Case!=null)Item(Affairs.Titles[w.Case.Kind],"","Решить до "+DayOf(Month(w.Period+1)-Day),false,()=>putOff=false,null,true,"Вернуться к решению");
        if(Opened==0)Para("После первой оплаты откроются модели и наука, после первого продукта рынок, серверы и команда.",ListX+18,listY+20,ListW-36,14,dim);
        else foreach(var item in Waiting()){if(listY>510)break;Item(item.Title,"",item.Sub,false,item.Act,null,true,item.Next);}
        if(Opened>0){
            var news=w.Log.AsEnumerable().Reverse().Where(Mine).Take(3).Select(l=>(l.Text,Brief(l.At))).ToArray();
            if(news.Length>0&&listY<Top+High-150)Facts("Недавно",news);
        }
        if(fresh){
            var o=w.Market.Where(Open).FirstOrDefault();
            Mid(Opened==0?"Ваша студия открылась":"Первые шаги студии",Opened==0?"Выберите модель для первого клиента, назовите цену и отправьте заявку.":"Когда закончатся два месяца, здесь появится график прибыли.");
            NetArt(Top+130,310,1,["Разбор текста"]);
            if(o!=null)Strip(("Клиент",Client(o),null),("Заплатит","до "+Cash(o.Limit),null),("Выбор",DayOf(o.Due),null));
            else Strip(("Офис в месяц",Cash(Upkeep()),null),("Денег хватит",Runway(),null));
        }else{
            var books=a.Books.TakeLast(12).ToArray();int last=books[^1].Operating,before=books[^2].Operating;
            Mid(books.Length>=12?"Прибыль за год":"Прибыль по месяцам",last<0?before>=0?"Прошлый месяц закрыт с убытком.":"Студия тратит больше, чем зарабатывает.":last>before?"Прошлый месяц лучше предыдущего.":"Прибыль есть, но рост остановился.");
            Columns(books.Select(b=>(double)b.Operating).ToArray(),books.Select(b=>MonthTick(b.Month)).ToArray(),Top+150,290,v=>Cash((int)v));
            Strip((w.Era()>0?"Ниши":"Продукты",(w.Era()>0?a.Listings.Count:a.Products.Count).ToString(),null),("Модели",(w.Labs?a.Nets.Count+a.Models.Count(m=>m.Field==0&&w.NetOf(a,m.Spec)==null):a.ModelCount()).ToString(),null),
                ("Серверы",(a.Hardware.Bays.Count(b=>b!=null)+a.Sites.Sum(s=>s.Servers.Count(d=>d.Due<=w.Now))).ToString(),null),("Команда",a.Team.Count==0?"основатели":a.Team.Count.ToString(),null));
        }
        Live("Студия сегодня");
        int month=a.Books.Count>0?a.Books[^1].Operating:-Upkeep(),place=1+w.Firms.Count(v=>v.Revenue>a.Revenue);
        Stats(("Деньги",Cash(a.Cash),null),(a.Books.Count>0?"За месяц":"В месяц",DeltaCash(month),Tone(month)),("Место",place+"-е из "+w.Firms.Count,null),
            w.Labs?("Слава",$"{a.Lab.Fame:F0} из 100",null):("Победы",a.Wins.ToString(),null));
        Rows("Скоро",ahead.Take(4).Select(e=>(e.Title,Brief(e.At),(Color?)null)).ToArray());
        var goal=Aim(a.Goal);Say("Главная цель: "+char.ToLower(goal.Name[0])+goal.Name[1..]+". Сейчас "+goal.State+".");
        LiveLink("Все цели",()=>{Go(7);homeTab=2;});
        Foot(w.Over?"Партия закончена":advice.Title,!(a.Forecast(w.Period)<0),(advice.Next,advice.Act,true));
    }
    void Events(){
        var lines=w.Log.AsEnumerable().Reverse().Where(Mine).ToArray();
        Mid("События","Нажмите на строку, чтобы открыть подробности.",true);
        feed=Math.Clamp(feed,0,Math.Max(0,(lines.Length-1)/10));int y=Top+92;
        foreach(var l in lines.Skip(feed*10).Take(10)){
            RowBox(y,42,l.Text,()=>Open(l.At,l.Text,Target(l.Text)));
            Cell(DayOf(l.At),0,y+27,false,dim);Cell(l.Text,150,y+27,false,l.Text.Contains("на счёт",StringComparison.OrdinalIgnoreCase)?cyan:ink,false,midW-160);y+=42;
        }
        if(lines.Length>10){Button("‹",midX,Top+High-52,46,36,()=>feed--,false,feed>0);Button("›",midX+54,Top+High-52,46,36,()=>feed++,false,feed*10+10<lines.Length);Put(sans,$"{feed+1} из {(lines.Length+9)/10}",midX+112,Top+High-28,14,dim);}
        Live("Что впереди");
        int next=w.Eras?Array.FindIndex(Niches.EraStart,v=>v>w.Now):-1;
        Stats(("Новая эпоха",next<0?"—":MonthOf(PeriodOf(Niches.EraStart[next])),null),("Конец партии","дек. "+w.LastYear,null));
        Rows("Календарь",Ahead().Take(8).Select(e=>(e.Title,Brief(e.At),(Color?)null)).ToArray());
        if(Opened==2)LiveLink("Журнал решений",()=>Go(9));
        Foot(w.View().Latest,true);
    }
    static int PeriodOf(int time){var d=Origin.AddMinutes(time);return (d.Year-2019)*12+d.Month-1;}
    // Name, what is done, how much of it and what still separates the studio from the goal.
    // The count alone does not win, so a full count with a missing condition names that condition.
    (string Name,string About,double Share,string State,string Need) Aim(int id){
        var g=Tally(id);if(g.Share<1||w.Reached(id))return g;
        g.Share=.99;g.State=id switch{0=>"не первые продажи",1=>"не первая прибыль",_=>w.Me.FounderValue()>w.Firms.Skip(1).Max(f=>f.FounderValue())?"мало прибыли":"есть доля дороже"};return g;
    }
    (string Name,string About,double Share,string State,string Need) Tally(int id){
        var a=w.Me;int clients=a.Products.Sum(p=>p.Accounts.Count);
        return id switch{
            1 when w.Eras=>("Стать первым в двух нишах","Нужно быть первым по клиентам сразу в двух нишах и зарабатывать в каждой.",w.Led()/2d,w.Era()==0?"ниши ещё закрыты":$"{w.Led()} из 2","2 ниши"),
            1=>("Собрать 100 клиентов","Нужно 100 компаний и прибыль от продуктов выше, чем у всех соперников.",clients/100d,$"{clients} из 100","100 клиентов"),
            2=>($"Поднять свою долю до {(w.Eras?"3":"1,5")} млн $","Доля дорожает от прибыли, денег на счёте и дата-центров. Она должна стать самой дорогой среди основателей.",a.FounderValue()/(double)w.ValueGoal,Short(a.FounderValue()),Short(w.ValueGoal)),
            3=>("Удержать три мировых рекорда","Рекорд держит самая сильная модель в мире. К концу партии нужны три рекорда из шести.",w.Records(a)/3d,$"{w.Records(a)} из 3","3 рекорда"),
            _=>("Выиграть 18 заказов","Кроме побед нужны самые большие продажи среди всех студий.",a.Wins/18d,$"{a.Wins} из 18","18 побед")};
    }
    void Goals(){
        var a=w.Me;int count=w.Labs?4:3;if(goalView<0||goalView>=count)goalView=a.Goal;
        List("Цели");
        for(int i=0;i<count;i++){int k=i;var g=Aim(i);Item(g.Name,"",(a.Goal==i?"Главная цель, ":"")+g.State,goalView==i,()=>goalView=k);}
        Facts("Как победить",("Нужно целей","одна"),("Последний день","31 дек. "+w.LastYear),("Прошло",$"{Math.Min(w.Period,w.Months)} из {w.Months} мес."));
        var aim=Aim(goalView);bool chosen=a.Goal==goalView;
        Mid(aim.Name,aim.About);
        Ring(midX+midW/2f,Top+300,130,aim.Share,$"{Math.Floor(Math.Clamp(aim.Share,0,1)*100)}\u00a0%",aim.State);
        Strip(("Сейчас",Capital(aim.State),null),("Нужно",aim.Need,null),("Срок","декабрь "+w.LastYear,null));
        Live("Ваше положение");
        int left=Math.Max(0,w.Months-w.Period);
        Stats(("По продажам",1+w.Firms.Count(v=>v.Revenue>a.Revenue)+"-е место",null),("По цене доли",1+w.Firms.Count(v=>v.FounderValue()>a.FounderValue())+"-е место",null),("Осталось",Often(left),null),("Студий",w.Firms.Count(v=>!v.Closed).ToString(),null));
        Rows("Сколько уже готово",Enumerable.Range(0,count).Select(i=>(Aim(i).Name,$"{Math.Floor(Math.Clamp(Aim(i).Share,0,1)*100)} %",(Color?)(i==a.Goal?glow:null))).ToArray());
        Say(w.Sandbox?"В песочнице победы нет, цели помогают следить за успехами.":"Достаточно выполнить любую цель. Главная всегда видна на первом экране.");
        if(Opened==2)LiveLink("Рейтинг студий",()=>Go(3));
        if(goalView==3)LiveLink("Открыть гонку моделей",ShowRace);
        Foot(chosen?"Это ваша главная цель":"Главную цель можно сменить в любой момент",true,chosen?default:("Сделать главной",()=>a.Goal=goalView,true));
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
        if(idx>=0){Go(2);pastOrder=w.Results.Count-1-idx;return;}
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
