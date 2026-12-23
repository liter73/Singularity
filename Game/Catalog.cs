using Godot;
using Singularity.Race;
using System;
using System.Linq;
using static Singularity.Race.Products;
using static Singularity.Race.Calendar;

public partial class Main {
    Plan simulated;
    int quoteMonth;
    (Statement Bill,int Gain) quote;
    int segment,channel,rate,review,replicas,modelIndex;
    int ProductKey=>segment*3+channel;
    Product ProductHere=>w.Me.Products.FirstOrDefault(x=>x.Key==ProductKey);
    Weights[] LibraryHere=>w.Me.Models.Where(x=>x.Field==segment).ToArray();
    void Choose(int a,int b){
        simulated=null;segment=a;channel=b;selling=false;
        var item=ProductHere;
        Plan p=item?.Draft??item?.Live;
        rate=p?.Price??DefaultPrice[b];review=p?.Review??0;replicas=p?.Capacity??1;
        modelIndex=Math.Max(0,Array.FindIndex(LibraryHere,x=>x.Spec==p?.Model));
    }
    // What a product earned last month and the settings that rarely change.
    void ProductDetail(){
        var a=w.Me;var item=ProductHere;var options=LibraryHere;ProductList();modelIndex%=options.Length;bool can=!w.Over&&w.Period<w.Months-1;
        var chosen=options[modelIndex];var p=new Plan(segment,channel,chosen.Spec,rate,review,replicas);var metric=Audit(chosen,w.Period,review);var bill=item?.Bill??a.Reports.LastOrDefault(r=>r.Key==ProductKey);
        Mid(Areas[segment]+": подробности",bill==null?"Первый отчёт придёт через месяц после запуска.":$"Из чего сложилась прибыль за {MonthNames2[bill.Month%12]} {2019+bill.Month/12} года.");
        if(bill==null)NetArt(Top+130,310,Look(chosen.Spec),[Areas[segment]]);
        else Bars([("Поступило",bill.Sales,DeltaCash(bill.Sales),false),("Серверы",-bill.Inference,DeltaCash(-bill.Inference),false),("Проверка людьми",-bill.Labor,DeltaCash(-bill.Labor),false),("Поддержка клиентов",-bill.Service,DeltaCash(-bill.Service),false),("Прибыль",bill.Profit,DeltaCash(bill.Profit),true)],Top+160,58,190);
        Strip(("Отказали клиентам",(bill?.Refused??0).ToString(),bill?.Refused>0?gold:null),("Больше всего клиентов",a.BestAudience.ToString(),null),("Продажи за всё время",Short(a.ProductSales),null));
        var (guess,gain)=Forecast(p);Live("Живой расчёт");SalesTwin(item?.Bill,guess);
        if(options.Length>1)Picker("Модель",ModelName(chosen.Spec),options.Length,s=>modelIndex=(modelIndex+s+options.Length)%options.Length);
        if(channel!=2){
            Choice("Проверять вручную",["Нет","5 %","10 %"],review/5,i=>review=i*5,can);
            Choice("Видеокарт под продукт",["1","2","3","4"],replicas-1,i=>replicas=i+1,can);
            Rows("Качество",("Пропускает",$"{One(metric.Miss*100)} %",null),("Зря тревожит",$"{One(metric.FalseAlarm*100)} %",null),("Успеет за месяц",Num(MaxUnits(p))+" тыс.",null));
            Say("Ручная проверка исправляет ошибки, но стоит 0,06 $ за документ.");
        }else{
            Rows("Качество",("Пропускает",$"{One(metric.Miss*100)} %",null),("Зря тревожит",$"{One(metric.FalseAlarm*100)} %",null));
            Say("Модель стоит на сервере клиента. Он сам платит за вычисления, а вы отвечаете за поддержку.");
        }
        bool same=p==(item?.Draft??item?.Live);
        if(SalesVerdict(item,p,guess,gain) is {Length:>0} verdict&&liveY<Top+High-48)Say(verdict,Tone(gain));
        Foot(item==null?"Продукт ещё не запущен":item.Retire?"Продажи остановятся в конце месяца":same?"Продукт работает на этих условиях":"Изменения начнут действовать с 1-го числа",item?.Retire!=true,
            item==null?default:("Сохранить с 1-го числа",()=>{if(w.Publish(a,p)){Choose(segment,channel);productMore=true;note="Изменения начнут действовать с 1-го числа.";}},can&&!same),
            item!=null&&!item.Retire?Sure("retire","Остановить продажи",()=>{w.Withdraw(a,ProductKey);return true;},can):default,("Вернуться к цене",()=>productMore=false,true));
    }
}
