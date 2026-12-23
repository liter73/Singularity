using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// The market: niches, their comparison, companies with documents and the subscription app.
public partial class Main {
    static readonly string[] Wants={"качество","универсальность","низкая цена","скорость","доверие"};
    static int[] Weigh(Niche n)=>[n.Quality,n.Breadth,n.Price,n.Speed,n.Trust];
    static string Wanted(Niche n){var all=Weigh(n);int top=all.Max();return string.Join(", ",Wants.Where((_,i)=>all[i]==top).Take(2));}
    // How well a model does the weakest of the tasks a niche needs. NaN when it cannot do one of them.
    double Grade(Net net,Niche n)=>Niches.Bits(n.Skills).Any(s=>(net.Plan.Skills&s)==0)?double.NaN:Niches.Bits(n.Skills).Min(s=>w.Quality(net,s));
    string NetTitle(Net net)=>net.Name??NetName(net.Plan);
    int BestNiche(){
        var a=w.Me;
        return a.Listings.OrderBy(l=>Paid(l)?.Profit??0).Select(l=>l.Niche).Concat(Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()&&a.Nets.Any(x=>w.Serves(x).Contains(i))))
            .Append(Array.FindIndex(Niches.All,n=>n.Era==w.Era())).First();
    }
    // After the last month the results of December stay on the screens.
    bool Finished=>w.Over||w.Period>=w.Months;
    NicheBill Paid(NicheOffer l)=>l?.Bill??(Finished?l?.Last:null);
    void NicheTab(){
        var a=w.Me;if(niche<0)OpenNiche(BestNiche());int id=niche;var n=w.Terms(id);
        List("Ниши");
        for(int i=0;i<Niches.All.Length;i++){
            int k=i;var v=w.Terms(i);var mine=a.Listings.Find(l=>l.Niche==i);
            if(v.Era>w.Era()+1)continue;
            if(v.Era>w.Era()){Item(v.Name,MonthOf(PeriodOf(Niches.EraStart[v.Era])),"",false,null,null,false);continue;}
            bool fits=a.Nets.Any(x=>w.Serves(x).Contains(k));
            Item(v.Name,mine!=null?Paid(mine)==null?"скоро":DeltaCash(Paid(mine).Profit):$"до {v.Budget:F0}\u00a0$",mine!=null?$"Вы продаёте за {mine.Price} $":fits?"Ваша модель подходит":"",niche==i,()=>{int s=scroll;OpenNiche(k);},Paid(mine)==null?null:Tone(Paid(mine).Profit));
        }
        var live=a.Listings.Find(l=>l.Niche==id);
        bool able=a.Nets.Any(x=>(x.Plan.Skills&n.Skills)!=0),can=!w.Over&&w.Period<w.Months-1&&!w.Closed(id);
        if(able){offerNet=Math.Clamp(offerNet,0,a.Nets.Count-1);offerPrice=Math.Max(1,offerPrice);}
        var net=able?a.Nets[offerNet]:null;
        // The next month and the time when most buyers have got used to the offer.
        int later=Math.Clamp(w.Months-w.Period-1,2,6);string far=later==6?"полгода":Often(later);NicheBill Then(int months)=>w.Outlook(a,id,offerNet,offerPrice,months);
        var soon=able?Then(1):null;var calm=able?Then(later):null;int first=able?Enumerable.Range(1,later).FirstOrDefault(m=>Then(m).Profit>=0,later):0;
        string why=w.Closed(id)?$"Вы обещали не продавать здесь. Вернуться можно {DayOf(Month(w.Shut[id]))}.":able?w.Why(a,id,offerNet,offerPrice):"";
        Mid(n.Name,why!=""?why:able?$"Покупателей всё устраивает. Здесь нужно: {SkillList(n.Skills)}.":$"Нужна модель, которая умеет: {SkillList(n.Skills)}."+(a.Run!=null?" Сейчас учится другая модель.":""),false,why!=""?gold:null);
        Scatter(id,n,net);
        Put(bold,"Что важно клиентам",midX,Top+High-88,15,ink);
        var weights=Weigh(n);int y=Top+High-76,cell=midW/5;Box(midX,y,midW,60,panel,edge,12);
        for(int i=0;i<5;i++){
            int x=midX+i*cell;if(i>0)R(x,y+1,1,58,edge);
            string name=Capital(Wants[i]);int fit=Snug(sans,name,cell-18,14);Put(sans,Cut(sans,name,cell-18,fit),x+11,y+24,fit,dim);
            for(int k=0;k<5;k++)Box(x+11+k*22,y+38,18,6,k<weights[i]?copper:edge,k<weights[i]?copper:edge,3);
            Tip(x,y,cell,60,$"{name}: {Heavy[weights[i]-1]}."+(i==0&&n.Tone?$" Чаще просят характер: {Niches.Tones[w.Liked(id)].ToLower()}.":""));
        }
        Live(live==null?"Ваше предложение":w.Over?"Вы продавали здесь":"Ваши дела здесь");
        var offers=w.Firms.Where(f=>!f.Closed).SelectMany(f=>f.Listings.Where(l=>l.Niche==id).Select(l=>(f,l))).OrderByDescending(v=>(v.l.Bill??v.l.Last)?.Clients??0).ToArray();
        int size=w.NicheSize(id,w.Period);
        if(!able){
            Stats(("Покупателей",size==0?"с 1-го числа":Num(size),null),("Заплатят",$"до {n.Budget:F0} $",null),("Студий здесь",offers.Length.ToString(),null),("Нужно качество",w.Show(n.Enough),null));
        }else{
            double grade=Grade(net,n);
            if(Paid(live) is {} end&&Finished)Stats(("Клиентов",Num(end.Clients),null),("Прибыль",DeltaCash(end.Profit),Tone(end.Profit)));
            else if(!Finished){
                Twin("Через месяц","Через "+far,("Клиенты",Num(soon.Clients),Num(calm.Clients),null,null),("Прибыль",DeltaCash(soon.Profit),DeltaCash(calm.Profit),Tone(soon.Profit),Tone(calm.Profit)));
                Tip(LiveX+18,Top+52,LiveW-36,100,$"Клиенты привыкают к новой цене понемногу. Серверы на одного клиента {Dollars(w.Serving(a,n,net))}, отдел продаж ниши {Cash(soon.Desk)} в месяц.");
            }
            Stats(("Качество",double.IsNaN(grade)?"не умеет":$"{w.Show(grade)} из {w.Show(n.Enough)}",double.IsNaN(grade)||grade<n.Enough?gold:cyan),("Заплатят",$"до {n.Budget:F0} $",null));
            void Turn(int step){offerNet=(offerNet+step+a.Nets.Count)%a.Nets.Count;if(live==null)offerPrice=Suggested();}
            Picker("Модель",NetTitle(net),a.Nets.Count,Turn);
            SlideCard("Ваша цена",offerPrice+" $",1,Math.Max(offerPrice,(int)(n.Budget*1.2)),1,offerPrice,v=>offerPrice=v,can);
        }
        if(offers.Length>0)Rows("Клиенты у студий",offers.Take(able?3:6).Select(v=>($"{(v.f==a?"Вы":v.f.Name)}, {v.l.Price} $",Num((v.l.Bill??v.l.Last)?.Clients??0),(Color?)(v.f==a?glow:null))).ToArray());
        else Say("Здесь пока никто не продаёт. Можно стать первым.");
        if(!able){Foot("Для этой ниши нужна новая модель",false,("Создать такую модель",()=>MakeFor(id),can&&a.Run==null));return;}
        string result=w.Closed(id)?"Ниша закрыта для вас из-за принятого решения":!can?"До конца партии не осталось месяца для продаж":calm.Clients==0?"При такой цене покупателей не будет":soon.Profit<0&&calm.Profit>0?$"Сначала убыток, прибыль появится {(first>1?"через "+Often(first):"в следующем месяце")}":
            calm.Profit<0?"При этих условиях ниша будет приносить убыток":$"Через {far} ниша будет приносить {Cash(calm.Profit)} в месяц";
        void Enter(){if(w.Offer(a,id,offerNet,offerPrice))note="Продажи начнутся с 1-го числа.";}
        if(live==null){
            bool better=a.Run==null&&!a.Nets.Any(x=>w.Serves(x).Contains(id));
            if(better)Foot(result,calm.Profit>0,("Создать подходящую модель",()=>MakeFor(id),can),("Выйти с этой",Enter,can));
            else Foot(result,calm.Profit>0,("Выйти в нишу",Enter,can));
        }else Foot(result,calm.Profit>0,("Сохранить изменения",()=>{if(w.Offer(a,id,offerNet,offerPrice))note="Новые условия действуют с 1-го числа.";},can&&(live.Price!=offerPrice||live.Net!=offerNet)),
            ("Уйти из ниши",()=>{w.Leave(a,id);OpenNiche(id);note="Продажи в этой нише закончены.";},can));
    }
    // Price against quality. Models in the green field are good enough for most buyers.
    void Scatter(int id,Niche n,Net mine){
        var points=new List<(string Name,double Q,double Price,bool Me)>();
        foreach(var f in w.Firms.Where(f=>!f.Closed&&f!=w.Me))foreach(var l in f.Listings.Where(l=>l.Niche==id))points.Add((f.Name,Grade(f.Nets[l.Net],n),l.Price,false));
        if(mine!=null)points.Add(("Вы",Grade(mine,n),offerPrice,true));
        double low=Math.Max(n.Enough-24,points.Where(p=>!double.IsNaN(p.Q)).Select(p=>p.Q).Append(n.Enough-8).Min()-2),high=Math.Min(n.Enough+24,points.Where(p=>!double.IsNaN(p.Q)).Select(p=>p.Q).Append(n.Enough+8).Max()+3);
        double wide=Math.Max(n.Budget*1.2,points.Select(p=>p.Price*1.06).Append(1).Max());
        int left=midX+44,right=midX+midW-8,top=Top+112,bottom=Top+418;
        float X(double p)=>(float)(left+(right-left)*Math.Clamp(p/wide,0,1));
        float Y(double q)=>(float)(bottom-(bottom-top)*Math.Clamp((q-low)/(high-low),0,1));
        float line=Y(n.Enough),end=X(n.Budget);
        DrawRect(new Rect2(left,top,end-left,line-top),new Color("dfeadd"));
        Put(sans,"Здесь клиентам хватает качества",left+10,top+20,14,cyan);
        for(int i=0;i<5;i++){
            double q=low+(high-low)*(i+.5)/5;float y=Y(q);R(left,y,right-left,1,new Color("e6dccb"));
            string s=w.Show(q);Put(sans,s,left-10-Len(sans,s,14),y+5,14,dim);
        }
        for(int x=left;x<right;x+=12)R(x,line-1,7,2,cyan);
        for(int i=0;i<=4;i++){string s=$"{wide*i/4:F0} $";Put(sans,s,Math.Min(X(wide*i/4)-Len(sans,s,14)/2,right-Len(sans,s,14)),bottom+22,14,dim);}
        R(left,bottom,right-left,1,sand);
        const string axis="Цена в месяц. Слева качество.";Put(sans,axis,(left+right-Len(sans,axis,14))/2,bottom+46,14,dim);
        var taken=new List<Rect2>();
        foreach(var p in points)taken.Add(new Rect2(X(p.Price)-9,(double.IsNaN(p.Q)?bottom-6:Y(p.Q))-9,18,18));
        foreach(var p in points.OrderByDescending(p=>p.Me)){
            float x=X(p.Price),y=double.IsNaN(p.Q)?bottom-6:Y(p.Q);var face=p.Me?bold:sans;float width=Len(face,p.Name,15);
            DrawCircle(new(x,y),p.Me?10:8.5f,panel,true,-1,true);DrawCircle(new(x,y),p.Me?8:6.5f,p.Me?copper:mark,true,-1,true);
            var spots=new[]{new Vector2(x+13,y+5),new(x-13-width,y+5),new(x-width/2,y-14),new(x-width/2,y+25)}.Select(v=>new Rect2(Math.Clamp(v.X,left,right-width),v.Y-14,width,18)).ToArray();
            int at=Array.FindIndex(spots,r=>r.End.Y<bottom&&!taken.Any(t=>t.Intersects(r)));
            if(at>=0||p.Me){var r=spots[Math.Max(0,at)];Put(face,p.Name,r.Position.X,r.Position.Y+14,15,ink);taken.Add(r);}
            Tip((int)x-14,(int)y-14,28,28,$"{p.Name}: {p.Price:F0} $ в месяц, "+(double.IsNaN(p.Q)?"модель умеет не всё нужное":"качество "+w.Show(p.Q))+".");
        }
    }
    void CompareTab(){
        var a=w.Me;Mid("Где выгоднее продавать","Нажмите на строку, чтобы открыть нишу.",true);
        Heads(Top+108,("Ниша",0,false),("Людей",330,true),("Заплатят до",450,true),("Сейчас первая",490,false),("Важнее всего",640,false),("Ваша прибыль",midW,true));
        int y=Top+122;var open=Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()).ToArray();
        foreach(int i in open){
            int id=i;var n=w.Terms(i);var mine=a.Listings.Find(l=>l.Niche==i);var top=w.Leader(i);int size=w.NicheSize(i,w.Period);bool fits=a.Nets.Any(x=>w.Serves(x).Contains(id));
            RowBox(y,52,n.Name,()=>ShowNiches(id));
            Cell(n.Name,0,y+32,false,null,true);Cell(size==0?"с 1-го числа":Num(size),330,y+32,true);Cell($"{n.Budget:F0} $",450,y+32,true);
            Cell(top==null?"никого":top==a?"вы":top.Name,490,y+32,false,top==a?cyan:null,false,140);Cell(Wanted(n),640,y+32,false,null,false,190);
            Cell(mine!=null?Paid(mine)==null?"скоро":DeltaCash(Paid(mine).Profit):fits?"подойдёт":"нет",midW,y+32,true,Paid(mine)!=null?Tone(Paid(mine).Profit):fits?cyan:dim);y+=52;
        }
        if(w.Era()<3)Cell("Новые ниши появятся вместе со следующей эпохой.",0,y+34,false,dim);
        Live("Весь рынок");
        Stats(("Ваши ниши",$"{a.Listings.Count} из {open.Length}",null),("Вы первые","в "+w.Led(),null),("Поступило",Short(a.Listings.Sum(l=>Paid(l)?.Sales??0)),null),("Покупателей",Num(open.Sum(i=>w.NicheSize(i,w.Period))),null));
        var calm=open.Select(i=>(i,n:w.Firms.Count(f=>f!=a&&!f.Closed&&f.Listings.Any(l=>l.Niche==i)))).OrderBy(v=>v.n).ThenByDescending(v=>w.Terms(v.i).Budget).Take(3).ToArray();
        Rows("Меньше всего соперников",calm.Select(v=>(Niches.All[v.i].Name,v.n==0?"никого":Count(v.n,"студия","студии","студий"),(Color?)null)).ToArray());
        int free=Idle()>=0?w.Serves(a.Nets[Idle()]).First(k=>a.Listings.All(l=>l.Niche!=k)):calm[0].i;
        LiveLink($"Открыть «{Niches.All[free].Name}»",()=>ShowNiches(free));
        Say(Idle()>=0?$"Ваша модель «{NetTitle(a.Nets[Idle()])}» подходит для этой ниши, но пока там не продаётся.":"Две ниши обслуживает одна команда. Для каждой следующей нужен отдел дороже.");
        Foot("Нажмите на строку, чтобы открыть нишу",true);
    }

    // Companies that pay for checking their documents. This market fades as chat models take over.
    void CompaniesTab(){
        int period=Math.Min(w.Months-1,w.Period),g=buyerGroup;var mine=w.Me;
        var customers=Products.Audience(w.Seed,period,demandField);var firms=w.Firms.Where(f=>!f.Closed).ToArray();
        var offers=firms.SelectMany(f=>f.Products.Where(p=>p.Live?.Field==demandField).Select(p=>(f,p))).ToArray();
        var owners=offers.SelectMany(x=>x.p.Accounts.Select(id=>(id,x.f))).ToDictionary(t=>t.id,t=>t.f);
        int Served(int k,Firm f)=>k==3?f.LiveApp!=null&&f.Models[f.LiveApp.Model].Field==demandField?f.Users.Count*10:0:customers.Count(c=>Group(c)==k&&owners.TryGetValue(c.Id,out var o)&&o==f);
        int All(int k)=>k==3?(120+5*period)*10:customers.Count(c=>Group(c)==k);
        var orders=w.Market.Where(o=>o.Field==demandField&&o.Due>w.Now).ToArray();var contract=w.Contract();bool tender=contract?.Field==demandField;
        List("Кто покупает");
        for(int i=0;i<5;i++){
            int k=i;
            if(i==4){Item(Segments[i],(orders.Length+(tender?1:0)).ToString(),"Разовые заказы и договоры",g==4,()=>buyerGroup=4);continue;}
            int us=Served(i,mine);Item(Segments[i],Num(All(i)),us>0?$"У вас {Num(us)}":$"Свободны {Num(All(i)-firms.Sum(f=>Served(k,f)))}",g==i,()=>buyerGroup=k);
        }
        Facts("Чем они отличаются",(g==3?"Кто это":"Объём",g==0?"до 12 тыс.":g==1?"от 12 тыс.":g==2?"любой":g==3?"люди":"разный"),("Как платят",new[]{"за объём","каждый месяц","за лицензию","подписка","за работу"}[g]));
        string[] need={"Проверяют до 12 тысяч документов в месяц и считают каждую копейку.","Проверяют много документов. Им важны понятные расходы.","Хранят данные у себя, поэтому ставят модель на свой сервер.","Обычные люди. Смотрят на цену, качество и рекламу.","Нанимают студию на один заказ или на несколько месяцев."};
        Mid(Segments[g],need[g]);
        int third=(midW-20)/3;for(int i=0;i<3;i++){int j=i;Button(Areas[i],midX+i*(third+10),Top+92,third,40,()=>demandField=j,demandField==i);}
        if(g==4){
            int y=Top+158;
            foreach(var o in orders){RowBox(y,54,Client(o),()=>{Go(0);slot=Array.FindIndex(w.Market.ToArray(),x=>x.Id==o.Id);});Cell(Client(o),0,y+33,false,null,true);Cell("решение "+DayOf(o.Due),170,y+33,false,dim);Cell("до "+Cash(o.Limit),midW,y+33,true);y+=54;}
            if(tender){RowBox(y,54,contract.Client,()=>OpenBusiness(3));Cell(contract.Client,0,y+33,false,null,true,160);Cell("договор на "+Often(contract.Months),170,y+33,false,dim);Cell("до "+Cash(contract.Budget)+" в месяц",midW,y+33,true);y+=54;}
            if(orders.Length==0&&!tender)Cell("По этой задаче сейчас никто не ищет студию.",0,y+30,false,dim);
            Live("Работа для компаний");
            Stats(("Заказов",orders.Length.ToString(),null),("Договоров",tender?"1":"0",null),("Ваши победы",mine.Wins.ToString(),null),("Ваши договоры",mine.Clients.Count+" из 2",null));
            LiveLink("Все договоры",()=>OpenBusiness(3));
            Foot("Нажмите на строку, чтобы открыть заказ",true,("Все заказы",()=>Go(0),true));return;
        }
        int total=All(g);var rows=firms.Select(f=>(f,n:Served(g,f))).OrderByDescending(v=>v.f==mine).ThenByDescending(v=>v.n).ToArray();int free=total-rows.Sum(r=>r.n);
        Bars(rows.Where(r=>r.f==mine||r.n>0).Take(6).Select(r=>(r.f==mine?"Вы":r.f.Name,(double)r.n,Num(r.n),r.f==mine)).Append((g==3?"Без подписки":"Вручную",free,Num(free),false)).ToArray(),Top+190,46);
        var group=customers.Where(c=>Group(c)==g).ToArray();
        Strip((g==3?"Всего людей":"Всего компаний",Num(total),null),("Свободны",Num(free),null),g==3?("Реклама","расширяет охват",null):("Документов в месяц",Num(group.Sum(c=>c.Units))+" тыс.",null));
        Live("Ваше место здесь");
        int us2=Served(g,mine);
        Stats((g==3?"Ваши люди":"Ваши клиенты",Num(us2),null),("Ваша доля",$"{100d*us2/Math.Max(1,total):F0} %",null),("У соперников",Num(rows.Where(r=>r.f!=mine).Sum(r=>r.n)),null),("Свободны",Num(free),null));
        var prices=g==3?firms.Where(f=>f.LiveApp!=null&&f.Models[f.LiveApp.Model].Field==demandField).Select(f=>(f==mine?"Вы":f.Name,Cash(f.LiveApp.Price),(Color?)(f==mine?glow:null))).ToArray():
            offers.Where(o=>(o.p.Live.Channel==2)==(g==2)&&(g==2||o.p.Live.Channel==g)).Select(o=>(o.f==mine?"Вы":o.f.Name,Cash(o.p.Live.Price),(Color?)(o.f==mine?glow:null))).ToArray();
        if(prices.Length>0)Rows(new[]{"Цена за 1000 документов","Подписка в месяц","Лицензия в месяц","Подписка в месяц"}[g],prices.Take(5).ToArray());
        if(w.Era()>0)Say("Эпоха чат-моделей меняет этот рынок: каждый год компаний, которые покупают разбор документов, становится меньше.");
        bool has=mine.Models.Any(m=>m.Field==demandField);
        Foot(has?"У вас есть модель для этой задачи":"Для этой задачи у вас нет модели",has,(has?g==3?"Открыть приложение":"Открыть продукт":"Создать модель",()=>{
            if(!has){Go(5);if(w.Labs)return;step=0;D.Field=demandField;}
            else if(g==3){OpenBusiness(2);appModel=mine.Models.FindIndex(m=>m.Field==demandField);}
            else {Go(4);Choose(demandField,g);}
        },!w.Over));
    }

    void AppTab(){
        var a=w.Me;var u=a.Usage;bool on=a.App!=null||a.LiveApp!=null;
        List("Приложение");
        if(a.Models.Count==0){
            Para("Приложению нужна модель. Подойдёт любая, даже обученная для заказа.",ListX+18,listY+20,ListW-36,15,dim);
            Mid("Приложение для обычных людей","Люди платят сами, без договоров и отдела продаж.");NetArt(Top+140,300,0,Areas);
            Live("Живой расчёт");Stats(("Подписчиков","0",null),("Запуск",Cash(a.AppFee()),null));
            Foot("Сначала обучите модель",false,("Обучить модель",()=>Go(5),!w.Over),("Получить первый заказ",()=>Go(0),true));return;
        }
        appModel=Math.Clamp(appModel,0,a.Models.Count-1);
        Put(bold,"Какая модель отвечает",ListX+18,listY+14,15,ink);listY+=28;
        var best=Enumerable.Range(0,a.Models.Count).GroupBy(i=>a.Models[i].Field).Select(g=>g.MaxBy(i=>a.Models[i].AtMonth(w.Period))).ToHashSet();
        if(!best.Any(i=>a.Models[i]==a.Models[appModel]))best.Add(appModel);
        foreach(int i in best.OrderBy(i=>a.Models[i].Field)){int k=i;var v=a.Models[i];Item(Areas[v.Field],$"{v.AtMonth(w.Period):F0} %",ModelName(v.Spec),appModel==i,()=>{appModel=k;confirm="";});}
        Put(bold,"Реклама в месяц",ListX+18,listY+20,15,ink);
        int each=(ListW-28-16)/3,z=0;foreach(int cost in new[]{0,1000,4000}){int c=cost;Button(cost==0?"Нет":Cash(cost),ListX+14+z++*(each+8),listY+32,each,38,()=>{ads=c;confirm="";},ads==cost);}
        Para("Реклама приводит новых людей, но не заставит платить за слабую модель.",ListX+18,listY+96,ListW-36,14,dim);
        var m=a.Models[appModel];var history=a.Mix.TakeLast(12).ToArray();
        Mid(on?"Подписчики приложения":"Приложение для обычных людей",on?"Обычные люди платят сами, без договоров и отдела продаж.":"Люди платят сами, без договоров и отдела продаж. Выберите модель и цену.");
        if(history.Any(t=>t.Subscribers>0))Columns(history.Select(t=>(double)t.Subscribers).ToArray(),history.Select(t=>MonthTick(t.Month)).ToArray(),Top+150,290,v=>Cash((int)v));
        else NetArt(Top+130,310,m.Spec.Size<200?0:m.Spec.Size<600?1:2,[Areas[m.Field]]);
        Strip(("Подписчиков",Num(u?.Customers??0),null),("Пришли","+"+(u?.New??0),cyan),("Ушли","−"+(u?.Lost??0),u?.Lost>0?gold:null),("Верных ответов",$"{m.AtMonth(w.Period):F0} %",null));
        Live("Живой расчёт");
        int people=u?.Customers??0,income=people*fee,left=income-(on?350+2*people+income*3/100:0)-(u?.Cloud??0)-ads,need=(int)Math.Ceiling((350+ads)/(.97*fee-2));
        Stats(("Подписчиков",Num(people),null),("Поступит",Cash(income),null),("Реклама",Cash(-ads),ads>0?gold:null),("Останется",DeltaCash(left),Tone(left)));
        SlideCard("Цена подписки",fee+" $",4,40,1,fee,v=>{fee=v;confirm="";});
        var rivals=w.Firms.Where(f=>f!=a&&!f.Closed&&f.LiveApp!=null).OrderByDescending(f=>f.Users.Count).Take(4).Select(f=>($"{f.Name}, {f.LiveApp.Price} $",Num(f.Users.Count*10),(Color?)null)).ToArray();
        if(rivals.Length>0)Rows("Люди у соперников",rivals);
        Say($"При такой цене и рекламе приложение окупается от {Count(need,"подписчика","подписчиков","подписчиков")}.");
        var plan=new Tariff(appModel,fee,ads);bool can=w.Period<w.Months-1;
        Foot(!on?"Сейчас приложение не работает":a.App==null?"Приложение отключится в конце месяца":plan==a.App?"Приложение работает на этих условиях":"Новые условия начнут действовать с 1-го числа",on&&a.App!=null,
            Sure("app",on?"Сохранить с 1-го числа":"Запустить за "+Cash(a.AppFee()),()=>w.Subscribe(a,plan),can&&plan!=a.App&&(on||a.Cash>=a.AppFee())),
            a.App!=null?Sure("stop","Отключить",()=>w.Subscribe(a,null)):default);
    }
}
