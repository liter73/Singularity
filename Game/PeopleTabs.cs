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
            Para(hire?Finished?"Партия закончилась, новых людей больше не ищут.":"Сейчас никто не ищет работу. Новые кандидаты появятся 1-го числа.":"Пока в студии только основатели.",ListX+18,listY+20,ListW-36,15,dim);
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

    string Fate_()=>w.Me.Closed?"Студия закрылась":w.Over?w.Sandbox?"Песочница окончена":w.Victory?"Победа":"Партия закончена":"Кто впереди";
    string Ending()=>w.Me.Closed?"Не хватило денег на выплаты. Начните заново из меню.":!w.Over?"Нажмите на студию, чтобы узнать о ней больше.":w.Sandbox?"Спасибо за игру. Начать заново можно из меню.":!w.Victory?"Ни одна цель не достигнута. Начать заново можно из меню.":
        w.CapitalLead?"Ваша доля самая дорогая среди основателей.":w.ModelLead?"Ваши рекорды в гонке моделей никто не побил.":(w.Eras?w.NicheLead:w.ProductLead)?w.Eras?"Вы первые по клиентам сразу в двух нишах.":"Ваши продукты приносят больше, чем у всех соперников.":"Вы лучшие по продажам и выиграли 18 заказов.";
    static readonly string[] Sources={"Заказы","Продукты и ниши","Приложение","Дата-центры","Договоры"};
    // Rows of niches, columns of studios. A denser colour means a larger part of the row.
    void Heat(string[] names,int mine,(string Name,double[] Values,Action Open)[] rows,Func<double,string> say){
        int left=250,step=(midW-left)/names.Length,y=Top+128,h=Math.Min(56,(Top+High-16-y)/Math.Max(1,rows.Length));
        Heads(Top+114,names.Select((n,k)=>(Cut(sans,n,step-10,14),left+(k+1)*step-14,true)).Prepend(("Ниша",0,false)).ToArray());
        foreach(var (name,values,open) in rows){
            double all=values.Sum(),most=Math.Max(.4*all,values.Max());RowBox(y,h,name,open);Cell(name,0,y+h/2+6,false,null,true,left-10);
            for(int k=0;k<values.Length;k++){if(values[k]<=0)continue;var tint=coolest.Lerp(warmest,(float)(values[k]/most));Box(midX+left+k*step+3,y+3,step-6,h-7,tint,tint,7);Cell(say(values[k]),left+(k+1)*step-14,y+h/2+6,true,Contrast(ink,tint)>=Contrast(white,tint)?ink:white,k==mine);}
            y+=h;
        }
    }
    // Clients of every studio in every niche. Darker cells mean a larger share.
    void MapTab(){
        var a=w.Me;var firms=w.Firms.Where(f=>!f.Closed).ToArray();var open=Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()).ToArray();
        int Clients(Firm f,int i)=>f.Listings.Find(l=>l.Niche==i) is {} l?(l.Bill??l.Last)?.Clients??0:0;
        Mid("Кто где продаёт","Чем гуще цвет клетки, тем больше доля студии в нише.",true);
        Heat(firms.Select(Who).ToArray(),Array.IndexOf(firms,a),open.Select(i=>(Niches.All[i].Name,firms.Select(f=>(double)Clients(f,i)).ToArray(),(Action)(()=>ShowNiches(i)))).ToArray(),v=>Num((int)v));
        Live("Где есть место");
        Stats(("Ваши клиенты",Num(open.Sum(i=>Clients(a,i))),null),("Вы первые","в "+w.Led(),null),("Студий",firms.Length.ToString(),null),("Покупателей",Num(open.Sum(i=>w.NicheSize(i,w.Period))),null));
        var free=open.Select(i=>(i,n:Math.Max(0,w.NicheSize(i,w.Period)-firms.Sum(f=>Clients(f,i))))).OrderByDescending(v=>v.n).Take(4).ToArray();
        Rows("Ещё без модели",free.Select(v=>(Niches.All[v.i].Name,Num(v.n),(Color?)null)).ToArray());
        LiveLink($"Открыть «{Niches.All[free[0].i].Name}»",()=>ShowNiches(free[0].i));Say("Свободные покупатели считают нынешние предложения дорогими или слабыми.");
        Foot("Нажмите на строку, чтобы открыть нишу",true);
    }
    static Color[] SourceTint=>Series;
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
            R(midX,y+41,midW,1,rule);if(Len(sans,text,16)>midW-134-(sum==""?0:110))Tip(midX,y,midW,42,text);y+=43;
        }
        if(lines.Length==0)Cell("Записи появятся, когда закончится месяц.",0,y+30,false,dim);
        Live(archiveIndex==0?"Ваша студия":firm.Name);
        if(whole)Stats(("На счёте",Cash(firm.Cash),null),("Зарплаты",Cash(firm.Payroll()),null),("Записей",Num(lines.Length),null),("Побед",firm.Wins.ToString(),null));else Stats(("Продажи",Short(firm.Revenue),null),("Побед",firm.Wins.ToString(),null),("Записей",Num(lines.Length),null));
        Say(whole?"Здесь видно, как решения сложились в результат.":"Полный журнал соперника откроется, когда он закроется или закончится партия.");
        Foot(Count(lines.Length,"запись","записи","записей"),true);
    }
}
