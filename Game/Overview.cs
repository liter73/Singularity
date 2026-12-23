using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Products;
using System;
using System.Linq;

// Products for companies: one model, many buyers.
public partial class Main {
    void OpenScience(int tab){Go(8);scienceTab=tab;}
    void ProductsTab(){
        var a=w.Me;var item=ProductHere;var options=LibraryHere;bool can=!w.Over&&w.Period<w.Months-1;ProductList();
        if(options.Length==0){
            Mid(Areas[segment],$"Нужна модель, которая {Does[segment]}. Обучите её или выиграйте такой заказ.");NetArt(Top+130,310,1,[Areas[segment]]);
            Live("Живой расчёт");Stats(("Клиентов","0",null),("Запуск",Cash(a.SetupFee(0)),null));Say("Один продукт покупают многие компании. Они платят каждый месяц.");
            Foot("Для продукта нужна модель",false,("Обучить модель",()=>{Go(5);if(w.Labs)return;D.Field=segment;step=1;guided=true;},!w.Over));return;
        }
        modelIndex%=options.Length;var p=new Plan(segment,channel,options[modelIndex].Spec,rate,review,replicas);
        var reports=a.Reports.Where(r=>r.Key==ProductKey).Append(item?.Bill).Where(r=>r!=null).DistinctBy(r=>r.Month).TakeLast(12).ToArray();
        Mid(item==null?"Новый продукт: "+Areas[segment].ToLowerInvariant():Areas[segment],item==null?new[]{"Компании платят за каждую тысячу проверенных документов.","Компании платят одинаковую сумму каждый месяц.","Компания ставит модель на свой сервер и платит за лицензию."}[channel]:
            item.Bill==null&&Finished?"Сколько компаний платило за продукт в последний год.":item.Bill==null?$"Первые клиенты придут {DayOf(Month(w.Period+1))}.":w.Era()>0?"Старый рынок. Компании понемногу уходят к чат-моделям.":"Сколько компаний платит за продукт каждый месяц.");
        if(reports.Length>1)Columns(reports.Select(r=>(double)r.Clients).ToArray(),reports.Select(r=>MonthTick(r.Month)).ToArray(),Top+140,290,v=>Num((int)v));
        else NetArt(Top+130,310,options[modelIndex].Spec.Size<200?0:options[modelIndex].Spec.Size<600?1:2,[Areas[segment]]);
        var bill=item?.Bill??reports.LastOrDefault();
        Strip(("Клиентов",(bill?.Clients??0).ToString(),null),("За месяц",bill==null?"—":$"+{bill.Joined}, −{bill.Lost}",bill?.Lost>bill?.Joined?gold:null),("Верных ответов",$"{options[modelIndex].AtMonth(w.Period):F0} %",null),("Документов",bill==null?"—":Num(bill.Volume)+" тыс.",null));
        var guess=Forecast(p).Bill;int gain2=quote.Gain;
        if(Finished){Live("Итоги");Stats(("Клиентов",(bill?.Clients??0).ToString(),null),("Прибыль",DeltaCash(bill?.Profit??0),Tone(bill?.Profit??0)));}
        else{Live("Живой расчёт");SalesTwin(item?.Bill,guess);}
        Choice("Как платят",["За объём","Подписка","Лицензия"],channel,i=>Choose(segment,i));
        if(options.Length>1)Picker("Модель",ModelName(options[modelIndex].Spec),options.Length,s=>modelIndex=(modelIndex+s+options.Length)%options.Length);
        SlideCard(new[]{"Цена за 1000","Цена в месяц","Цена в месяц"}[channel],Cash(rate),Step[channel],Math.Max(DefaultPrice[channel]*2,rate),Step[channel],rate,v=>rate=v,can);
        var prices=w.Firms.Where(f=>f!=a&&!f.Closed).Select(f=>(f,p:f.Products.FirstOrDefault(v=>v.Live?.Key==ProductKey))).Where(v=>v.p!=null).OrderByDescending(v=>v.p.Accounts.Count).Take(options.Length>1?2:3).ToArray();
        if(prices.Length>0)Rows("Цены соперников",prices.Select(v=>($"{v.f.Name}, {Count(v.p.Accounts.Count,"клиент","клиента","клиентов")}",Cash(v.p.Live.Price),(Color?)null)).ToArray());
        else if(p==(item?.Draft??item?.Live))Say("Чем ниже цена, тем больше клиентов, но меньше прибыль с каждого.");
        if(SalesVerdict(item,p,guess,gain2) is {Length:>0} verdict&&liveY<Top+High-48)Say(verdict,Tone(gain2));
        int fee=a.SetupFee(channel);bool paid=item!=null||a.Cash>=fee;
        Foot(!can?"До конца партии не осталось месяца для продаж":item?.Retire==true?"Продажи остановятся в конце месяца":item==null?"Продажи начнутся с 1-го числа":p!=(item.Draft??item.Live)?"Новая цена начнёт действовать с 1-го числа":"Продукт работает на этих условиях",guess.Profit>=0,
            (item==null?paid?"Запустить продукт за "+Cash(fee):"Нужно "+Cash(fee)+" на запуск":"Сохранить с 1-го числа",()=>{
                if(!w.Publish(a,p))return;
                if(item==null)Go(7);else{Choose(segment,channel);note="Новая цена начнёт действовать с 1-го числа.";}
            },can&&paid&&p!=(item?.Draft??item?.Live)),("Подробнее",()=>productMore=true,true),Opened==2&&item!=null?("Скидки",()=>OpenSales(ProductKey),true):default);
    }
    void ProductList(){
        var a=w.Me;
        List("Продукты");
        for(int i=0;i<3;i++){
            int k=i;var mine=a.Products.Where(p=>p.Key/3==i&&!p.Retire).ToArray();int clients=mine.Sum(p=>p.Accounts.Count),gain=mine.Sum(p=>Paid(p)?.Profit??0);bool any=a.Models.Any(m=>m.Field==k);
            Item(Areas[i],mine.Length==0?"":mine.All(p=>Paid(p)==null)?"скоро":DeltaCash(gain),mine.Length>0?Count(clients,"компания","компании","компаний"):any?"Модель есть, продукта нет":"Нужна модель",segment==i,()=>OpenProduct(k),mine.All(p=>Paid(p)==null)?null:Tone(gain));
        }
        int from=Math.Min(w.Period,w.Months-1)-2;
        var flows=Enumerable.Range(-1,w.Firms.Count+1).Where(i=>i!=0).Select(i=>(name:i<0?"К ручной работе":"К студии "+w.Firms[i].Name,n:w.Transfers.Where(t=>t.Month>=from&&t.From==0&&t.To==i).Sum(t=>t.Count))).Where(v=>v.n>0).OrderByDescending(v=>v.n).Take(3).ToArray();
        if(flows.Length>0)Facts("Куда ушли за 3 месяца",flows.Select(v=>(v.name,v.n.ToString())).ToArray());
    }
    // What the product earns now and what it will earn from the first day of the next month.
    void SalesTwin(Statement now,Statement next)=>Twin("Сейчас","С 1-го числа",("Клиенты",now==null?"—":Num(now.Clients),Num(next.Clients),null,null),
        ("Прибыль",now==null?"—":DeltaCash(now.Profit),DeltaCash(next.Profit),now==null?null:Tone(now.Profit),Tone(next.Profit)));
    // One sentence about a change. Without a change there is nothing to compare.
    static string SalesVerdict(Product item,Plan p,Statement next,int gain)=>item==null?gain<next.Profit-200?$"Часть клиентов перейдёт с ваших других продуктов. Общая прибыль изменится на {DeltaCash(gain)}.":"":
        p==(item.Draft??item.Live)?"":Math.Abs(gain)<50?"Прибыль почти не изменится.":gain>0?$"Это на {Cash(gain)} в месяц выгоднее, чем ничего не менять.":$"Это на {Cash(-gain)} в месяц хуже, чем ничего не менять.";
    // A product already on sale opens with its own way of selling.
    void OpenProduct(int field)=>Choose(field,w.Me.Products.Where(p=>p.Key/3==field&&!p.Retire).Select(p=>p.Key%3).FirstOrDefault());
    Statement Paid(Product p)=>p.Bill??(Finished?w.Me.Reports.LastOrDefault(r=>r.Key==p.Key):null);
    (Statement Bill,int Gain) Forecast(Plan p){
        if(simulated!=p||quoteMonth!=w.Period){simulated=p;quoteMonth=w.Period;quote=w.QuoteSales(w.Me,p);}
        return quote;
    }
}
