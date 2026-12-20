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
        segment=a;channel=b;stopConfirm=analysis=lab=false;design=1;labNode=0;
        var item=ProductHere;
        Plan p=item?.Draft??item?.Live;
        rate=p?.Price??DefaultPrice[b];review=p?.Review??0;replicas=p?.Capacity??1;
        modelIndex=Math.Max(0,Array.FindIndex(LibraryHere,x=>x.Spec==p?.Model));
    }
    void Catalog(){
        var item=ProductHere;
        var last=w.Me.Reports.LastOrDefault(x=>x.Key==ProductKey);
        var bill=item?.Bill??last;
        R(32,95,482,602,panel);
        T("СТУДИЯ   /   "+Cash(w.Me.Cash),54,131,18,cyan);
        T("Продажи продуктов  "+Cash(w.Me.ProductSales),54,166,19,ink);
        T($"Клиенты   {w.Me.Products.Sum(x=>x.Accounts.Count)} / 100    ·    Рекорд   {w.Me.BestAudience}",54,199,17,dim);
        R(54,218,438,1,edge);
        T(Areas[segment]+"   /   "+Names[channel],54,254,21,ink);
        if(bill!=null){
            string when=Origin.AddMonths(bill.Month).ToString("MM.yyyy");
            T((item?.Bill==null?"Итог ":"Текущий месяц ")+when,54,283,15,dim);
            T($"{bill.Clients} клиентов    +{bill.Joined} / −{bill.Lost}    •    {bill.Refused} отказов",54,320,17,cyan);
            T($"Объём    {bill.Volume:N0} тыс. документов",54,351,16,dim);
            string[] labels={"Выручка","Вычисления","Проверка людьми","Сопровождение","До общих расходов"};
            int[] amounts={bill.Sales,-bill.Inference,-bill.Labor,-bill.Service,bill.Profit};
            for(int i=0;i<5;i++){
                T(labels[i],54,392+31*i,16,dim);
                T(Cash(amounts[i]),340,392+31*i,17,amounts[i]<0?gold:cyan);
            }
            T("Результат по месяцам",54,554,15,dim);
            var series=w.Me.Reports.Where(x=>x.Key==ProductKey).TakeLast(12).Select(x=>x.Profit).ToArray();
            int high=series.Select(Math.Abs).Append(1).Max();
            R(54,600,438,1,dim);
            for(int i=0;i<series.Length;i++){
                float h=series[i]*34f/high;
                R(57+i*36,600-Math.Max(h,0),27,Math.Max(1,Math.Abs(h)),h<0?gold:cyan);
            }
        }else{
            T("Как войти на рынок",54,308,22,ink);
            string[] lines={"1. Обучите свою сеть или возьмите","    готовую из завершённого тендера.","2. Подберите тариф под объём работы.","3. Запустите продукт до начала месяца.","4. В конце месяца придёт оплата.","","У клиента есть выбор. Если сумма","цены и потерь слишком высока, он","останется с ручной обработкой."};
            for(int i=0;i<lines.Length;i++)T(lines[i],54,353+i*30,16,dim);
        }
        Button(analysis?"К тарифу":"Спрос и конкуренты",54,644,435,38,()=>analysis=!analysis);
        for(int i=0;i<3;i++){
            int ix=i;
            bool exists=w.Me.Products.Any(x=>x.Key/3==i&&!x.Retire);
            Button((exists?"• ":"")+Areas[i],555+i*225,167,215,37,()=>Choose(ix,channel),segment==i);
            Button((w.Me.Products.Any(x=>x.Key==segment*3+ix&&!x.Retire)?"• ":"")+Names[ix],555+i*225,212,215,37,()=>Choose(segment,ix),channel==i);
        }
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
        Button("Разработка сети",943,264,278,36,()=>lab=true);
        Fit($"Пропуски {metric.Miss:P1}   ·   ложные тревоги {metric.FalseAlarm:P1}",556,328,665,16,cyan);
        T(new[]{"Цена за 1 000 запросов","Цена подписки в месяц","Лицензия на месяц"}[channel],556,372,17,ink);
        Button("−",885,342,46,43,()=>rate-=Step[channel],false,rate>Step[channel]);
        T(Cash(rate),979,371,20,ink);
        Button("+",1172,342,48,43,()=>rate+=Step[channel],false,rate<Step[channel]*30);
        if(channel!=2){
            T("Проверять вручную",556,419,17,ink);
            for(int i=0;i<3;i++){int x=i*5;Button(x+"%",885+i*114,392,106,38,()=>review=x,review==x);}
            T("Лимит облачных GPU",556,466,17,ink);
            for(int i=0;i<4;i++){int x=i+1;Button(x.ToString(),885+i*85,438,77,38,()=>replicas=x,replicas==x);}
            Fit($"До {MaxUnits(p):N0} тыс. документов в месяц. Проверка — 0,06 $ за документ.",556,503,662,15,dim);
        }else{
            T("Изолированное развёртывание у заказчика.",556,424,17,cyan);
            T("Он оплачивает вычисления, вы — поддержку.",556,458,16,dim);
        }
        int count=channel==2?5:40;
        int units=channel==2?900:Math.Min(800,MaxUnits(p));
        if(item?.Bill!=null&&item.Bill.Clients>0){count=item.Bill.Clients;units=item.Bill.Volume;}
        int net=Report(p,w.Period,count,units).Profit;
        Fit(units>MaxUnits(p)?"Текущий объём превышает мощность. Часть клиентов уйдёт.":$"Пример · {count} клиентов, {units} тыс. документов → {Cash(net)} до общих расходов",556,539,661,16,net<0||units>MaxUnits(p)?gold:ink);
        bool edit=item!=null;
        string status=item?.Retire==true?"Снятие в конце месяца":item?.Draft!=null?"В плане с 1-го числа · "+Cash(item.Draft.Price):item?.Live!=null?"Текущий тариф · "+Cash(item.Live.Price):"Запуск с 1-го числа · взнос не возвращается";
        Fit(w.Period>=35?"Последний период · изменения закрыты":status,556,578,660,17,gold);
        bool can=!w.Over&&w.Period<35;
        Button(edit?"Сохранить с 1-го числа":"Запуск за "+Cash(Setup[channel]),556,605,401,61,()=>{
            if(w.Publish(w.Me,p)){Choose(segment,channel);note="Условия вступят в силу с начала следующего месяца.";}
        },true,can&&(edit||w.Me.Cash>=Setup[channel]));
        Button(stopConfirm?"Подтвердить":"Снять с рынка",970,605,251,61,()=>{
            if(stopConfirm){w.Withdraw(w.Me,ProductKey);Choose(segment,channel);note="Следующий месяц пройдёт без этого продукта.";}
            else stopConfirm=true;
        },false,can&&edit&&!item.Retire);
    }
    void Lab(bool back){
        var designs=Presets.Concat(Presets.Take(2).Select(x=>x with{Public=true}).Where(x=>Available(x,w.Now))).Append(spec.Graph==null?spec:Presets[1]).Distinct().ToArray();
        design=Math.Clamp(design,0,designs.Length-1);
        var m=designs[design];var q=w.StudyQuote(w.Me,m,segment,labNode);
        T("Разработка   /   "+Tasks[segment],556,295,21,ink);
        T("Свою конфигурацию можно задать в разделе «Заявки» → «Схема».",556,332,16,dim);
        Button("‹",556,356,64,43,()=>design=(design+designs.Length-1)%designs.Length);
        T(m.Label+"    /    "+m.Layers+" × "+m.Width,666,384,18,cyan);
        Button("›",1159,356,62,43,()=>design=(design+1)%designs.Length);
        Button("Свой сервер",556,422,320,43,()=>labNode=0,labNode==0);
        Button("Облако P3",890,422,331,43,()=>labNode=1,labNode==1);
        T($"Старт {Stamp(q.Start)}   →   готовность {Stamp(q.End)}",556,504,18,ink);
        var pending=w.Me.Research.FirstOrDefault(x=>x.Field==segment&&x.Model==m);
        bool known=LibraryHere.Any(x=>x.Spec==m);
        string error=w.Me.Trials.Any(x=>x.Field==segment&&x.Model==m&&x.Percent<100)?"Продолжите опыт в лаборатории":known?"Уже в библиотеке":pending!=null?"В работе до "+Stamp(pending.End):w.Me.Jobs.Any(j=>j.Plan.Spec==m&&Order(j.Plan.RequestId,w.Seed).Field==segment)?"Эта сеть уже обучается для тендера":q.Cost>w.Me.Cash?"Не хватает средств":q.End>=Month(35)||w.Over?"Нет времени на выпуск":"";
        Fit(error==""?$"Прогноз ≈ {q.Skill:F1}%   ·   обучение без обязательств по тендеру":error,556,547,665,17,gold);
        T("После завершения выберите модель и опубликуйте тариф.",556,580,16,dim);
        Button("Обучить за "+Cash(q.Cost),556,606,411,58,()=>{if(w.Develop(w.Me,m,segment,labNode))note="Сеть поставлена в общую очередь.";},true,error=="");
        Button("К тарифу",978,606,243,58,()=>lab=false,false,back);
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
            y+=34;
        }
        R(556,525,660,1,edge);
        T("Проверка ошибок",556,560,19,ink);
        T("Пропуск — система не заметила важный случай.",556,591,16,dim);
        T("Ложная тревога — она отметила обычный случай как важный.",556,620,16,dim);
        T("Клиенты оценивают эти ошибки по-разному и учитывают переезд.",556,650,16,dim);
    }
}
