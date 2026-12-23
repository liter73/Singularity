using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// People of the studio and the other studios.
public partial class Main {
    static readonly string[] Loves={"поиском похожих вопросов","проверкой утверждений","тоном отзывов"};
    void Portrait(float x,float y,int id){
        var rng=new Random(id*7919+13);Color[] skins={new("c98a5f"),new("e3b48f"),new("8c5a3c"),new("d9a27a")},hairs={new("332722"),new("6b4a33"),new("a86f3d"),new("4a4038")},coats={new("a9643a"),new("5f8f6b"),new("6b7f9e"),new("7c6a94")};
        var skin=skins[rng.Next(4)];var hair=hairs[rng.Next(4)];var coat=coats[rng.Next(4)];
        DrawCircle(new(x,y),92,pick,true,-1,true);DrawArc(new(x,y),92,0,Mathf.Tau,72,sand,2,true);
        // Shoulders are cut by the frame, so they follow its circle.
        var body=new List<Vector2>();for(int i=0;i<=24;i++){float a=Mathf.Pi*(.16f+.68f*i/24);body.Add(new(x+Mathf.Cos(a)*90,y+Mathf.Sin(a)*90));}
        for(int i=0;i<=12;i++){float a=Mathf.Pi+Mathf.Pi*i/12;body.Add(new(x+Mathf.Cos(a)*60,y+66+Mathf.Sin(a)*36));}
        DrawColoredPolygon(body.ToArray(),coat);
        DrawRect(new Rect2(x-12,y+14,24,26),skin.Darkened(.12f));DrawCircle(new(x,y-12),36,skin,true,-1,true);
        var top=new List<Vector2>();for(int i=0;i<=16;i++){float a=Mathf.Pi+Mathf.Pi*i/16;top.Add(new(x+Mathf.Cos(a)*38,y-14+Mathf.Sin(a)*37));}
        bool side=rng.Next(2)==0;top.Add(new(x+(side?20:34),y-26));top.Add(new(x+(side?-10:8),y-34));top.Add(new(x-30,y-22));DrawColoredPolygon(top.ToArray(),hair);
        if(rng.Next(2)==0){DrawColoredPolygon([new(x-39,y-16),new(x-30,y-20),new(x-28,y+22),new(x-42,y+18)],hair);DrawColoredPolygon([new(x+39,y-16),new(x+30,y-20),new(x+28,y+22),new(x+42,y+18)],hair);}
        foreach(int s in new[]{-1,1})DrawCircle(new(x+s*13,y-10),2.6f,new Color("332722"),true,-1,true);DrawArc(new(x,y+2),9,.5f,Mathf.Pi-.5f,12,new Color("6b3b28"),2,true);
    }
    void TeamTab(){
        bool hire=scienceTab==0;var a=w.Me;var list=hire?w.Applicants.ToArray():a.Team.Select(c=>c.Person).ToArray();personIndex=Math.Clamp(personIndex,0,Math.Max(0,list.Length-1));
        List(hire?"Кандидаты":"Ваши люди");
        int from=personIndex/6*6;
        for(int i=from;i<Math.Min(from+6,list.Length);i++){
            int k=i;var v=list[i];var bid=a.Bids.Find(x=>x.Id==v.Id);var deal=a.Team.Find(x=>x.Person.Id==v.Id);
            Item(v.Name,Cash(bid?.Salary??deal?.Salary??v.Ask),v.Title+(bid!=null?", вы позвали":deal?.Leaving==true?", уходит":""),personIndex==i,()=>{personIndex=k;plus=(bid?.Salary??v.Ask)-v.Ask;},bid!=null?cyan:deal?.Leaving==true?gold:null);
        }
        if(list.Length>6){Button("‹",ListX+14,listY,44,34,()=>personIndex=from-1,false,from>0);Button("›",ListX+66,listY,44,34,()=>personIndex=from+6,false,from+6<list.Length);}
        Facts("Расходы на людей",("Офис и основатели",Cash(12000)),("Зарплаты",Cash(a.Payroll())),("С предложениями",Cash(12000+a.Committed())));
        if(list.Length==0){
            Para(hire?"Сейчас никто не ищет работу. Новые кандидаты появятся 1-го числа.":"Пока в студии только основатели.",ListX+18,listY+20,ListW-36,15,dim);
            Mid(hire?"Кандидатов нет":"Основатели справляются сами",w.Labs?"Лаборатория работает и без найма, но медленно. Один опытный специалист примерно удваивает её скорость.":"Новые люди сокращают сроки исследований и проверок.");
            for(int i=0;i<3;i++)Portrait(midX+midW*(i+.5f)/3,Top+290,900+i);
            Live("Команда");Stats(("Людей","0",null),("Скорость",w.Labs?One(w.Speed(a,0)):"—",null));Say("Зарплата списывается 1-го числа за весь месяц.");Foot("В студии только основатели",true,hire?default:("Посмотреть кандидатов",()=>{scienceTab=0;personIndex=0;},true));return;
        }
        var p=list[personIndex];var offer=a.Bids.Find(x=>x.Id==p.Id);var contract=a.Team.Find(x=>x.Person.Id==p.Id);
        Mid($"{p.Name}, {p.Title.ToLower()}",$"Опыт {Count(p.Years,"год","года","лет")}. Интересуется {Loves[p.Interest]}.");
        Portrait(midX+112,Top+268,p.Id);int save=midX,room=midW;midX+=240;midW-=240;
        if(w.Labs){Put(bold,"Помощь по веткам",midX,Top+170,16,ink);Bars(Topics.Branches.Select((b,i)=>(b,w.Hands(p,i),One(w.Hands(p,i)),Topics.Expert[i]==p.Role)).ToArray(),Top+212,42,120);Put(sans,"Основатели дают каждой ветке 4.",midX,Top+430,14,dim);}
        else{Put(bold,"Что умеет",midX,Top+190,16,ink);Para(p.Role switch{0=>$"Готовит исследование за {Math.Max(2,6-p.Years/2)} дней и разбирает результат за два.",1=>$"Настраивает запуск за {Math.Max(30,110-p.Years*9)} минут.",_=>"Делает выборку больше, поэтому выводы точнее."},midX,Top+222,midW,16,dim);}
        midX=save;midW=room;double pace(Specialist s)=>Topics.Expert.Select((_,i)=>w.Hands(s,i)).Average();
        if(hire){
            plus=Math.Clamp(plus,0,p.Ask);int amount=p.Ask+plus,monthly=12000+a.Committed()-(offer?.Salary??0)+amount;bool poor=monthly>a.Cash;
            Strip(("Просит",Cash(p.Ask),null),("Ответ",DayOf(Month(w.Period+1)),null),("Лучше всего в ветках",w.Labs?string.Join(", ",Topics.Branches.Where((_,i)=>Topics.Expert[i]==p.Role)).ToLower():p.Title.ToLower(),null));
            Live("Если нанять");Stats(("Все зарплаты",Cash(monthly-12000),null),("Денег хватит",$"на {Math.Floor(a.Cash/(double)monthly):F0} мес.",poor?gold:null),("Людей станет",(a.Team.Count+1).ToString(),null),("Ускорение",w.Labs?"+"+One(pace(p)):"—",w.Labs?cyan:null));
            SlideCard("Предложить оклад",Cash(amount),p.Ask,p.Ask*2/500*500+p.Ask%500>p.Ask*2?p.Ask*2-500:p.Ask+p.Ask/500*500,500,amount,v=>plus=v-p.Ask);
            Say("Кандидат сравнит оклады"+(w.Labs?", темы исследований и славу студий.":", темы исследований и открытые работы.")+" Больше просьбы предлагают, когда есть соперники.");
            Foot(poor?"Не хватает денег на такой оклад":offer!=null?"Предложение отправлено, ответ "+DayOf(Month(w.Period+1)):"Кандидат ждёт предложений",!poor,(offer==null?"Предложить работу":"Изменить предложение",()=>{if(w.OfferJob(a,p.Id,amount))note="Ответ придёт 1-го числа.";},!w.Over&&!poor&&offer?.Salary!=amount),offer!=null?("Отозвать",()=>{w.CancelOffer(a,p.Id);plus=0;},!w.Over):default);
        }else{
            bool locked=a.Active()?.Crew.Contains(p.Id)==true||a.Build?.Crew.Contains(p.Id)==true;
            Strip(("Зарплата",Cash(contract.Salary),null),("В студии с",DayOf(contract.Since)+" "+Origin.AddMinutes(contract.Since).Year,null),("Сейчас",contract.Leaving?"уходит в конце месяца":locked?"занят проектом":w.Labs?a.Lab.Plan.Count>0?"исследует":"ждёт задания":"свободен",contract.Leaving?gold:null));
            Live("Команда");Stats(("Людей",a.Team.Count.ToString(),null),("Зарплаты",Cash(a.Payroll()),null),("Скорость",w.Labs?One(w.Speed(a,Array.IndexOf(Topics.Expert,p.Role))):"—",null),("Слава",w.Labs?$"{a.Lab.Fame:F0} из 100":"—",null));
            Say(w.Labs?"Каждый человек ускоряет всю лабораторию, но в своих ветках помогает почти вдвое больше.":"В серию назначается самый опытный сотрудник каждой специальности.");LiveLink("Посмотреть кандидатов",()=>{scienceTab=0;personIndex=0;plus=0;});
            Foot(contract.Leaving?"Человек уходит в конце месяца":"При уходе оплачивается весь месяц",!contract.Leaving,contract.Leaving?("Оставить в команде",()=>w.Notice(a,p.Id),!w.Over):default,!contract.Leaving?("Попрощаться",()=>w.Notice(a,p.Id),!locked&&!w.Over):default);
        }
    }

    string Fate_()=>w.Me.Closed?"Студия закрылась":w.Over?w.Sandbox?"Песочница окончена":w.Victory?"Вы победили":"Партия окончена":"Кто впереди";
    string Ending()=>w.Me.Closed?"Не хватило денег на выплаты. Начните заново из меню.":!w.Over?"Нажмите на студию, чтобы узнать о ней больше.":w.Sandbox?"Спасибо за игру. Начать заново можно из меню.":!w.Victory?"Ни одна цель не достигнута. Начните заново из меню.":
        w.CapitalLead?"Ваша доля самая дорогая среди основателей.":w.ModelLead?"Ваши рекорды в гонке моделей никто не побил.":(w.Eras?w.NicheLead:w.ProductLead)?w.Eras?"Вы первые по клиентам сразу в двух нишах.":"Ваши продукты приносят больше, чем у всех соперников.":"Вы лучшие по продажам и выиграли 18 заказов.";
    int rankBy;
    void RatingTab(){
        var a=w.Me;Mid(Fate_(),Ending(),true,w.Over&&w.Victory?cyan:null);
        Func<Firm,int> value=rankBy==0?f=>f.FounderValue():rankBy==1?f=>f.Revenue:f=>f.Listings.Sum(l=>(l.Bill??l.Last)?.Clients??0)+f.Products.Sum(p=>p.Accounts.Count);
        string[] kinds=["Цена доли","Продажи","Клиенты"];for(int i=0;i<3;i++){int k=i;Button(kinds[i],midX+i*150,Top+94,140,38,()=>rankBy=k,rankBy==i);}
        var rows=w.Firms.OrderByDescending(value).ToArray();int y=Top+186,gap=Math.Min(56,322/rows.Length);
        Bars(rows.Select(f=>(f==a?"Вы":f.Name+(f.Closed?", закрылась":""),(double)Math.Max(0,value(f)),rankBy==2?Num(value(f)):Short(value(f)),f==a)).ToArray(),y,gap,230);
        for(int i=0;i<rows.Length;i++){int id=w.Firms.IndexOf(rows[i]);if(id>0)Link(new Rect2(midX-6,y-24+i*gap,midW+12,gap-6),rows[i].Name,()=>OpenStudio(id));}
        int place=Array.IndexOf(rows,a),ahead=place>0?value(rows[place-1])-value(a):0;var aim=Aim(a.Goal);
        Strip(("Ваше место",$"{place+1}-е из {rows.Length}",place==0?cyan:null),(place>0?"До следующего места":"Отрыв",rankBy==2?Num(place>0?ahead:rows.Length>1?value(a)-value(rows[1]):0):Short(place>0?ahead:rows.Length>1?value(a)-value(rows[1]):0),null),("Главная цель",aim.State,null));
        Live("Ваш путь");
        Stats(("Цена доли",Short(a.FounderValue()),null),("Доля",$"{a.Ownership*100:F0} %",null),("Побед",a.Wins.ToString(),null),w.Labs?("Рекордов",w.Records(a).ToString(),null):("Осталось",Often(Math.Max(0,w.Months-w.Period)),null));
        int money=a.Cash+a.Pending.Sum(i=>i.Amount)-a.Loan,sales=a.NetSales()*24,halls=a.Sites.Sum(s=>s.Invested/2),sum=Math.Max(1,Math.Max(0,money)+sales+halls);
        Rows("Из чего цена студии",("Продажи",$"{100*sales/sum} %",null),("Деньги на счёте",$"{100*Math.Max(0,money)/sum} %",null),("Дата-центры",$"{100*halls/sum} %",null));
        Say("Цель: "+char.ToLower(aim.Name[0])+aim.Name[1..]+". Сейчас "+aim.State+".");LiveLink("Выбрать главную цель",()=>{Go(7);homeTab=2;});
        Foot(w.Over?Fate_():$"Вы на {place+1}-м месте из {rows.Length}",!a.Closed,w.Over?("Новая игра",()=>reset=true,true):default);
    }
    void OpenStudio(int id){Go(3);rivalTab=0;compareFirm=Math.Clamp(id,1,Math.Max(1,w.Firms.Count-1));}
    static readonly string[] Sources={"Заказы","Продукты и ниши","Приложение","Дата-центры","Договоры"};
    void StudiosTab(){
        var a=w.Me;if(w.Firms.Count<2){Mid("Соперников пока нет","Другие студии появятся позже.",true);NetArt(Top+130,310,0,["Рынок"]);Live("Соперники");Stats(("Студий","0",null));Foot("Вы одни на рынке",true);return;}
        compareFirm=Math.Clamp(compareFirm,1,w.Firms.Count-1);List("Студии");
        for(int i=1;i<w.Firms.Count;i++){int k=i;var v=w.Firms[i];Item(v.Name,v.Closed?"закрылась":w.Nemesis==v.Name?"соперник":"",Rivals.Find(v.Name)?.Title??"Студия",compareFirm==i,()=>compareFirm=k,v.Closed?gold:copper);}
        var open=Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()&&w.Leader(i)!=null).ToArray();
        if(open.Length>0&&listY<470)Facts("Первые в нишах",open.OrderByDescending(i=>w.NicheSize(i,w.Period)).Take(3).Select(i=>(Niches.All[i].Name,w.Leader(i)==a?"вы":w.Leader(i).Name)).ToArray());
        var f=w.Firms[compareFirm];var habit=Rivals.Find(f.Name);
        Mid(habit!=null?$"{f.Name}: {habit.Title.ToLower()}":f.Name,f.Closed?"Студия закрылась и больше не продаёт модели.":habit?.Habit??"");
        var mine=f.Listings.Where(l=>(l.Bill??l.Last)?.Clients>0).OrderByDescending(l=>(l.Bill??l.Last).Clients).ToArray();
        if(mine.Length>0){Put(bold,"Клиенты в нишах",midX,Top+136,16,ink);Bars(mine.Select(l=>(Niches.All[l.Niche].Name,(double)(l.Bill??l.Last).Clients,Num((l.Bill??l.Last).Clients),w.Leader(l.Niche)==f)).ToArray(),Top+178,48,200);}
        else{
            var sums=new double[5];foreach(var m in f.Mix.TakeLast(12)){var p=m.Parts();for(int j=0;j<5;j++)sums[j]+=p[j];}
            Put(bold,"Доходы за последний год",midX,Top+136,16,ink);if(sums.Sum()>0)Bars(Sources.Select((s,i)=>(s,sums[i],Short((int)sums[i]),sums[i]==sums.Max())).ToArray(),Top+178,48,200);else Cell("Доходов пока не было.",0,Top+180,false,dim);
        }
        Strip(("Продуктов",f.Products.Count.ToString(),null),("Дата-центров",f.Sites.Count.ToString(),null),("Моделей",f.Nets.Count.ToString(),null),("Договоров",f.Clients.Count.ToString(),null));
        Live("Что о ней известно");
        Stats(("Продажи",Short(f.Revenue),null),("Доля хозяев",Short(f.FounderValue()),null),("Ниш",mine.Length.ToString(),null),("Побед",f.Wins.ToString(),null));
        var news=w.Log.AsEnumerable().Reverse().Where(l=>(l.Text.StartsWith(f.Name+" ")||l.Text.Contains("("+f.Name+")"))&&Story(l).Weight>0).Take(3).ToArray();
        if(news.Length>0){Put(bold,"Последние новости",LiveX+18,liveY+14,15,ink);liveY+=26;foreach(var n in news){Say(Brief(n.At)+". "+Capital(Story(n).Text.Replace(f.Name+" ","")));liveY+=2;}}
        if(w.Labs&&!f.Closed&&w.Nemesis!=f.Name&&w.NemesisBlock(f.Name)==""&&liveY<Top+High-60)LiveLink("Сделать главным соперником",()=>w.Challenge(f.Name));
        Foot(f.Closed?"Студия закрылась":f.Revenue>a.Revenue?"Эта студия продаёт больше вас":"Вы продаёте больше",f.Closed||f.Revenue<=a.Revenue,w.Labs&&OpenAt(3)?("Сравнить модели",ShowRace,true):default);
    }
    // Clients of every studio in every niche. Darker cells mean a larger share.
    void MapTab(){
        var a=w.Me;var firms=w.Firms.Where(f=>!f.Closed).ToArray();var open=Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()).ToArray();
        int Clients(Firm f,int i)=>f.Listings.Find(l=>l.Niche==i) is {} l?(l.Bill??l.Last)?.Clients??0:0;
        Mid("Кто где продаёт","Чем темнее клетка, тем больше доля студии в нише.",true);
        int left=250,step=(midW-left)/firms.Length,y=Top+128;Heads(Top+114,firms.Select((f,k)=>(f==a?"Вы":f.Name,left+(k+1)*step-14,true)).Prepend(("Ниша",0,false)).ToArray());
        foreach(int i in open){
            int id=i,all=firms.Sum(f=>Clients(f,i));RowBox(y,56,Niches.All[i].Name,()=>ShowNiches(id));
            Cell(Niches.All[i].Name,0,y+34,false,null,true,left-10);
            for(int k=0;k<firms.Length;k++){int n=Clients(firms[k],i);if(n==0)continue;Box(midX+left+k*step+3,y+3,step-6,49,new Color("f7efe3").Lerp(new Color("d59f77"),(float)n/all),new Color("f7efe3").Lerp(new Color("d59f77"),(float)n/all),7);Cell(Num(n),left+(k+1)*step-14,y+34,true,null,firms[k]==a);}
            y+=56;
        }
        Live("Где есть место");
        Stats(("Ваши клиенты",Num(open.Sum(i=>Clients(a,i))),null),("Вы первые","в "+w.Led(),null),("Студий",firms.Length.ToString(),null),("Покупателей",Num(open.Sum(i=>w.NicheSize(i,w.Period))),null));
        var free=open.Select(i=>(i,n:Math.Max(0,w.NicheSize(i,w.Period)-firms.Sum(f=>Clients(f,i))))).OrderByDescending(v=>v.n).Take(4).ToArray();
        Rows("Ещё без модели",free.Select(v=>(Niches.All[v.i].Name,Num(v.n),(Color?)null)).ToArray());
        LiveLink($"Открыть «{Niches.All[free[0].i].Name}»",()=>ShowNiches(free[0].i));Say("Свободные покупатели считают нынешние предложения дорогими или слабыми.");
        Foot("Нажмите на строку, чтобы открыть нишу",true);
    }
    static readonly Color[] SourceTint={new("a9643a"),new("5f8f6b"),new("6b7f9e"),new("c79a3c"),new("7c6a94")};
    void IncomeTab(){
        var a=w.Me;Mid("Откуда приходят деньги","Продажи без кредитов и инвестиций.",true);
        Button("3 месяца",midX+midW-300,Top+20,140,38,()=>allMonths=false,!allMonths);Button("Всё время",midX+midW-150,Top+20,140,38,()=>allMonths=true,allMonths);
        var rows=w.Firms.Select((firm,id)=>{var sums=new int[5];foreach(var m in firm.Mix.Where(v=>allMonths||v.Month>=Math.Min(w.Period,w.Months)-3)){var p=m.Parts();for(int j=0;j<5;j++)sums[j]+=p[j];}return (firm,id,sums,total:sums.Sum());}).OrderByDescending(r=>r.total).ToArray();
        float x=midX;for(int i=0;i<5;i++){Box(x,Top+104,14,14,SourceTint[i],SourceTint[i],4);Put(sans,Sources[i],x+21,Top+117,15,dim);x+=Len(sans,Sources[i],15)+48;}
        int max=Math.Max(1,rows.Max(r=>r.total)),y=Top+146,gap=Math.Min(58,420/rows.Length);compareFirm=Math.Clamp(compareFirm,0,w.Firms.Count-1);
        foreach(var r in rows){
            var box=new Rect2(midX-8,y,midW+16,gap-6);bool on=compareFirm==r.id;if(on||box.HasPoint(pointer))Box(midX-8,y,midW+16,gap-6,on?pick:over,on?copper:over,10);
            Put(r.firm==a?bold:sans,r.firm==a?"Вы":r.firm.Name,midX+4,y+gap/2+3,16,ink);float at=midX+170;
            for(int j=0;j<5;j++){float len=(midW-310f)*r.sums[j]/max;if(len>=1){Box(at,y+gap/2-14,Math.Max(2,len-2),24,SourceTint[j],SourceTint[j],4);Tip((int)at,y,(int)len,gap-6,$"{Sources[j]}: {Cash(r.sums[j])}.");}at+=len;}
            string s=Short(r.total);Put(bold,s,midX+midW-6-Len(bold,s,15),y+gap/2+3,15,ink);Link(box,r.firm.Name,()=>compareFirm=r.id);y+=gap;
        }
        var chosen=rows.First(r=>r.id==compareFirm);YearBars(chosen.firm,y+16);Live(chosen.firm==a?"Ваши доходы":chosen.firm.Name);
        Stats(("Всего",Short(chosen.total),null),("Дата-центры",chosen.firm.Sites.Count.ToString(),null),("Договоры",chosen.firm.Clients.Count+" из 2",null),("Людей",chosen.firm.Team.Count.ToString(),null));
        Rows("Источники",Sources.Select((s,i)=>(s,chosen.total==0?"0 %":$"{100d*chosen.sums[i]/chosen.total:F0} %",(Color?)(chosen.sums[i]==chosen.sums.Max()&&chosen.total>0?glow:null))).ToArray());
        if(chosen.firm.Sites.Count>0&&!chosen.firm.Closed)LiveLink("Дата-центры на карте",()=>{OpenBusiness(1);layer=chosen.firm==a?0:1;company=Math.Max(0,w.Firms.Skip(1).Where(v=>!v.Closed).ToList().IndexOf(chosen.firm)+1);SelectState(chosen.firm.Sites[0].Region);});
        if(chosen.id>0)LiveLink("Подробнее о студии",()=>OpenStudio(chosen.id));
        Foot("Нажмите на студию, чтобы увидеть её доходы",true);
    }
    // Income of one studio month by month, in the colours of the sources above.
    void YearBars(Firm f,int top){
        var months=f.Mix.Where(v=>v.Month<=w.Period).TakeLast(12).ToArray();int h=Top+High-top-84;if(months.Length<2||h<70)return;
        T((f==w.Me?"Ваш последний год":f.Name+", последний год"),midX,top+22,18,ink);top+=36;
        float step=midW/12f;int max=Math.Max(1,months.Max(m=>m.Parts().Sum()));
        for(int i=0;i<months.Length;i++){
            var p=months[i].Parts();float x=midX+i*step,at=top+h;int sum=p.Sum();
            for(int j=0;j<5;j++){float len=(h-20f)*p[j]/max;if(len<1)continue;Box(x+6,at-len,step-12,Math.Max(1,len-1),SourceTint[j],SourceTint[j],3);at-=len;}
            if(sum>0){string s=sum>=1000000?(sum/1000000d).ToString("0.0",Ru)+" млн":sum>=1000?sum/1000+" тыс.":sum.ToString();Put(sans,s,x+step/2-Len(sans,s,13)/2,at-6,13,sum==max?copper:dim);}
            string name=MonthTick(months[i].Month);Put(sans,name,x+step/2-Len(sans,name,14)/2,top+h+20,14,dim);
        }
        R(midX,top+h,midW,1,edge);
    }
    void JournalTab(){
        archiveIndex=Math.Clamp(archiveIndex,0,w.Firms.Count-1);List("Чьи решения");
        for(int i=0;i<w.Firms.Count;i++){int k=i;var v=w.Firms[i];Item(i==0?"Ваша студия":v.Name,v.Closed?"закрылась":"",i==0?v.Name=="Ваша студия"?"Все ваши записи":v.Name:Rivals.Find(v.Name)?.Title??"Студия",archiveIndex==i,()=>{archiveIndex=k;scroll=0;},gold);}
        var firm=w.Firms[archiveIndex];bool whole=firm==w.Me||w.Over||firm.Closed;var lines=w.ArchiveEntries(firm).OrderBy(l=>l.At).Reverse().ToArray();
        Mid(archiveIndex==0?"Журнал студии":"Журнал "+firm.Name,whole?"Все решения и движения денег.":"Видны только решения за закрытые месяцы.");int from=Turn(lines.Length,10,midX,Top+High-50),y=Top+88;
        foreach(var l in lines.Skip(from).Take(10)){
            Cell(Brief(l.At)+" "+Origin.AddMinutes(l.At).Year,0,y+27,false,dim);string sum=l.Sum==0?"":DeltaCash(l.Sum);string text=w.Tell(firm,l).Text;Cell(text,124,y+27,false,null,false,midW-134-(sum==""?0:110));if(sum!="")Cell(sum,midW,y+27,true,Tone(l.Sum));
            R(midX,y+41,midW,1,new Color("e9dfcf"));if(Len(sans,text,16)>midW-134-(sum==""?0:110))Tip(midX,y,midW,42,text);y+=43;
        }
        if(lines.Length==0)Cell("Записи появятся, когда закончится месяц.",0,y+30,false,dim);
        Live(archiveIndex==0?"Ваша студия":firm.Name);
        if(whole)Stats(("На счёте",Cash(firm.Cash),null),("Зарплаты",Cash(firm.Payroll()),null),("Записей",Num(lines.Length),null),("Побед",firm.Wins.ToString(),null));else Stats(("Продажи",Short(firm.Revenue),null),("Побед",firm.Wins.ToString(),null),("Записей",Num(lines.Length),null));
        Say(whole?"Здесь видно, как решения сложились в результат.":"Полный журнал соперника откроется, когда он закроется или закончится партия.");
        Foot(Count(lines.Length,"запись","записи","записей"),true);
    }
}
