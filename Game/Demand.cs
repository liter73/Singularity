using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int demandField,buyerGroup;
    bool standings;
    static readonly string[] Segments={"Малые команды","Крупные потоки","Закрытые данные","Частные лица","Заказчики проектов"};
    static int Group(Customer c)=>c.Private?2:c.Units<=12?0:1;
    void OpenDemand(int field,int group=0){
        Go(3);standings=false;demandField=field;buyerGroup=group;
    }
    void Demand(){
        Button("Спрос на модели",350,90,209,42,()=>standings=false,!standings);
        Button("Рейтинг и цели",570,90,203,42,()=>standings=true,standings);
        Button("Доходы компаний",784,90,221,42,()=>OpenBusiness(4));
        if(standings){Panel(535,151,713,546);Brief();Race();return;}
        Panel(32,151,1216,86);
        T("Задача",55,202,18,dim);
        for(int i=0;i<3;i++){int j=i;Button(Tasks[i],160+i*357,171,345,46,()=>demandField=j,demandField==i);}
        Panel(32,251,565,446);Panel(612,251,636,446,true);
        int period=Math.Min(w.Months-1,w.Period);
        var customers=Products.Audience(w.Seed,period,demandField);
        var firms=w.Firms.Where(f=>!f.Closed).ToArray();
        var offers=firms.SelectMany(f=>f.Products.Where(p=>p.Live?.Field==demandField).Select(p=>(f,p))).ToArray();
        var owners=offers.SelectMany(x=>x.p.Accounts.Select(id=>(id,x.f))).ToDictionary(t=>t.id,t=>t.f);
        var mine=w.Me;
        int seats=firms.Where(f=>f.LiveApp!=null&&f.Models[f.LiveApp.Model].Field==demandField).Sum(f=>f.Users.Count*10);
        var orders=w.Market.Where(o=>o.Field==demandField&&o.Due>w.Now).ToArray();
        var contract=w.Contract();
        bool available=contract?.Field==demandField;
        int count=orders.Length+(available?1:0);
        T("Кто покупает",54,294,22,ink);
        T("Обслуживаются / всего",363,294,15,dim);
        int[] totals=new int[5],served=new int[5],ours=new int[5];
        foreach(var c in customers){
            int k=Group(c);totals[k]++;
            if(owners.TryGetValue(c.Id,out var f)){served[k]++;if(f==mine)ours[k]++;}
        }
        totals[3]=(120+5*period)*10;served[3]=seats;
        ours[3]=mine.LiveApp!=null&&mine.Models[mine.LiveApp.Model].Field==demandField?mine.Users.Count*10:0;
        totals[4]=count;served[4]=orders.Count(o=>mine.Jobs.Any(j=>j.Plan.RequestId==o.Id))+(available&&mine.Offer!=null?1:0);
        for(int i=0;i<5;i++){
            int k=i,y=313+i*68;
            var rect=new Rect2(51,y,526,61);
            Box(51,y,526,61,i==buyerGroup?new("193a39"):coal,i==buyerGroup?cyan:rect.HasPoint(pointer)?dim:edge);
            T(Segments[i],66,y+25,17,ink);
            Fit(i==4?$"Заявки   {served[i]} / {totals[i]}":$"{served[i]:N0} / {totals[i]:N0}",397,y+25,162,16,dim);
            Meter(66,y+40,491,served[i],Math.Max(1,totals[i]),i==4?gold:cyan);
            hit.Add((rect,()=>buyerGroup=k));
        }
        Fit("Первые три строки — организации. Частные лица указаны в людях.",54,677,518,15,dim);
        int g=buyerGroup;
        T(Segments[g],637,295,23,ink);
        string[] need={"До 12 тыс. документов в месяц. Важна цена небольшого заказа.","Более 12 тыс. документов. Нужны предсказуемые расходы и мощность.","Данные хранятся у клиента. Требуется локальная установка.","Личное приложение. Важны месячная цена, качество и известность.","Разовая поставка или обслуживание компании на несколько месяцев."};
        Fit(need[g],637,331,582,16,dim);
        if(g==4){
            T("Открытые заказы",637,384,18,cyan);
            int y=429;
            foreach(var o in orders){
                Fit(o.Name+"   •   до "+Date(o.Due),637,y,310,16,ink);
                Button("Бюджет "+Cash(o.Limit)+" ›",965,y-28,252,38,()=>{Go(0);slot=Array.FindIndex(w.Market.ToArray(),x=>x.Id==o.Id);});y+=48;
            }
            if(available){
                T(contract.Client+"   •   "+contract.Months+" мес.",637,y,16,ink);
                Button(Cash(contract.Budget)+" / мес.  ›",965,y-28,252,38,()=>OpenBusiness(3));y+=48;
            }
            if(count==0)Fit("Новых заказов по этой задаче сейчас нет. Выберите другую задачу.",637,437,580,16,dim);
            Button("Все тендеры",637,615,280,53,()=>Go(0));Button("Все договоры",932,615,285,53,()=>OpenBusiness(3));return;
        }
        int free=totals[g]-served[g];
        string[] stat={"Ваша студия","У соперников",g==3?"Без подписки":"Вручную"};
        int[] values={ours[g],served[g]-ours[g],free};
        Color[] colors={cyan,new("89a9ff"),gold};
        float start=638;
        R(start,372,580,18,edge);
        for(int j=0;j<3;j++){
            float len=580f*values[j]/Math.Max(1,totals[g]);if(len>0)R(start,372,len,18,colors[j]);start+=len;
            T(stat[j],638+j*193,422,15,dim);T(values[j].ToString("N0"),638+j*193,452,21,colors[j]);
        }
        R(638,475,580,1,edge);
        string[] approach={"API с оплатой за объём","Подписка для организаций","Лицензия на сервер клиента","Приложение по подписке"};
        T("Вариант продажи",637,511,15,dim);T(approach[g],637,545,21,cyan);
        if(g<3){
            var group=customers.Where(c=>Group(c)==g).ToArray();
            int volume=group.Sum(c=>c.Units);
            Fit($"Спрос   {volume:N0} тыс. документов / мес.    •    Вручную   {group.Where(c=>!owners.ContainsKey(c.Id)).Sum(c=>c.Units):N0} тыс.",637,581,580,16,ink);
        }else Fit("Один пользователь оплачивает месяц. Реклама расширяет охват.",637,581,580,16,ink);
        bool has=mine.Models.Any(m=>m.Field==demandField);
        Button(has?"Выбрать модель":"Создать модель",637,611,282,54,()=>{
            if(!has){Go(5);step=0;D.Field=demandField;}
            else if(g==3){OpenBusiness(2);appModel=mine.Models.FindIndex(m=>m.Field==demandField);}
            else {Go(4);Choose(demandField,g);}
        },true,!w.Over);
        Button(g==3?"Сравнить компании":"Цены конкурентов",932,611,285,54,()=>{
            if(g==3)OpenBusiness(4);else{Go(4);Choose(demandField,g);analysis=true;}
        });
    }
    async void MarketTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        async System.Threading.Tasks.Task Click(int x,int y){
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            _Input(new InputEventMouseButton{Position=new(x+192,y),ButtonIndex=MouseButton.Left,Pressed=true});
        }
        await Click(-90,680);await Click(643,192);await Click(116,478);
        bool ok=page==3&&!standings&&demandField==1&&buyerGroup==2;
        await Click(747,642);ok&=page==5&&step==0&&D.Field==1;
        await Click(150,644);await Click(245,304);ok&=guided&&Blueprint.Width==Presets[0].Width;
        await Click(530,655);ok&=step==4;
        await Click(-100,313);await Click(980,633);ok&=w.Me.Build?.Id==3;
        if(w.Me.Build!=null)Move(w.Me.Build.End);
        ok&=w.Me.Knows(3);
        GD.Print("Demand, guided model and research: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
