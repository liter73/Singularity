using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Products;
using System;
using System.Linq;

public partial class Main {
    bool selling,poach,threeMonths;
    int promoOwner,promoPercent=50,promoBudget=1500,salesTab,pilotBack,previewPeriod=-1;
    Intro previewOffer;
    Impact projection;
    static string ProductTitle(int key)=>Areas[key/3]+" · "+Names[key%3];
    static string Signed(int value)=>value.ToString("+0;-0;0");
    static string DeltaCash(int value)=>(value>0?"+":"")+Cash(value);
    void SelectProduct(int field,int kind){
        if(selling)OpenSales(field*3+kind);else Choose(field,kind);
    }
    void OpenSales(int key,int tab=0){
        Choose(key/3,key%3);
        selling=true;promoOwner=0;previewPeriod=-1;pilotBack=0;salesTab=tab;
        var offer=w.Me.NextIntro;
        poach=offer?.Key==key?offer.Switchers:w.Firms.Skip(1).Any(f=>!f.Closed&&f.Products.Any(p=>p.Key/3==segment&&p.Accounts.Count>0));
        promoPercent=offer?.Key==key?offer.Percent:50;
        promoBudget=offer?.Key==key?offer.Budget:1500;
    }
    void SwitchBoard(){
        int last=Math.Min(w.Period,w.Months-1);
        var flows=w.Transfers.Where(t=>t.Month>=last-(threeMonths?2:0)&&t.Month<=last&&t.From!=t.To).ToArray();
        int Count(int from,int to)=>flows.Where(t=>t.From==from&&t.To==to).Sum(t=>t.Count);
        var rows=Enumerable.Range(-1,w.Firms.Count+1).Where(i=>i!=0)
            .Select(i=>(id:i,name:i<0?"Ручная работа":w.Firms[i].Name,won:Count(i,0),lost:Count(0,i))).ToArray();
        int won=rows.Sum(x=>x.won),lost=rows.Sum(x=>x.lost);
        T("Клиенты всей студии",55,190,22,ink);
        Fit(w.Me.Products.Sum(p=>p.Accounts.Count)+" орг.",382,190,108,17,cyan);
        Button("Этот месяц",55,209,204,36,()=>threeMonths=false,!threeMonths);
        Button("3 месяца",270,209,218,36,()=>threeMonths=true,threeMonths);
        T("Изменение числа клиентов",55,282,17,dim);
        Fit(Signed(won-lost),370,283,198,20,won>=lost?cyan:gold);
        T("Поставщик",55,325,15,dim);T("Ушли к ним",221,325,15,gold);T("Пришли к нам",370,325,15,cyan);
        R(334,338,1,rows.Length*38,edge);
        int max=Math.Max(1,rows.Max(r=>Math.Max(r.won,r.lost)));
        int y=363;
        foreach(var r in rows.OrderByDescending(r=>r.won+r.lost)){
            if(r.id>0)Button(r.name,54,y-21,122,30,()=>{salesTab=1;promoOwner=r.id;pilotBack=0;},salesTab==1&&promoOwner==r.id);
            else Fit(r.name,55,y,119,15,ink);
            Fit(r.lost.ToString(),184,y,43,15,r.lost==0?dim:gold);
            Fit(r.won.ToString(),447,y,44,15,r.won==0?dim:cyan);
            float l=98f*r.lost/max,h=98f*r.won/max;
            R(232,y-11,98,10,edge);R(339,y-11,98,10,edge);
            if(l>0)R(330-l,y-11,l,10,gold);
            if(h>0)R(339,y-11,h,10,cyan);
            Tip(54,y-24,436,35,r.id<0?"Эти компании обрабатывали документы сами или вернулись к ручной работе.":
                $"{r.name}   •   Нажмите на компанию, чтобы открыть историю её акций.");
            y+=38;
        }
        if(rows.Length<=5){
            R(55,553,432,1,edge);
            Fit("Нажмите на компанию, чтобы изучить её скидки.",55,585,432,16,dim);
        }
        Fit($"Все продукты    •    Пришли {won}    •    Ушли {lost}",55,622,431,16,dim);
    }
    void SalesDesk(){
        string[] tabs={"Пробный месяц","Мои акции","Управление"};
        for(int i=0;i<3;i++){int j=i;Button(tabs[i],555+i*225,264,215,37,()=>{salesTab=j;promoOwner=pilotBack=0;},salesTab==i&&(i!=1||promoOwner==0));}
        if(salesTab==1){PromoHistory();return;}
        if(salesTab==2){SalesManager();return;}
        var a=w.Me;var item=ProductHere;
        var p=new Intro(ProductKey,poach,promoPercent,promoBudget);
        string block=w.PromoBlock(a,p);
        var prev=a.NextIntro;
        if(block!=""){
            Fit(block,556,384,660,21,gold);
            Fit("Акция действует один месяц. Можно выбрать один продукт на всю компанию.",556,426,661,16,ink);
            Button("К настройке продукта",556,466,320,47,()=>Choose(segment,channel),true);
            if(prev!=null)Button("Открыть назначенную акцию",889,466,329,47,()=>OpenSales(prev.Key));
            return;
        }
        if(previewOffer!=p||previewPeriod!=w.Period){
            previewOffer=p;previewPeriod=w.Period;projection=w.PreviewIntro(a,p);
        }
        var effect=projection;
        Fit($"С 1-го числа    •    {ProductTitle(p.Key)}    •    тариф {Cash((item.Draft??item.Live).Price)}"+(channel==0?" за 1 000 документов":" в месяц"),556,331,657,17,ink);
        T("Кому предложить",556,377,17,dim);
        Button("Работают вручную",763,350,218,38,()=>poach=false,!poach);
        Button("У конкурентов",993,350,227,38,()=>poach=true,poach);
        T("Скидка на 1-й месяц",556,424,17,dim);T("Лимит на все скидки",556,471,17,dim);
        for(int i=0;i<3;i++){
            int d=(i+1)*25,c=new[]{500,1500,4000}[i];
            Button(d+"%",763+i*155,397,147,38,()=>promoPercent=d,promoPercent==d);
            Button(Cash(c),763+i*155,444,147,38,()=>promoBudget=c,promoBudget==c);
        }
        Tip(551,443,663,40,"Платите только скидками из выставленных счетов. Один клиент может получить скидку раз в полгода.");
        Box(555,497,666,87,coal,edge);
        T("Прогноз относительно обычных продаж",572,524,16,dim);
        Fit($"Клиенты  {Signed(effect.Extra)}",572,561,147,19,ink);
        Fit($"Скидки  {Cash(effect.Credit)}",729,561,184,18,gold);
        Fit($"Прибыль  {DeltaCash(effect.Change)}",920,561,281,19,effect.Change<0?gold:cyan);
        Tip(555,497,666,87,"Оценка по выборке клиентов и публичным тарифам. В обоих вариантах вычисления оплачены по цене облака.");
        string text=prev==null?"Действует один месяц. При продлении клиент платит полную цену.":$"Назначено   •   {ProductTitle(prev.Key)}   −{prev.Percent}%  до {Cash(prev.Budget)}";
        Fit(text,556,611,662,16,prev==null?dim:cyan);
        Button(prev==p?"Акция назначена":prev==null?"Назначить на следующий месяц":"Заменить назначенную акцию",555,626,422,47,()=>w.ScheduleIntro(a,p),true,prev!=p);
        Button("Отменить акцию",988,626,231,47,()=>w.ScheduleIntro(a,null),false,prev!=null);
    }
    void PromoHistory(){
        var series=w.Firms[promoOwner].Pilots;
        if(series.Count==0){
            if(promoOwner!=0){Fit(w.Firms[promoOwner].Name+" пока не проводит акций.",556,382,663,21,ink);return;}
            T("Здесь появятся итоги всех акций",556,382,22,ink);
            Fit("Задайте скидку и закройте месяц. Вы увидите, сколько клиентов прибавилось.",556,428,660,16,dim);
            Fit("Ещё через два месяца станет ясно, сколько из них осталось.",556,461,660,16,dim);
            Button("Настроить пробный месяц",556,497,323,45,()=>salesTab=0,true);return;
        }
        pilotBack=Math.Min(pilotBack,series.Count-1);
        var row=series[^(pilotBack+1)];var p=row.Offer;var e=row.Effect;
        Fit($"{w.Firms[promoOwner].Name}   •   {Origin.AddMonths(row.Month):MM.yyyy}   •   {ProductTitle(p.Key)}   −{p.Percent}%",555,339,453,19,ink);
        Button("‹ Раньше",1015,312,100,37,()=>pilotBack++,false,pilotBack+1<series.Count);
        Button("Позже ›",1123,312,96,37,()=>pilotBack--,false,pilotBack>0);
        Fit((p.Switchers?"От других поставщиков":"С ручной обработки")+$"    •    Скидки {Cash(e.Credit)} из {Cash(p.Budget)}",556,375,661,16,dim);
        T("Сколько клиентов осталось",556,420,19,ink);
        int[] counts={e.Clients,row.Second,row.Third};
        for(int i=0;i<3;i++){
            int y=453+34*i;
            T(i==0?"Получили скидку":i==1?"Второй месяц":"Третий месяц",556,y,16,dim);
            if(counts[i]<0)T("Ждём продления",787,y,16,dim);
            else{
                Meter(787,y-10,359,counts[i],Math.Max(1,e.Clients),cyan);
                T(counts[i].ToString(),1160,y,16,ink);
            }
        }
        Box(555,544,665,92,coal,edge);
        Fit("Первый месяц в сравнении с тем же рынком без этой акции",572,573,627,16,dim);
        Fit($"Дополнительные клиенты  {Signed(e.Extra)}",572,612,318,18,ink);
        Fit($"Изменение прибыли  {DeltaCash(e.Change)}",900,612,302,18,e.Change<0?gold:cyan);
        Tip(555,544,666,92,"Повторный расчёт при тех же ценах и составе клиентов. Для обоих вариантов применён тариф облака.");
        Fit("Учтены все продукты компании по этой задаче и продления без перерыва.",556,666,663,15,dim);
    }
    void SalesManager(){
        var a=w.Me;
        T("Цены и скидки всей студии",556,348,22,ink);
        Button(a.AutoSales?"Вернуть ручное управление":"Поручить отделу продаж",994,318,225,42,()=>{w.DelegateSales(a,!a.AutoSales);previewPeriod=-1;},!a.AutoSales,!w.Over&&w.Period<w.Months-1);
        Fit("После закрытия месяца отдел предложит новые тарифы и не более одной акции.",556,389,664,16,ink);
        Fit("До 1-го числа их можно изменить. Отключение отменит только решения отдела.",556,418,665,16,dim);
        Fit("Запуск, выбор модели, проверка и остановка продаж останутся за вами.",556,447,665,16,dim);
        R(556,467,662,1,edge);
        var changes=a.Products.Where(p=>p.AutoPrice).OrderBy(p=>p.Key).ToArray();
        T($"Автоматические изменения цен   •   {changes.Length}",556,498,18,ink);
        for(int i=0;i<changes.Length;i++){
            var item=changes[i];int key=item.Key;
            Button($"{ProductTitle(key)}   {item.Live.Price} → {item.Draft.Price} $",556+i%3*224,513+i/3*36,215,31,()=>Choose(key/3,key%3));
        }
        if(changes.Length==0)Fit(a.AutoSales?"Пока тарифы не менялись.":"Сейчас вы сами задаёте цены и скидки.",556,558,662,16,dim);
        Button(a.NextIntro is {} p?$"Акция   •   {ProductTitle(p.Key)}   −{p.Percent}%":"Выбрать акцию",556,631,415,42,()=>OpenSales(a.NextIntro?.Key??ProductKey));
        Button("Итоги моих акций",983,631,236,42,()=>salesTab=1);
    }
    async void SalesTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        async System.Threading.Tasks.Task Click(int x,int y){
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            LocalInput(new InputEventMouseButton{Position=new(x,y),ButtonIndex=MouseButton.Left,Pressed=true});
        }
        await Click(376,663);await Click(1080,366);await Click(1130,413);await Click(800,457);
        await Click(675,650);
        bool ok=w.Me.NextIntro==new Intro(0,true,75,500);
        await Click(1080,643);ok&=w.Me.NextIntro==null;
        await Click(960,459);await Click(695,649);await Click(381,666);
        ok&=w.Me.Pilots.Count==1&&w.Me.NextIntro==null;
        await Click(865,283);ok&=salesTab==1;
        await Click(1120,287);await Click(1110,345);ok&=w.Me.AutoSales;
        await Click(389,665);await Click(389,665);ok&=w.Me.Pilots[0].Third>=0;
        await Click(1120,338);ok&=!w.Me.AutoSales;
        await Click(110,355);if(promoOwner!=1)await Click(110,393);
        ok&=promoOwner==1&&salesTab==1;
        await Click(881,281);ok&=promoOwner==0;
        Go(9);await Click(284,244);ok&=archiveIndex==1;
        GD.Print("Sales, targeting, cancel, credit, history, delegation, retention, rival reports and journal: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
