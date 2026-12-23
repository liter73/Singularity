using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Products;
using System;
using System.Linq;

// First screens of Models, Servers and Company, and the short product form.
public partial class Main {
    void ServersHome(){
        Panel(32,151,1216,546);
        var own=Enumerable.Range(0,2).Where(i=>H.Bays[i]!=null).ToArray();
        var busy=own.Where(i=>w.Me.Available(i*2,w.Now)>w.Now).ToArray();
        T(own.Length==0?"Своего сервера нет":busy.Length==0?own.Length==1?"Свой сервер свободен":"Оба сервера свободны":
            busy.Length<own.Length?"Один сервер свободен, второй занят":"Сервер занят до "+DayOf(busy.Min(i=>w.Me.Available(i*2,w.Now))),57,203,28,ink);
        string text=own.Length==0?"Модели можно обучать на арендованных серверах. Свой сервер дешевле, если учить часто.":
            $"{string.Join(" и ",own.Select(i=>H.Get(i*2,w.Now).Name))}. Средняя модель учится {Days(H.Get(own[0]*2,w.Now).Minutes(Presets[1],Presets[1].Tokens)+180)}. "+
            (own.Length==1?"Второй сервер нужен, если заказы начнут ждать очереди.":"Две модели можно учить одновременно.");
        int y=Para(text,57,246,900,18,dim);
        foreach(var order in H.Orders){T($"{Hardware.Catalog[order.Model].Name} привезут {DayOf(order.Due)}",57,y+8,17,cyan);y+=30;}
        int halls=w.Me.Sites.Count;
        if(halls>0){T($"Дата-центры: {halls}. Работают: {w.Me.Sites.Count(s=>s.Ready())}.",57,y+8,17,ink);y+=30;}
        int at=Primary("Сравнить с арендой",57,y+22,()=>compareCompute=true);
        at=Second("Купить оборудование",at,y+22,()=>rack=true);
        Second("Дата-центры в США",at,y+22,()=>OpenBusiness(1));
    }
    void CompanyHome(){
        var a=w.Me;
        Panel(32,151,1216,546);
        int next=w.Period>=w.Months?a.Cash+a.Pending.Sum(i=>i.Amount):a.Forecast(w.Period),change=next-a.Cash;
        T(change<0?$"До конца месяца станет меньше на {Cash(-change)}":$"До конца месяца прибавится {Cash(change)}",57,203,28,ink);
        void Row(int y,string name,string value,Color color){R(57,y-28,1166,1,edge);T(name,57,y,18,dim);T(value,1223-Wide(value,19),y,19,color);}
        Row(258,"Сейчас",Cash(a.Cash),ink);
        Row(304,"Ожидается к "+DayOf(Month(w.Period+1)),Cash(next),next<0?gold:cyan);
        Row(350,"Офис и команда в месяц",Cash(Upkeep()),ink);
        Row(396,"Долг банку",Cash(a.Loan),ink);
        T(next<0?"Денег не хватит на обязательные выплаты.":$"Если новых доходов не появится, денег хватит {Runway()}.",57,452,17,next<0?gold:dim);
        int at=Primary("Найти деньги",57,480,()=>OpenBusiness(0));
        at=Second(a.Team.Count==0?"Команда":$"Команда: {a.Team.Count}",at,480,()=>OpenScience(a.Team.Count==0?0:1));
        at=Second("Соперники",at,480,()=>OpenBusiness(4));
        at=Second("Рейтинг и цели",at,480,()=>Go(3));
        Second("Все операции",at,480,()=>ledger=true);
        if(w.Labs)Second(a.Name=="Ваша студия"?"Назвать компанию":"Название: "+a.Name,57,548,AskCompany);
    }
    void OpenScience(int tab){Go(8);scienceTab=tab;}
    void ProductsTab(){
        var a=w.Me;var item=ProductHere;var options=LibraryHere;bool can=!w.Over&&w.Period<w.Months-1;
        List("Продукты");
        for(int i=0;i<3;i++){
            int k=i;var mine=a.Products.Where(p=>p.Key/3==i&&!p.Retire).ToArray();int clients=mine.Sum(p=>p.Accounts.Count),gain=mine.Sum(p=>p.Bill?.Profit??0);bool any=a.Models.Any(m=>m.Field==k);
            Item(Areas[i],mine.Length==0?"":mine.All(p=>p.Bill==null)?"скоро":DeltaCash(gain),mine.Length>0?Count(clients,"компания","компании","компаний"):any?"Модель есть, продукта нет":"Нужна модель",segment==i,()=>OpenProduct(k),mine.All(p=>p.Bill==null)?null:Tone(gain));
        }
        int from=Math.Min(w.Period,w.Months-1)-2;
        var flows=Enumerable.Range(-1,w.Firms.Count+1).Where(i=>i!=0).Select(i=>(name:i<0?"К ручной работе":"К студии "+w.Firms[i].Name,n:w.Transfers.Where(t=>t.Month>=from&&t.From==0&&t.To==i).Sum(t=>t.Count))).Where(v=>v.n>0).OrderByDescending(v=>v.n).Take(3).ToArray();
        if(flows.Length>0)Facts("Куда ушли за 3 месяца",flows.Select(v=>(v.name,v.n.ToString())).ToArray());
        if(options.Length==0){
            Mid(Areas[segment],$"Нужна модель, которая {Does[segment]}. Обучите её или выиграйте такой заказ.");NetArt(Top+130,310,1,[Areas[segment]]);
            Live("Живой расчёт");Stats(("Клиентов","0",null),("Запуск",Cash(a.SetupFee(0)),null));Say("Один продукт покупают многие компании. Они платят каждый месяц.");
            Foot("Для продукта нужна модель",false,("Обучить модель",()=>{Go(5);if(w.Labs)return;D.Field=segment;step=1;guided=true;},!w.Over));return;
        }
        modelIndex%=options.Length;var p=new Plan(segment,channel,options[modelIndex].Spec,rate,review,replicas);
        var reports=a.Reports.Where(r=>r.Key==ProductKey).Append(item?.Bill).Where(r=>r!=null).DistinctBy(r=>r.Month).TakeLast(12).ToArray();
        Mid(item==null?"Новый продукт: "+Areas[segment].ToLowerInvariant():Areas[segment],item==null?new[]{"Компании платят за каждую тысячу проверенных документов.","Компании платят одинаковую сумму каждый месяц.","Компания ставит модель на свой сервер и платит за лицензию."}[channel]:
            item.Bill==null?$"Первые клиенты придут {DayOf(Month(w.Period+1))}.":w.Era()>0?"Старый рынок. Компании понемногу уходят к чат-моделям.":"Сколько компаний платит за продукт каждый месяц.");
        if(reports.Length>1)Columns(reports.Select(r=>(double)r.Clients).ToArray(),reports.Select(r=>MonthTick(r.Month)).ToArray(),Top+140,290,v=>Num((int)v));
        else NetArt(Top+130,310,options[modelIndex].Spec.Size<200?0:options[modelIndex].Spec.Size<600?1:2,[Areas[segment]]);
        var bill=item?.Bill??reports.LastOrDefault();
        Strip(("Клиентов",(bill?.Clients??0).ToString(),null),("За месяц",bill==null?"—":$"+{bill.Joined}, −{bill.Lost}",bill?.Lost>bill?.Joined?gold:null),("Верных ответов",$"{options[modelIndex].AtMonth(w.Period):F0} %",null),("Документов",bill==null?"—":Num(bill.Volume)+" тыс.",null));
        var guess=Forecast(p).Bill;int gain2=quote.Gain;
        Live("Живой расчёт");
        Stats(("Клиентов будет",guess.Clients.ToString(),null),("Прибыль",DeltaCash(guess.Profit),Tone(guess.Profit)),("Сейчас",bill==null||item==null?"—":DeltaCash(bill.Profit),null),("Разница",DeltaCash(gain2),Tone(gain2)));
        Choice("Как платят",["За объём","Подписка","Лицензия"],channel,i=>Choose(segment,i));
        if(options.Length>1)Picker("Модель",ModelName(options[modelIndex].Spec),options.Length,s=>modelIndex=(modelIndex+s+options.Length)%options.Length);
        SlideCard(new[]{"Цена за 1000","Цена в месяц","Цена в месяц"}[channel],Cash(rate),Step[channel],Math.Max(DefaultPrice[channel]*2,rate),Step[channel],rate,v=>rate=v,can);
        var prices=w.Firms.Where(f=>f!=a&&!f.Closed).Select(f=>(f,p:f.Products.FirstOrDefault(v=>v.Live?.Key==ProductKey))).Where(v=>v.p!=null).OrderByDescending(v=>v.p.Accounts.Count).Take(options.Length>1?2:3).ToArray();
        if(prices.Length>0)Rows("Цены соперников",prices.Select(v=>($"{v.f.Name}, {Count(v.p.Accounts.Count,"клиент","клиента","клиентов")}",Cash(v.p.Live.Price),(Color?)null)).ToArray());
        else Say("Чем ниже цена, тем больше клиентов, но меньше прибыль с каждого.");
        int fee=a.SetupFee(channel);bool paid=item!=null||a.Cash>=fee;
        Foot(!can?"До конца партии не осталось месяца для продаж":item?.Retire==true?"Продажи остановятся в конце месяца":item==null?"Продажи начнутся с 1-го числа":p!=(item.Draft??item.Live)?"Новая цена начнёт действовать с 1-го числа":"Продукт работает на этих условиях",guess.Profit>=0,
            (item==null?paid?"Запустить продукт за "+Cash(fee):"Нужно "+Cash(fee)+" на запуск":"Сохранить с 1-го числа",()=>{
                if(!w.Publish(a,p))return;
                if(item==null)Go(7);else{Choose(segment,channel);note="Новая цена начнёт действовать с 1-го числа.";}
            },can&&paid&&p!=(item?.Draft??item?.Live)),("Подробнее",()=>productMore=true,true),Opened==2&&item!=null?("Скидки",()=>{productMore=true;OpenSales(ProductKey);},true):default);
    }
    // A product already on sale opens with its own way of selling.
    void OpenProduct(int field)=>Choose(field,w.Me.Products.Where(p=>p.Key/3==field&&!p.Retire).Select(p=>p.Key%3).FirstOrDefault());
    (Statement Bill,int Gain) Forecast(Plan p){
        if(simulated!=p||quoteMonth!=w.Period){simulated=p;quoteMonth=w.Period;quote=w.QuoteSales(w.Me,p);}
        return quote;
    }
}
