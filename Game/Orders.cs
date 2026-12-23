using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using Calendar=Singularity.Race.Calendar;
using System;
using System.Linq;

// The order screen: pick a model, name a price, send the bid. Exact figures live under "Подробнее".
public partial class Main {
    int suggestedFor=-1;
    static readonly string[] Benchmarks={"QQP","MNLI","SST-2"};
    int Loss(Request o,double accuracy)=>(int)Math.Round((100-accuracy)*o.ErrorCost);
    static string Plain(string block)=>block switch{
        "Не успеете к приёмке"=>"Не успеет обучиться к сроку","Недостаточно средств"=>"Не хватает денег на обучение",
        "Превышен лимит параметров"=>"Клиент не сможет её запустить",_=>block};
    // The cheapest server that can do the job, and what this model means for the client in one line.
    (Singularity.Race.Estimate Quote,int Node,string Text,bool Fits) Judge(Request o,Spec s){
        var (n,q)=H.Routes(w.Now).Select(n=>(n,q:w.Price(w.Me,new(o.Id,s,n,1000)))).OrderBy(x=>x.q.Block!="").ThenBy(x=>x.q.Cost).First();
        string wrong=s.Size>o.MaxSize?"Клиент не сможет её запустить":q.Block!=""?Plain(q.Block):
            q.Forecast<o.Pass?"Слишком много ошибок для этого клиента":Loss(o,q.Forecast)+1000>o.Limit?"Ошибки обойдутся клиенту слишком дорого":"";
        return (q,n,wrong!=""?wrong:(q.Reuse?"Уже обучена. Подготовка ":s.Public?"Подходит. Доработка ":"Подходит. Обучение ")+Cash(q.Cost)+", "+Days(q.Finish-w.Now),wrong=="");
    }
    // Orders are sorted by date. Prefer one that some ready-made or own model can win.
    Request Pending(){
        var open=w.Market.Where(Open).ToArray();
        return open.FirstOrDefault(o=>Fitting(o).Any())??open.FirstOrDefault();
    }
    System.Collections.Generic.IEnumerable<(Spec s,(Singularity.Race.Estimate Quote,int Node,string Text,bool Fits) j)> Fitting(Request o)=>Presets.Select(m=>m with{Context=o.Context}).Concat(w.Me.Models.Where(m=>m.Field==o.Field).Select(m=>m.Spec)).Distinct()
            .Select(s=>(s,j:Judge(o,s))).Where(x=>x.j.Fits);
    void Suggest(Request o){
        var best=Fitting(o).OrderBy(x=>x.j.Quote.Cost+Loss(o,x.j.Quote.Forecast)).FirstOrDefault();
        if(best.s!=null){spec=best.s;node=best.j.Node;}
        else if(!Presets.Contains(spec with{Context=1024}))spec=Presets[1] with{Context=o.Context};
    }
    static string Brisk(string text)=>text switch{"Клиент не сможет её запустить"=>"Не запустится у клиента","Слишком много ошибок для этого клиента"=>"Точности не хватит",
        "Ошибки обойдутся клиенту слишком дорого"=>"Ошибки слишком дороги",_=>text};
    static readonly string[] Quotes={"Люди пишут нам об одном и том же разными словами. Нужна модель, которая находит такие вопросы.","Проверяем отчёты вручную и не успеваем. Нужна модель, которая сверит утверждения с документом.",
        "Отзывов слишком много, чтобы читать каждый. Нужна модель, которая отличит похвалу от жалобы."};
    void Orders(){
        var a=w.Me;var orders=w.Market.ToArray();
        List("Новые заказы");
        if(w.Period>=w.Months||w.Over||orders.Length==0){
            Para("Новых заказов больше не будет.",ListX+18,listY+20,ListW-36,15,dim);Mid("Все заказы закончились","Посмотрите, чем закончились прошлые.");NetArt(Top+130,310,1,Areas);
            Live("Ваши итоги");Totals();Foot("Партия закончена",true,("Прошлые заказы",()=>Go(2),w.Results.Count>0));return;
        }
        slot=Math.Clamp(slot,0,orders.Length-1);
        for(int i=0;i<orders.Length;i++){
            int k=i;var v=orders[i];bool sent=a.Jobs.Any(x=>x.Plan.RequestId==v.Id);
            Item(Client(v),v.Due<=w.Now?"решён":sent?"ждёт ответа":$"до {v.Limit/1000} тыс.",Areas[v.Field],i==slot,()=>{slot=k;scroll=0;expert=library=false;},v.Due<=w.Now?null:sent?cyan:null);
        }
        var wait=a.Jobs.Select(j=>(o:w.Tender(j.Plan.RequestId),j)).Where(v=>v.o.Due>w.Now).OrderBy(v=>v.o.Due).Take(3).ToArray();
        if(wait.Length>0)Facts("Ждут ответа клиента",wait.Select(v=>($"{Client(v.o)}, {Cash(v.j.Plan.Price)}",Brief(v.o.Due))).ToArray());
        else if(a.Pending.Count>0)Facts("Скоро заплатят",a.Pending.OrderBy(v=>v.Due).Take(3).Select(v=>(Cash(v.Amount),Brief(v.Due))).ToArray());
        var o=orders[slot];var job=a.Jobs.FirstOrDefault(x=>x.Plan.RequestId==o.Id);
        if(o.Due<=w.Now)Decided(o);else if(job!=null)Waiting(o,job);else if(library)Shelf(o);else if(expert)Expert(o);else Bid(o);
    }
    void Totals(){
        var a=w.Me;var mine=w.Results.Where(r=>r.Bids.Any(b=>b.Name==a.Name)).ToArray();var won=mine.Where(r=>r.Winner==a.Name).Select(r=>r.Bids.First(b=>b.Name==a.Name).Bid).ToArray();
        Stats(("Победы",a.Wins.ToString(),null),("Заявки",mine.Length.ToString(),null),("Заработано",Short(won.Sum()),null),("Средняя цена",won.Length==0?"—":Cash((int)won.Average()/100*100),null));
    }
    void Bid(Request o){
        var a=w.Me;
        if(suggestedFor!=o.Id){suggestedFor=o.Id;Suggest(o);}
        Mid(Tasks[o.Field],$"Заказ от компании {Client(o)}. Клиент выберет студию {DayOf(o.Due)}, деньги придут {DayOf(o.Pay)}.");
        if(orderMore){
            var told=w.Price(a,new(o.Id,spec,node,1000));int row=Top+118;
            foreach(var (name,value) in new[]{("Точность модели",$"около {told.Forecast:F1} %, нужно от {o.Pass} %"),("Размер модели",$"{spec.Size} млн параметров, можно до {o.MaxSize}"),w.NetOf(a,spec)!=null?("Окно",$"{spec.Context} токенов, модель из конструктора"):("Данные и окно",$"{spec.Tokens} млрд токенов, окно {spec.Context}"),
                ("Бюджет клиента",$"до {Cash(o.Limit)}, один процент ошибок стоит {Cash(o.ErrorCost)}"),("Проверка",$"тест {Benchmarks[o.Field]}"+(Hardware.Private(o.Id,w.Seed)?", только свой сервер":""))}){Cell(name,0,row,false,dim);Cell(value,midW,row,true);R(midX,row+11,midW,1,edge);row+=31;}
            RouteButton(midX,row-6,midW,node,spec,told.Reuse?.15:spec.Public?.6:spec.Tokens,i=>node=i);
        }else{
            Box(midX,Top+112,midW,74,panel,edge,12);Box(midX,Top+112,4,74,copper,copper,2);Para("«"+Quotes[o.Field]+"»",midX+18,Top+142,midW-36,16,ink);
        }
        int y=orderMore?Top+332:Top+222;Put(bold,"Какую модель предложить",midX,y,16,ink);y+=16;
        var cards=Presets.Select(m=>m with{Context=o.Context}).Concat(a.Models.Where(m=>m.Field==o.Field).OrderByDescending(m=>m.AtMonth(w.Period)).Select(m=>m.Spec)).Distinct().Take(6).ToList();
        if(!cards.Contains(spec))cards[^1]=spec;
        int width=(midW-24)/3;
        for(int i=0;i<cards.Count;i++){
            var model=cards[i];var (q,best,text,fits)=Judge(o,model);bool on=model==spec&&fits;
            int x=midX+i%3*(width+12),top=y+i/3*108;var rect=new Rect2(x,top,width,98);bool hover=fits&&rect.HasPoint(pointer);
            Box(x,top,width,98,on?pick:hover?over:panel,on||hover?copper:edge,12,on?2:1);
            string name=ModelName(model);if(i>2&&w.NetOf(a,model)==null)name="Ваша "+char.ToLower(name[0])+name[1..];Put(bold,Cut(bold,name,width-28,15),x+14,top+25,15,fits?ink:dim);
            Put(serif,$"{q.Forecast:F0} %",x+14,top+59,28,fits?ink:new Color("a5998b"));
            string cost=q.Reuse?$"Готова, {Cash(q.Cost)}":$"{Cash(q.Cost)}, {Days(q.Finish-w.Now)}";Put(sans,Cut(sans,fits?cost:Brisk(text),width-24,14),x+14,top+83,14,dim);
            Tip(x,top,width,98,text+$". Точность около {q.Forecast:F1} %.");
            if(fits)Link(rect,name,()=>{spec=model;node=best;});
        }
        // The open details already hold these numbers and need the room for two rows of models.
        if(!orderMore)Strip(("Нужно точности",$"от {o.Pass} %",null),("Заплатит","до "+Cash(o.Limit),null),("Выбор",DayOf(o.Due),null));
        var plan=w.Price(a,new(o.Id,spec,node,1000));
        int loss=Loss(o,plan.Forecast),most=Math.Max(5000,Math.Min(o.Limit/1000,(o.Limit-loss)/1000+4)*1000);price=Math.Clamp(price,1000,most);
        var p=new Proposal(o.Id,spec,node,price);int left=o.Limit-loss-price;bool bad=plan.Block!=""||!Judge(o,spec).Fits,tight=plan.FreeCash<Upkeep();
        string text2=bad&&!Fitting(o).Any()?w.Market.Any(v=>v!=o&&Open(v)&&Fitting(v).Any())?"Ни одна модель сейчас не подходит к этому заказу. Посмотрите другой заказ слева.":"Ни одна модель сейчас не подходит к этому заказу. Новые заказы появятся "+DayOf(Month(w.Period+1))+".":plan.Block!=""?Plain(plan.Block)+".":bad?"Эта модель клиенту не подойдёт. Выберите другую.":
            left<0?$"Слишком дорого: вместе с ошибками выходит больше {Cash(o.Limit)}.":tight?"После обучения может не хватить денег на офис и зарплаты.":
            plan.Forecast<o.Pass+2?"Модель едва проходит по точности. Клиент может её отклонить.":left<4000?"Сумма почти равна бюджету клиента. Соперник легко предложит меньше.":
            "Клиент прибавит к вашей цене потери от ошибок и выберет самую маленькую сумму.";
        Live("Ваша заявка");
        Stats(("Обучение",Cash(plan.Cost),null),("Останется вам",DeltaCash(price-plan.Cost),Tone(price-plan.Cost)),("Для клиента",Cash(price+loss),left<0?gold:null),("Деньги после",Cash(plan.FreeCash),tight?gold:null));
        SlideCard("Ваша цена",Cash(price),1000,most,1000,price,v=>price=v);
        Rows("Как считает клиент",("Ваша цена",Cash(price),null),("Ошибки модели",Cash(loss),null),(left<0?"Дороже бюджета на":"Запас до бюджета",Cash(Math.Abs(left)),left<4000?gold:cyan));
        Say(text2,bad||left<4000||tight||plan.Forecast<o.Pass+2?gold:null);
        LiveLink(orderMore?"Скрыть подробности":"Подробнее",()=>orderMore=!orderMore);
        if(Opened>0)LiveLink("Другая модель",()=>expert=true);
        Foot(bad?"Эта модель не подходит":left<0?"Цена выше бюджета клиента":"Заявка готова",!bad&&left>=0,("Подать заявку на "+Cash(price),()=>{if(w.Submit(w.Me,p))Go(7);},!bad&&left>=0),a.Models.Count(m=>m.Field==o.Field)>3?("Мои модели",()=>{library=true;scroll=0;},true):default);
    }
    void Waiting(Request o,Job j){
        bool ready=w.Now>=j.Quote.Finish;
        Mid(Tasks[o.Field],ready?$"Модель готова. Клиент {Client(o)} решит {DayOf(o.Due)}.":$"Модель учится и будет готова {DayOf(j.Quote.Finish)}. Клиент решит {DayOf(o.Due)}.");
        NetArt(Top+130,310,j.Plan.Spec.Size<200?0:j.Plan.Spec.Size<600?1:2,[Areas[o.Field]]);
        Strip(("Модель",ModelName(j.Plan.Spec),null),("Нужно точности",$"от {o.Pass} %",null),(ready?"На проверке":"Ожидаем",$"{(ready?w.Actual(j):j.Quote.Forecast):F1} %",null));
        Live("Ваша заявка");int loss=Loss(o,ready?w.Actual(j):j.Quote.Forecast);
        Stats(("Ваша цена",Cash(j.Plan.Price),null),("Бюджет клиента",Cash(o.Limit),null),("Ошибки модели",Cash(loss),null),("Для клиента",Cash(j.Plan.Price+loss),null));
        Say("Соперники называют цену одновременно с вами. Победит самая маленькая сумма цены и ошибок.");
        Foot("Заявка отправлена",true,("Дождаться решения",()=>Move(o.Due),true));
    }
    static string Fate(Result r,Offer b)=>b.Name==r.Winner?"победа":b.Status=="допуск"?"обошлась дороже":b.Status=="качество"?"не хватило точности":"дороже бюджета";
    void BidTable(Result r,Request o,int y){
        Heads(y,("Студия",0,false),("Точность",midW*36/100,true),("Цена",midW*52/100,true),("Ошибки",midW*66/100,true),("Всего",midW*80/100,true),("Решение",midW,true));y+=14;
        foreach(var b in r.Bids.OrderBy(b=>b.Name!=r.Winner).ThenBy(b=>b.Total)){
            bool me=b.Name==w.Me.Name;var tint=b.Name==r.Winner?cyan:(Color?)null;
            Cell(me?"Вы":b.Name,0,y+30,false,null,me,midW*22/100);Cell($"{b.Quality:F1} %",midW*36/100,y+30,true);Cell(Num(b.Bid),midW*52/100,y+30,true);Cell(Num(b.Loss),midW*66/100,y+30,true);Cell(Num(b.Total),midW*80/100,y+30,true,null,true);
            string fate=Fate(r,b);Put(sans,Cut(sans,fate,midW*19/100,14),midX+midW-Math.Min(midW*19/100,Len(sans,fate,14)),y+30,14,tint??dim);Tip(midX+midW*81/100,y+6,midW*19/100,34,Capital(fate)+".");
            R(midX,y+46,midW,1,new Color("e9dfcf"));y+=47;
        }
    }
    string Verdict(Result r,Request o){
        var own=r.Bids.FirstOrDefault(b=>b.Name==w.Me.Name);
        return r.Winner==w.Me.Name?$"Вы выиграли. Клиент платит {Cash(own.Bid)}, деньги приходят {DayOf(o.Pay)}.":r.Winner=="Нет победителя"?"Клиент отклонил все заявки.":
            $"Заказ получила студия {r.Winner}. "+(own==null?"Вы не участвовали.":own.Status=="качество"?"Ваша модель ошибалась слишком часто.":own.Status=="бюджет"?"Ваша цена вместе с ошибками вышла за бюджет.":"Её предложение обошлось клиенту дешевле.");
    }
    void Decided(Request o){
        var r=w.Results.First(x=>x.Id==o.Id);var own=r.Bids.FirstOrDefault(b=>b.Name==w.Me.Name);bool won=r.Winner==w.Me.Name;
        Mid(Tasks[o.Field],Verdict(r,o),false,won?cyan:null);BidTable(r,o,Top+122);
        Strip(("Нужно точности",$"от {o.Pass} %",null),("Бюджет","до "+Cash(o.Limit),null),("Решение",DayOf(o.Due),null));
        Live("Ваши итоги");Totals();
        if(!won&&own!=null&&r.Bids.FirstOrDefault(b=>b.Name==r.Winner) is {} best)Rows("Вы и победитель",("Цена",DeltaCash(own.Bid-best.Bid),null),("Ошибки",DeltaCash(own.Loss-best.Loss),null),("Всего",DeltaCash(own.Total-best.Total),own.Total>best.Total?gold:null));
        Say("Клиент складывает цену и потери от ошибок. Точная модель может стоить дороже и всё равно победить.");
        Foot(won?"Заказ ваш":"Заказ решён",won,own!=null&&w.Me.Models.Count>0&&Opened>0&&w.Period<w.Months-1?("Продать модель другим компаниям",()=>Go(4),true):("На главную",()=>Go(7),true));
    }
    void Expert(Request o){
        Mid("Другая модель",w.Labs?"Соберите свою модель с умением «Разбор текста» или возьмите готовую открытую.":"Соберите свою модель или возьмите готовую открытую.");
        var released=Calendar.Weights.Where(t=>t.Date<=w.Now).Select(t=>t.Model).ToArray();int y=Top+92;
        if(released.Length==0)Cell("Первая открытая модель выйдет 14 февраля 2019 года.",0,y+30,false,dim);
        foreach(var open in released){
            var model=open with{Context=Math.Max(open.Context,1024)};var (q,best,text,fits)=Judge(o,model);
            RowBox(y,58,model.Label,fits?()=>{spec=model;node=best;expert=false;}:null);Cell(ModelName(model),0,y+25,false,fits?null:dim,true,300);Put(sans,Cut(sans,text,midW-150,14),midX,y+46,14,dim);Cell($"{q.Forecast:F0} %",midW,y+34,true,fits?null:dim,true);y+=58;
        }
        Live("Ваша заявка");Stats(("Нужно точности",$"от {o.Pass} %",null),("Заплатит","до "+Cash(o.Limit),null));
        Say("Открытую модель учить не нужно, только доработать. Своя обычно точнее.");LiveLink("Вернуться к заказу",()=>expert=false);
        Foot("Выберите модель для заказа "+Client(o),true,("Собрать модель",()=>{Go(5);if(w.Labs)return;step=0;D.Field=o.Field;D.Context=o.Context;},true),("К заказу",()=>expert=false,true));
    }
    void Shelf(Request o){
        var all=w.Me.Models.Where(m=>m.Field==o.Field).OrderByDescending(m=>m.AtMonth(w.Period)).ToArray();
        Mid("Ваши модели для этой задачи","Готовую модель не нужно учить заново.");int from=Turn(all.Length,7,midX,Top+High-52),y=Top+86;
        foreach(var m in all.Skip(from).Take(7)){
            var model=m.Spec;var (_,best,text,fits)=Judge(o,model);
            RowBox(y,58,ModelName(model),fits?()=>{spec=model;node=best;library=false;scroll=0;}:null);
            Cell(ModelName(model),0,y+25,false,fits?null:dim,true,320);Put(sans,Cut(sans,text,midW-150,14),midX,y+46,14,dim);Cell($"{m.AtMonth(w.Period):F1} %",midW,y+34,true,fits?null:dim,true);y+=58;
        }
        if(all.Length==0)Cell("Для этой задачи моделей пока нет.",0,y+30,false,gold);
        Live("Ваша заявка");Stats(("Нужно точности",$"от {o.Pass} %",null),("Заплатит","до "+Cash(o.Limit),null));LiveLink("Вернуться к заказу",()=>{library=false;scroll=0;});
        Foot("Выберите модель для заказа "+Client(o),true,("К заказу",()=>{library=false;scroll=0;},true));
    }
    // Every decided order. The newest comes first.
    void PastOrders(){
        var all=w.Results.AsEnumerable().Reverse().ToArray();
        if(pastOrder>=0&&pastOrder<all.Length){
            var r=all[pastOrder];var o=w.Tender(r.Id);
            Mid($"{Client(o)}: {Areas[o.Field].ToLower()}",Verdict(r,o),true);BidTable(r,o,Top+122);
            Strip(("Нужно точности",$"от {o.Pass} %",null),("Бюджет","до "+Cash(o.Limit),null),("Решение",LongDate(o.Due),null),("Оплата",DayOf(o.Pay),null));
        }else{
            Mid("Прошлые заказы",all.Length==0?"Здесь появятся заказы, по которым клиент уже выбрал студию.":"Кто победил и почему. Нажмите на строку, чтобы увидеть все заявки.",true);
            if(all.Length>0)Heads(Top+108,("Клиент",0,false),("Задача",150,false),("Победитель",370,false),("Цена",620,true),("Ваш итог",660,false));
            int from=Turn(all.Length,8,midX,Top+High-50),y=Top+122;
            for(int i=from;i<Math.Min(all.Length,from+8);i++){
                int k=i;var r=all[i];var o=w.Tender(r.Id);var own=r.Bids.FirstOrDefault(b=>b.Name==w.Me.Name);var best=r.Bids.FirstOrDefault(b=>b.Name==r.Winner);bool won=r.Winner==w.Me.Name;
                RowBox(y,49,Client(o)+" "+Date(o.Due),()=>pastOrder=k);Cell(Client(o),0,y+30,false,null,true,145);Cell(Areas[o.Field],150,y+30,false,dim,false,210);Cell(won?"вы":best==null?"никто":r.Winner,370,y+30,false,won?cyan:null,false,170);
                Cell(best==null?"—":Num(best.Bid),620,y+30,true);Cell(won?"победа":own==null?"не участвовали":own.Status!="допуск"?Fate(r,own):$"дороже на {Num(Math.Max(0,own.Total-(best?.Total??0)))} $",660,y+30,false,won?cyan:own==null?dim:null,false,300);y+=49;
            }
        }
        Live("Ваши итоги");Totals();
        var lost=all.Select(r=>(r,b:r.Bids.FirstOrDefault(b=>b.Name==w.Me.Name))).Where(v=>v.b!=null&&v.r.Winner!=w.Me.Name).ToArray();
        if(lost.Length>0)Rows("Почему выбирали не вас",new[]{("Обошлись дороже","допуск"),("Мало точности","качество"),("Дороже бюджета","бюджет")}.Select(v=>(v.Item1,Count(lost.Count(l=>l.b.Status==v.Item2),"раз","раза","раз"),(Color?)null)).ToArray());
        if(pastOrder>=0)LiveLink("Все прошлые заказы",()=>pastOrder=-1);else LiveLink("Посмотреть новые заказы",()=>Go(0));
        int more=18-w.Me.Wins;Foot(more>0?$"До цели «18 заказов» осталось {more}":w.SalesLead?"Цель «18 заказов» достигнута":"18 заказов есть, осталось стать первым по продажам",true,pastOrder>=0?("Назад к списку",()=>pastOrder=-1,true):default);
    }
    int pastOrder=-1;
}
