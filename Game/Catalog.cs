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
    int segment,channel,rate,review,replicas,modelIndex,design,labNode;
    bool analysis,lab,stopConfirm;
    int ProductKey=>segment*3+channel;
    Product ProductHere=>w.Me.Products.FirstOrDefault(x=>x.Key==ProductKey);
    Weights[] LibraryHere=>w.Me.Models.Where(x=>x.Field==segment).ToArray();
    void Choose(int a,int b){
        simulated=null;segment=a;channel=b;selling=stopConfirm=analysis=lab=false;design=1;labNode=0;
        var item=ProductHere;
        Plan p=item?.Draft??item?.Live;
        rate=p?.Price??DefaultPrice[b];review=p?.Review??0;replicas=p?.Capacity??1;
        modelIndex=Math.Max(0,Array.FindIndex(LibraryHere,x=>x.Spec==p?.Model));
    }
    void Catalog(){
        var item=ProductHere;
        var last=w.Me.Reports.LastOrDefault(x=>x.Key==ProductKey);
        var bill=item?.Bill??last;
        Panel(32,151,482,546);

        if(!selling)Button("‹  Простой вид",795,712,205,40,()=>{int f=segment,c=channel;Go(4);Choose(f,c);});
        if(selling)SwitchBoard();
        else CatalogTotals(item,bill);
        Button(analysis||selling?"К тарифу":"Спрос и цены",54,644,201,38,()=>{if(selling)Choose(segment,channel);else analysis=!analysis;});
        if(selling)Button("К началу месяца  ›",264,644,225,38,()=>Move(Month(w.Period+1)),true,!w.Over);
        else Button("Отдел продаж  ›",264,644,225,38,()=>OpenSales(ProductKey),true);
        for(int i=0;i<3;i++){
            int ix=i;
            bool exists=w.Me.Products.Any(x=>x.Key/3==i&&!x.Retire);
            Button((exists?"• ":"")+Areas[i],555+i*225,167,215,37,()=>SelectProduct(ix,channel),segment==i);
            Button((w.Me.Products.Any(x=>x.Key==segment*3+ix&&!x.Retire)?"• ":"")+Names[ix],555+i*225,212,215,37,()=>SelectProduct(segment,ix),channel==i);
        }
        if(selling){SalesDesk();return;}
        CatalogOffer(item);
    }
    void CatalogTotals(Product item,Statement bill){
        T("Продажи компаниям  "+Cash(w.Me.ProductSales),54,180,18,ink);
        T($"Клиенты   {w.Me.Products.Sum(x=>x.Accounts.Count)} / 100    ·    Рекорд   {w.Me.BestAudience}",54,204,16,dim);
        R(54,218,438,1,edge);
        T(Areas[segment]+"   /   "+Names[channel],54,254,21,ink);
        if(bill!=null){
            string when=Origin.AddMonths(bill.Month).ToString("MM.yyyy");
            T((item?.Bill==null?"Итог ":"Текущий месяц ")+when,54,283,15,dim);
            Fit($"Клиенты   {bill.Clients}    +{bill.Joined} / −{bill.Lost}    •    Отказы   {bill.Refused}",54,320,432,17,cyan);
            T($"Объём    {bill.Volume:N0} тыс. документов",54,351,16,dim);
            string[] labels={"Выручка после скидок","Вычисления","Проверка людьми","Сопровождение","До общих расходов"};
            int[] amounts={bill.Sales,-bill.Inference,-bill.Labor,-bill.Service,bill.Profit};
            for(int i=0;i<5;i++){
                Fit(labels[i],54,392+31*i,174,16,dim);
                Meter(234,382+31*i,92,Math.Abs(amounts[i]),Math.Max(1,bill.Sales),amounts[i]<0?gold:cyan);
                Fit(Cash(amounts[i]),340,392+31*i,148,17,amounts[i]<0?gold:cyan);
            }
            T("Прибыль до общих расходов по месяцам",54,554,15,dim);
            var series=w.Me.Reports.Where(x=>x.Key==ProductKey).TakeLast(12).Select(x=>x.Profit).ToArray();
            int high=series.Select(Math.Abs).Append(1).Max();
            R(54,600,438,1,dim);
            for(int i=0;i<series.Length;i++){
                float h=series[i]*34f/high;
                R(57+i*36,600-Math.Max(h,0),27,Math.Max(1,Math.Abs(h)),h<0?gold:cyan);
            }
        }else{
            var audience=Audience(w.Seed,Math.Min(w.Period,w.Months-1),segment).Where(c=>c.Private==(channel==2)).ToArray();
            int served=w.Firms.Where(a=>!a.Closed).SelectMany(a=>a.Products).Where(x=>x.Live?.Field==segment&&(x.Live.Channel==2)==(channel==2)).Sum(x=>x.Accounts.Count);
            T("Потенциальные клиенты",54,312,21,ink);
            T($"{audience.Length-served} из {audience.Length} работают вручную",54,352,17,cyan);
            Meter(54,370,432,audience.Length-served,audience.Length,cyan);
            Fit(new[]{"Плата за объём выгодна при малой нагрузке.","Фиксированная цена привлекает крупные команды.","Клиент хранит данные на своём сервере."}[channel],54,417,437,16,dim);
            T("Выход на рынок",54,471,20,ink);
            string[] steps={"Подготовить сеть","Подобрать тариф справа","Запустить продажи с первого числа"};
            for(int i=0;i<3;i++){
                bool done=i==0?LibraryHere.Length>0:item?.Draft!=null;
                T((done?"✓   ":$"{i+1}    ")+steps[i],54,511+i*43,17,done?cyan:dim);
            }
        }
    }
    void CatalogOffer(Product item){
        if(analysis){Insights();return;}
        var options=LibraryHere;
        if(lab||options.Length==0){Lab(options.Length>0);return;}
        modelIndex%=options.Length;
        var chosen=options[modelIndex];
        var p=new Plan(segment,channel,chosen.Spec,rate,review,replicas);
        var metric=Audit(chosen,w.Period,review);
        Button("‹",556,264,40,36,()=>modelIndex=(modelIndex+options.Length-1)%options.Length,false,options.Length>1);
        Fit((w.NetOf(w.Me,chosen.Spec)?.Name??chosen.Spec.Label)+"   /   "+(modelIndex+1)+" из "+options.Length,609,289,274,17,ink);
        Button("›",886,264,40,36,()=>modelIndex=(modelIndex+1)%options.Length,false,options.Length>1);
        Button("Обучить новую модель",943,264,278,36,()=>lab=true);
        Fit($"Пропуски {metric.Miss:P1}   ·   ложные тревоги {metric.FalseAlarm:P1}",556,328,665,16,cyan);
        T(new[]{"За 1 000 документов","Цена подписки в месяц","Лицензия на месяц"}[channel],556,372,17,ink);
        Button("−",885,342,46,43,()=>rate-=Step[channel],false,rate>Step[channel]);
        T(Cash(rate),979,371,20,ink);
        Button("+",1172,342,48,43,()=>rate+=Step[channel],false,rate<Step[channel]*30);
        if(channel!=2){
            T("Доля ручной проверки",556,419,17,ink);
            Button("‹",885,392,46,38,()=>review-=5,false,review>0);
            T(review+"%",983,418,19,ink);Button("›",1172,392,48,38,()=>review+=5,false,review<10);
            T("Лимит ускорителей",556,466,17,ink);
            Button("‹",885,438,46,38,()=>replicas--,false,replicas>1);
            T(replicas.ToString(),983,465,19,ink);Button("›",1172,438,48,38,()=>replicas++,false,replicas<4);
            Fit($"До {MaxUnits(p):N0} тыс. документов в месяц. Проверка — 0,06 $ за документ.",556,503,662,15,dim);
        }else{
            T("Изолированное развёртывание у заказчика.",556,424,17,cyan);
            T("Он оплачивает вычисления, вы — поддержку.",556,458,16,dim);
        }
        if(w.Me.Closed){T("Компания закрыта.",556,542,18,gold);return;}
        var estimate=Forecast(p).Bill;
        Fit($"Прогноз   {estimate.Clients} клиентов   •   прибыль продукта {Cash(estimate.Profit)}   •   изменение прибыли студии {DeltaCash(quote.Gain)}",556,539,661,16,quote.Gain<0?gold:cyan);
        Tip(552,510,674,40,"За месяц до общих затрат и разового запуска. Изменение включает переходы с других ваших тарифов. Конкуренты могут поменять цены.");
        bool edit=item!=null;
        string status=item?.Retire==true?"Продажи остановятся в конце месяца":item?.Draft!=null?"Тариф со следующего месяца · "+Cash(item.Draft.Price):item?.Live!=null?"Текущий тариф · "+Cash(item.Live.Price):"Продажи с 1-го числа. Стоимость запуска не возвращается.";
        Fit(w.Period>=w.Months-1?"До конца игры нет полного месяца для продаж":status,556,578,660,17,gold);
        bool can=!w.Over&&w.Period<w.Months-1;
        Button(edit?"Изменить тариф с 1-го числа":"Начать продажи за "+Cash(w.Me.SetupFee(channel)),556,605,401,61,()=>{
            if(w.Publish(w.Me,p)){Choose(segment,channel);note="Условия вступят в силу с начала следующего месяца.";}
        },true,can&&(edit||w.Me.Cash>=w.Me.SetupFee(channel)));
        Button(stopConfirm?"Подтвердить остановку":"Остановить продажи",970,605,251,61,()=>{
            if(stopConfirm){w.Withdraw(w.Me,ProductKey);Choose(segment,channel);note="Следующий месяц пройдёт без этого продукта.";}
            else stopConfirm=true;
        },false,can&&edit&&!item.Retire);
    }
    void Lab(bool back){
        var designs=Presets.Select(m=>m with{Corpus=Science.Mix[0]}).Concat(Calendar.Weights.Where(x=>x.Date<=w.Now).Select(x=>x.Model)).Append(spec.Graph==null&&spec.Corpus!=null&&Available(spec,w.Now)?spec:Presets[1] with{Corpus=Science.Mix[0]}).Distinct().ToArray();
        design=Math.Clamp(design,0,designs.Length-1);
        var m=designs[design];var q=w.StudyQuote(w.Me,m,segment,labNode);
        T("Разработка   /   "+Tasks[segment],556,295,21,ink);
        Button("Собрать свою архитектуру  ›",556,305,665,38,()=>{Go(5);step=0;D.Field=segment;});
        Button("‹",556,356,64,43,()=>design=(design+designs.Length-1)%designs.Length);
        T(m.Label+"    /    "+m.Layers+" × "+m.Width,666,384,18,cyan);
        Button("›",1159,356,62,43,()=>design=(design+1)%designs.Length);
        RouteButton(556,422,665,labNode,m,m.Public?.6:m.Tokens,i=>labNode=i);
        T($"Старт {Stamp(q.Start)}   →   готовность {Stamp(q.End)}",556,504,18,ink);
        var pending=w.Me.Research.FirstOrDefault(x=>(m.Corpus!=null||x.Field==segment)&&x.Model==m);
        bool known=LibraryHere.Any(x=>x.Spec==m);
        string error=w.Me.Trials.Any(x=>(m.Corpus!=null||x.Field==segment)&&x.Model==m&&x.Percent<100)?"Продолжите опыт в лаборатории":known?"Уже в библиотеке":pending!=null?"В работе до "+Stamp(pending.End):w.Me.Jobs.Any(j=>j.Plan.Spec==m&&Order(j.Plan.RequestId,w.Seed).Field==segment)?"Эта сеть уже обучается для заказа":q.Cost>w.Me.Cash?"Не хватает средств":q.End>=Month(w.Months-1)||w.Over?"Нет времени на выпуск":"";
        if(error=="")error=w.Me.Hardware.Get(labNode,w.Now).Problem(m);
        Fit(error==""?$"Прогноз ≈ {q.Skill:F1}%   ·   обучение без обязательств по заказу":error,556,547,665,17,gold);
        Fit(m.Public?"Адаптация под один рынок.":"Доли в метке сети — проценты диалогов, статей и отзывов. Доступны три рынка.",556,580,665,16,dim);
        Button("Обучить за "+Cash(q.Cost),556,606,411,58,()=>{if(w.Develop(w.Me,m,segment,labNode))note="Обучение добавлено в очередь выбранного сервера.";},true,error=="");
        Button("Настроить тариф",978,606,243,58,()=>lab=false,false,back);
    }
    void Insights(){
        var clients=Audience(w.Seed,w.Period,segment).Where(c=>c.Private==(channel==2)).ToArray();
        T("Доступный рынок    /    "+clients.Length+" организаций",556,295,21,ink);
        T(channel==2?"Данные нельзя передавать в облако.":"Подписка и API конкурируют за одни и те же команды.",556,329,16,dim);
        T("Компания",556,360,14,dim);
        T(channel==2?"Лицензия / клиенты":"API за 1 000 / клиенты",746,360,14,dim);
        if(channel!=2)T("Подписка / клиенты",987,360,14,dim);
        int y=392;
        foreach(var f in w.Firms){
            string OfferText(int ch){
                var product=f.Products.FirstOrDefault(p=>p.Live?.Key==segment*3+ch);
                return product==null||f.Closed?"—":Cash(product.Live.Price)+"   /   "+product.Accounts.Count;
            }
            T(f.Name,556,y,17,ink);
            T(OfferText(channel==2?2:0),746,y,16,channel==1?dim:cyan);
            if(channel!=2)T(OfferText(1),987,y,16,channel==1?cyan:dim);
            y+=27;
        }
        R(556,566,660,1,edge);

        Fit("Покупатели сравнивают цены раз в квартал или при подорожании.",556,595,655,16,dim);
        Fit("Они учитывают ошибки, совместимость и стоимость перехода.",556,624,655,16,dim);
        Fit("Скидка на первый месяц даёт повод рассмотреть ваш продукт раньше.",556,653,655,16,dim);
    }
}
