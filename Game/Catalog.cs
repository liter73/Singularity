using Godot;
using Singularity.Race;
using System;
using System.Linq;
using static Singularity.Race.Products;
using static Singularity.Race.Calendar;

public partial class Main {
    int segment,channel,rate,review,replicas,modelIndex,design,labNode;
    bool analysis,lab,stopConfirm;
    int ProductKey=>segment*3+channel;
    Product ProductHere=>w.Me.Products.FirstOrDefault(x=>x.Key==ProductKey);
    Weights[] LibraryHere=>w.Me.Models.Where(x=>x.Field==segment).ToArray();
    void Choose(int a,int b){
        segment=a;channel=b;selling=stopConfirm=analysis=lab=false;design=1;labNode=0;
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

        if(selling)SwitchBoard();
        else CatalogTotals(item,bill);
        Button(analysis||selling?"К тарифу":"Спрос и цены",54,644,201,38,()=>{if(selling)Choose(segment,channel);else analysis=!analysis;});
        if(selling)Button("Закрыть месяц  ›",264,644,225,38,()=>Move(Month(w.Period+1)),true,!w.Over);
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
                T(labels[i],54,392+31*i,16,dim);
                T(Cash(amounts[i]),340,392+31*i,17,amounts[i]<0?gold:cyan);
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
            T("Как продать модель",54,308,22,ink);
            string[] lines={"1. Обучите свою сеть или возьмите","    готовую из завершённого тендера.","2. Подберите тариф под объём работы.","3. Запустите продукт до начала месяца.","4. В конце месяца придёт оплата.","","У клиента есть выбор. Если сумма","цены и потерь слишком высока, он","останется с ручной обработкой."};
            for(int i=0;i<lines.Length;i++)T(lines[i],54,353+i*30,16,dim);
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
        Fit(chosen.Spec.Label+"   /   "+(modelIndex+1)+" из "+options.Length,609,289,274,17,ink);
        Button("›",886,264,40,36,()=>modelIndex=(modelIndex+1)%options.Length,false,options.Length>1);
        Button("Обучить новую модель",943,264,278,36,()=>lab=true);
        Fit($"Пропуски {metric.Miss:P1}   ·   ложные тревоги {metric.FalseAlarm:P1}",556,328,665,16,cyan);
        T(new[]{"За 1 000 документов","Цена подписки в месяц","Лицензия на месяц"}[channel],556,372,17,ink);
        Button("−",885,342,46,43,()=>rate-=Step[channel],false,rate>Step[channel]);
        T(Cash(rate),979,371,20,ink);
        Button("+",1172,342,48,43,()=>rate+=Step[channel],false,rate<Step[channel]*30);
        if(channel!=2){
            T("Доля ручной проверки",556,419,17,ink);
            for(int i=0;i<3;i++){int x=i*5;Button(x+"%",885+i*114,392,106,38,()=>review=x,review==x);}
            T("Лимит ускорителей",556,466,17,ink);
            for(int i=0;i<4;i++){int x=i+1;Button(x.ToString(),885+i*85,438,77,38,()=>replicas=x,replicas==x);}
            Fit($"До {MaxUnits(p):N0} тыс. документов в месяц. Проверка — 0,06 $ за документ.",556,503,662,15,dim);
        }else{
            T("Изолированное развёртывание у заказчика.",556,424,17,cyan);
            T("Он оплачивает вычисления, вы — поддержку.",556,458,16,dim);
        }
        int count=channel==2?5:40;
        int units=channel==2?900:Math.Min(800,MaxUnits(p));
        if(item?.Bill!=null&&item.Bill.Clients>0){count=item.Bill.Clients;units=item.Bill.Volume;}
        int net=Report(p,w.Period,count,units,owner:w.Me).Profit;
        Fit(units>MaxUnits(p)?"Текущий объём превышает мощность. Часть клиентов уйдёт.":$"Пример · {count} клиентов, {units} тыс. документов → {Cash(net)} до общих расходов",556,539,661,16,net<0||units>MaxUnits(p)?gold:ink);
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
        var designs=Presets.Concat(Calendar.Weights.Where(x=>x.Date<=w.Now).Select(x=>x.Model)).Append(spec.Graph==null&&Available(spec,w.Now)?spec:Presets[1]).Distinct().ToArray();
        design=Math.Clamp(design,0,designs.Length-1);
        var m=designs[design];var q=w.StudyQuote(w.Me,m,segment,labNode);
        T("Разработка   /   "+Tasks[segment],556,295,21,ink);
        Button("Собрать свою архитектуру  ›",556,305,665,38,()=>{Go(5);step=0;D.Field=segment;});
        Button("‹",556,356,64,43,()=>design=(design+designs.Length-1)%designs.Length);
        T(m.Label+"    /    "+m.Layers+" × "+m.Width,666,384,18,cyan);
        Button("›",1159,356,62,43,()=>design=(design+1)%designs.Length);
        RouteButton(556,422,665,labNode,m,m.Public?.6:m.Tokens,i=>labNode=i);
        T($"Старт {Stamp(q.Start)}   →   готовность {Stamp(q.End)}",556,504,18,ink);
        var pending=w.Me.Research.FirstOrDefault(x=>x.Field==segment&&x.Model==m);
        bool known=LibraryHere.Any(x=>x.Spec==m);
        string error=w.Me.Trials.Any(x=>x.Field==segment&&x.Model==m&&x.Percent<100)?"Продолжите опыт в лаборатории":known?"Уже в библиотеке":pending!=null?"В работе до "+Stamp(pending.End):w.Me.Jobs.Any(j=>j.Plan.Spec==m&&Order(j.Plan.RequestId,w.Seed).Field==segment)?"Эта сеть уже обучается для тендера":q.Cost>w.Me.Cash?"Не хватает средств":q.End>=Month(w.Months-1)||w.Over?"Нет времени на выпуск":"";
        if(error=="")error=w.Me.Hardware.Get(labNode,w.Now).Problem(m);
        Fit(error==""?$"Прогноз ≈ {q.Skill:F1}%   ·   обучение без обязательств по тендеру":error,556,547,665,17,gold);
        T("После завершения выберите модель и опубликуйте тариф.",556,580,16,dim);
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
