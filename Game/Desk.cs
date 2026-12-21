using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class Main {
    static readonly Color ink=new("edf5ff"),dim=new("a3b8cf"),cyan=new("5ae0c0"),gold=new("ffbc6b"),navy=new("0a111d"),panel=new("131f30"),edge=new("30425b"),
        coal=new("101a29"),cream=new("edf5ff"),peach=new("ffbc6b"),mint=new("5ae0c0");
    readonly Dictionary<(Color,Color,int),StyleBoxFlat> styles=new();
    void Box(float x,float y,float width,float height,Color fill,Color border,int radius=9){
        var key=(fill,border,radius);
        if(!styles.TryGetValue(key,out var style)){
            style=new(){BgColor=fill,BorderColor=border,AntiAliasing=true};
            style.SetCornerRadiusAll(radius);style.SetBorderWidthAll(border==fill?0:1);styles[key]=style;
        }
        DrawStyleBox(style,new Rect2(x,y,width,height));
    }
    void Panel(int x,int y,int width,int height,bool dark=false){
        Box(x,y+3,width,height,new("070c14"),new("070c14"),14);
        Box(x,y,width,height,dark?coal:panel,dark?coal:edge,14);
    }
    void R(float x,float y,float width,float height,Color c){
        if(c==panel&&height>70){Panel((int)x,(int)y,(int)width,(int)height);return;}
        DrawRect(new Rect2(x,y,width,height),c);
    }
    bool overlay;
    bool Dark(int x,int y)=>!overlay&&y>=151&&y<=697&&
        ((page==0||page==4)&&x>=535||page==5&&!history&&!help&&x>=754||page==6&&x>=887||page==7&&x>=851||(page==8||page==10)&&x>=822);
    void T(string text,int x,int y,int size,Color color){
        if(Dark(x,y))color=color==ink?cream:color==dim?new("a8bcd1"):color==cyan?mint:color==gold?peach:color;
        DrawString(f,new(x,y),text,HorizontalAlignment.Left,-1,size,color);
    }
    void Button(string s,int x,int y,int w,int h,Action a,bool on=false,bool enabled=true){
        Rect2 box=new(x,y,w,h);
        bool hover=enabled&&box.HasPoint(pointer);
        Color fill=!enabled?navy:on?cyan:hover?new("28435a"):new("1c2e43");
        Box(x,y,w,h,fill,hover?gold:on?fill:edge,7);
        Hint(box,s);
        int size=h>=45?17:15;
        float width=f.GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
        while(size>11&&width>w-12)width=f.GetStringSize(s,HorizontalAlignment.Left,-1,--size).X;
        Color text=!enabled?new("778aa2"):on?navy:ink;
        DrawString(f,new(x+(w-width)/2,y+h/2+size*.36f),s,HorizontalAlignment.Left,-1,size,text);
        if(enabled)hit.Add((box,a));
    }
    void Go(int tab){
        page=tab;scroll=0;expert=library=help=history=false;confirm="";picker=null;moving=wire=-1;
        if(page==11)SyncApp();
        if(page==9)archiveIndex=0;
        if(page==10){yearView=Math.Min(w.LastYear,Origin.AddMinutes(w.Now).Year);techNode=H.Routes(w.Now).First();if(w.Me.Build!=null)tech=w.Me.Build.Id;}
        if(page==8){scienceTab=w.Me.Active()!=null?2:0;personIndex=reportIndex=0;plus=0;}
        if(page==4)Choose(segment,channel);
        if(page==6)selectedServer=H.Bays[bay]?.Model??H.Orders.Find(d=>d.Slot==bay)?.Model??selectedServer;
        if(page==0){
            slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),Open));
            if(H.Get(node,w.Now).Block!="")node=H.Routes(w.Now).First();
        }
    }
    Fleet H=>w.Me.Hardware;
    bool Open(Request o)=>o.Due>w.Now&&!w.Me.Jobs.Any(j=>j.Plan.RequestId==o.Id);
    void Frame(){
        overlay=false;
        R(0,0,1280,768,navy);R(0,0,1280,73,panel);R(0,72,1280,1,edge);
        Box(32,16,40,40,coal,coal);
        for(int i=0;i<3;i++)R(41+i*8,36-6*i,5,11+6*i,peach);
        T("Singularity",84,45,24,ink);
        void Key(int x,string name,string val,Color color){
            R(x-16,15,1,42,edge);T(name,x,27,12,dim);Fit(val,x,51,162,18,color);
        }
        Key(258,"НА СЧЕТУ",Cash(w.Me.Cash),w.Me.Cash<2*(12000+w.Me.Payroll())?gold:cyan);
        Key(431,"ОЖИДАЕМ ОПЛАТУ",Cash(w.Me.Pending.Sum(i=>i.Amount)),ink);
        Key(615,"КАЛЕНДАРЬ",Origin.AddMinutes(w.Now).ToString("dd.MM.yyyy   HH:mm"),ink);
        Button("Пауза",790,16,74,40,()=>pace=0,pace==0);
        Button("1×",870,16,44,40,()=>pace=360,pace==360,!w.Over);
        Button("8×",920,16,44,40,()=>pace=2880,pace==2880,!w.Over);
        Button("К событию",975,16,126,40,()=>Move(-2),false,!w.Over);
        Button("До новостей",1107,16,141,40,()=>Move(-1),false,!w.Over);
        string[] labels={"Студия","Тендеры","Лаборатория","Наука","Серверная","Продукты","Финансы","Итоги","Рынок","Эпоха","Бизнес"};
        int[] tabs={7,0,5,8,6,4,1,2,3,10,11};
        for(int i=0;i<11;i++){
            int tab=tabs[i],x=32+i*111;var rect=new Rect2(x,86,108,48);
            if(page==tab||rect.HasPoint(pointer))Box(x,86,108,48,page==tab?new("243850"):panel,navy);
            var label=labels[i];int size=tab==5?14:16;T(label,x+(108-(int)f.GetStringSize(label,HorizontalAlignment.Left,-1,size).X)/2,116,size,page==tab?gold:ink);
            if(page==tab)R(x+16,132,76,3,gold);
            Hint(rect,label);hit.Add((rect,()=>Go(tab)));
        }
        DrawCircle(new(41,733),5,note==""?cyan:gold);
        Fit(note==""?w.View().Latest:note,57,739,page==5?721:945,16,note==""?dim:gold);
        if(page!=5){
            Button("Помощь  F1",1010,712,116,40,()=>guide=true);
            Button("Новая игра",1132,712,116,40,()=>reset=true);
        }
        if(w.Sandbox)T("ПЕСОЧНИЦА",87,63,11,gold);
    }
    void Home(){
        Panel(32,151,798,546);Panel(851,151,397,546,true);
        T("ОБЗОР СТУДИИ     /     "+(Math.Min(w.Months,w.Period+1))+" ИЗ "+w.Months+" МЕСЯЦЕВ",58,188,14,gold);
        T("План на месяц",58,231,32,ink);
        Fit("Команда и офис    "+Cash(12000+w.Me.Payroll())+" / мес.",465,227,328,16,dim);
        var orders=w.Market.ToArray();
        for(int i=0;i<orders.Length;i++){
            var o=orders[i];int y=255+i*86,k=i;
            var job=w.Me.Jobs.Find(j=>j.Plan.RequestId==o.Id);
            string state=o.Due<=w.Now?"Завершён":job==null?"До "+Date(o.Due):w.Now>=job.Quote.Finish?"На проверке":"Принят";
            Box(56,y,750,75,new("19293b"),edge);
            R(56,y+10,4,55,Open(o)?gold:cyan);
            T(o.Name,75,y+29,20,ink);Fit(Tasks[o.Field]+(o.Context>1024?$" · {o.Context/1024}K":"")+(Hardware.Private(o.Id,w.Seed)?" · без облака":""),75,y+56,330,15,dim);
            T(Cash(o.Limit),415,y+30,19,ink);T(state,415,y+55,15,Open(o)?gold:cyan);
            Button(Open(o)?"Подготовить заявку":"Подробнее",601,y+15,186,45,()=>{Go(0);slot=k;},Open(o)&&!orders.Take(k).Any(Open));
        }
        if(orders.Length<3){
            var queued=w.Me.Research.OrderBy(x=>x.End).FirstOrDefault();
            var delivery=H.Orders.OrderBy(x=>x.Due).FirstOrDefault();
            string hint=w.Me.Active() is Project study?$"Серия №{study.Id} · отчёт {Date(study.Plan.End)}":queued!=null?$"Обучение · {Areas[queued.Field]} до {Stamp(queued.End)}":delivery!=null?$"Поставка {Hardware.Catalog[delivery.Model].Name} · {Date(delivery.Due)}":"Третий тендер появится с открытием рынка API в июле 2020 г.";
            Fit(hint,76,454,690,15,dim);
            int start=Month(w.Period),end=Month(w.Period+1);
            int Axis(int time)=>76+Math.Clamp((time-start)*710/(end-start),0,710);
            R(76,483,710,2,edge);
            foreach(var order in orders){
                int mark=Axis(order.Due);
                R(mark,476,2,15,gold);
                if(pointer.DistanceTo(new Vector2(mark,484))<13)
                    Fit(order.Name+" · дедлайн "+Date(order.Due),252,509,418,14,gold);
            }
            DrawCircle(new(Axis(w.Now),484),6,cyan);
            T("1-е",76,507,13,dim);T("Конец месяца",683,507,13,dim);
        }
        T("ВЫЧИСЛЕНИЯ",58,550,14,dim);
        Button(w.Me.Build!=null?Methods.All[w.Me.Build.Id].Name+" до "+Date(w.Me.Build.End):w.Me.Active()!=null?"Серия в работе":"Наука · "+w.Me.Team.Count+" в штате",337,522,312,38,()=>Go(w.Me.Build!=null?10:8));
        Button("Все узлы   ›",664,522,140,38,()=>Go(6));
        for(int i=0;i<2;i++){
            int n=i*2,x=56+i*382;var c=H.Get(n,w.Now);int free=w.Me.Available(n,w.Now);
            Box(x,575,368,98,new("101c2a"),edge);
            DrawCircle(new(x+23,603),6,c.Block!=""?dim:free>w.Now?gold:cyan);
            T(c.Block==""?c.Name:(i==0?"Место A":"Место B"),x+41,609,18,ink);
            hit.Add((new Rect2(x,575,368,98),()=>{Go(6);bay=n/2;selectedServer=H.Bays[bay]?.Model??0;}));
            Fit(c.Block!=""?c.Block:free==w.Now?"Свободен  ·  "+c.GB+" ГБ на карту":"Занят до "+Stamp(free),x+18,647,325,16,dim);
        }
        var pending=orders.FirstOrDefault(Open);
        bool first=w.Now==0&&w.Me.Jobs.Count==0;
        T("СЛЕДУЮЩИЙ ШАГ",877,193,14,gold);
        T(first?"Первый контракт":pending!=null?"Свободный тендер":"Время исследований",877,238,25,ink);
        string[] lines=first?new[]{"Начните с модели на 355 млн весов.","Укажите цену за работу. Клиент учтёт","также стоимость ошибок. Оплата","придёт после победы в торгах."}:pending!=null?new[]{"Проверьте срок и доступность узлов.","Если сервер занят, проверьте","допустимость аренды в облаке.","Готовые сети дешевле применять."}:new[]{"Пока ожидаете результатов, можно","проверить новую схему или выпустить","готовую сеть в виде продукта.","Время идёт только по вашей команде."};
        for(int i=0;i<4;i++)Fit(lines[i],877,278+26*i,345,16,dim);
        Button(pending!=null?"Открыть тендер":"Перейти в лабораторию",877,385,344,50,()=>Go(pending!=null?0:5),true);
        R(877,464,344,1,new("304257"));T(w.Sandbox?"ПОКАЗАТЕЛИ":"ЦЕЛИ СЕЗОНА",877,502,14,gold);
        T($"Победы в торгах      {w.Me.Wins} / 18",877,540,18,ink);
        T($"Клиенты продуктов     {w.Me.Products.Sum(p=>p.Accounts.Count)} / 100",877,578,18,ink);
        Meter(877,549,344,w.Me.Wins,18,gold);
        Meter(877,588,344,w.Me.Products.Sum(p=>p.Accounts.Count),100,cyan);
        Button("Соперники",877,618,142,48,()=>Go(3));
        Button("Капитал и ЦОД  ›",1029,618,192,48,()=>Go(11));
    }
    void Brief(){
        Panel(32,151,482,546);
        string title=page switch{0=>"Условия сделки",1=>"Запас средств",2=>"Решение клиента",_=>"Положение студии"};
        T(title,57,202,26,ink);
        if(page==0&&w.Market.Any()){
            var o=w.Market.ElementAt(Math.Min(slot,w.Market.Count()-1));
            if(o.Due<=w.Now){
                var r=w.Results.First(x=>x.Id==o.Id);
                var own=r.Bids.FirstOrDefault(b=>b.Name==w.Me.Name);
                T(o.Name+"   /   "+Date(o.Due),57,265,20,ink);
                Fit("Победитель · "+r.Winner,57,316,421,21,cyan);
                T(own==null?"Вы не подавали заявку.":"Ваш итог с ошибками   "+Cash(own.Total),57,370,17,ink);
                Fit(r.Winner==w.Me.Name?"Срок выплаты   "+Date(o.Pay):own?.Status=="допуск"?"Клиент нашёл более выгодное предложение.":own==null?"Откройте другие доступные тендеры.":"Причина отказа · "+own.Status,57,422,426,17,gold);
                Button("Все итоги торгов",57,625,430,48,()=>Go(2));return;
            }
            var job=w.Me.Jobs.Find(j=>j.Plan.RequestId==o.Id);
            var q=job?.Quote??w.Price(w.Me,new(o.Id,spec,node,price));
            int bid=job?.Plan.Price??price;
            int loss=(int)Math.Round((100-q.Forecast)*o.ErrorCost);
            void Row(int y,string name,string value,Color color){T(name,57,y,16,dim);Fit(value,315,y,173,19,color);}
            Row(251,"Ваш гонорар",Cash(bid),ink);Row(290,"Оценка потерь клиента",Cash(loss),gold);
            R(57,313,430,1,edge);Row(353,"Итого для клиента",Cash(loss+bid),loss+bid>o.Limit?gold:cyan);
            R(57,376,430,9,edge);R(57,376,430*Math.Clamp((loss+bid)/(float)o.Limit,0,1),9,loss+bid>o.Limit?gold:cyan);
            T("Бюджет клиента   "+Cash(o.Limit),57,417,16,dim);
            Row(472,"Ваши затраты",Cash(q.Cost),ink);
            Row(511,"При победе останется",Cash(bid-q.Cost),bid>q.Cost?cyan:gold);
            T("Затраты спишутся сразу. В случае проигрыша",57,565,16,dim);
            T("модель останется в вашей библиотеке.",57,591,16,dim);
            if(job==null&&o.Due>w.Now)
                Button("Сравнить стоимость и сроки",57,625,430,48,()=>Pick(spec,q.Reuse?.15:spec.Public?.6:spec.Tokens,node,i=>node=i));
            else Button("К плану на месяц",57,625,430,48,()=>Go(7));return;
        }
        string[] labels={"В кассе","Доход от продаж","Аренда для обучения","Энергия на обучение","Победы в торгах"};
        string[] vals={Cash(w.Me.Cash),Cash(w.Me.Revenue),Cash(H.CloudSpend),$"{H.Kwh:N0} кВт·ч",w.Me.Wins+" / 18"};
        for(int i=0;i<5;i++){int y=262+i*64;R(57,y+20,430,1,edge);T(labels[i],57,y,16,dim);Fit(vals[i],305,y,180,19,ink);}
        Fit("Офис и команда   −"+Cash(12000+w.Me.Payroll())+" в месяц",57,591,426,17,gold);
        if(page==3){
            Button("Журнал решений",57,625,233,48,()=>Go(9),true);
            Button("Хронология",298,625,189,48,()=>Go(10));
        }
        else Button("К плану на месяц",57,625,430,48,()=>Go(7));
    }
}
