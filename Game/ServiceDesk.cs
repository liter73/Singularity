using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int servicePeriod=-1,proposalModel,contractFee,dealView,clientSlot,awardBack,compareFirm;
    bool checkWork,allMonths;
    int[] Qualified(int field)=>Enumerable.Range(0,w.Me.Models.Count)
        .Where(i=>w.Me.Models[i].Field==field).OrderByDescending(i=>w.Me.Models[i].AtMonth(w.Period)).ToArray();
    void ServiceDesk(){
        var a=w.Me;var o=w.Contract();
        if(servicePeriod!=w.Period){
            servicePeriod=w.Period;clientSlot=awardBack=0;
            proposalModel=a.Offer?.Model??(o==null?-1:Qualified(o.Field).FirstOrDefault(-1));
            contractFee=a.Offer?.Fee??0;checkWork=a.Offer?.Review??false;
        }
        if(o!=null)Solicitation(o);
        else Fit("До финала не осталось времени на новый договор.",55,262,548,19,dim);
        Button($"Мои договоры   {a.Clients.Count} / 2",667,224,266,40,()=>dealView=0,dealView==0);
        Button("Результаты конкурсов",945,224,277,40,()=>dealView=1,dealView==1);
        if(dealView==1){AwardList();return;}
        if(a.Clients.Count==0){
            T("Как получить первый договор",669,320,22,ink);
            string[] steps={"Подберите готовую модель по задаче клиента.","Предложите цену на весь срок в расчёте за месяц.","Первого числа заказчик сравнит цену и потери от ошибок.","Оплату вы получите после месяца обслуживания."};
            for(int i=0;i<4;i++){int y=373+i*51;DrawCircle(new(684,y-6),14,edge);T((i+1).ToString(),679,y,15,cyan);Fit(steps[i],711,y,505,16,ink);}
            Fit("Два месяца подряд ниже порога — клиент расторгнет договор.",669,599,550,16,gold);
            Fit("Заказы для бизнеса и частные подписки работают отдельно.",669,633,550,16,dim);
            return;
        }
        clientSlot=Math.Min(clientSlot,a.Clients.Count-1);
        for(int i=0;i<a.Clients.Count;i++){
            int n=i;var item=a.Clients[i];
            Button(item.Order.Client+(item.Bill.Credit>0?" • скидка":""),669+i*278,281,270,36,()=>clientSlot=n,clientSlot==i);
        }
        var c=a.Clients[clientSlot];var b=c.Bill;
        Fit($"{Tasks[c.Order.Field]}    •    до {Origin.AddMonths(c.End()).ToString("MM.yyyy")}",669,350,549,18,ink);
        T($"В работе {b.Volume:N0} тыс. документов",669,384,16,dim);
        Fit($"Точность {b.Quality:F1}%   /   нужно {c.Order.Target}%",946,384,277,16,b.Credit>0?gold:cyan);
        Meter(669,398,548,b.Quality,100,b.Credit>0?gold:cyan);R(668+548*c.Order.Target/100,394,3,14,ink);
        Fit($"К оплате {Cash(b.Paid)}    •    Расходы {Cash(b.Paid-b.Net)}    •    Остаток {Cash(b.Net)}",669,438,552,17,ink);
        Tip(664,412,558,40,$"Сопровождение {Cash(b.Support)}   •   Проверка {Cash(b.Labor)}   •   Облако {Cash(b.Compute)}");
        Fit(b.Credit==0?"Требования выполнены. Цена договора сохраняется.":c.Misses>0?"Второе нарушение подряд. Клиент уйдёт 1-го числа.":$"Скидка {Cash(b.Credit)}. Ещё одно нарушение подряд — потеря клиента.",669,472,551,16,b.Credit>0?gold:dim);
        if(c.End()<=w.Period||c.Leaving()||w.Over){
            T("Последний месяц обслуживания",669,551,18,gold);return;
        }
        T("Обработка со следующего месяца",669,519,18,ink);
        var ids=Qualified(c.Order.Field);int pos=Array.IndexOf(ids,c.Plan.Model);
        Button("‹",669,537,42,38,()=>w.ChangeService(a,c,ids[(pos+ids.Length-1)%ids.Length],c.Plan.Review),false,ids.Length>1);
        Fit(a.Models[c.Plan.Model].Spec.Label+"   •   "+(pos+1)+" из "+ids.Length,721,562,191,16,ink);
        Button("›",916,537,42,38,()=>w.ChangeService(a,c,ids[(pos+1)%ids.Length],c.Plan.Review),false,ids.Length>1);
        Button(c.Plan.Review?"Проверяем 5% вручную":"Включить проверку 5%",971,537,246,38,()=>w.ChangeService(a,c,c.Plan.Model,!c.Plan.Review),c.Plan.Review);
        var next=World.ServiceEstimate(a,c.Order,c.Plan,w.Period+1,c.Order.Volume);
        Fit($"Прогноз на облаке   •   точность {next.Quality:F1}%   •   остаток {Cash(next.Net)}",669,616,548,16,next.Credit>0?gold:cyan);
        Fit("Настройки сохраняются сразу. Текущий счёт уже рассчитан.",669,652,547,15,dim);
    }
    void Solicitation(ServiceOrder o){
        var a=w.Me;var ids=Qualified(o.Field);
        T(o.Client,56,247,23,ink);
        Fit($"Выбор поставщика   {Date(Month(w.Period+1))}",310,245,295,15,dim);
        Fit($"{Tasks[o.Field]}    •    {o.Months} мес.    •    ≈ {o.Volume:N0} тыс. документов в месяц",56,284,548,17,ink);
        Fit($"Точность от {o.Target}%    •    Бюджет {Cash(o.Budget)}    •    1% ошибок стоит {Cash(o.ErrorPrice)}",56,317,548,16,dim);
        if(!ids.Any()){
            T("Нужна модель для этой задачи",56,389,21,gold);
            Fit("Обучите её до конца месяца, затем вернитесь к договору.",56,433,545,16,ink);
            Button("Обучить модель   •   "+Areas[o.Field],56,479,545,50,()=>{Go(4);Choose(o.Field,0);lab=true;},true);
            return;
        }
        if(!ids.Contains(proposalModel))proposalModel=ids[0];
        int pos=Array.IndexOf(ids,proposalModel);
        var recent=w.RecentAwards(o.Field);
        int errors=World.Score(a,o,new(o.Id,proposalModel,0,checkWork)).Evaluated;
        int suggested=Math.Max(500,((int)(o.Budget*World.PriceRatio(recent))-errors)/250*250);
        if(contractFee==0)contractFee=suggested;
        var p=new ServiceBid(o.Id,proposalModel,contractFee,checkWork);
        var score=World.Score(a,o,p);
        Button("‹",56,340,43,38,()=>proposalModel=ids[(pos+ids.Length-1)%ids.Length],false,ids.Length>1);
        Fit($"{a.Models[proposalModel].Spec.Label}   •   {score.Quality:F1}%",112,365,196,16,ink);
        Button("›",310,340,43,38,()=>proposalModel=ids[(pos+1)%ids.Length],false,ids.Length>1);
        Button(checkWork?"Проверяем 5% вручную":"Включить проверку 5%",366,340,237,38,()=>checkWork=!checkWork,checkWork);
        Tip(360,337,245,43,"Ручная проверка 5% документов стоит 3 $ за каждую тысячу входящих документов.");
        Button($"Ориентир   {Cash(suggested)}",56,397,245,40,()=>contractFee=suggested,false,contractFee!=suggested);
        Tip(56,397,245,40,recent.Length==0?"Первая оценка — 93% бюджета за вычетом потерь от ошибок. Проверьте расходы.":$"По победам в похожих конкурсах ({recent.Length}), с учётом ошибок вашей модели. Проверьте расходы.");
        Button("−",315,397,50,40,()=>contractFee-=250,false,contractFee>500);
        T(Cash(contractFee),401,425,19,cyan);
        Button("+",554,397,49,40,()=>contractFee+=250,false,contractFee+250<=o.Budget);
        Fit($"За месяц с потерями клиента   {Cash(score.Evaluated)} из {Cash(o.Budget)}",56,470,545,16,dim);
        Meter(56,482,546,score.Evaluated,o.Budget,score.Evaluated>o.Budget?gold:cyan);
        var first=World.ServiceEstimate(a,o,p,w.Period+1,o.Volume);
        var stress=World.ServiceEstimate(a,o,p,w.Period+o.Months,o.Volume*13/10,-1.6);
        Fit($"На облаке останется   •   первый месяц {Cash(first.Net)}   •   далее ≈ {Cash(first.Net+a.Onboarding())}",56,522,544,16,ink);
        Fit($"При росте объёма на 30% и падении точности   {Cash(stress.Net)}",56,552,546,16,stress.Net<0?gold:dim);
        Tip(52,498,552,68,$"Запуск стоит {Cash(a.Onboarding())} в первый месяц. Риск рассчитан для конца срока и снижения на 1,6 п.п.");
        string why=w.ServiceBlock(a,p);
        Fit(why!=""?why:a.Offer==null?"Заявку можно изменить или отозвать до конца месяца.":$"Подано за {Cash(a.Offer.Fee)} в месяц. Цена фиксируется при победе.",56,597,548,16,why!=""?gold:cyan);
        Button(a.Offer==null?"Подать заявку":a.Offer==p?"Заявка подана":"Изменить заявку",56,618,359,51,()=>w.BidService(a,p),true,why==""&&a.Offer!=p);
        Button("Отозвать",428,618,174,51,()=>w.WithdrawService(a),false,a.Offer!=null);
    }
    void AwardList(){
        if(w.Awards.Count==0){T("Первый результат появится 1-го числа.",669,338,18,dim);return;}
        var r=w.Awards[^(1+awardBack)];
        Fit(r.Order.Client+"    •    "+Date(Month(r.Order.Id+1)),669,310,540,20,ink);
        T("Компания",669,354,15,dim);T("Цена",840,354,15,dim);T("Точность",953,354,15,dim);T("С потерями",1094,354,15,dim);
        if(r.Scores.Length==0)T("Подходящих предложений не было.",669,407,17,dim);
        for(int i=0;i<r.Scores.Length;i++){
            var row=r.Scores[i];int y=391+i*32;var color=i==0?cyan:row.Company==w.Me.Name?gold:ink;
            Fit(row.Company,669,y,164,16,color);T(Cash(row.Fee),840,y,16,color);
            T(row.Quality.ToString("F1")+"%",953,y,16,color);T(Cash(row.Evaluated),1094,y,16,color);
        }
        Button("‹  Раньше",669,628,150,40,()=>awardBack++,false,awardBack<w.Awards.Count-1);
        T("Победитель сверху",869,654,15,dim);
        Button("Позже  ›",1066,628,150,40,()=>awardBack--,false,awardBack>0);
    }
    void Comparison(){
        Panel(32,207,748,490);Panel(795,207,453,490,true);
        T("Откуда приходят деньги",54,246,21,ink);
        Button("3 месяца",466,220,136,38,()=>allMonths=false,!allMonths);
        Button("С начала учёта",611,220,148,38,()=>allMonths=true,allMonths);
        string[] labels={"Тендеры","Компании","Подписки","ЦОД","Договоры"};
        Color[] colors={new("82adff"),cyan,new("be9afa"),gold,new("ff8890")};
        for(int i=0;i<5;i++){
            int x=56+i*141;DrawCircle(new(x+5,292),5,colors[i]);T(labels[i],x+17,298,15,dim);
        }
        var rows=w.Firms.Select((firm,id)=>{
            var data=firm.Mix.Where(v=>allMonths||v.Month>=Math.Min(w.Period,w.Months)-3).ToArray();
            int[] amounts=new int[5];
            foreach(var m in data){var p=m.Parts();for(int j=0;j<5;j++)amounts[j]+=p[j];}
            return (firm,id,amounts,total:amounts.Sum());
        }).ToArray();
        int max=Math.Max(rows.Max(v=>v.total),1),y=324;
        foreach(var r in rows.OrderByDescending(row=>row.total)){
            Button(r.firm.Name,53,y,157,38,()=>compareFirm=r.id,compareFirm==r.id);
            float x=223;R(x,y+11,382,16,edge);
            for(int j=0;j<5;j++){
                float len=382f*r.amounts[j]/max;R(x,y+11,len,16,colors[j]);x+=len;
            }
            Fit(Cash(r.total),619,y+26,140,17,ink);y+=43;
        }
        Fit("Поступления за закрытые месяцы. Кредиты, инвестиции и продажа серверов исключены.",53,665,705,15,dim);
        var selected=rows[compareFirm];var a=selected.firm;
        T(a.Name,818,251,23,ink);
        Fit(a.Closed?"Компания закрыта":$"ЦОД   {a.Sites.Count}    •    Договоры   {a.Clients.Count} / 2    •    Штат   {a.Team.Count}",819,287,404,16,dim);
        string[] titles={"Оплаченные тендеры","Продукты для компаний","Частные подписки","Аренда серверов","Долгосрочные договоры"};
        for(int j=0;j<5;j++){
            y=328+j*47;T(titles[j],819,y,16,ink);Fit(Cash(selected.amounts[j]),1085,y,135,16,colors[j]);
            Meter(819,y+10,404,selected.amounts[j],selected.total,colors[j]);
        }
        Fit(selected.total==0?"Поступлений за выбранный период нет.":"Главный источник   •   "+titles[Array.IndexOf(selected.amounts,selected.amounts.Max())],819,574,402,17,cyan);
        Button("Рынок договоров",819,612,196,48,()=>OpenBusiness(3));
        Button("ЦОД на карте",1024,612,198,48,()=>{
            OpenBusiness(1);layer=a==w.Me?0:1;company=Math.Max(0,w.Firms.Skip(1).Where(v=>!v.Closed).ToList().IndexOf(a)+1);
            if(a.Sites.Count>0)SelectState(a.Sites[0].Region);
        },false,!a.Closed);
    }
    async void ServiceTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        async System.Threading.Tasks.Task Click(int x,int y){
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            LocalInput(new InputEventMouseButton{Position=new(x,y),ButtonIndex=MouseButton.Left,Pressed=true});
        }
        w.Me.Models.Add(new(spec,0,96));await Click(327,660);await Click(336,417);await Click(137,413);await Click(211,635);
        bool ok=w.Me.Offer!=null;await Click(510,637);ok&=w.Me.Offer==null;
        // OpenAI narrowly beats the suggested price, so undercut it by two steps.
        int suggested=contractFee;await Click(336,417);await Click(336,417);ok&=contractFee==suggested-500;
        await Click(222,633);await Click(1150,172);ok&=w.Me.Clients.Count==1;
        await Click(1072,551);ok&=w.Me.Clients.FirstOrDefault()?.Plan.Review==true;
        await Click(1010,235);ok&=dealView==1;await Click(1150,172);await Click(938,173);
        ok&=section==4&&w.Me.Mix.Last().Services>0;
        GD.Print("Service bid, withdrawal, award, review and payment: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
