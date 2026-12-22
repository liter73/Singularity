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
    void Market(){
        Panel(32,151,1216,546);
        if(w.Period>=w.Months||w.Over){T("Новых заказов больше не будет.",57,200,24,ink);return;}
        var orders=w.Market.ToArray();slot=Math.Min(slot,orders.Length-1);
        int d=0;
        if(Opened>0||w.Me.Jobs.Count>0||w.Results.Count>0){
            d=48;
            for(int i=0;i<orders.Length;i++){
                int k=i;var v=orders[i];
                string mark=v.Due<=w.Now?"✓  ":w.Me.Jobs.Any(x=>x.Plan.RequestId==v.Id)?"•  ":"";
                Tab(mark+Client(v)+", "+DayOf(v.Due),57+i*250,167,240,i==slot,()=>{slot=k;scroll=0;expert=library=false;});
            }
        }
        var o=orders[slot];
        T($"Заказ от компании {Client(o)}.   Решение {DayOf(o.Due)}, оплата {DayOf(o.Pay)}",57,187+d,16,dim);
        T(Tasks[o.Field],57,223+d,27,ink);
        var j=w.Me.Jobs.FirstOrDefault(x=>x.Plan.RequestId==o.Id);
        if(o.Due<=w.Now){Decided(o,d);return;}
        if(j!=null){Waiting(o,j,d);return;}
        if(library){Shelf(o,d);return;}
        if(expert){Expert(o,d);return;}
        if(suggestedFor!=o.Id){suggestedFor=o.Id;Suggest(o);}
        T("Какую модель обучить?",57,258+d,17,ink);
        var cards=Presets.Select(m=>m with{Context=o.Context}).ToList();
        if(!cards.Contains(spec))cards.Add(spec);
        int width=(1166-(cards.Count-1)*14)/cards.Count;
        for(int i=0;i<cards.Count;i++){
            var model=cards[i];var (_,best,text,fits)=Judge(o,model);
            int x=57+i*(width+14);bool on=model==spec&&fits;
            var rect=new Rect2(x,271+d,width,68);
            Box(x,271+d,width,68,on?new("193a39"):fits&&rect.HasPoint(pointer)?new("334766"):fits?new("222e42"):navy,on?cyan:edge,8);
            string name=i<3?ModelName(model):"Своя: "+ModelName(model).ToLowerInvariant();
            T(name,x+16,299+d,18,fits?ink:dim);Fit(text,x+16,324+d,width-28,15,dim);
            if(fits)Link(rect,name,()=>{spec=model;node=best;});
        }
        var plan=w.Price(w.Me,new(o.Id,spec,node,1000));
        int loss=Loss(o,plan.Forecast),most=Math.Max(5000,Math.Min(o.Limit/1000,(o.Limit-loss)/1000+4)*1000);
        price=Math.Clamp(price,1000,most);
        var p=new Proposal(o.Id,spec,node,price);
        int left=o.Limit-loss-price;
        T("Сколько попросить?",57,377+d,17,ink);T(Cash(price),245,380+d,28,ink);
        Button("−",1077,352+d,68,38,()=>price-=1000,false,price>1000);
        Button("+",1155,352+d,68,38,()=>price+=1000,false,price<most);
        Slider(65,408+d,1150,1000,most,1000,price,v=>price=v);
        T("Ваша цена",57,446+d,15,cyan);T("Возможные потери от ошибок",160,446+d,15,gold);
        string budget="Бюджет клиента "+Cash(o.Limit);T(budget,1223-Wide(budget,15),446+d,15,dim);
        float mine=1166f*price/o.Limit;
        R(57,455+d,1166,10,edge);R(57,455+d,mine,10,cyan);R(57+mine,455+d,Math.Min(1166-mine,1166f*loss/o.Limit),10,gold);
        bool bad=plan.Block!=""||!Judge(o,spec).Fits;
        string text2=bad&&!Fitting(o).Any()?w.Market.Any(v=>v!=o&&Open(v)&&Fitting(v).Any())?"Ни одна модель сейчас не подходит к этому заказу. Посмотрите другой заказ сверху.":"Ни одна модель сейчас не подходит к этому заказу. Новые заказы появятся "+DayOf(Month(w.Period+1))+".":plan.Block!=""?Plain(plan.Block)+".":bad?"Эта модель клиенту не подойдёт. Выберите другую.":
            left<0?$"Слишком дорого: вместе с потерями от ошибок выходит больше {Cash(o.Limit)}.":
            plan.FreeCash<Upkeep()?"После обучения может не хватить денег на офис и зарплаты.":
            plan.Forecast<o.Pass+2?"Модель едва проходит по точности. Клиент может её отклонить.":
            left<4000?$"Сумма почти равна бюджету клиента. Соперник легко предложит меньше.":
            $"К вашей цене клиент прибавит {Cash(loss)} возможных потерь. Чем меньше сумма, тем проще обойти соперников.";
        Fit(text2,57,491+d,1166,16,bad||left<4000||plan.FreeCash<Upkeep()||plan.Forecast<o.Pass+2?gold:ink);
        Button("Подать заявку на "+Cash(price),57,506+d,340,52,()=>{
            if(!w.Submit(w.Me,p))return;
            Go(7);
        },true,!bad&&left>=0);
        int at=Second(orderMore?"Скрыть подробности":"Подробнее",411,506+d,()=>orderMore=!orderMore);
        if(Opened>0){
            at=Second("Мои модели",at,506+d,()=>{library=true;scroll=0;});
            Second("Другая модель",at,506+d,()=>expert=true);
        }
        if(!orderMore)return;
        RouteButton(57,563+d,1166,node,spec,plan.Reuse?.15:spec.Public?.6:spec.Tokens,i=>node=i);
        string[] facts={$"Точность ≈ {plan.Forecast:F1}%, нужно от {o.Pass}%",$"{spec.Size} млн параметров, лимит {o.MaxSize}",$"Данные: {spec.Tokens} млрд токенов",$"Окно текста: {spec.Context} токенов",
            $"1% ошибок стоит клиенту {Cash(o.ErrorCost)}",$"Готовность {Stamp(plan.Finish)}",$"Останется {Cash(plan.FreeCash)}",$"Тест {Benchmarks[o.Field]}"+(Hardware.Private(o.Id,w.Seed)?", только свой сервер":"")};
        for(int i=0;i<8;i++)Fit(facts[i],57+i%4*294,(d==0?632:667)+i/4*(d==0?26:20),284,d==0?15:14,dim);
    }
    void Waiting(Request o,Job j,int d){
        bool ready=w.Now>=j.Quote.Finish;
        Fit($"Вы предложили {Cash(j.Plan.Price)}. "+(ready?"Модель готова. ":$"Модель закончит обучение {DayOf(j.Quote.Finish)}. ")+$"Клиент решит {DayOf(o.Due)}.",57,268+d,1160,18,ink);
        Primary("Дождаться решения",57,300+d,()=>Move(o.Due));
        if(ready)T($"Точность на проверке {w.Actual(j):F1}%, нужно от {o.Pass}%",57,390+d,16,dim);
    }
    void Decided(Request o,int d){
        var r=w.Results.First(x=>x.Id==o.Id);
        var own=r.Bids.FirstOrDefault(b=>b.Name==w.Me.Name);
        bool won=r.Winner==w.Me.Name;
        Fit(won?$"Вы выиграли. Клиент заплатит {Cash(own.Bid)}, деньги приходят {DayOf(o.Pay)}.":r.Winner=="Нет победителя"?"Клиент отклонил все заявки.":
            $"Заказ получила компания {r.Winner}. "+(own==null?"Вы не участвовали.":own.Status=="качество"?"Ваша модель ошибалась слишком часто.":own.Status=="бюджет"?"Ваша цена вместе с потерями вышла за бюджет.":"Её предложение обошлось клиенту дешевле."),57,268+d,1160,18,won?cyan:gold);
        ShowResult(r,57,320+d);
        if(own!=null&&w.Me.Models.Count>0&&Opened>0&&w.Period<w.Months-1)Primary("Продать модель другим компаниям",57,620,()=>Go(4));
        else Primary("На главную",57,620,()=>Go(7));
    }
    void Expert(Request o,int d){
        T("Соберите свою модель",57,275+d,20,ink);
        Fit(w.Labs?"Модель с умением «Разбор текста» подходит для заказов и продуктов. После обучения она появится среди ваших моделей.":"Выберите тексты, устройство сети, размер и сервер. После обучения вернитесь к заказу.",57,303+d,1100,16,dim);
        Primary("Собрать модель",57,321+d,()=>{Go(5);if(w.Labs)return;step=0;D.Field=o.Field;D.Context=o.Context;});
        T("Или возьмите готовую открытую модель",57,427+d,20,ink);
        var released=Calendar.Weights.Where(t=>t.Date<=w.Now).Select(t=>t.Model).ToArray();
        if(released.Length==0)T("Первая открытая модель выйдет 14 февраля 2019 года.",57,459+d,16,dim);
        for(int i=0;i<released.Length;i++){
            var model=released[i] with{Context=Math.Max(released[i].Context,1024)};
            var (_,best,text,fits)=Judge(o,model);
            int x=57+i%3*394,y=445+d+i/3*76;
            Button(model.Label+(fits?"":"  ·  не подходит"),x,y,378,42,()=>{spec=model;node=best;expert=false;},model==spec,fits);
            Fit(text,x+4,y+60,370,14,dim);
        }
        Button("‹  К заказу",57,638,170,44,()=>expert=false);
    }
    void Shelf(Request o,int d){
        T("Ваши модели для этой задачи",57,275+d,20,ink);
        var all=w.Me.Models.Where(m=>m.Field==o.Field).OrderByDescending(m=>m.AtMonth(w.Period)).ToArray();
        int pages=Math.Max(1,(all.Length+4)/5);scroll=Math.Clamp(scroll,0,pages-1);
        int y=295+d;
        foreach(var m in all.Skip(scroll*5).Take(5)){
            var model=m.Spec;var (_,best,text,fits)=Judge(o,model);
            Button($"{ModelName(model)}{(w.NetOf(w.Me,model)==null?"  ·  "+model.Label:"")}  ·  точность {m.AtMonth(w.Period):F1}%",57,y,640,44,()=>{spec=model;node=best;library=false;scroll=0;},model==spec,fits);
            Fit(text,715,y+28,500,16,dim);y+=54;
        }
        if(all.Length==0)T("Для этой задачи моделей пока нет.",57,330+d,17,gold);
        Button("‹  К заказу",57,638,170,44,()=>{library=false;scroll=0;});
        if(pages>1){Button("‹",1077,638,68,44,()=>scroll--,false,scroll>0);Button("›",1155,638,68,44,()=>scroll++,false,scroll<pages-1);}
    }
}
