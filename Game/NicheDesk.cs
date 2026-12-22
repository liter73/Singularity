using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

// The niche market: cards of niches, one niche with the player's offer, own models and the model maker.
public partial class Main {
    bool documents,classic,making;
    int niche=-1,offerNet,offerPrice;
    NetPlan draft=new(1,Niches.Talk);
    static readonly string[] Heavy={"почти неважно","немного важно","заметно","важно","решает всё"};
    static string SkillList(int skills)=>string.Join(", ",Niches.Bits(skills).Select(s=>Niches.SkillName(s).ToLower()));
    static string NetName(NetPlan p)=>(p.Kind==1?"Лёгкая ":p.Kind==2?"Открытая ":"")+(p.Kind==0?Niches.Sizes[p.Size].Name:Niches.Sizes[p.Size].Name.ToLower())+": "+SkillList(p.Skills);
    static string Called(string name,NetPlan p)=>name==null?NetName(p):name+", "+NetName(p).ToLower();
    string NicheNames(int[] ids)=>string.Join(", ",ids.Select(i=>Niches.All[i].Name.ToLower()));
    static string Dollars(double sum)=>sum.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+"\u00a0$";
    static bool Awaits(World w)=>w.Me.Run is {Rest:>0} r&&w.Period>=r.Check;
    void ShowNiches(int id=-1){
        Go(3);standings=false;documents=w.Era()==0;niche=-1;
        if(id>=0&&w.Era()>0)OpenNiche(id);
    }
    void OpenNiche(int id){
        niche=id;var old=w.Me.Listings.Find(l=>l.Niche==id);
        // The strongest candidate comes first.
        offerNet=old?.Net??Enumerable.Range(0,w.Me.Nets.Count).OrderByDescending(i=>w.WorthTo(w.Me,id,i)-w.Serving(w.Me,Niches.All[id],w.Me.Nets[i])).FirstOrDefault();
        offerPrice=old?.Price??(w.Me.Nets.Count==0?0:Suggested());
    }
    int Suggested(){
        double cost=w.Serving(w.Me,Niches.All[niche],w.Me.Nets[offerNet]),worth=w.WorthTo(w.Me,niche,offerNet);
        return Math.Max(1,(int)Math.Round(cost+Math.Max(0,worth-cost)*.42));
    }
    void Make(NetPlan plan){if(w.Labs){StartMaker(ForDocs);quick=false;draft=w.Advise(w.Me,plan);return;}Go(12);making=true;draft=plan;}
    void MakeFor(int id){if(w.Labs)StartMaker(id);else MakeOld(id);}
    void MakeOld(int id)=>Make(new(id==2?0:id>=5?2:1,Niches.All[id].Skills,w.Liked(id)));

    void NicheBoard(){
        if(niche>=0){NicheCard();return;}
        Panel(32,151,1216,546);
        T("Ниша",57,182,14,dim);T("Готовы платить",455,182,14,dim);T("Покупатели",620,182,14,dim);T("Лидер",775,182,14,dim);T("Вы",985,182,14,dim);
        int y=191;
        void Row(string name,string needs,string pay,string crowd,string leader,string you,Color tint,Action open){
            var row=new Rect2(48,y,1184,58);
            Box(48,y,1184,58,row.HasPoint(pointer)?new("222e42"):coal,edge);
            T(name,64,y+25,18,ink);Fit(needs,64,y+46,375,14,dim);
            T(pay,455,y+35,16,ink);T(crowd,620,y+35,16,ink);Fit(leader,775,y+35,195,16,dim);Fit(you,985,y+35,225,16,tint);
            Link(row,name,open);y+=61;
        }
        int sold=w.Me.Products.Sum(p=>p.Accounts.Count);
        Row("Документы и отзывы","Нужно: разбор текста","","компании","",sold>0?Count(sold,"клиент","клиента","клиентов"):"не продаёте",sold>0?cyan:dim,()=>{documents=true;});
        for(int i=0;i<Niches.All.Length;i++){
            int id=i;var n=w.Terms(i);
            if(n.Era>w.Era())continue;
            var mine=w.Me.Listings.Find(l=>l.Niche==i);var top=w.Leader(i);int size=w.NicheSize(i,w.Period);
            bool ready=w.Me.Nets.Any(x=>w.Serves(x).Contains(id));
            Row(n.Name,"Нужно: "+SkillList(n.Skills),$"до {n.Budget:F0} $ в месяц",size==0?"с 1-го числа":Num(size),top==null?"пока никого":top==w.Me?"вы":top.Name,
                mine!=null?mine.Bill==null?"начнёте 1-го числа":$"{Count(mine.Bill.Clients,"клиент","клиента","клиентов")}, {DeltaCash(mine.Bill.Profit)}":ready?"модель подходит":"нужна модель",
                mine?.Bill?.Profit<0?gold:mine!=null||ready?cyan:dim,()=>OpenNiche(id));
        }
        if(w.Era()<3)T("Новые ниши появятся вместе со следующей эпохой.",64,y+27,16,dim);
    }
    void NicheCard(){
        var a=w.Me;int id=niche;var n=w.Terms(id);
        Panel(32,151,590,546);Panel(638,151,610,546);
        Button("‹  Все ниши",57,169,130,40,()=>niche=-1);
        T(n.Name,57,250,27,ink);
        Fit($"Платят до {n.Budget:F0} $ в месяц. Нужно: {SkillList(n.Skills)}.",57,280,545,16,dim);
        T("Что здесь важно",57,320,18,ink);
        var weights=new[]{("Качество",n.Quality),("Универсальность",n.Breadth),("Низкая цена",n.Price),("Скорость",n.Speed),("Доверие",n.Trust)};
        for(int i=0;i<5;i++){
            int y=351+i*28;T(weights[i].Item1,57,y,16,dim);Meter(225,y-9,180,weights[i].Item2,5,weights[i].Item2>=4?cyan:new("506784"));T(Heavy[weights[i].Item2-1],425,y,15,weights[i].Item2>=4?ink:dim);
        }
        if(n.Tone)T($"Чаще просят характер: {Niches.Tones[w.Liked(id)].ToLower()}.",57,500,16,dim);
        T("Кто здесь продаёт",57,540,18,ink);
        var offers=w.Firms.Where(f=>!f.Closed).SelectMany(f=>f.Listings.Where(l=>l.Niche==id).Select(l=>(f,l))).OrderByDescending(x=>(x.l.Bill??x.l.Last)?.Clients??0).ToArray();
        if(offers.Length==0)T("Пока никто. Можно стать первым.",57,570,16,dim);
        for(int i=0;i<Math.Min(4,offers.Length);i++){
            var (f,l)=offers[i];int y=570+i*28;
            Fit(f.Name,57,y,190,16,f==a?cyan:ink);T(l.Price+" $",265,y,16,dim);Fit(Count((l.Bill??l.Last)?.Clients??0,"клиент","клиента","клиентов"),345,y,250,16,dim);
        }
        var live=a.Listings.Find(l=>l.Niche==id);
        T(live==null?"Ваше предложение":w.Over?"Вы продавали здесь":"Вы продаёте здесь",663,196,24,ink);
        if(a.Nets.Count==0||a.Nets.All(x=>(x.Plan.Skills&n.Skills)==0)){
            int below=Para("Для этой ниши нужна модель, которая умеет: "+SkillList(n.Skills)+".",663,240,560,18,dim);
            if(a.Run!=null)Para("Сейчас учится другая модель. Дождитесь её или загляните в раздел «Модели».",663,below+8,560,16,gold);
            Primary("Создать такую модель",663,628,()=>MakeFor(id),!w.Over);return;
        }
        offerNet=Math.Clamp(offerNet,0,a.Nets.Count-1);offerPrice=Math.Max(1,offerPrice);
        var net=a.Nets[offerNet];
        if(live?.Bill is {} bill)Fit($"{Count(bill.Clients,"клиент","клиента","клиентов")}, {DeltaCash(bill.Profit)} за месяц",925,195,300,16,bill.Profit<0?gold:cyan);
        void Turn(int step){offerNet=(offerNet+step+a.Nets.Count)%a.Nets.Count;if(live==null)offerPrice=Suggested();}
        Button("‹",663,215,42,40,()=>Turn(-1),false,a.Nets.Count>1);
        Fit((net.Name!=null?net.Name+", ":"")+NetName(net.Plan).ToLower(),718,241,450,17,ink);
        Button("›",1181,215,42,40,()=>Turn(1),false,a.Nets.Count>1);
        int row=288;
        foreach(int s in Niches.Bits(n.Skills)){
            bool has=(net.Plan.Skills&s)!=0;double q=has?w.Quality(net,s):0;
            T(Niches.SkillName(s),663,row,16,dim);Meter(815,row-9,200,q,100,q>=n.Enough?cyan:gold);
            T(has?q>=n.Enough?$"{w.Show(q)}, этого достаточно":$"{w.Show(q)} из нужных {w.Show(n.Enough)}":"не умеет",1030,row,15,q>=n.Enough?cyan:gold);row+=28;
        }
        bool can=!w.Over&&w.Period<w.Months-1;
        T("Цена в месяц",663,421,17,ink);T(offerPrice+" $",820,424,26,ink);
        Slider(671,452,544,1,Math.Max(offerPrice,(int)(n.Budget*1.2)),1,offerPrice,v=>offerPrice=v);
        var guess=w.Estimate(a,id,offerNet,offerPrice);
        Fit(guess.Clients==0?"При такой цене покупателей не будет.":$"Постепенно придут около {Count(guess.Clients,"клиента","клиентов","клиентов")}. {(guess.Profit<0?"Убыток":"Прибыль")} {Cash(Math.Abs(guess.Profit))} в месяц.",663,494,560,17,guess.Profit<=0?gold:cyan);
        Fit($"Серверы на одного клиента {Dollars(w.Serving(a,n,net))}, отдел продаж ниши {Cash(guess.Desk)} в месяц.",663,520,560,15,dim);
        string why=w.Why(a,id,offerNet,offerPrice);
        if(why!=""){
            T(live==null?"Что может помешать":"Почему выбирают не вас",663,555,16,ink);Para(why,663,579,560,16,gold);
        }
        int at=663;
        void Enter(){if(w.Offer(a,id,offerNet,offerPrice))note="Продажи начнутся с 1-го числа.";}
        if(live==null&&a.Run==null&&!a.Nets.Any(x=>w.Serves(x).Contains(id))){
            at=Primary("Создать подходящую модель",at,628,()=>MakeFor(id),can);if(can)Second("Выйти с этой",at,628,Enter);
        }else if(live==null)Primary("Выйти в нишу",at,628,Enter,can);
        else at=Primary("Сохранить изменения",at,628,()=>{if(w.Offer(a,id,offerNet,offerPrice))note="Новые условия действуют с 1-го числа.";},can&&(live.Price!=offerPrice||live.Net!=offerNet));
        if(live!=null&&can)Second("Уйти из ниши",at,628,()=>{w.Leave(a,id);OpenNiche(id);});
    }
    void NetsHome(){
        var a=w.Me;
        Panel(32,151,1216,546);
        T(a.Nets.Count==0?w.Labs?"Своих моделей пока нет":"Моделей для ниш пока нет":"Ваши модели",57,199,26,ink);
        int y=218;
        if(a.Run is {} run){
            Box(54,y,1172,Awaits(w)?142:62,new("193a39"),cyan);
            if(Awaits(w)){
                Fit($"{Called(run.Name,run.Plan)}. Готов прогноз",72,y+31,1130,19,ink);
                Fit(run.Forecast>0?"Модель обещает выйти сильнее обычной.":run.Forecast<0?"Модель обещает выйти слабее обычной. Остановка сохранит оставшиеся деньги.":"Модель идёт по плану, без сюрпризов.",72,y+57,1130,17,run.Forecast<0?gold:cyan);
                int next=72;bool enough=a.Cash>=run.Rest;
                next=Primary(enough?"Продолжить за "+Cash(run.Rest):"Нужно "+Cash(run.Rest),next,y+76,()=>{if(w.Decide(a,true))note="Обучение продолжается.";},enough);
                next=Second("Остановить",next,y+76,()=>{if(w.Decide(a,false))note="Обучение остановлено, вторая часть не потрачена.";});
                T("Прогноз ошибается примерно в одном случае из семи.",next+8,y+108,15,dim);
                y+=152;
            }else{
                Fit($"Учится: {Called(run.Name,run.Plan)}",72,y+27,1130,18,ink);
                T(run.Rest>0?$"Прогноз появится {DayOf(Month(run.Check))}. Тогда вы решите, платить ли ещё {Cash(run.Rest)}.":$"Будет готова {DayOf(Month(run.Due))}.",72,y+50,15,dim);y+=72;
            }
        }
        for(int i=0;i<Math.Min(2,w.Lots.Count);i++){
            int id=i;var lot=w.Lots[i];string block=w.LotBlock(a,i);var fits=w.Serves(lot.Net);
            Box(54,y,1172,72,panel,gold);
            Fit($"{lot.Seller} распродаёт: {Called(lot.Net.Name,lot.Net.Plan)}",72,y+30,850,18,ink);
            Fit((fits.Length>0?"Подойдёт для: "+NicheNames(fits):"Сейчас не подходит ни одной нише")+$". Продажа до {DayOf(Month(lot.Until))}.",72,y+55,850,15,dim);
            Button("Купить за "+Cash(lot.Price),962,y+14,250,44,()=>{if(w.BuyLot(a,id))note="Модель ваша. Выберите для неё нишу.";},true,block=="");
            y+=82;
        }
        int fit=Math.Max(1,(615-y)/82),pages=Math.Max(1,(a.Nets.Count+fit-1)/fit);scroll=Math.Clamp(scroll,0,pages-1);
        foreach(int i in Enumerable.Range(0,a.Nets.Count).Reverse().Skip(scroll*fit).Take(fit)){
            int id=i;var net=a.Nets[i];var sells=a.Listings.Where(l=>l.Net==i).ToArray();var suits=w.Serves(net);
            Box(54,y,1172,72,coal,edge);
            if(net.Power==null)Fit(NetName(net.Plan),72,y+30,800,18,ink);
            else{
                T(net.Name,72,y+30,18,ink);int won=Enumerable.Range(0,6).Count(s=>w.Crowns[s] is {} c&&c.Firm==a.Name&&c.Model==net.Name);
                Fit(NetName(net.Plan).ToLower()+"  ·  сила "+string.Join(", ",Skills(net.Plan.Skills).Select(s=>Force(net.Power[s]))),90+Wide(net.Name,18),y+30,790-Wide(net.Name,18),15,dim);
                if(won>0){Box(900,y+24,112,25,gold,gold,6);DrawString(f,new(910,y+42),Count(won,"рекорд","рекорда","рекордов"),HorizontalAlignment.Left,-1,14,navy);}
                Button("Итоги",sells.Length>0||suits.Length>0?1024:1118,y+14,94,44,()=>OpenReport(id));
            }
            Fit(sells.Length>0?"Продаётся: "+NicheNames(sells.Select(l=>l.Niche).ToArray()):suits.Length>0?"Подойдёт для: "+NicheNames(suits):"Уступает тому, чего ждут клиенты. Лучше обучить новую.",72,y+55,800,15,sells.Length>0?cyan:suits.Length>0?dim:gold);
            if(net.Era<w.Era()&&net.Power==null)Fit("Прошлая эпоха",900,y+42,150,15,gold);
            if(sells.Length>0||suits.Length>0)Button(w.Labs?sells.Length>0?"Ниша":"Продать":sells.Length>0?"Открыть нишу":"Продавать",w.Labs?1126:1062,y+14,w.Labs?88:150,44,()=>{
                ShowNiches(sells.Length>0?sells[0].Niche:suits.OrderBy(k=>a.Listings.Any(l=>l.Niche==k)).First());
                if(sells.Length==0){offerNet=id;if(a.Listings.All(l=>l.Niche!=niche))offerPrice=Suggested();}});
            y+=82;
        }
        if(a.Nets.Count==0&&a.Run==null)Para("Выберите размер и умения модели. Узкая модель дешевле и точнее в своём деле. Универсальная закрывает много задач, но дорого стоит и в обучении, и в работе.",57,y+30,900,18,ink);
        int at=a.Run==null?Primary("Создать модель",57,628,()=>{if(w.Labs)StartMaker(BestPurpose());else making=true;},!w.Over&&w.Period<w.Months-1):57;
        if(w.Labs&&a.Models.Any(m=>w.NetOf(a,m.Spec)==null))Second("Модели для заказов",at,628,()=>{Go(12);classic=true;});
        if(pages>1){Button("‹",1077,634,68,44,()=>scroll--,false,scroll>0);Button("›",1155,634,68,44,()=>scroll++,false,scroll<pages-1);}
    }
    void ModelMaker(){
        var a=w.Me;
        Panel(32,151,776,546);Panel(824,151,424,546);
        T("Размер",57,188,19,ink);
        string[] pace={"отвечает быстро","средняя скорость","отвечает медленно"};
        for(int i=0;i<3;i++){
            int size=i,x=57+i*244;bool on=draft.Size==i;var box=new Rect2(x,202,234,92);
            Box(x,202,234,92,on?new("193a39"):box.HasPoint(pointer)?new("222e42"):coal,on?cyan:edge);
            T(Niches.Sizes[i].Name,x+16,230,18,on?cyan:ink);
            T("от "+Cash(w.TrainingCost(new(i,Niches.Talk))),x+16,256,15,dim);T(pace[i],x+16,280,15,dim);
            Link(box,Niches.Sizes[i].Name,()=>draft=draft with{Size=size,Kind=0});
        }
        T("Умения",57,331,19,ink);Fit("Каждое добавляет четверть цены и немного ослабляет остальные.",150,331,630,15,dim);
        for(int i=0;i<Niches.Skills.Length;i++){
            int bit=1<<i,x=57+i%3*244,y=346+i/3*54;bool on=(draft.Skills&bit)!=0,open=Niches.SkillEra[i]<=w.Era();
            Button(open?(on?"✓  ":"")+Niches.Skills[i]:Niches.Skills[i]+": позже",x,y,234,46,()=>{if(draft.Skills!=bit)draft=draft with{Skills=draft.Skills^bit};},on,open);
        }
        bool tone=(draft.Skills&Niches.Talk)!=0;
        T("Характер",57,489,19,ink);
        if(tone)for(int i=0;i<3;i++){int t=i;Button(Niches.Tones[i],57+i*244,503,234,46,()=>draft=draft with{Tone=t},draft.Tone==i);}
        else T("Нужен только моделям для общения.",57,520,16,dim);
        bool Way(NetPlan p)=>w.TrainingBlock(a,p) is ""or"Не хватает средств";
        var ways=new[]{(Name:"С нуля",Plan:draft with{Kind=0}),(Name:"Из своей большой",Plan:draft with{Kind=1}),(Name:"Из открытой",Plan:draft with{Kind=2})};
        var shown=ways.Where(v=>v.Plan.Kind==0||v.Plan.Kind==draft.Kind||Way(v.Plan)).ToArray();
        if(shown.Length>1){
            T("Способ",57,586,19,ink);
            for(int i=0;i<shown.Length;i++){var way=shown[i];Button(way.Name,57+i*244,600,234,46,()=>draft=way.Plan,draft.Kind==way.Plan.Kind);}
            Fit(draft.Kind==1?"Половина обычной цены.":draft.Kind==2?"40 % обычной цены, но качество чуть ниже.":"Готовую основу взять дешевле, чем учить с нуля.",57,672,725,15,dim);
        }
        int cost=w.TrainingCost(draft),first=draft.Size==2?cost*3/10:cost;string block=w.TrainingBlock(a,draft);
        T("Обучение",849,188,16,dim);T(Cash(cost),849,224,30,ink);
        int line=Para(draft.Size==2?$"Сейчас {Cash(first)}. Через месяц увидите прогноз и решите, платить ли остальное.":"Без неожиданностей: качество известно заранее.",849,256,375,16,dim);
        T("Готова "+LongDate(Month(w.Period+w.TrainingMonths(draft))),849,line+8,16,ink);
        var suits=w.Suits(draft);
        T("Подойдёт для",849,line+48,16,dim);
        int end=Para(suits.Length>0?NicheNames(suits):"Ни одной нише не хватит качества или умений. Измените размер или умения.",849,line+75,375,17,suits.Length>0?cyan:gold);
        int left=a.Cash-cost,months=left/Math.Max(1,a.Commitments());
        if(left>=0&&months<3)Para(months==0?"После обучения денег не хватит даже на месяц расходов. Компания может обанкротиться.":$"После обучения денег хватит только на {Count(months,"месяц","месяца","месяцев")} расходов.",849,Math.Max(end+14,480),375,16,gold);
        if(block!="")Para(block+(block=="Не хватает средств"?$". Нужно {Cash(cost)}, у вас {Cash(a.Cash)}.":"."),849,582,375,16,gold);
        Button(draft.Size==2?"Начать за "+Cash(first):"Обучить за "+Cash(cost),849,628,374,52,()=>{
            if(!w.Train(a,draft))return;
            making=false;note="Обучение началось.";},true,block=="");
    }
    // The next step on the home screen while the niche market matters most.
    bool NicheCoach(Action<string,string,string,Action> card){
        var a=w.Me;
        if(w.Era()==0||w.Period>=w.Months-1)return false;
        if(Awaits(w)){card("Готов прогноз по большой модели","Можно заплатить вторую часть и закончить обучение или остановиться и сохранить деньги.","Посмотреть прогноз",()=>Go(12));return true;}
        if(Enumerable.Range(0,w.Lots.Count).Any(i=>w.LotBlock(a,i)==""&&w.Serves(w.Lots[i].Net).Length>0)){
            card($"{w.Lots[^1].Seller} закрывается",$"Клиенты этой студии ищут замену, а её модели продаются за полцены до {DayOf(Month(w.Lots[^1].Until))}.","Посмотреть модели",()=>{Go(12);classic=false;making=false;});return true;
        }
        int idle=Enumerable.Range(0,a.Nets.Count).Where(i=>a.Listings.All(l=>l.Net!=i)&&w.Serves(a.Nets[i]).Any(k=>a.Listings.All(l=>l.Niche!=k))).DefaultIfEmpty(-1).Last();
        if(idle>=0&&a.Listings.Count<2){
            int target=w.Serves(a.Nets[idle]).First(k=>a.Listings.All(l=>l.Niche!=k));
            card("Модель готова. Кому её продавать?",$"Она подойдёт для ниши «{Niches.All[target].Name}». Назначьте цену, и клиенты начнут приходить с 1-го числа.","Открыть нишу",()=>{ShowNiches(target);offerNet=idle;offerPrice=Suggested();});return true;
        }
        var bad=a.Listings.Where(l=>l.Bill?.Profit<0&&w.Estimate(a,l.Niche,l.Net,l.Price).Profit<0).OrderBy(l=>l.Bill.Profit).FirstOrDefault();
        if(bad!=null){card($"Ниша «{Niches.All[bad.Niche].Name}» приносит убыток",w.Why(a,bad.Niche,bad.Net,bad.Price) is {Length:>0} why?why:"Клиентов не хватает, чтобы окупить отдел продаж.","Изменить условия",()=>ShowNiches(bad.Niche));return true;}
        bool fresh=w.Now-Niches.EraStart[w.Era()]<365*Day;
        if(fresh&&a.Run==null&&a.Nets.All(n=>n.Era<w.Era())&&a.Cash>=w.TrainingCost(new(0,Niches.Talk))+3*a.Commitments()){
            card($"Началась эпоха «{Niches.EraNames[w.Era()]}»",$"Открылись ниши: {NicheNames(Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era==w.Era()).ToArray())}. Прежний спрос будет слабеть.","Создать модель",()=>MakeFor(Array.FindIndex(Niches.All,n=>n.Era==w.Era())));return true;
        }
        return false;
    }
}
