using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Products;
using System;
using System.Linq;

public partial class Main {
    bool selling,poach;
    int promoOwner,promoPercent=50,promoBudget=1500,salesTab,pilotBack,previewPeriod=-1;
    Intro previewOffer;
    Impact projection;
    static string ProductTitle(int key)=>Areas[key/3]+", "+new[]{"за объём","подписка","лицензия"}[key%3];
    static string Signed(int value)=>value.ToString("+0;-0;0");
    static string DeltaCash(int value)=>(value>0?"+":"")+Cash(value);
    void OpenSales(int key,int tab=0){
        Choose(key/3,key%3);
        selling=true;promoOwner=0;previewPeriod=-1;pilotBack=0;salesTab=tab;
        var offer=w.Me.NextIntro;
        poach=offer?.Key==key?offer.Switchers:w.Firms.Skip(1).Any(f=>!f.Closed&&f.Products.Any(p=>p.Key/3==segment&&p.Accounts.Count>0));
        promoPercent=offer?.Key==key?offer.Percent:50;
        promoBudget=offer?.Key==key?offer.Budget:1500;
    }
    // Discounts: a new one, how earlier ones went, and a department that decides alone.
    void SalesTabs(){
        var a=w.Me;List("Скидки");
        Item("Новая скидка",a.NextIntro!=null?"назначена":"","",salesTab==0,()=>salesTab=0,cyan);
        Item("Мои прошлые скидки",a.Pilots.Count.ToString(),"",salesTab==1&&promoOwner==0,()=>{salesTab=1;promoOwner=pilotBack=0;});
        Item("Отдел продаж",a.AutoSales?"работает":"","",salesTab==2,()=>salesTab=2,cyan);
        for(int i=1;i<w.Firms.Count;i++){int k=i;var f=w.Firms[i];if(f.Pilots.Count>0||promoOwner==i)Item("Скидки "+f.Name,f.Pilots.Count.ToString(),"",salesTab==1&&promoOwner==i,()=>{salesTab=1;promoOwner=k;pilotBack=0;});}
        if(salesTab==1)PastOffers();else if(salesTab==2)SalesManager();else NewOffer();
    }
    (string,Action,bool) Leave=>("Вернуться к продукту",()=>{int f=segment,c=channel;Go(4);Choose(f,c);},true);
    void NewOffer(){
        var a=w.Me;var item=ProductHere;var p=new Intro(ProductKey,poach,promoPercent,promoBudget);var prev=a.NextIntro;string block=w.PromoBlock(a,p);
        int last=Math.Min(w.Period,w.Months-1);var flows=w.Transfers.Where(t=>t.Month>=last-2&&t.Month<=last&&t.From!=t.To).ToArray();
        int Moved(int from,int to)=>flows.Where(t=>t.From==from&&t.To==to).Sum(t=>t.Count);
        var rows=Enumerable.Range(-1,w.Firms.Count+1).Where(i=>i!=0).Select(i=>(Name:i<0?"Ручная работа":w.Firms[i].Name,Won:Moved(i,0),Lost:Moved(0,i))).OrderByDescending(r=>r.Won+r.Lost).Take(7).ToArray();
        Mid("Скидка на первый месяц","Клиент пробует продукт дешевле, а потом платит полную цену.");
        Put(bold,"Откуда пришли и куда ушли клиенты за 3 месяца",midX,Top+138,16,ink);
        Bars(rows.Select(r=>(r.Name,(double)(r.Won-r.Lost),$"+{r.Won}, −{r.Lost}",false)).ToArray(),Top+180,42,170);
        Live("Живой расчёт");
        if(block!=""){Say(block.TrimEnd('.')+".",gold);Foot("Скидку сейчас не назначить",false,Leave,prev!=null?("Отменить скидку",()=>w.ScheduleIntro(a,null),true):default);Strip(("Назначена",prev==null?"нет":ProductTitle(prev.Key),null));return;}
        if(previewOffer!=p||previewPeriod!=w.Period){previewOffer=p;previewPeriod=w.Period;projection=w.PreviewIntro(a,p);}
        var effect=projection;
        Strip(("Продукт",ProductTitle(p.Key),null),("Обычная цена",Cash((item.Draft??item.Live).Price),null),("Назначена",prev==null?"нет":$"−{prev.Percent} %, до {Cash(prev.Budget)}",prev==null?null:cyan));
        Stats(("Новых клиентов",Signed(effect.Extra),null),("Прибыль",DeltaCash(effect.Change),Tone(effect.Change)));
        Tip(LiveX+18,Top+52,LiveW-36,62,"Сравнение с тем же месяцем без скидки. Соперники могут изменить цены.");
        var mine=a.Products.Where(v=>!v.Retire).Select(v=>v.Key).OrderBy(k=>k).ToArray();int at=Array.IndexOf(mine,ProductKey);
        Picker("Продукт",ProductTitle(ProductKey),mine.Length,s=>OpenSales(mine[(at+s+mine.Length)%mine.Length]));
        Choice("Кому предложить",["Без студии","У соперников"],poach?1:0,i=>poach=i==1);
        Choice("Скидка",["25 %","50 %","75 %"],promoPercent/25-1,i=>promoPercent=(i+1)*25);
        int[] limits={500,1500,4000};Choice("Не больше, чем",limits.Select(Cash).ToArray(),Array.IndexOf(limits,promoBudget),i=>promoBudget=limits[i]);
        Foot(prev==p?"Скидка начнёт действовать с 1-го числа":effect.Change<0?"По расчёту скидка не окупится за месяц":"Скидка должна окупиться",prev==p||effect.Change>=0,
            (prev==p?"Скидка назначена":prev==null?"Назначить скидку":"Заменить скидку",()=>w.ScheduleIntro(a,p),prev!=p),prev!=null?("Отменить",()=>w.ScheduleIntro(a,null),true):default,Leave);
    }
    void PastOffers(){
        var series=w.Firms[promoOwner].Pilots;string whose=promoOwner==0?"Мои прошлые скидки":"Скидки "+w.Firms[promoOwner].Name;
        if(series.Count==0){
            Mid(whose,"Здесь будет видно, сколько клиентов пришло по скидке и сколько осталось.");NetArt(Top+130,310,1,["Скидки"]);Live("Итоги");Stats(("Скидок","0",null));
            Foot("Скидок ещё не было",true,promoOwner==0?("Назначить скидку",()=>salesTab=0,true):Leave);return;
        }
        pilotBack=Math.Clamp(pilotBack,0,series.Count-1);var row=series[^(pilotBack+1)];var p=row.Offer;var e=row.Effect;
        Mid(whose,$"{Capital(MonthNames2[row.Month%12])} {2019+row.Month/12}. {ProductTitle(p.Key)}. Скидка {p.Percent} %.");
        Button("‹",midX+midW-100,Top+20,44,36,()=>pilotBack++,false,pilotBack+1<series.Count);Button("›",midX+midW-48,Top+20,44,36,()=>pilotBack--,false,pilotBack>0);
        Put(bold,"Сколько клиентов осталось",midX,Top+134,16,ink);
        Bars([("Получили скидку",e.Clients,e.Clients.ToString(),true),("Второй месяц",Math.Max(0,row.Second),row.Second<0?"ещё рано":row.Second.ToString(),false),("Третий месяц",Math.Max(0,row.Third),row.Third<0?"ещё рано":row.Third.ToString(),false)],Top+190,64,180);
        Strip(("Кому",p.Switchers?"у соперников":"без студии",null),("Потратили на скидки",Cash(e.Credit),null),("Можно было до",Cash(p.Budget),null),("Осталось клиентов",row.Third>=0?$"{100*row.Third/Math.Max(1,e.Clients)} %":"узнаем позже",null));
        Live("Первый месяц");Stats(("Новых клиентов",Signed(e.Extra),null),("Прибыль",DeltaCash(e.Change),Tone(e.Change)));
        Say("Это сравнение с тем же рынком, но без скидки.");Say("Показана скидка "+(series.Count-pilotBack)+" из "+series.Count+".");
        Foot(e.Change<0?"В первый месяц скидка не окупилась":"Скидка окупилась сразу",e.Change>=0,promoOwner==0?("Назначить новую",()=>salesTab=0,true):Leave,promoOwner==0?Leave:default);
    }
    void SalesManager(){
        var a=w.Me;var changes=a.Products.Where(p=>p.AutoPrice).OrderBy(p=>p.Key).ToArray();
        Mid("Отдел продаж",a.AutoSales?"Отдел сам меняет цены и назначает скидки. До 1-го числа вы можете всё исправить.":"Отдел может сам менять цены и назначать скидки. Запуск, модели и остановка останутся за вами.");
        Heads(Top+140,("Продукт",0,false),("Сейчас",midW-130,true),("С 1-го числа",midW,true));int y=Top+152;
        foreach(var item in changes.Take(7)){int key=item.Key;RowBox(y,44,ProductTitle(key),()=>{Go(4);Choose(key/3,key%3);});Cell(ProductTitle(key),0,y+28,false,null,true,340);Cell(Cash(item.Live?.Price??0),midW-130,y+28,true,dim);Cell(Cash(item.Draft?.Price??item.Live?.Price??0),midW,y+28,true,copper,true);y+=46;}
        if(changes.Length==0)Cell(a.AutoSales?"Пока отдел оставил цены как есть.":"Сейчас вы сами задаёте все цены.",0,y+28,false,dim);
        Live("Как идут продажи");var bills=a.Products.Where(p=>p.Bill!=null).Select(p=>p.Bill).ToArray();
        Stats(("Клиентов",bills.Sum(b=>b.Clients).ToString(),null),("Прибыль",DeltaCash(bills.Sum(b=>b.Profit)),Tone(bills.Sum(b=>b.Profit))),("Продуктов",a.Products.Count(p=>!p.Retire).ToString(),null),("Скидок было",a.Pilots.Count.ToString(),null));
        Say(a.NextIntro is {} n?$"Назначена скидка {n.Percent} % на продукт «{ProductTitle(n.Key)}».":"Скидок на следующий месяц нет.");Say("Если забрать управление, отменятся только решения отдела.");
        Foot(a.AutoSales?"Отдел работает":"Ценами управляете вы",true,(a.AutoSales?"Управлять самому":"Поручить отделу",()=>{w.DelegateSales(a,!a.AutoSales);previewPeriod=-1;},!w.Over&&w.Period<w.Months-1),Leave);
    }
    async void SalesTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        opened=2;await Press("Скидки");await Press("У соперников");await Press("75 %");await Press("500\u00a0$");await Press("Назначить скидку");
        Expect(w.Me.NextIntro==new Intro(0,true,75,500),"scheduled "+w.Me.NextIntro);await Press("Отменить");Expect(w.Me.NextIntro==null,"cancelled");
        await Press("Без студии");await Press("4\u00a0000");await Press("Назначить скидку");NextMonth();Expect(w.Me.Pilots.Count==1&&w.Me.NextIntro==null,"first month");
        await Press("Мои прошлые скидки");Expect(salesTab==1,"history");
        await Press("Отдел продаж");await Press("Поручить отделу");Expect(w.Me.AutoSales,"delegated");
        NextMonth();NextMonth();Expect(w.Me.Pilots[0].Third>=0,"third month");await Press("Управлять самому");Expect(!w.Me.AutoSales,"back by hand");
        while(w.Firms[1].Pilots.Count==0&&w.Period<40){w.Me.Cash=900000;NextMonth();}
        await Press("Скидки "+w.Firms[1].Name);Expect(promoOwner==1&&salesTab==1,"a rival's discounts");await Press("Вернуться к продукту");Expect(!selling&&page==4,"back to the product");
        await Press("Подробнее");Expect(productMore,"details");await Press("5 %");Expect(review==5,"checks by hand");await Press("Сохранить");Expect(ProductHere.Draft?.Review==5,"saved");
        await Press("Остановить продажи");await Press("Подтвердить");Expect(ProductHere.Retire,"stopped");
        await Press("Статистика");await Press("Журнал");await Press("OpenAI");Expect(archiveIndex==1,"journal of a rival");
        GD.Print("Discounts, history, delegation, retention, rivals, details and stopping: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
