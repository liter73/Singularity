using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// Servers of the studio and its money.
public partial class Main {
    int usage=50;
    void MyServers(){
        var a=w.Me;bay=Math.Clamp(bay,0,1);List("Ваши серверы");
        for(int i=0;i<2;i++){
            int k=i;var unit=H.Bays[i];var order=H.Orders.Find(o=>o.Slot==i);bool busy=unit!=null&&a.Available(i*2,w.Now)>w.Now;
            Item(unit!=null?Hardware.Catalog[unit.Model].Name:order!=null?Hardware.Catalog[order.Model].Name:"Свободное место",unit!=null?busy?"занят":"свободен":order!=null?"в пути":"",
                unit!=null?busy?"До "+DayOf(a.Available(i*2,w.Now)):"Готов к работе":order!=null?"Привезут "+DayOf(order.Due):"Сюда можно поставить сервер",bay==i,()=>{bay=k;confirm="";},unit!=null&&!busy?cyan:null);
        }
        if(a.Sites.Count>0)Item("Дата-центры",a.Sites.Count.ToString(),$"Работают: {a.Sites.Count(s=>s.Ready())}",false,()=>OpenBusiness(1));
        Facts("Комната для серверов",("Питание",$"{One(H.Reserved())} из {H.Limit()} кВт"),("Сеть",H.Fabric?"быстрая":"обычная"),("Аренда за всё время",Short(H.CloudSpend)));
        var here=H.Bays[bay];var due=H.Orders.Find(o=>o.Slot==bay);bool work=here!=null&&a.Available(bay*2,w.Now)>w.Now;var item=here!=null?Hardware.Catalog[here.Model]:due!=null?Hardware.Catalog[due.Model]:null;
        Mid(item?.Name??"Свободное место",here!=null?work?$"Обучает модель до {DayOf(a.Available(bay*2,w.Now))}.":"Сервер свободен. Обучение на нём дешевле, чем на арендованном.":due!=null?$"Сервер привезут {LongDate(due.Due)} года.":"Свой сервер снижает цену обучения. Он нужен, если вы часто учите модели.");
        Machine(item,here!=null,work,Top+128,300);
        if(item!=null)Strip(("Карт",$"{item.Cards} × {item.Gpu}",null),("Память карты",item.GB+" ГБ",null),("Питание",One(item.KW)+" кВт",null),(here!=null?"Можно продать за":"Цена",Cash(here!=null?H.Resale(bay,w.Now):due?.Cost??0),null));
        else Strip(("Занято мест",H.Bays.Count(b=>b!=null)+" из 2",null),("Питание",$"{One(H.Reserved())} из {H.Limit()} кВт",null),("Сеть",(H.Fabric?100:10)+" Гбит/с",null));
        Live("Мощность студии");double own=w.OwnShare(a);
        Stats(("Свои серверы",H.Bays.Count(b=>b!=null).ToString(),null),("Дата-центры",a.Sites.Count.ToString(),null),w.Labs?("Цена обучения",own>0?$"−{Math.Round(own*100)} %":"обычная",own>0?cyan:null):("Часы дома",Num((int)H.LocalHours),null),("Аренда, часов",Num((int)H.CloudHours),null));
        bool can=!w.Over&&w.Period<w.Months;
        void Upgrade(string title,string about,string code,bool power,int cost,bool done){
            int x=LiveX+18,wide=LiveW-36;Box(x,liveY,wide,104,coal,edge,12);Put(bold,title,x+13,liveY+25,15,ink);Put(sans,done?"готово":about,x+13,liveY+47,14,dim);
            var (text,act,_)=Sure(code,Cash(cost),()=>w.Upgrade(a,power));Button(done?"Сделано":confirm==code?text:"Подключить за "+Cash(cost),x+13,liveY+58,wide-26,36,act,false,!done&&can&&a.Cash>=cost);liveY+=116;
        }
        Upgrade("Питание 14 кВт","Потянет два мощных сервера","power",true,Hardware.PowerCost,H.Power);Upgrade("Быстрая сеть","Два сервера учат одну модель","link",false,Hardware.LinkCost,H.Fabric);
        var pair=H.Get(3,w.Now);Say(pair.Block==""?$"Вместе серверы работают со скоростью {pair.Speed:F0} терафлопс.":H.Bays.All(b=>b!=null)?"Серверы разные, поэтому учат модели по отдельности.":"Два одинаковых сервера можно объединить в один.");
        Foot(here!=null?work?"Сервер работает":"Сервер свободен":"Место свободно",true,(H.Bays.All(b=>b!=null)?"Заменить сервер":"Купить сервер",OpenShop,can),here!=null?Sure("sale","Продать за "+Cash(H.Resale(bay,w.Now)),()=>w.Sell(a,bay),!work):default);
    }
    // A server seen from the front: eight or four cards with fans.
    void Machine(Server item,bool here,bool busy,int y,int h){
        int wide=Math.Min(520,midW),x=midX+(midW-wide)/2;Box(x,y,wide,h,panel,sand,16,2);
        if(item==null){Put(sans,"Здесь может стоять сервер",x+(wide-Len(sans,"Здесь может стоять сервер",17))/2,y+h/2+6,17,dim);return;}
        Box(x+18,y+18,wide-36,36,night,night,9);DrawCircle(new(x+38,y+36),5,here?busy?glow:mint:sand,true,-1,true);Put(bold,item.Name,x+54,y+42,16,white);string state=here?busy?"работает":"свободен":"в пути";Put(sans,state,x+wide-34-Len(sans,state,15),y+41,15,white);
        int rows=item.Cards/4;float cell=(wide-36-30)/4f,tall=rows==2?98:140,top=y+70+(rows==1?28:0);
        for(int i=0;i<item.Cards;i++){
            float cx=x+18+i%4*(cell+10),cy=top+i/4*(tall+10);var tint=here?copper:sand;Box(cx,cy,cell,tall,here?pick:panel,tint,10);
            var c=new Vector2(cx+cell/2,cy+tall/2-8);float r=rows==2?25:36,turn=here&&busy?t*4+i:.5f;DrawArc(c,r,0,Mathf.Tau,36,tint,2.4f,true);
            for(int k=0;k<4;k++){float angle=turn+k*Mathf.Pi/2;DrawLine(c,c+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r,tint,2.4f,true);}
            Put(sans,item.Gpu,cx+(cell-Len(sans,item.Gpu,13))/2,cy+tall-9,13,dim);
        }
    }
    static double CloudRate(Server s,int now)=>(s.Gpu=="H100"&&now>=Hardware.P5?98.32/593.7:s.Gpu!="V100"&&now>=Hardware.P4?32.77/187.2:24.48/75)*s.Speed;
    static double OwnRate(Server s)=>s.KW*Hardware.Load*Hardware.Pue*Hardware.Kwh;
    void Shop(){
        var a=w.Me;List("Магазин");
        for(int i=0;i<Hardware.Catalog.Length;i++){int id=i;var v=Hardware.Catalog[i];bool ready=w.Now>=v.Release;Item(v.Name,ready?$"{Hardware.Price(i,w.Now)/1000} тыс.":"позже",ready?$"Привезут за {Count(Hardware.Lead(i,w.Now),"день","дня","дней")}":"С "+LongDate(v.Release)+" года",selectedServer==i,()=>{selectedServer=id;confirm="";},null,true);}
        var s=Hardware.Catalog[selectedServer];int price=Hardware.Price(selectedServer,w.Now);bool swap=H.Bays[bay]!=null;string problem=swap?w.SwapBlock(a,bay,selectedServer):w.PurchaseBlock(a,bay,selectedServer);bool soon=s.Release>w.Now;
        // An occupied place offers to change the old server for this one.
        int back=swap?H.Resale(bay,w.Now):0;string old=swap?Hardware.Catalog[H.Bays[bay].Model].Name:"";
        Mid(s.Name,$"{s.Cards} × {s.Gpu}, {s.GB} ГБ памяти. Чем больше память, тем крупнее модель.");
        double most=Hardware.Catalog.Max(v=>v.Speed);Put(bold,"Скорость обучения",midX,Top+128,16,ink);
        Bars(Hardware.Catalog.Select((v,i)=>(v,i)).OrderByDescending(v=>v.v.Speed).Select(v=>(v.v.Name,v.v.Speed,$"{v.v.Speed/most*100:F0} %",v.i==selectedServer)).ToArray(),Top+174,54);
        Strip(("Цена",Cash(price),price>a.Cash?gold:null),("Доставка",Count(Hardware.Lead(selectedServer,w.Now),"день","дня","дней"),null),("Память карты",s.GB+" ГБ",null),("Питание",One(s.KW)+" кВт",null));
        Live(swap?"После замены":"После покупки");double days=price/(CloudRate(s,w.Now)-OwnRate(s))/24;int left=a.Cash+back-price;
        Stats(("Останется",Cash(left),left<2*a.Commitments()?gold:cyan),("Окупится",days>60?"за "+Math.Ceiling(days/30)+" мес.":"за "+Math.Ceiling(days)+" дн.",null),("Час работы",Dollars(OwnRate(s)),null),("Час аренды",Dollars(CloudRate(s,w.Now)),null));
        Choice("Куда поставить",H.Bays.Select((b,i)=>b!=null?Hardware.Catalog[b.Model].Name.Replace("DGX Station ","Station "):H.Orders.Any(o=>o.Slot==i)?"В пути":"Место "+(i+1)).ToArray(),bay,i=>{bay=i;confirm="";});
        if(swap&&problem=="")Say($"За старый {old} сразу дадут {Cash(back)}. Доплата {Cash(Math.Max(0,price-back))}. Новый привезут за {Count(Hardware.Lead(selectedServer,w.Now),"день","дня","дней")}, до этого место будет пустым.");
        else Say(soon?"Этот сервер ещё не продаётся.":problem!=""?problem.TrimEnd('.')+".":left<2*a.Commitments()?"После покупки денег хватит меньше чем на два месяца.":"Окупаемость посчитана для сервера, который работает без перерыва.",problem!=""||left<2*a.Commitments()?gold:null);
        if(H.Bays.All(b=>b!=null))LiveLink("Построить дата-центр",()=>OpenBusiness(1));
        LiveLink("Сравнить с арендой",()=>{rack=false;compareCompute=true;});
        if(swap){Foot(problem==""?"Место занято, но сервер можно заменить":soon?"Пока нет в продаже":"Заменить пока нельзя",problem=="",Sure("buy",$"Заменить {old}",()=>w.Swap(a,bay,selectedServer),problem==""));return;}
        Foot(problem==""?"Заказ нельзя отменить":soon?"Пока нет в продаже":"Купить пока нельзя",problem=="",Sure("buy","Купить за "+Cash(price),()=>w.Buy(a,bay,selectedServer),problem==""));
    }
    // Two years of renting against buying the same power.
    void RentTab(){
        var s=Hardware.Catalog[selectedServer];int price=Hardware.Price(selectedServer,w.Now);double hours=720*usage/100d,rent=CloudRate(s,w.Now)*hours,own=OwnRate(s)*hours;
        List("С чем сравнить");
        for(int i=0;i<Hardware.Catalog.Length;i++){int id=i;var v=Hardware.Catalog[i];if(v.Release<=w.Now)Item(v.Name,$"{Hardware.Price(i,w.Now)/1000} тыс.",v.Label,selectedServer==i,()=>selectedServer=id);}
        var clouds=new[]{1,4,5}.Select(n=>H.Get(n,w.Now)).Where(c=>c.Block=="").ToArray();Facts("Час аренды",clouds.Select(c=>(c.Name.Split(" ·")[0]+", "+c.GB+" ГБ",Dollars(c.Hourly))).ToArray());
        Mid("Аренда или свой сервер",$"Сколько вы потратите за два года на мощность одного {s.Name}.");
        int left=midX+62,right=midX+midW-10,top=Top+130,bottom=Top+440;double most=Math.Max(1,Math.Max(rent*24,price+own*24));
        for(int i=0;i<=3;i++){float y=bottom-(bottom-top)*i/3f;R(left,y,right-left,1,edge);string v=$"{most*i/3/1000:F0} тыс.";Put(sans,v,left-10-Len(sans,v,14),y+5,14,dim);}
        for(int m=0;m<=24;m+=6){float x=left+(right-left)*m/24f;string v=m==0?"сейчас":m+" мес.";Put(sans,v,Math.Min(x-Len(sans,v,14)/2,right-Len(sans,v,14)),bottom+24,14,dim);}
        Vector2 P(double m,double sum)=>new((float)(left+(right-left)*m/24),(float)(bottom-(bottom-top)*sum/most));
        DrawLine(P(0,0),P(24,rent*24),copper,3,true);DrawLine(P(0,price),P(24,price+own*24),ink,3,true);
        double cross=rent>own?price/(rent-own):99;
        if(cross<=24){var p=P(cross,rent*cross);DrawCircle(p,8,cyan,true,-1,true);DrawCircle(p,5,panel,true,-1,true);string v="окупится за "+Math.Ceiling(cross)+" мес.";Put(bold,v,Math.Clamp(p.X-Len(bold,v,15)-14,left+4,right-Len(bold,v,15)),p.Y-12,15,ink);}
        Box(left,bottom+44,14,14,copper,copper,4);Put(sans,"Аренда",left+22,bottom+57,15,ink);Box(left+110,bottom+44,14,14,ink,ink,4);Put(sans,"Свой сервер",left+132,bottom+57,15,ink);
        Live("Живой расчёт");
        Stats(("Аренда в месяц",Cash((int)rent),null),("Свой в месяц",Cash((int)own),null),("Окупится",cross>99?"никогда":cross>24?"дольше 2 лет":Math.Ceiling(cross)+" мес.",cross<=24?cyan:gold),("Цена сервера",Short(price),null));
        SlideCard("Сколько он занят",usage+" %",5,100,5,usage,v=>usage=v);
        Rows("У вас сейчас",("Аренда, часов",Num((int)H.CloudHours),null),("Свои серверы, часов",Num((int)H.LocalHours),null),("Заплачено за аренду",Short(H.CloudSpend),null));
        Say(cross<=12?"При такой загрузке свой сервер выгоднее.":cross<=24?"Свой сервер окупится, но не скоро.":"Если учить модели редко, аренда дешевле.");
        Foot("Обучение само выбирает самый дешёвый путь",true,("Перейти в магазин",OpenShop,true));
    }

    static string Sort(Line l){
        string s=l.Text;bool At(params string[] all)=>all.Any(s.StartsWith);
        if(l.Sum>0)return Niches.All.Any(n=>s.EndsWith(n.Name))?"Ниши":At("Продажи")?"Продукты":At("Подписка")?"Приложение":At("Арендаторы")?"Дата-центры":At("Оплата")?"Заказы":At("Договор")?"Договоры":"Другие доходы";
        return At("Отдел")?"Отделы продаж":At("Серверы","GPU","Обработка","Аренда","Энергия")?"Серверы и аренда":At("Зарплаты","Офис","Оклад","Штат")?"Люди и офис":At("Обучение","Разработка","Подготовка","Внедрение API","Опыт","Покупка модели")?"Обучение моделей":
            At("Исследование","Внедрение","Серия","Препринт")?"Исследования":At("Питание")?"Залы дата-центров":At("Поддержка","Проверка","Обслуживание","Продвижение","Запуск")?"Поддержка и реклама":"Другие расходы";
    }
    void MoneyTab(){
        var a=w.Me;var book=a.Books.LastOrDefault();int next=w.Period>=w.Months?a.Cash+a.Pending.Sum(i=>i.Amount):a.Forecast(w.Period);
        if(book==null){
            Mid("Первый отчёт придёт 1 февраля","Пока видны только обязательные траты.",true);
            Bars([("Люди и офис",-Upkeep(),Cash(-Upkeep()),false)],Top+190,46,220);
            Strip(("Каждый месяц",Cash(-Upkeep()),gold),("Денег хватит",Runway(),null),("Ждём оплату",Cash(a.Pending.Sum(p=>p.Amount)),null));
        }else{
            // The rent of the office is the last regular line of a month, so it separates one month from the next.
            int last=a.Ledger.FindLastIndex(l=>l.Text=="Офис и обслуживание"),first=last<1?0:a.Ledger.FindLastIndex(last-1,l=>l.Text=="Офис и обслуживание")+1;
            var parts=a.Ledger.Skip(first).Take(last-first+1).Where(l=>l.Kind=="ops").GroupBy(Sort).Select(g=>(Name:g.Key,Sum:g.Sum(l=>l.Sum))).ToList();
            int plus=book.Income-parts.Where(p=>p.Sum>0).Sum(p=>p.Sum),minus=-book.Expenses-parts.Where(p=>p.Sum<0).Sum(p=>p.Sum);
            if(Math.Abs(plus)>1)parts.Add(("Прочие доходы",plus));if(Math.Abs(minus)>1)parts.Add(("Прочие расходы",minus));
            var rows=parts.Where(p=>p.Sum!=0).OrderByDescending(p=>p.Sum).ToArray();var good=rows.Where(p=>p.Sum>0).ToArray();var bad=rows.Where(p=>p.Sum<0).OrderBy(p=>p.Sum).ToArray();
            string month=MonthNames2[book.Month%12];
            Mid("Доходы и расходы за "+month,(good.Length>0?$"Больше всего приносят {good[0].Name.ToLower()}":"Доходов не было")+(bad.Length>0?$", больше всего стоит {bad[0].Name.ToLower()}.":"."),true);
            if(rows.Length>0)Bars(good.Concat(bad).Select(p=>(p.Name,(double)p.Sum,DeltaCash(p.Sum),false)).ToArray(),Top+130,Math.Min(46,380/rows.Length),220);
            Strip(("Доходы",DeltaCash(book.Income),book.Income>0?cyan:null),("Расходы",DeltaCash(-book.Expenses),gold),("Итог месяца",DeltaCash(book.Operating),Tone(book.Operating)),("Вложения",Cash(book.Capex),null));
        }
        Live("Счёт студии");
        Stats(("Сейчас",Cash(a.Cash),null),("К 1-му числу",Cash(next),next<0?gold:cyan),("Кредит",a.Loan==0?"нет":Cash(a.Loan),null),("Ваша доля",$"{a.Ownership*100:F0} %",null));
        var past=a.Books.AsEnumerable().Reverse().Skip(1).Take(5).ToArray();
        if(past.Length>0)Rows("Прошлые месяцы",past.Select(b=>(Capital(MonthTick(b.Month))+" "+(2019+b.Month/12),DeltaCash(b.Operating),Tone(b.Operating))).ToArray());
        if(Finished)Say("Партия закончилась, новых счетов не будет.");
        else Say(next<0?"Денег не хватит на обязательные выплаты. Если после 1-го числа счёт уйдёт в минус, студия закроется.":$"Если новых доходов не появится, денег хватит {Runway()}.",next<0?gold:null);
        Foot(Finished?"Последний месяц закрыт":next<0?"Денег не хватит до конца месяца":book?.Operating<0?"Прошлый месяц закрыт с убытком":"Денег хватает",Finished||next>=0,Opened==2&&!Finished?("Найти деньги",ShowLoan,true):("Все операции",()=>ledger=true,true));
    }
    static readonly string[] MonthNames2={"январь","февраль","март","апрель","май","июнь","июль","август","сентябрь","октябрь","ноябрь","декабрь"};
    void LoanTab(){
        var a=w.Me;int size=deal%2;var q=w.Quote(a,false,size);int profit=a.Books.Count==0?0:a.Books.TakeLast(3).Sum(b=>b.Operating)/Math.Min(3,a.Books.Count);
        if(a.Loan>0){
            int left=a.Term,pay=a.DebtDue();Mid("Ваш кредит",$"Осталось {Often(left)}. Каждый месяц банк забирает {Cash(pay)}.",true);
            var debt=new List<double>{a.Loan};for(int i=0;i<left;i++)debt.Add(Math.Max(0,debt[^1]*(1+a.Apr/12)-a.Instalment));
            Columns(debt.ToArray(),debt.Select((_,i)=>i==0?"сейчас":i%4==0?i+" мес.":"").ToArray(),Top+150,290,v=>Cash((int)v),0);
            Strip(("Остаток долга",Cash(a.Loan),null),("Платёж",Cash(pay),null),("Ставка",$"{One(a.Apr*100)} % в год",null));
            Live("Живой расчёт");Stats(("Прибыль в среднем",DeltaCash(profit),Tone(profit)),("После платежа",DeltaCash(profit-pay),Tone(profit-pay)),("На счёте",Cash(a.Cash),null),("Если погасить",Cash(a.Cash-a.Loan),a.Cash<a.Loan?gold:null));
            Say("Кредит можно вернуть раньше срока без штрафа. Новый дадут только после этого.");
            Foot(a.Cash>=a.Loan?"Денег хватает, чтобы закрыть долг":"Пока не хватает денег, чтобы закрыть долг",true,Sure("pay","Погасить "+Cash(a.Loan),()=>w.Repay(a),a.Cash>=a.Loan));return;
        }
        Mid("Кредит","Доля остаётся у вас. Возвращать нужно одинаковыми частями два года.",true);
        double rest=q.Amount;var plan=new List<double>{rest};for(int i=0;i<24;i++){rest=Math.Max(0,rest*(1+q.Rate/12)-q.Payment);plan.Add(rest);}
        Columns(plan.ToArray(),plan.Select((_,i)=>i==0?"сейчас":i%4==0?i+" мес.":"").ToArray(),Top+150,290,v=>Cash((int)v),0);
        Strip(("Получите",Cash(q.Amount),cyan),("Вернёте",Cash(q.Payment*24),null),("Переплата",Cash(q.Payment*24-q.Amount),null),("Ставка",$"{One(q.Rate*100)} % в год",null));
        Live("Живой расчёт");
        Stats(("Платёж",Cash(q.Payment),null),("Прибыль сейчас",DeltaCash(profit),Tone(profit)),("После платежа",DeltaCash(profit-q.Payment),Tone(profit-q.Payment)),("На счёте",Cash(a.Cash+q.Amount),null));
        Choice("Сумма кредита",["100 тыс.","250 тыс."],size,i=>{deal=2+i;confirm="";});
        Say(q.Block==""?"Банк согласен. Он смотрит на ваши продажи за три месяца.":q.Block.TrimEnd('.')+".",q.Block==""?null:gold);
        LiveLink("Сравнить с инвестором",()=>moneyTab=2);
        Foot(q.Block==""?"Банк готов дать деньги":"Банк пока не даст кредит",q.Block=="",Sure("fund","Взять "+Cash(q.Amount),()=>w.Finance(a,false,size),q.Block==""));
    }
    void InvestTab(){
        var a=w.Me;int size=deal%2;var q=w.Quote(a,true,size);double after=a.Ownership*(1-q.Share),old=1-a.Ownership;
        Mid("Продать долю","Инвестор даёт деньги навсегда, но забирает часть компании.",true);
        void Shares(string title,int y,params (double Part,Color Fill,string Name)[] parts){
            Put(sans,title,midX,y,17,dim);float x=midX;
            foreach(var p in parts){if(p.Part<.004)continue;float wide=(float)(midW*p.Part)-4;Box(x,y+14,wide,74,p.Fill,p.Fill,12);string s=$"{p.Name} {p.Part*100:F0} %";if(Len(bold,s,18)>wide-20)s=$"{p.Part*100:F0} %";if(Len(bold,s,18)<wide)Put(bold,s,x+Math.Min(18,(wide-Len(bold,s,18))/2),y+58,18,p.Fill==sand?ink:white);Tip((int)x,y+14,(int)wide,74,$"{p.Name}: {p.Part*100:F1} %.");x+=wide+4;}
        }
        Shares("Сейчас",Top+140,(a.Ownership,copper,"Вы"),(old,sand,"Прежние инвесторы"));
        Shares("После сделки",Top+280,(after,copper,"Вы"),(old*(1-q.Share),sand,"Прежние инвесторы"),(q.Share,new Color("4a3d35"),"Новый инвестор"));
        Strip(("Новый инвестор",$"{q.Share*100:F0} %",null),("Прежние инвесторы",$"{old*(1-q.Share)*100:F0} %",null),("Вы",$"{after*100:F0} %",null),("Раундов осталось",(3-a.Rounds).ToString(),null));
        Live("Живой расчёт");
        Stats(("Получите",Short(q.Amount),cyan),("Ваша доля",$"{after*100:F0} %",null),("Цена студии",Short(q.Valuation),null),("Продажи в месяц",Short(a.MonthlySales()),null));
        Choice("Сколько продать",["Меньше","Больше"],size,i=>{deal=i;confirm="";});
        Say(q.Block==""?"Возвращать эти деньги не нужно. Но доля дорожает вместе со студией.":q.Block.TrimEnd('.')+".",q.Block==""?null:gold);
        if(a.Goal==2)Say("Ваша главная цель связана с долей. После сделки до неё станет дальше.");
        LiveLink("Сравнить с кредитом",()=>moneyTab=1);
        Foot(q.Block==""?"Инвестор готов вложиться":"Инвесторы пока ждут",q.Block=="",Sure("fund",$"Продать {q.Share*100:F0} %",()=>w.Finance(a,true,size),q.Block==""));
    }
    void LedgerTab(){
        var a=w.Me;Mid("Все операции","",true);string[] labels={"Все","Ожидаем","Приход","Расход"};
        for(int i=0;i<4;i++){int j=i;Button(labels[i],midX+midW-4*118+i*118,Top+18,110,38,()=>{ledgerMode=j;scroll=0;},ledgerMode==i);}
        var due=a.Pending.Select(i=>new Line(i.Due,i.Amount,"Оплата · "+Order(i.Id,w.Seed).Name)).OrderBy(x=>x.At);var booked=a.Ledger.AsEnumerable().Reverse();
        var rows=(ledgerMode switch{1=>due,2=>booked.Where(l=>l.Sum>0),3=>booked.Where(l=>l.Sum<0),_=>due.Concat(booked)}).ToArray();
        Heads(Top+92,("Дата",0,false),("Операция",130,false),("Раздел",620,false),("Сумма",midW,true));
        int from=Turn(rows.Length,10,midX,Top+High-50),y=Top+105;
        foreach(var l in rows.Skip(from).Take(10)){
            bool wait=l.At>w.Now;Cell(DayOf(l.At),0,y+27,false,dim);Cell(Tales.Entry(l.Text),130,y+27,false,null,false,470);Cell(wait?"ждём оплату":l.Kind=="capex"?"Вложения":l.Kind=="debt"?"Кредит":l.Kind=="capital"?"Капитал":Sort(l),620,y+27,false,dim,false,200);
            Cell(DeltaCash(l.Sum),midW,y+27,true,Tone(l.Sum));R(midX,y+41,midW,1,new Color("e9dfcf"));y+=42;
        }
        if(rows.Length==0)Cell("Здесь пока нет операций.",0,y+30,false,dim);
        Live("Скоро");int pending=a.Pending.Sum(p=>p.Amount);
        Stats(("Ждём оплату",Cash(pending),pending>0?cyan:null),("К 1-му числу",Cash(a.Forecast(w.Period)),a.Forecast(w.Period)<0?gold:null));
        var fixedCosts=new List<(string,string,Color?)>{("Офис",Cash(-12000),null)};
        if(a.Payroll()>0)fixedCosts.Add(("Зарплаты",Cash(-a.Payroll()),null));if(a.DebtDue()>0)fixedCosts.Add(("Кредит",Cash(-a.DebtDue()),null));if(a.App?.Ads>0)fixedCosts.Add(("Реклама",Cash(-a.App.Ads),null));
        int desks=Finished?0:a.Listings.Sum(l=>l.Bill?.Desk??0);if(desks>0)fixedCosts.Add(("Отделы продаж",Cash(-desks),null));int halls=a.Sites.Sum(s=>s.Bill?.Cost??0);if(halls>0)fixedCosts.Add(("Дата-центры",Cash(-halls),null));
        Rows("Каждый месяц",fixedCosts.ToArray());
        Say("Счета списываются 1-го числа. Тогда же приходят деньги от ниш, продуктов и подписок.");
        Foot(Count(rows.Length,"операция","операции","операций"),true);
    }
}
