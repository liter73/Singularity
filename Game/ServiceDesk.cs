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
    // Contracts: a tender every month and up to two clients at a time.
    void Contracts(){
        var a=w.Me;var o=w.Contract();
        if(servicePeriod!=w.Period){
            servicePeriod=w.Period;awardBack=0;proposalModel=a.Offer?.Model??(o==null?-1:Qualified(o.Field).FirstOrDefault(-1));contractFee=a.Offer?.Fee??0;checkWork=a.Offer?.Review??false;
            if(dealView!=1)dealView=0;clientSlot=o==null?0:-1;
        }
        if(clientSlot>=a.Clients.Count)clientSlot=a.Clients.Count-1;
        List("Договоры");
        for(int i=0;i<a.Clients.Count;i++){int n=i;var c=a.Clients[i];Item(ServiceName(c.Order),c.Bill?.Credit>0?"ошибки":"идёт",Areas[c.Order.Field],dealView==0&&clientSlot==i,()=>{dealView=0;clientSlot=n;},c.Bill?.Credit>0?gold:cyan);}
        if(o!=null)Item(ServiceName(o),a.Offer!=null?"вы участвуете":"новый",Areas[o.Field],dealView==0&&clientSlot<0,()=>{dealView=0;clientSlot=-1;});
        Item("Прошлые конкурсы",w.Awards.Count.ToString(),"",dealView==1,()=>dealView=1);
        Facts("За всё время",("Оплачено месяцев",a.ServiceHistory.Count.ToString()),("Скидок за ошибки",a.ServiceHistory.Count(h=>h.Credit>0).ToString()),("Получено",Short(a.ServiceHistory.Sum(h=>h.Paid))));
        if(dealView==1){AwardList();return;}
        if(clientSlot>=0)Running(a.Clients[clientSlot]);else if(o!=null)Solicitation(o);
        else{Mid("Новых договоров нет","До конца партии не осталось времени на новый договор.");NetArt(Top+130,310,1,Areas);Live("Договоры");Stats(("Места",a.Clients.Count+" из 2",null));Foot("Новых договоров нет",true);}
    }
    static string ServiceName(ServiceOrder o)=>"«"+o.Client.Split(" №")[0]+"»";
    // One box for every month of a contract.
    void MonthBoxes(ServiceOrder o,int fee,int top){
        int w2=(midW-5*10)/6;
        for(int i=0;i<o.Months;i++){
            int month=o.Id+1+i,x=midX+i%6*(w2+10),y=top+i/6*86;var past=w.Me.ServiceHistory.Find(h=>h.Order==o.Id&&h.Month==month);bool now=month==w.Period&&past==null;
            var fill=past==null?panel:past.Credit>0?new Color("f3ddd3"):new Color("dfeadd");Box(x,y,w2,76,fill,now?copper:past==null?edge:fill,12,now?2:1);
            Put(sans,Capital(MonthTick(month))+" "+(2019+month/12),x+13,y+29,14,dim);string s=past==null?Cash(fee):past.Credit>0?"скидка":"оплачен";Put(bold,Cut(bold,s,w2-20,16),x+13,y+56,16,ink);
        }
    }
    void Running(Agreement c){
        var a=w.Me;var b=c.Bill;var o=c.Order;int left=Math.Max(0,c.End()-w.Period+1);
        Mid($"{ServiceName(o)}: {Areas[o.Field].ToLower()}",b==null?"Обслуживание начнётся 1-го числа.":b.Credit==0?$"Модель верна в {b.Quality:F1} % случаев, обещали {o.Target} %.":c.Misses>0?"Второе нарушение подряд. Клиент уйдёт 1-го числа.":$"Слишком много ошибок, скидка {Cash(b.Credit)}. Ещё одно нарушение подряд, и клиент уйдёт.",false,b?.Credit>0?gold:null);
        MonthBoxes(o,c.Plan.Fee,Top+170);
        Strip(("Платит в месяц",Cash(c.Plan.Fee),null),("Осталось",Often(left),null),("Верных ответов",b==null?"—":$"{b.Quality:F1} %",b?.Credit>0?gold:null),("Обещали",$"от {o.Target} %",null));
        Live("Идущий договор");
        if(b!=null)Stats(("Оплата",Cash(b.Paid),null),("Расходы",Cash(b.Paid-b.Net),null),("Останется",DeltaCash(b.Net),Tone(b.Net)),("Места",a.Clients.Count+" из 2",null));
        if(c.End()<=w.Period||c.Leaving()||w.Over||b==null){Say(b==null?"Первый счёт появится через месяц работы.":"Это последний месяц обслуживания.");Foot("Договор заканчивается",true);return;}
        var ids=Qualified(o.Field);int pos=Array.IndexOf(ids,c.Plan.Model);
        Picker("Модель",ModelName(a.Models[c.Plan.Model].Spec),ids.Length,s=>w.ChangeService(a,c,ids[(pos+s+ids.Length)%ids.Length],c.Plan.Review));
        Choice("Проверять вручную",["Нет","Каждый 20-й"],c.Plan.Review?1:0,i=>w.ChangeService(a,c,c.Plan.Model,i==1));
        var next=World.ServiceEstimate(a,o,c.Plan,w.Period+1,o.Volume);
        Rows("Прогноз на следующий месяц",("Верных ответов",$"{next.Quality:F1} %",next.Credit>0?gold:null),("Останется",DeltaCash(next.Net),Tone(next.Net)));
        Say("Изменения сохраняются сразу и действуют со следующего месяца.");
        Foot(b.Credit>0?"Клиент недоволен ошибками":"Клиент доволен",b.Credit==0);
    }
    void Solicitation(ServiceOrder o){
        var a=w.Me;var ids=Qualified(o.Field);
        Mid($"{ServiceName(o)}: {Areas[o.Field].ToLower()}",$"Клиент ищет студию на {Often(o.Months)}. Каждый месяц нужно проверять около {Num(o.Volume)} тысяч документов.");
        if(ids.Length==0){
            MonthBoxes(o,o.Budget,Top+170);Strip(("Точность",$"от {o.Target} %",null),("Бюджет в месяц",Cash(o.Budget),null),("Выбор",DayOf(Month(w.Period+1)),null));
            Live("Ваше предложение");Stats(("Места",a.Clients.Count+" из 2",null),("Моделей","нет",gold));Say("Для этой задачи нужна модель. Обучите её до конца месяца и вернитесь к договору.");
            Foot("Нет модели для этой задачи",false,("Обучить модель",()=>{Go(4);Choose(o.Field,0);if(w.Labs)Go(5);else{productMore=true;lab=true;}},!w.Over));return;
        }
        if(!ids.Contains(proposalModel))proposalModel=ids[0];
        int pos=Array.IndexOf(ids,proposalModel);var recent=w.RecentAwards(o.Field);int errors=World.Score(a,o,new(o.Id,proposalModel,0,checkWork)).Evaluated;
        int suggested=Math.Max(500,((int)(o.Budget*World.PriceRatio(recent))-errors)/250*250);if(contractFee==0)contractFee=suggested;
        var p=new ServiceBid(o.Id,proposalModel,contractFee,checkWork);var score=World.Score(a,o,p);
        MonthBoxes(o,contractFee,Top+170);
        Strip(("Точность",$"от {o.Target} %",score.Quality<o.Target?gold:null),("Бюджет в месяц",Cash(o.Budget),score.Evaluated>o.Budget?gold:null),("Ошибка в 1 % стоит",Cash(o.ErrorPrice),null),("Выбор",DayOf(Month(w.Period+1)),null));
        var first=World.ServiceEstimate(a,o,p,w.Period+1,o.Volume);var stress=World.ServiceEstimate(a,o,p,w.Period+o.Months,o.Volume*13/10,-1.6);
        Live("Ваше предложение");int steady=first.Net+a.Onboarding();
        Stats(("Останется",DeltaCash(steady),Tone(steady)),("Если не повезёт",DeltaCash(stress.Net),Tone(stress.Net)),("Верных ответов",$"{score.Quality:F1} %",score.Quality<o.Target?gold:null),("Для клиента",Cash(score.Evaluated),score.Evaluated>o.Budget?gold:null));
        Tip(LiveX+18,Top+52,LiveW-36,124,$"Запуск стоит {Cash(a.Onboarding())} в первый месяц. Невезение означает рост объёма на 30 % и больше ошибок в конце срока.");
        Picker("Модель",ModelName(a.Models[proposalModel].Spec),ids.Length,s=>proposalModel=ids[(pos+s+ids.Length)%ids.Length]);
        SlideCard("Цена в месяц",Cash(contractFee),500,o.Budget/250*250,250,contractFee,v=>contractFee=v);
        Choice("Проверять вручную",["Нет","Каждый 20-й"],checkWork?1:0,i=>checkWork=i==1);
        LiveLink("Поставить обычную цену: "+Cash(suggested),()=>contractFee=suggested);
        string why=w.ServiceBlock(a,p);
        if(why!="")Say(why.TrimEnd('.')+".",gold);
        Foot(why!=""?why.TrimEnd('.'):a.Offer==null?"Клиент выберет самую маленькую сумму цены и ошибок":$"Вы участвуете за {Cash(a.Offer.Fee)} в месяц",why=="",
            (a.Offer==null?"Подать заявку":a.Offer==p?"Заявка подана":"Изменить заявку",()=>w.BidService(a,p),why==""&&a.Offer!=p),a.Offer!=null?("Отозвать",()=>w.WithdrawService(a),true):default);
    }
    void AwardList(){
        Mid("Прошлые конкурсы",w.Awards.Count==0?"Первый результат появится 1-го числа.":"Побеждает самая маленькая сумма цены и ошибок.");
        Live("Ваши договоры");
        int won=w.Awards.Count(v=>v.Scores.FirstOrDefault()?.Company==w.Me.Name),tried=w.Awards.Count(v=>v.Scores.Any(s=>s.Company==w.Me.Name));
        Stats(("Участвовали",tried.ToString(),null),("Выиграли",won.ToString(),null));
        Say("Два месяца подряд со слишком частыми ошибками, и клиент расторгнет договор.");Foot("Каждый месяц появляется один новый договор",true);
        if(w.Awards.Count==0)return;
        awardBack=Math.Clamp(awardBack,0,w.Awards.Count-1);var r=w.Awards[^(1+awardBack)];
        Button("‹",midX,Top+92,44,36,()=>awardBack++,false,awardBack<w.Awards.Count-1);Button("›",midX+52,Top+92,44,36,()=>awardBack--,false,awardBack>0);
        Put(bold,$"{ServiceName(r.Order)}, {DayOf(Month(r.Order.Id+1))} {Origin.AddMonths(r.Order.Id+1).Year}",midX+112,Top+116,16,ink);
        Heads(Top+166,("Студия",0,false),("Цена",320,true),("Верных ответов",480,true),("Для клиента",midW,true));int y=Top+180;
        if(r.Scores.Length==0)Cell("Подходящих предложений не было.",0,y+30,false,dim);
        foreach(var row in r.Scores){bool first=row==r.Scores[0],me=row.Company==w.Me.Name;Cell(me?"Вы":row.Company,0,y+30,false,first?cyan:null,me||first,200);Cell(Cash(row.Fee),320,y+30,true);Cell($"{row.Quality:F1} %",480,y+30,true);Cell(Cash(row.Evaluated),midW,y+30,true,first?cyan:null,true);R(midX,y+46,midW,1,new Color("e9dfcf"));y+=47;}
    }
    void Comparison(){
        Panel(32,207,748,490);Panel(795,207,453,490,true);
        T("Откуда приходят деньги",54,246,21,ink);
        Button("3 месяца",466,220,136,38,()=>allMonths=false,!allMonths);
        Button("С начала учёта",611,220,148,38,()=>allMonths=true,allMonths);
        string[] labels={"Заказы","Компании","Подписки","ЦОД","Договоры"};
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
        if(w.Character(a) is {} habit){Fit(habit.Title,1010,249,215,16,gold);Tip(818,225,410,36,habit.Habit);}
        Fit(a.Closed?"Компания закрыта":$"ЦОД   {a.Sites.Count}    •    Договоры   {a.Clients.Count} / 2    •    Штат   {a.Team.Count}",819,287,404,16,dim);
        string[] titles={"Оплаченные заказы","Продукты для компаний","Частные подписки","Аренда серверов","Долгосрочные договоры"};
        for(int j=0;j<5;j++){
            y=328+j*47;T(titles[j],819,y,16,ink);Fit(Cash(selected.amounts[j]),1085,y,135,16,colors[j]);
            Meter(819,y+10,404,selected.amounts[j],selected.total,colors[j]);
        }
        Fit(selected.total==0?"Поступлений за выбранный период нет.":"Главный источник   •   "+titles[Array.IndexOf(selected.amounts,selected.amounts.Max())],819,574,402,17,cyan);
        Button("Договоры",819,612,196,48,()=>OpenBusiness(3));
        Button("ЦОД на карте",1024,612,198,48,()=>{
            OpenBusiness(1);layer=a==w.Me?0:1;company=Math.Max(0,w.Firms.Skip(1).Where(v=>!v.Closed).ToList().IndexOf(a)+1);
            if(a.Sites.Count>0)SelectState(a.Sites[0].Region);
        },false,!a.Closed);
    }
    async void ServiceTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        w.Me.Models.Add(new(spec,0,96));opened=2;await Press("Продажи");await Press("Договоры");await Click(336,417);await Click(137,413);await Click(211,635);
        bool ok=w.Me.Offer!=null;await Click(510,637);ok&=w.Me.Offer==null;
        // OpenAI keeps little in reserve and bids low, so undercut the suggested price by four steps.
        int suggested=contractFee;for(int i=0;i<4;i++)await Click(336,417);ok&=contractFee==suggested-1000;
        await Click(222,633);await Press("К началу месяца");ok&=w.Me.Clients.Count==1;
        await Click(1072,551);ok&=w.Me.Clients.FirstOrDefault()?.Plan.Review==true;
        await Click(1010,235);ok&=dealView==1;await Press("К началу месяца");await Press("Компания");await Press("Соперники");
        ok&=section==4&&w.Me.Mix.Last().Services>0;
        GD.Print("Service bid, withdrawal, award, review and payment: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
