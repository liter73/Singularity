using Godot;
using Singularity.Next;
using Talent=Singularity.Next.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Screens of the campaign without orders.
public partial class Main {
    // A lower item for long lists.
    int slim=48;
    void Slim(string title,string right,bool on,Action act,Color? tint=null,string tip=""){
        int x=ListX+14,w=ListW-28;var box=new Rect2(x,listY,w,slim-6);bool hover=box.HasPoint(pointer);
        Box(x,listY,w,slim-6,on?pick:hover?over:panel,on||hover?copper:edge,11);
        int side=right==""?0:(int)Len(bold,right,14)+10,size=Snug(bold,title,w-24-side,15);
        float line=listY+slim/2f+2;
        if(side>0)Put(bold,right,x+w-side-2,line,14,tint??dim);
        Put(bold,Cut(bold,title,w-24-side,size),x+13,line,size,ink);Link(box,title,act);if(tip!="")Tip(x,listY,w,slim-6,tip);listY+=slim;
    }
    // Bars with a mark: how much there is and how much is needed.
    void Level(string name,string value,double share,int y,bool good=true,string tip=""){
        Put(sans,name,midX,y,16,ink);Put(bold,value,midX+midW-Len(bold,value,16),y,16,good?ink:gold);
        Box(midX,y+9,midW,10,edge,edge,5);float len=(float)(midW*Math.Clamp(share,0,1));if(len>=1)Box(midX,y+9,Math.Max(10,len),10,good?leaf:copper,good?leaf:copper,5);
        if(tip!="")Tip(midX,y-18,midW,40,tip);
    }
    double Best(int skill)=>g.Studios.SelectMany(s=>s.Models).Select(m=>m.Scores[skill]).DefaultIfEmpty(0).Max();

    void StudioHome(){
        List("Что сделать");
        void Advice(string title,string sub,Action act,Color? tint=null)=>Item(title,"",sub,false,act,tint);
        int free=FreeNiche(),newest=Power.Newest(g.Month);var renew=g.RenewPlan(Us);
        if(g.Forecast(Us)<0)Advice("Не хватит денег","Меньше чем через месяц",()=>OpenHall(4,1));
        if(Us.Project==null)Advice("Обучить модель",Us.Models.Count==0?"С неё всё начинается":"Мощность для обучения стоит",()=>OpenHall(2,1));
        if(Queue()>1)Advice("Клиенты ждут ответов","Им не хватает мощности",()=>OpenHall(3));
        if(free>=0)Advice("Выйти в новую нишу",Market.Niches[free].Name,()=>{nicheAt=free;askPrice=0;OpenHall(1);});
        if(renew.Count>0&&Us.Machines.Any(b=>b.Machine<newest)&&Us.Cash>renew.Cost)Advice("Обновить серверы",$"Есть {Power.Machines[newest].Name}",()=>{machineAt=newest;OpenHall(3,1);});
        if(g.RoundBlock(Us)=="")Advice("Позвать инвесторов","Студию оценивают в "+Usd(g.Valuation(Us)),()=>OpenHall(4,1));
        if(listY==Top+50)Para("Всё идёт по плану. Запустите время или присмотритесь к соперникам.",ListX+18,listY+20,ListW-36,15,dim);

        Mid(Us.Name,"Выручка по месяцам");
        var pages=Us.Pages.TakeLast(12).ToArray();
        if(pages.Length>0)Columns(pages.Select(p=>(double)p.Income).ToArray(),pages.Select(p=>MonthTick(p.Month)).ToArray(),Top+116,170,Usd);
        else Para("Первая выручка появится, когда вы обучите модель и начнёте её продавать.",midX,Top+130,midW,16,dim);
        Put(bold,"Новости",midX,Top+362,17,ink);int y=Top+392;
        foreach(var n in g.Notes.Where(n=>n.Studio==""||n.Studio==Us.Name||n.Text.Contains("рынок выходит")||n.Text.Contains("закрывается")).TakeLast(5).Reverse()){
            Put(sans,Dates.Name(n.Month),midX,y,14,dim);string text=Cut(sans,n.Text,midW-130,15);Put(sans,text,midX+126,y,15,ink);
            if(text!=n.Text)Tip(midX,y-20,midW,30,n.Text);R(midX,y+12,midW,1,edge);y+=36;
        }
        Live("Сейчас");
        Stats(("Выручка",Usd(Us.Sales(1)),null),("Клиентов",Dates.Short(Us.Offers.Sum(o=>o.Clients)),null),("Мощность",Petas(Us.PF()),null),("Видеопамять",Dates.Short(g.TB(Us))+" ТБ",null),
            ("Доля в студии",Us.Owned.ToString("P0",Ru),null),("Доверие",Us.Trust.ToString("P0",Ru),null));
        var order=g.Studios.Where(s=>!s.Closed).OrderByDescending(s=>s.Sales()).ToList();
        Rows("Место среди студий",order.Take(6).Select((s,i)=>($"{i+1}. {s.Name}",Usd(s.Sales()),s==Us?(Color?)glow:null)).ToArray());
    }

    void StudioMarket(){
        List("Ниши");var open=Enumerable.Range(0,Market.Niches.Length).Where(i=>Market.Niches[i].From<=g.Month).ToArray();
        foreach(int i in open){var o=Us.Offers.Find(x=>x.Niche==i);Slim(Market.Niches[i].Name,o==null?"":Dates.Short(o.Clients),i==nicheAt,()=>{nicheAt=i;askPrice=0;confirm="";},cyan,o==null?"Вы здесь ещё не продаёте":"Ваших клиентов: "+Dates.Short(o.Clients));}
        var n=Market.Niches[nicheAt];var mine=Us.Offers.Find(o=>o.Niche==nicheAt);
        string needs=string.Join(", ",n.Needs.Select((v,i)=>(v,i)).Where(p=>p.v>0).OrderByDescending(p=>p.v).Select(p=>Talent.Names[p.i].ToLower()+(p.v<1?$" {p.v:P0}":"")));
        Mid(n.Name,n.Buyers+". Важно: "+needs+".");
        var offers=g.Studios.Where(s=>!s.Closed).SelectMany(s=>s.Offers.Where(o=>o.Niche==nicheAt).Select(o=>(s,o))).OrderByDescending(p=>p.o.Clients).ToArray();
        int y=Top+144;Heads(y,("Студия",0,false),("Подходит",midW-370,true),("Цена в месяц",midW-240,true),("Клиентов",midW-110,true),("Доля",midW,true));
        foreach(var (s,o) in offers){
            y+=37;if(s==Us)Box(midX-8,y-24,midW+16,34,pick,pick,8);
            Cell(s.Name,0,y,false,null,s==Us,midW-470);Cell(Math.Clamp(Market.Fit(n,s.Models[o.Model].Scores),0,1.5).ToString("P0",Ru),midW-370,y,true);Cell(o.Price.ToString("0.##",Ru)+" $",midW-240,y,true);
            Cell(Dates.Short(o.Clients),midW-110,y,true);Cell(o.Share.ToString("P0",Ru),midW,y,true);
        }
        if(offers.Length==0)Para("Здесь пока никто не продаёт. Первый получит всех покупателей.",midX,y+40,midW,16,dim);
        Strip(("Покупателей",Dates.Short(Market.Size(nicheAt,g.Month)),null),("Через год",Dates.Short(Market.Size(nicheAt,g.Month+12)),null),("Готовы платить","до "+n.Budget.ToString("0",Ru)+" $",null),("Ничего не выбрали",Math.Max(0,1-offers.Sum(p=>p.o.Share)).ToString("P0",Ru),null));

        Live(mine==null?"Выйти в нишу":"Ваше предложение");
        if(Us.Models.Count==0){Say("Сначала обучите модель.");LiveLink("Открыть обучение  ›",()=>OpenHall(2,1));return;}
        if(askPrice==0){
            modelAt=mine?.Model??Enumerable.Range(0,Us.Models.Count).MaxBy(i=>Market.Fit(n,Us.Models[i].Scores));
            askPrice=mine?.Price??Bot.BestPrice(g,Us,nicheAt,Us.Models[modelAt]);
        }
        modelAt=Math.Clamp(modelAt,0,Us.Models.Count-1);var m=Us.Models[modelAt];double worth=g.Worth(nicheAt,m,Us.Trust);
        Picker("Модель",m.Name,Us.Models.Count,d=>{int k=(modelAt+d+Us.Models.Count)%Us.Models.Count;askPrice=Math.Max(.01,Bot.BestPrice(g,Us,nicheAt,Us.Models[k]));modelAt=k;});
        if(worth<=0){
            Say($"Модель слишком слаба для этой ниши: нужно хотя бы {n.Floor:0} очков, а у неё {n.Needs.Select((v,i)=>v*m.Scores[i]).Sum():0}.",peach);
            LiveLink("Обучить модель сильнее  ›",()=>OpenHall(2,1));if(mine!=null)LiveButton(("Уйти из ниши",()=>{g.Leave(Us,nicheAt);askPrice=0;},true));return;
        }
        SlideCard("Цена в месяц",askPrice.ToString("0.##",Ru)+" $",1,60,1,(int)Math.Round(askPrice/worth*50),v=>askPrice=Math.Round(worth*v/50,2));
        var (next,later)=g.Outlook(Us,nicheAt,m,askPrice);
        double load=later/1000*Rules.Load(m.Design)*n.Usage;
        Twin("через месяц","через год",("Клиенты",Dates.Short(next),Dates.Short(later),null,null),("Выручка",Usd(next*askPrice),Usd(later*askPrice),null,null),
            ("Займут",Petas(next/1000*Rules.Load(m.Design)*n.Usage),Petas(load),null,null));
        Rows("",("Подходит нише",Market.Fit(n,m.Scores).ToString("P0",Ru),null),("Больше не заплатят",worth.ToString("0.##",Ru)+" $",null));
        if(later*askPrice<load*g.RentPrice()*.6)Say("Ответы обойдутся дороже выручки. Поднимите цену или возьмите модель меньше.",peach);
        else Say("Прогноз верен, пока соперники не меняют цены и модели.");
        if(mine!=null)LiveButton(("Уйти из ниши",()=>{g.Leave(Us,nicheAt);askPrice=0;},true));
        bool same=mine!=null&&mine.Model==modelAt&&Math.Abs(mine.Price-askPrice)<.005;
        Foot(Status(),true,(mine==null?"Начать продавать":"Сохранить предложение",()=>{note=g.Offer(Us,nicheAt,modelAt,askPrice)?"Предложение действует с этого месяца.":g.OfferBlock(Us,nicheAt,modelAt,askPrice);},!same&&!g.Over));
    }

    void StudioModels(){
        List("Мои модели");
        if(Us.Models.Count==0){Para("Здесь появятся модели, которые вы обучите.",ListX+18,listY+20,ListW-36,15,dim);Mid("Моделей пока нет","Обучите первую: одного сервера хватит на модель до 8 млрд параметров.");Live("С чего начать");LiveLink("Открыть обучение  ›",()=>OpenHall(2,1));return;}
        int first=Turn(Us.Models.Count,9,ListX+16,Top+High-50);modelAt=Math.Clamp(modelAt,0,Us.Models.Count-1);
        foreach(int i in Enumerable.Range(0,Us.Models.Count).Reverse().Skip(first).Take(9))Slim(Us.Models[i].Name,Params(Us.Models[i].Design.Size),i==modelAt,()=>modelAt=i);
        var m=Us.Models[modelAt];Mid(m.Name,$"Готова в {In(m.Made)}. {Params(m.Design.Size)} параметров.");
        int y=Top+140;Put(bold,"Оценки в тестах",midX,y,17,ink);Put(sans,"черта отмечает лучшую модель в мире",midX+160,y,14,dim);y+=44;
        double most=Enumerable.Range(0,Talent.Count).Max(Best)*1.08;
        for(int i=0;i<Talent.Count;i++){
            float left=midX+150,room=midW-220,len=(float)(room*m.Scores[i]/most),mark=(float)(left+room*Best(i)/most);
            Put(sans,Talent.Names[i],midX,y,16,ink);Box(left,y-15,Math.Max(4,len),20,copper,copper,6);R(mark,y-20,2,30,ink);
            string v=m.Scores[i].ToString("0");Put(bold,v,midX+midW-Len(bold,v,16),y,16,m.Scores[i]>=Best(i)?cyan:ink);y+=52;
        }
        var sold=Us.Offers.Where(o=>o.Model==modelAt).ToArray();Live("Где работает");
        if(sold.Length==0){Say("Модель пока никому не продаётся.");LiveLink("Открыть рынок  ›",()=>OpenHall(1));}
        else Rows("Клиенты",sold.Take(8).Select(o=>(Market.Niches[o.Niche].Name,Dates.Short(o.Clients),(Color?)null)).ToArray());
        if(sold.Length>0)Rows("",("Приносит в месяц",Usd(sold.Sum(o=>o.Income)),null),("Занимает мощности",Petas(sold.Sum(o=>g.LoadOf(Us,o))),null));
        Foot(Status(),true,("Новая модель",()=>OpenHall(2,1),!g.Over));
    }

    static double SizeOf(int at)=>Rules.Smallest*Math.Pow(Rules.Largest/Rules.Smallest,at/240d);
    static int SizeAt(double size)=>(int)Math.Floor(Math.Log(Math.Max(size,Rules.Smallest)/Rules.Smallest)/Math.Log(Rules.Largest/Rules.Smallest)*240);
    void StudioTraining(){
        if(Us.Project is {} p){
            double rate=Us.PF()*Us.Train;
            List("Идёт обучение");Facts("Модель",("Название",p.Name),("Размер",Params(p.Design.Size)),("Начато",Dates.Name(p.Started)),("Нужно",Petas(p.Need)+" · мес."),("Сделано",Petas(p.Done)+" · мес."));
            Mid("Учится «"+p.Name+"»",$"Каждый месяц обучение получает {Petas(rate)}. Осталось {Months((p.Need-p.Done)/Math.Max(1e-9,rate))}.");
            Ring(midX+midW/2f,Top+320,130,p.Done/p.Need,(p.Done/p.Need).ToString("P0",Ru),"готово");
            Live("Если остановить сейчас");var early=Rules.Scores(p.Design,p.Done/p.Need);var full=Rules.Scores(p.Design);
            Twin("сейчас","в конце",Talent.Names.Select((s,i)=>(Snip(s),early[i].ToString("0"),full[i].ToString("0"),(Color?)null,(Color?)null)).ToArray());
            Say("Недоученная модель слабее, зато мощность освободится раньше.");
            if(Rules.Memory(p.Design)>g.TB(Us))Say("Модель не помещается в видеопамять, обучение стоит. Верните серверы или аренду.",peach);
            Foot(Status(),true,Firm("finish","Остановить и выпустить",()=>g.Finish(Us),p.Done<p.Need*.2?"рано":""));return;
        }
        List("Для кого модель");slim=Math.Min(48,(High-64)/(1+Market.Niches.Count(n=>n.From<=g.Month+6)));
        for(int i=0;i<Market.Niches.Length;i++){
            if(Market.Niches[i].From>g.Month+6)continue;int k=i;var n=Market.Niches[i];
            var aim=n.Needs.Select(v=>.15+v).ToArray();bool on=aim.Zip(focus).All(q=>Math.Abs(q.First-q.Second)<.01);
            Slim(n.Name,n.From>g.Month?"скоро":"",on,()=>focus=aim.ToArray(),dim,"Направить силы модели на то, что нужно этой нише");
        }
        Slim("Для всего понемногу","",focus.All(f=>f==focus[0]),()=>focus=[1,1,1,1,1]);slim=48;
        var d=new Design(SizeOf(sizeAt),focus.ToArray());double months=g.MonthsFor(Us,d),memory=g.SizeByMemory(Us),time=g.SizeByTime(Us,6);
        Mid(Params(d.Size)+" параметров","Чем больше модель, тем она сильнее, но тем дольше учится и дороже отвечает.");
        double size=Math.Min(memory,time);string stop=memory<time?"Мешает видеопамять":"Мешает мощность";
        Level("Помещается в видеопамять","до "+Params(memory),d.Size/memory,Top+136,d.Size<=memory,"Видеопамяти в пуле: "+Dates.Short(g.TB(Us))+" ТБ. Её добавляют серверы и облако.");
        Level("Успеет выучиться за полгода","до "+Params(time),d.Size/Math.Max(time,1e-9),Top+184,d.Size<=time,"Мощность для обучения: "+Petas(Us.PF()*Us.Train)+" в месяц.");
        Put(bold,$"Самая большая модель сейчас: {Params(size)}. {stop}.",midX,Top+238,16,ink);
        var score=Rules.Scores(d);double top=Math.Max(score.Max(),Enumerable.Range(0,Talent.Count).Max(Best))*1.08;int y=Top+286;
        for(int i=0;i<Talent.Count;i++){
            float left=midX+150,room=midW-300;Put(sans,Talent.Names[i],midX,y,16,ink);Box(left,y-15,(float)Math.Max(4,room*score[i]/top),20,copper,copper,6);
            if(Best(i)>0)R((float)(left+room*Best(i)/top),y-20,2,30,ink);
            string v=score[i].ToString("0"),gap=Best(i)==0?"":(score[i]-Best(i)).ToString("+0;−0;0");
            Put(bold,v,midX+midW-100-Len(bold,v,16),y,16,ink);Put(sans,gap,midX+midW-Len(sans,gap,14),y,14,score[i]>=Best(i)?cyan:dim);y+=44;
        }
        Put(sans,"Черта и число справа: сравнение с лучшей моделью в мире.",midX,Top+High-24,14,dim);
        Live("Настройки");
        SlideCard("Размер",Params(d.Size),0,240,1,sizeAt,v=>sizeAt=v);
        int x=LiveX+18,w=LiveW-36;Box(x,liveY,w,5*41+38,coal,edge,12);Put(bold,"На что направить силы",x+13,liveY+25,15,ink);
        for(int i=0;i<Talent.Count;i++){int k=i,at=liveY+53+i*41;Put(sans,Talent.Names[i],x+13,at,14,dim);string part=(focus[i]/Math.Max(1e-9,focus.Sum())).ToString("P0",Ru);Put(mono,part,x+w-13-Len(mono,part,14),at,14,ink);
            Slider(x+22,at+15,w-44,0,20,1,(int)Math.Round(focus[i]*10),v=>{if(v>0||focus.Where((_,q)=>q!=k).Any(f=>f>0))focus[k]=v/10d;});}
        liveY+=5*41+50;
        Rows("",("Учиться",Months(months),months>12?peach:null),("Видеопамять",Dates.Short(Rules.Memory(d))+" ТБ",d.Size>memory?peach:null));
        LiveButton(("Подобрать размер",SuggestSize,true));
        string block=g.TrainBlock(Us,d);
        Foot(block==""?$"Модель будет готова {Wait(months)}.":block+".",block=="",("Начать обучение",()=>{if(g.Start(Us,d,"Модель "+(Us.Models.Count+1)))note="Обучение началось.";},block==""));
    }
    static string Snip(string s)=>s.Length>9?s[..7]+".":s;

    void StudioPool(){
        List("Из чего пул");
        foreach(var b in Us.Machines.GroupBy(b=>b.Machine).OrderByDescending(b=>b.Key))Slim(Power.Machines[b.Key].Name,Petas(b.Sum(z=>z.Count)*Power.Machines[b.Key].PF),false,()=>{machineAt=b.Key;OpenHall(3,1);},ink,"Штук: "+b.Sum(z=>z.Count));
        if(Us.LeasedPF()>0)Slim("Договоры с облаком",Petas(Us.LeasedPF()),false,()=>OpenHall(3,2),ink);
        if(Us.Rented>0)Slim("Аренда на месяц",Petas(Us.Rented),false,()=>OpenHall(3,2),ink);
        foreach(var c in Us.Coming)Slim("Едет: "+Power.Machines[c.Machine].Name,Dates.Name(c.Due).Split(' ')[0],false,()=>OpenHall(3,1));
        Facts("Всего",("Мощность",Petas(Us.PF())),("Видеопамять",Dates.Short(g.TB(Us))+" ТБ"),("Электричество",$"{Dates.Short(Us.Draw())} из {Dates.Short(Us.Site())} МВт"));
        Mid("Общий пул: "+Petas(Us.PF()),"Все серверы работают вместе. Решите, сколько мощности отдать обучению, а сколько ответам клиентам.");
        float left=(float)(midW*Us.Train);int y=Top+150;
        if(left>14)Box(midX,y,left-3,64,copper,copper,12);if(midW-left>14)Box(midX+left+3,y,midW-left-3,64,leaf,leaf,12);
        if(left>120)Put(bold,"Обучение "+Us.Train.ToString("P0",Ru),midX+16,y+39,17,white);if(midW-left>120)Put(bold,"Клиенты "+Us.Serve.ToString("P0",Ru),midX+left+20,y+39,17,white);
        double have=Us.PF()*Us.Serve,q=Queue();
        Level("Клиентам нужно",$"{Petas(Us.Busy)} из {Petas(have)}",Us.Busy/Math.Max(1e-9,have),y+122,q<=1,"Если мощности меньше, чем нужно, ответы замедляются и часть клиентов уходит.");
        Para(q>1?"Мощности не хватает: клиенты ждут ответов и уходят, доверие падает.":Us.Busy==0?"Клиентов пока нет, поэтому почти всю мощность можно отдать обучению.":q>.85?"Почти всё занято. Новым клиентам может не хватить.":"Запаса хватает.",midX,y+172,midW,16,q>1?gold:dim);
        if(Us.Project is {} p)Level("Обучение «"+p.Name+"»",Months((p.Need-p.Done)/Math.Max(1e-9,Us.PF()*Us.Train)),p.Done/p.Need,y+240);
        else Para("Сейчас ничего не учится. Доля обучения простаивает.",midX,y+240,midW,16,dim);
        Strip(("Свои серверы",Petas(Us.OwnPF()),null),("Аренда и договоры",Petas(Us.Rented+Us.LeasedPF()),null),("Свет и аренда в месяц",Usd(Us.Pages.Count==0?0:-(Us.Pages[^1].Sums[(int)Costs.Current]+Us.Pages[^1].Sums[(int)Costs.Rent])),null));
        Live("Разделить пул");
        SlideCard("Обучению",Us.Train.ToString("P0",Ru),0,100,1,(int)Math.Round(Us.Train*100),v=>g.Divide(Us,v/100d,1-v/100d));
        Rows("",("Обучению",Petas(Us.PF()*Us.Train),null),("Клиентам",Petas(have),q>1?peach:null));
        double enough=Math.Clamp(Us.Busy*1.15/Math.Max(1e-9,Us.PF()),0,1);
        LiveButton(("Клиентам с запасом",()=>g.Divide(Us,1-enough,enough),true));
        Say("Остальное получит обучение.");
        LiveLink("Купить серверы  ›",()=>OpenHall(3,1));LiveLink("Арендовать мощность  ›",()=>OpenHall(3,2));
    }
    void StudioShop(){
        List("Серверы");int newest=Power.Newest(g.Month);machineAt=Math.Clamp(machineAt,0,Math.Min(newest+1,Power.Machines.Length-1));
        for(int i=0;i<=Math.Min(newest+1,Power.Machines.Length-1);i++){int k=i;var z=Power.Machines[i];Item(z.Name,z.From>g.Month?"скоро":Petas(z.PF),z.From>g.Month?"с "+From(z.From):Usd(Power.Price(i,g.Month)),i==machineAt,()=>{machineAt=k;batchCount=1;confirm="";});}
        var m=Power.Machines[machineAt];bool ready=m.From<=g.Month;
        Mid(m.Name,ready?"Сколько стоит один петафлопс у разных поколений. Старые серверы дешевле, но занимают больше места и электричества.":"Поступит в продажу в "+In(m.From)+".");
        int count=newest+1;Columns(Enumerable.Range(0,count).Select(i=>Power.Price(i,g.Month)/Power.Machines[i].PF).ToArray(),Enumerable.Range(0,count).Select(i=>Power.Machines[i].Name.Replace("Vera Rubin ","")).ToArray(),Top+130,220,Usd,Math.Min(machineAt,newest));
        var own=Us.Machines.Select((b,i)=>(b,i)).Where(z=>z.b.Machine==machineAt).ToArray();
        Put(bold,own.Length==0?"Таких серверов у вас нет":$"У вас таких: {own.Sum(z=>z.b.Count)}",midX,Top+418,16,ink);
        if(own.Length>0){long back=own.Sum(z=>Power.Resale(z.b,g.Month));var (text,act,on)=Firm("sell","Продать все за "+Usd(back),()=>{bool done=true;foreach(var z in own.Reverse())done&=g.Sell(Us,z.i);return done;},Us.Machines.Count>own.Length||Us.Rented+Us.LeasedPF()>0?"":"последние");Button(text,midX,Top+434,340,40,act,false,on);}
        Strip(("Мощность",Petas(m.PF),null),("Видеопамять",Dates.Short(m.TB)+" ТБ",null),("Электричество",Dates.Short(m.KW)+" кВт",null));
        Live("Покупка");int fits=ready?g.Fits(Us,machineAt):0;batchCount=Math.Clamp(batchCount,1,Math.Max(1,fits));
        Func<int,int> At=k=>fits<=60?k:(int)Math.Round(Math.Pow(fits,k/60d));int steps=Math.Min(60,Math.Max(2,fits)),now=fits<=60?batchCount:(int)Math.Round(Math.Log(batchCount)/Math.Log(fits)*60);
        SlideCard("Сколько",Num(batchCount),fits<=60?1:0,steps,1,now,v=>{batchCount=Math.Clamp(At(v),1,Math.Max(1,fits));confirm="";},fits>1);
        Rows("",("Цена",Usd((double)Power.Price(machineAt,g.Month)*batchCount),null),("Добавит",Petas(m.PF*batchCount),null),("Память",Dates.Short(m.TB*batchCount)+" ТБ",null),("Доставка",Months(Power.Lead(batchCount)),null));
        string block=g.BuyBlock(Us,machineAt,batchCount);
        if(block.Contains("электричества")){Say(block+".",peach);LiveLink("Открыть места  ›",()=>OpenHall(3,3));}
        var renew=g.RenewPlan(Us);
        if(renew.Count>0){Say($"Всё старое можно сразу сменить на {Power.Machines[newest].Name}: {Num(renew.Count)} шт., {(renew.Cost>=0?"доплата ":"останется ")}{Usd(Math.Abs(renew.Cost))}.");LiveButton(Firm("renew","Обновить всё",()=>g.Renew(Us),renew.Cost>Us.Cash?"деньги":""));}
        Foot(block==""?Status():block+".",block=="",Firm("buy","Купить за "+Usd((double)Power.Price(machineAt,g.Month)*batchCount),()=>g.Buy(Us,machineAt,batchCount),block));
    }
    // Rent runs from nothing to the limit of the cloud on a stretched scale.
    double Scale(int at,double limit)=>at==0?0:Math.Round(limit*Math.Pow(at/100d,3),limit<1000?1:0);
    static int Unscale(double value,double limit)=>(int)Math.Round(Math.Pow(Math.Clamp(value/limit,0,1),1/3d)*100);
    void StudioCloud(){
        double price=g.RentPrice(),limit=g.RentLimit(),lease=Math.Max(0,g.LeaseLimit()-Us.LeasedPF());
        List("Договоры");
        if(Us.Leases.Count==0)Para("Договоров пока нет. Они дешевле аренды, но платить нужно два года.",ListX+18,listY+20,ListW-36,15,dim);
        foreach(var l in Us.Leases.TakeLast(8))Item(Petas(l.PF),"","до "+From(l.Until)+", "+Usd(l.Monthly)+" в месяц",false,()=>{});
        Mid("Облако","Аренду можно менять каждый месяц. Договор дешевле почти на 40 %, но действует два года.");
        double own=Power.Price(Power.Newest(g.Month),g.Month)/Power.Machines[Power.Newest(g.Month)].PF;
        Bars([("Аренда на месяц",price*24,Usd(price*24),true),("Договор на два года",g.LeasePrice(1000)/1000d*24,Usd(g.LeasePrice(1000)/1000d*24),false),
            ("Свой новый сервер",own+Power.Machines[Power.Newest(g.Month)].KW/Power.Machines[Power.Newest(g.Month)].PF*Power.Current*24,Usd(own+Power.Machines[Power.Newest(g.Month)].KW/Power.Machines[Power.Newest(g.Month)].PF*Power.Current*24),false)],Top+176,58,210);
        Put(sans,"Сколько стоит один петафлопс за два года.",midX,Top+134,15,dim);
        if(g.Shortage()>1)Para("Серверов не хватает на всех, поэтому аренда сейчас дороже обычного.",midX,Top+372,midW,16,gold);
        Strip(("Петафлопс в месяц",Usd(price),null),("Можно арендовать","до "+Petas(limit),null),("Занято у облаков",g.Crowding().ToString("P0",Ru),null));
        Live("Аренда на месяц");
        SlideCard("Мощность",Petas(Us.Rented),0,100,1,Unscale(Us.Rented,limit),v=>g.Rent(Us,Scale(v,limit)));
        Rows("",("Платить в месяц",Usd(Us.Rented*price),null));
        double pf=Math.Max(.1,Scale(leaseAt,lease));Put(serif,"Договор",LiveX+18,liveY+22,20,ink);liveY+=36;
        SlideCard("Мощность",Petas(pf),1,100,1,leaseAt,v=>{leaseAt=v;confirm="";});
        Rows("",("Платить в месяц",Usd(g.LeasePrice(pf)),null),("За два года",Usd(g.LeasePrice(pf)*24d),null));
        LiveButton(Firm("lease","Подписать",()=>g.Sign(Us,pf),lease<=0?"предел":""));
    }
    void StudioPlaces(){
        List("Места");placeAt=Math.Clamp(placeAt,0,Power.Places.Length-1);
        for(int i=0;i<Power.Places.Length;i++){int k=i;var z=Power.Places[i];int have=Us.Places.Count(b=>b==i);Item(z.Name,have>0?"есть":z.From>g.Month?"позже":"",Dates.Short(z.MW)+" МВт",i==placeAt,()=>{placeAt=k;confirm="";},cyan);}
        var p=Power.Places[placeAt];Mid("Электричество",$"Серверам нужны место и ток. Сейчас занято {Dates.Short(Us.Draw())} из {Dates.Short(Us.Site())} МВт.");
        double used=Us.Draw()/Us.Site();Ring(midX+midW/2f,Top+290,120,used,used.ToString("P0",Ru),"занято");
        var w=Us.Building.FirstOrDefault();if(w!=null)Put(bold,$"Строится: {Power.Places[w.Place].Name.ToLower()}, готово в {In(w.Due)}",midX,Top+470,16,copper);
        Live(p.Name);Say(p.About+".");liveY+=10;
        Rows("",("Мощность подвода",Dates.Short(p.MW)+" МВт",null),("Цена",p.Price==0?"уже ваш":Usd(p.Price),null),("Строить",p.Months==0?"не нужно":Months(p.Months),null),
            ("Вместит "+Power.Machines[Power.Newest(g.Month)].Name.Split(' ')[^1],Num((int)(p.MW*1000/Power.Machines[Power.Newest(g.Month)].KW)),null));
        string block=placeAt==0?"":g.BuildBlock(Us,placeAt);
        if(placeAt==0)return;
        Foot(block==""?Status():block+".",block=="",Firm("build","Построить за "+Usd(p.Price),()=>g.Build(Us,placeAt),block));
    }

    static readonly string[] CostNames={"Клиенты","Инвесторы","Серверы","Стройка","Электричество","Аренда","Люди и офис"};
    void StudioBooks(){
        Mid("Доходы и расходы","Что осталось после ежемесячных расходов. Покупка серверов и стройка сюда не входят.",true);
        var pages=Us.Pages.TakeLast(18).ToArray();
        if(pages.Length==0){Para("Первый месяц ещё не закончился.",midX,Top+140,midW,16,dim);}
        else Columns(pages.Select(q=>(double)(q.Income-q.Running)).ToArray(),pages.Select(q=>MonthTick(q.Month)).ToArray(),Top+140,280,Usd);
        Strip(("Деньги",Usd(Us.Cash),null),("Через месяц",Usd(g.Forecast(Us)),g.Forecast(Us)<0?gold:null),("Люди и офис",Usd(g.Payroll(Us)),null),("Оценка студии",Usd(g.Valuation(Us)),null));
        Live("Прошлый месяц");if(pages.Length>0){
            Rows("",Enumerable.Range(0,CostNames.Length).Select(i=>(CostNames[i],Usd(pages[^1].Sums[i]),(Color?)(pages[^1].Sums[i]<0?peach:pages[^1].Sums[i]>0?mint:null))).ToArray());
            var year=Us.Pages.TakeLast(12).ToArray();Rows("За последний год",("Выручка",Usd(year.Sum(q=>q.Income)),null),("Расходы",Usd(-year.Sum(q=>q.Running)),null),("Вложено",Usd(-year.Sum(q=>q.Sums[(int)Costs.Machines]+q.Sums[(int)Costs.Places])),null));
        }
    }
    void StudioInvestors(){
        long value=g.Valuation(Us);double share=shareAt/100d;long sum=(long)(value*share/(1-share));
        Mid("Инвесторы","Инвестор даёт деньги навсегда, но забирает часть студии. Чем дороже студия, тем меньше придётся отдать.",true);
        Ring(midX+midW/2f,Top+300,130,Us.Owned,Us.Owned.ToString("P0",Ru),"ваша доля");
        Strip(("Студию оценивают в",Usd(value),null),("Раундов прошло",Num(Us.Rounds),null),("Деньги сейчас",Usd(Us.Cash),null));
        Live("Новый раунд");SlideCard("Продать долю",share.ToString("P0",Ru),1,20,1,shareAt,v=>{shareAt=v;confirm="";});
        Rows("",("Получите",Usd(sum),mint),("Останется у вас",(Us.Owned*(1-share)).ToString("P1",Ru),null));
        string block=g.RoundBlock(Us);Say(block==""?"Следующий раунд будет возможен через девять месяцев.":block+".",block==""?null:peach);
        Foot(block==""?Status():block+".",block=="",Firm("raise","Продать за "+Usd(sum),()=>g.Raise(Us,share),block));
    }
    void StudioRivals(){
        rivalAt=Math.Clamp(rivalAt,0,g.Studios.Count-1);
        Mid("Студии","Кто больше зарабатывает и у кого сильнее модели.",true);int y=Top+124;
        Heads(y,("Студия",0,false),("Выручка в месяц",midW-560,true),("Мощность",midW-420,true),("Клиентов",midW-300,true),("Крупнейшая модель",midW-130,true),("Лучшая оценка",midW,true));
        foreach(var s in g.Studios.OrderBy(s=>s.Closed).ThenByDescending(s=>s.Sales())){
            int k=g.Studios.IndexOf(s);y+=42;if(k==rivalAt)Box(midX-8,y-26,midW+16,38,pick,pick,8);
            Cell(s.Name+(s.Closed?", закрыта":""),0,y,false,s.Closed?dim:null,s==Us,midW-700);
            if(!s.Closed){Cell(Usd(s.Sales()),midW-560,y,true);Cell(Petas(s.PF()),midW-420,y,true);Cell(Dates.Short(s.Offers.Sum(o=>o.Clients)),midW-300,y,true);
                Cell(s.Models.Count==0?"нет":Params(s.Models.Max(m=>m.Design.Size)),midW-130,y,true);Cell(s.Models.Count==0?"":s.Models.Max(m=>m.Scores.Max()).ToString("0"),midW,y,true);}
            Link(new Rect2(midX-8,y-26,midW+16,38),s.Name,()=>rivalAt=k);
        }
        var a=g.Studios[rivalAt];Live(a.Name);
        if(a.Closed){Say("Студия закрылась: закончились деньги.");return;}
        if(a.Models.Count>0){var m=a.Models[^1];Rows("Последняя модель",Talent.Names.Select((n,i)=>(n,m.Scores[i].ToString("0"),(Color?)(m.Scores[i]>=Best(i)?mint:null))).Prepend((m.Name,Params(m.Design.Size),null)).ToArray());}
        else Say("Студия ещё не выпустила ни одной модели.");
        var where=a.Offers.OrderByDescending(o=>o.Income).Take(5).ToArray();
        if(where.Length>0)Rows("На чём зарабатывает",where.Select(o=>(Market.Niches[o.Niche].Name,Usd(o.Income),(Color?)null)).ToArray());
    }
}
