using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// Models the studio owns, what came out of each training, models of closing studios and the race for records.
public partial class Main {
    // Position in the list of own models. -1 follows whatever is most urgent, -2 is the training under way.
    int ownModel=-1,lotAt;
    record struct Own(int Net,Spec Spec);
    // Newest first: models with skills, then the older ones made for orders only.
    Own[] OwnAll(){
        var a=w.Me;
        return Enumerable.Range(0,a.Nets.Count).Reverse().Select(i=>new Own(i,null)).Concat(a.Models.Select(m=>m.Spec).Distinct().Where(s=>w.NetOf(a,s)==null).Reverse().Select(s=>new Own(-1,s))).ToArray();
    }
    static int Look(NetPlan p)=>p.Size;
    static int Look(Spec s)=>s.Size<200?0:s.Size<600?1:2;
    string[] SkillNames(int set)=>Skills(set).Select(i=>Niches.Skills[i]).ToArray();
    void MyModels(){
        var a=w.Me;var all=OwnAll();int crowns=w.Labs?w.Records(a):0;
        if(ownModel>=all.Length||ownModel==-2&&a.Run==null)ownModel=-1;
        if(ownModel==-1)ownModel=a.Run!=null&&(Awaits(w)||all.Length==0)?-2:0;
        List("Ваши модели");
        if(a.Run is {} run)Item(run.Name??Niches.Sizes[run.Plan.Size].Name+" модель",Awaits(w)?"решайте":"учится",Awaits(w)?"Готов прогноз":"Будет готова "+DayOf(Month(run.Due)),ownModel==-2,()=>ownModel=-2,Awaits(w)?gold:cyan);
        foreach(var r in a.Research.Where(r=>r.End>w.Now).Take(1))Item(ModelName(r.Model),"учится","Будет готова "+DayOf(r.End),false,()=>Go(0),cyan);
        int per=(Top+High-60-(w.Labs?128:0)-listY)/70,from=0;
        if(all.Length>per){int y=Top+High-(w.Labs?200:58);from=Turn(all.Length,per,ListX+14,y+8);}else scroll=0;
        for(int i=from;i<Math.Min(all.Length,from+per);i++){
            int k=i;var (id,made)=all[i];
            if(id<0){Item(ModelName(made),"","Для заказов и продуктов",ownModel==i,()=>ownModel=k);continue;}
            var net=a.Nets[id];var sells=a.Listings.Where(l=>l.Net==id).ToArray();var suits=w.Serves(net);int gain=sells.Sum(l=>Paid(l)?.Profit??0);
            Item(NetTitle(net),sells.Length==0?"":sells.All(l=>Paid(l)==null)?"скоро":DeltaCash(gain),sells.Length>0?"Продаётся: "+NicheNames(sells.Select(l=>l.Niche).ToArray()):suits.Length>0?"Подойдёт: "+NicheNames(suits):net.Era<w.Era()&&net.Power==null?"Прошлая эпоха":"Пока без дела",ownModel==i,()=>ownModel=k,sells.All(l=>Paid(l)==null)?null:Tone(gain));
        }
        if(w.Labs){
            var top=Enumerable.Range(0,6).Where(s=>w.Crowns[s]!=null).Select(s=>(s,c:w.Crowns[s])).OrderByDescending(v=>v.c.Firm==a.Name).Take(3).ToArray();
            if(top.Length>0)Facts("Лучшие в мире",top.Select(v=>(Niches.Skills[v.s],v.c.Firm==a.Name?"вы":v.c.Firm)).ToArray());
        }
        bool can=!w.Over&&w.Period<w.Months-1;
        void Create(){if(w.Labs)StartMaker(BestPurpose());else if(w.Era()>0){Go(12);making=true;}else Go(5);}
        var create=("Создать модель",(Action)Create,can&&a.Run==null);
        if(ownModel==-2){Learning(a.Run);return;}
        if(all.Length==0){
            Mid("Своих моделей пока нет",w.Labs?"Решите, для чего нужна модель. Инженер предложит три варианта.":"Обучите первую модель. Её можно отдать заказчику и продавать другим компаниям.");NetArt(Top+130,310,1,["Разбор текста"]);
            Live("Работа модели");Stats(("Моделей","0",null),("Деньги",Cash(a.Cash),null));
            Say("Узкая модель дешевле и точнее в своём деле. Универсальная закрывает много задач, но стоит дороже.");Foot("Можно создать первую модель",true,create);return;
        }
        var pick=all[Math.Clamp(ownModel,0,all.Length-1)];
        if(pick.Net<0){OrderModel(pick.Spec,create);return;}
        int at=pick.Net;var n=a.Nets[at];var sold=a.Listings.Where(l=>l.Net==at).ToArray();var fits=w.Serves(n);var ids=Skills(n.Plan.Skills);
        Mid(NetTitle(n),(n.Name!=null?NetName(n.Plan)+". ":"")+(sold.Length>0?"Продаётся в нишах: "+NicheNames(sold.Select(l=>l.Niche).ToArray())+".":fits.Length>0?"Подойдёт для ниш: "+NicheNames(fits)+".":ids.Contains(0)&&w.Labs?"Нишам уже нужно большее, но для заказов и продуктов годится.":"Клиенты уже ждут большего. Лучше обучить новую."),false,sold.Length+fits.Length==0&&!(ids.Contains(0)&&w.Labs)?gold:null);
        NetArt(Top+148,300,Look(n.Plan),SkillNames(n.Plan.Skills));
        double slow=w.Slowness(a,n);int age=n.Made>0?w.Period-n.Made:0;
        if(n.Power!=null){int best=ids.MinBy(s=>PlaceOf(s,n.Power[s])),place=PlaceOf(best,n.Power[best]);Strip(("Средняя сила",Force(ids.Average(s=>n.Power[s])),null),("Место в мире",$"{place}-е, {Niches.Skills[best].ToLower()}",place==1?cyan:null),("Скорость",slow<=.1?"быстрая":slow<=.5?"средняя":"медленная",slow>.5?gold:null),("Возраст",age==0?"новая":Often(age),null));}
        else Strip(("Качество",string.Join(", ",ids.Select(s=>w.Show(w.Quality(n,1<<s)))),null),("Скорость",slow<=.1?"быстрая":slow<=.5?"средняя":"медленная",slow>.5?gold:null),("Обучена","в эпоху «"+Niches.EraNames[n.Era]+"»",null));
        Live("Работа модели");
        int clients=sold.Sum(l=>Paid(l)?.Clients??0),profit=sold.Sum(l=>Paid(l)?.Profit??0);
        Stats(("Клиенты",Num(clients),null),("Прибыль",sold.Length==0?"—":DeltaCash(profit),sold.Length==0?null:Tone(profit)),("Один клиент",Dollars(w.Serving(a,Niches.All[sold.Length>0?sold[0].Niche:fits.Length>0?fits[0]:0],n)),null),("Ниш",sold.Length.ToString(),null));
        if(sold.Length==1&&Paid(sold[0]) is {} bill)Rows("Деньги за месяц",("Поступило",DeltaCash(bill.Sales),null),("Серверы",DeltaCash(-bill.Serving),null),("Отдел продаж",DeltaCash(-bill.Desk),null));
        else if(sold.Length>1)Rows("Прибыль по нишам",sold.Select(l=>(Niches.All[l.Niche].Name,Paid(l)==null?"скоро":DeltaCash(Paid(l).Profit),Paid(l)==null?null:Tone(Paid(l).Profit))).ToArray());
        if(n.Power!=null)Rows("Сила по умениям",ids.Select(s=>(Niches.Skills[s],Force(n.Power[s]),(Color?)(w.Crowns[s] is {} c&&c.Firm==a.Name&&c.Model==n.Name?mint:null))).ToArray());
        if(n.Power!=null&&liveY<Top+High-40)LiveLink("Итоги обучения",()=>OpenReport(at));
        void Sell(){
            ShowNiches(sold.Length>0?sold[0].Niche:fits.OrderBy(k=>a.Listings.Any(l=>l.Niche==k)).First());
            if(sold.Length==0){offerNet=at;if(a.Listings.All(l=>l.Niche!=niche))offerPrice=Suggested();}
        }
        if(sold.Length>0||fits.Length>0)Foot(sold.Length>0?profit<0?"Модель приносит убыток":"Модель продаётся":"Модель ждёт, когда вы выведете её на рынок",sold.Length==0||profit>=0,(sold.Length>0?"Открыть нишу":"Продавать",Sell,!w.Over),create);
        else Foot("Для ниш эта модель слабовата",false,create,ids.Contains(0)&&w.Labs&&can?("Продавать компаниям",()=>Go(4),true):default);
    }
    void OrderModel(Spec spec,(string,Action,bool) create){
        var a=w.Me;var rows=a.Models.Where(m=>m.Spec==spec).OrderBy(m=>m.Field).ToArray();var sold=a.Products.Where(p=>!p.Retire&&p.Live?.Model==spec).ToArray();int gain=sold.Sum(p=>p.Bill?.Profit??0);
        Mid(ModelName(spec),"Работает с документами. Её можно предлагать в заказах и продавать компаниям.");NetArt(Top+148,300,Look(spec),rows.Select(m=>Areas[m.Field]).ToArray());
        Strip(("Размер",$"{spec.Size} млн",null),("Данные",$"{spec.Tokens} млрд",null),("Клиентов",sold.Sum(p=>p.Accounts.Count).ToString(),null));
        Live("Работа модели");Stats(("Продуктов",sold.Length.ToString(),null),("Прибыль",sold.Length==0?"—":DeltaCash(gain),sold.Length==0?null:Tone(gain)));
        Rows("Верных ответов",rows.Select(m=>(Areas[m.Field],$"{m.AtMonth(w.Period):F1} %",(Color?)null)).ToArray());
        Say("Модели стареют: соперники выпускают новые, и клиенты ждут большего.");
        int field=rows.OrderByDescending(m=>m.AtMonth(w.Period)).First().Field;
        Foot("Модель для заказов",true,("Продавать",()=>{Go(4);Choose(field,0);modelIndex=Math.Max(0,Array.FindIndex(LibraryHere,x=>x.Spec==spec));},w.Period<w.Months-1&&!w.Over),create);
    }
    void Learning(Training run){
        var a=w.Me;bool ask=Awaits(w),enough=a.Cash>=run.Rest;
        Mid(run.Name??NetName(run.Plan),ask?run.Forecast>0?"Модель обещает выйти сильнее обычной.":run.Forecast<0?"Модель обещает выйти слабее обычной. Остановка сохранит оставшиеся деньги.":"Модель идёт по плану, без сюрпризов.":
            run.Rest>0?$"Прогноз появится {DayOf(Month(run.Check))}. Тогда вы решите, платить ли ещё {Cash(run.Rest)}.":$"Модель учится и будет готова {DayOf(Month(run.Due))}.",false,ask?run.Forecast<0?gold:cyan:null);
        NetArt(Top+148,300,Look(run.Plan),SkillNames(run.Plan.Skills));
        Strip(("Размер",Niches.Sizes[run.Plan.Size].Name,null),("Оплачено",Cash(run.Paid),null),("Осталось оплатить",Cash(run.Rest),null),("Готова",DayOf(Month(run.Due)),null));
        Live("Обучение");Stats(("Прогноз",run.Rest>0&&!ask?"рано":run.Forecast>0?"сильнее":run.Forecast<0?"слабее":"по плану",run.Forecast<0?gold:run.Forecast>0?cyan:null),("Деньги",Cash(a.Cash),null));
        Say(run.Rest>0?"Прогноз ошибается примерно в одном случае из семи.":"Пока модель учится, можно готовить для неё нишу.");
        if(ask)Foot("Пора решить судьбу модели",enough,(enough?"Продолжить за "+Cash(run.Rest):"Нужно "+Cash(run.Rest),()=>{if(w.Decide(a,true))note="Обучение продолжается.";},enough),("Остановить",()=>{if(w.Decide(a,false))note="Обучение остановлено, вторая часть не потрачена.";},true));
        else Foot("Модель учится",true);
    }
    // Studios that leave the market sell their models at half price.
    void LotTab(){
        var a=w.Me;
        if(w.Lots.Count==0){Mid("Распродажа закончилась","Модели появятся здесь, когда какая-нибудь студия закроется.",true);NetArt(Top+130,310,1,["Чужая модель"]);Live("Распродажа");Stats(("Моделей","0",null),("Деньги",Cash(a.Cash),null));Foot("Сейчас никто не продаёт модели",true,("Мои модели",()=>Go(12),true));return;}
        lotAt=Math.Clamp(lotAt,0,w.Lots.Count-1);List("Распродажа");
        for(int i=0;i<Math.Min(7,w.Lots.Count);i++){int k=i;var v=w.Lots[i];Item(v.Net.Name??Niches.Sizes[v.Net.Plan.Size].Name,Cash(v.Price),"Продаёт "+v.Seller,lotAt==i,()=>lotAt=k);}
        int id=lotAt;var lot=w.Lots[id];var net=lot.Net;string block=w.LotBlock(a,id);var fits=w.Serves(net);int fresh=w.TrainingCost(net.Plan with{Kind=0},a);
        Mid(NetTitle(net),$"{lot.Seller} закрывается и продаёт свою модель. "+(fits.Length>0?"Она подойдёт для ниш: "+NicheNames(fits)+".":"Сейчас она не подходит ни одной нише."));NetArt(Top+148,300,Look(net.Plan),SkillNames(net.Plan.Skills));
        double slow=w.Slowness(a,net);
        Strip(("Качество",string.Join(", ",Skills(net.Plan.Skills).Select(s=>w.Show(w.Quality(net,1<<s)))),null),("Скорость",slow<=.1?"быстрая":slow<=.5?"средняя":"медленная",null),("Продажа до",DayOf(Month(lot.Until)),null));
        Live("Сколько вы сэкономите");Stats(("Цена",Cash(lot.Price),null),("Новая такая же",Cash(fresh),null),("Останется",Cash(a.Cash-lot.Price),a.Cash<lot.Price?gold:null),("Готова","сразу",null));
        Say(block!=""?block.TrimEnd('.')+".":"Учить такую модель самому пришлось бы "+Often(w.TrainingMonths(net.Plan))+".",block!=""?gold:null);
        Foot($"Распродажа идёт до {DayOf(Month(lot.Until))}",block=="",("Купить за "+Cash(lot.Price),()=>{if(w.BuyLot(a,id)){Go(12);ownModel=0;note="Модель ваша. Выберите для неё нишу.";}},block==""));
    }

    // What came out of a training: strength, places, lessons and the next step.
    void ReportDesk(){
        var a=w.Me;if(report>=a.Nets.Count){report=-1;return;}
        var net=a.Nets[report];var ids=Skills(net.Plan.Skills);
        Mid(net.Name,$"{Niches.Sizes[net.Plan.Size].Name} модель{(net.Plan.Kind==1?", копия большой":net.Plan.Kind==2?", на открытой основе":"")}. Готова {LongDate(Month(net.Made))}.",true);
        int crowns=ids.Count(s=>w.Crowns[s]?.Model==net.Name&&w.Crowns[s]?.Firm==a.Name);
        if(crowns>0){string text=crowns==1?"Мировой рекорд":"Мировых рекордов: "+crowns;int width=(int)Len(bold,text,17)+40;Box(midX+midW-width,Top+20,width,40,copper,copper,12);Put(bold,text,midX+midW-width+20,Top+46,17,white);}
        Put(bold,"Сила по умениям",midX,Top+120,17,ink);Put(sans,"Чёрная черта показывает прогноз",midX+230,Top+120,14,dim);
        int y=Top+158;
        foreach(int s in ids){
            var board=w.Ranking(s);double most=Math.Max(board.Length>0?board[0].Power:0,net.Power[s]);float Bar(double v)=>(float)(200*Math.Clamp((v-50)/(most-50),.03,1));int place=1+board.Count(p=>p.Firm!=a&&p.Power>net.Power[s]);
            Put(sans,Niches.Skills[s],midX,y,16,ink);Box(midX+130,y-13,200,14,edge,edge,5);Box(midX+130,y-13,Bar(net.Power[s]),14,place==1?copper:sand,place==1?copper:sand,5);
            if(net.Promise!=null&&net.Promise.Length>s&&net.Promise[s]>0)R(midX+129+Bar(net.Promise[s]),y-18,3,24,ink);
            Put(bold,Force(net.Power[s]),midX+344,y,17,ink);Put(sans,place+"-е",midX+396,y,15,dim);y+=42;
        }
        int x=midX+478;R(x-20,Top+104,1,High-130,edge);Put(bold,"Что мы узнали",x,Top+120,17,ink);int line=Top+154;
        foreach(var text in w.Review(a,net)){DrawCircle(new(x+5,line-5),4,copper,true,-1,true);line=Para(text,x+20,line,midX+midW-x-24,16,ink)+10;}
        var suits=w.Serves(net).Where(i=>!w.Over).ToArray();int id=report;bool can=!w.Over&&w.Period<w.Months-1;
        Live("Где пригодится");
        if(suits.Length>0)Rows("Подойдёт для ниш",suits.Select(k=>(Niches.All[k].Name,a.Listings.Any(l=>l.Niche==k)?"вы здесь":$"до {w.Terms(k).Budget:F0} $",(Color?)null)).ToArray());
        Say(suits.Length>0?ids.Contains(0)?"Ещё модель годится для заказов и продуктов.":"Назначьте цену, и клиенты начнут приходить с 1-го числа.":ids.Contains(0)?"Заказы и продукты для компаний. В нишах эта модель пока слабовата.":"Клиенты уже ждут большего. Модель даёт опыт и имя, но продать её трудно.",suits.Length>0||ids.Contains(0)?null:gold);
        LiveLink("Гонка моделей",ShowRace);LiveLink("Все мои модели",()=>Go(12));
        var better=("Сделать лучше",(Action)(()=>{int skills=net.Plan.Skills,tone=net.Plan.Tone;Go(12);making=true;quick=false;makerTab=0;draft=w.Advise(a,new(Math.Min(2,net.Plan.Size),skills,tone),2);if(w.RecipeBlock(a,draft)!="")draft=w.Advise(a,new(1,skills,tone),2);}),can);
        string status=crowns>0?"Новый рекорд":"Обучение закончено";
        if(suits.Length>0)Foot(status,true,("Назначить цену и продавать",()=>{ShowNiches(suits.OrderBy(k=>a.Listings.Any(l=>l.Niche==k)).First());offerNet=id;if(a.Listings.All(l=>l.Niche!=niche))offerPrice=Suggested();},true),better);
        else if(ids.Contains(0)&&can)Foot(status,true,("Продавать компаниям",()=>Go(4),true),better);else Foot(status,true,better);
    }

    void RaceDesk(){
        var a=w.Me;var open=Enumerable.Range(0,Niches.Skills.Length).Where(i=>Niches.SkillEra[i]<=w.Era()).ToArray();
        Mid("Чья модель сильнее",$"Для победы нужны три рекорда из шести в конце {w.LastYear} года. Рекорды отмечены цветом.",true);
        int step=Math.Min(128,(midW-230)/open.Length),left=230;
        Heads(Top+112,open.Select((s,k)=>(Niches.Skills[s],left+k*step,false)).Prepend(("Студия",0,false)).ToArray());
        var firms=w.Firms.Where(f=>!f.Closed&&(f==a||f.Nets.Count>0)).OrderByDescending(w.Records).ThenByDescending(f=>open.Sum(s=>w.Best(f,s))).ToArray();int y=Top+126;
        foreach(var firm in firms){
            bool foe=w.Nemesis==firm.Name;if(firm==a)Box(midX-10,y+1,midW+20,50,pick,pick,8);
            Cell(firm==a?"Вы":firm.Name,0,y+(foe?24:32),false,null,true,210);if(foe)Put(sans,"главный соперник",midX,y+43,13,gold);
            for(int k=0;k<open.Length;k++){
                double best=w.Best(firm,open[k]);bool record=w.Crowns[open[k]]?.Firm==firm.Name;string v=best<=0?"—":Force(best);int x=midX+left+k*step;
                if(record)Box(x-10,y+11,Len(bold,v,16)+20,30,copper,copper,9);Put(record?bold:sans,v,x,y+32,16,record?white:best<=0?sand:ink);
                if(best>0)Tip(x-10,y+4,step-6,44,(firm.Nets.Where(n=>n.Power!=null).MaxBy(n=>n.Power[open[k]])?.Name??"")+(record?": рекорд с "+MonthGen(w.Crowns[open[k]].Since):""));
            }
            R(midX,y+52,midW,1,new Color("e9dfcf"));y+=53;
        }
        Strip(("Ваши рекорды",w.Records(a)+" из 3",w.Records(a)>=3?cyan:null),("Слава",$"{a.Lab.Fame:F0} из 100",null),("Рекорд даёт","славу и доверие клиентов",null));
        var enemy=w.Foe();bool can=!w.Over&&w.Period<w.Months-1;int lx=LiveX+18,wide=LiveW-36;
        if(enemy==null){
            Live("Главный соперник");Say(w.Nemesis!=null?$"{w.Nemesis} больше нет на рынке. Можно выбрать нового соперника.":"Выберите студию. Обгоните её модель, и часть её репутации перейдёт к вам.");y=liveY+8;
            foreach(var firm in w.Firms.Skip(1).Where(f=>!f.Closed)){
                var habit=Rivals.Find(firm.Name);var box=new Rect2(lx,y,wide,56);bool hover=box.HasPoint(pointer);Box(lx,y,wide,56,hover?over:coal,hover?copper:edge,12);
                Put(bold,firm.Name,lx+14,y+23,15,ink);Put(sans,Cut(sans,habit?.Title??"",wide-28,14),lx+14,y+44,14,dim);Link(box,"Соперник: "+firm.Name,()=>w.Challenge(firm.Name));Tip(lx,y,wide,56,habit?.Habit??"");y+=62;
            }
            Foot("Главный соперник ещё не выбран",true,("Создать модель для рекорда",()=>StartMaker(ForRecord),can));return;
        }
        Live("Вы и "+enemy.Name);Say(Rivals.Find(enemy.Name)?.Habit??"");
        int ahead=open.Count(s=>w.Best(a,s)>w.Best(enemy,s));Put(bold,$"Вы впереди в {ahead} из {open.Length}",lx,liveY+18,15,ink);y=liveY+50;
        foreach(int s in open){
            double mine=w.Best(a,s),theirs=w.Best(enemy,s),most=Math.Max(80,Math.Max(mine,theirs));float Bar(double v)=>v<=0?0:(float)(104*Math.Clamp((v-50)/(most-50),.04,1));
            Put(sans,Niches.Skills[s],lx,y,14,ink);R(lx+112,y-12,104,6,edge);R(lx+112,y-12,Bar(mine),6,cyan);R(lx+112,y-3,104,6,edge);R(lx+112,y-3,Bar(theirs),6,copper);
            Put(mono,mine<=0?"—":Force(mine),lx+226,y-5,13,cyan);Put(mono,theirs<=0?"—":Force(theirs),lx+226,y+8,13,copper);y+=36;
        }
        // The cheapest record to take back is the smallest gap.
        var goal=open.Where(s=>w.Best(enemy,s)>=w.Best(a,s)&&w.Best(enemy,s)>0).OrderBy(s=>w.Best(enemy,s)-w.Best(a,s)).DefaultIfEmpty(-1).First();liveY=y;
        Say(goal<0?"Вы впереди во всём. Держите темп: соперник готовит ответ.":w.Best(a,goal)<=0?$"У вас ещё нет модели с умением «{Niches.Skills[goal]}».":$"Ближе всего реванш в умении «{Niches.Skills[goal]}»: не хватает {Count(Math.Max(1,World.Points(w.Best(enemy,goal))-World.Points(w.Best(a,goal))),"балла","баллов","баллов")}.",goal<0?cyan:gold);
        if(w.Firms.Skip(1).Any(f=>f!=enemy&&w.NemesisBlock(f.Name)==""))LiveLink("Сменить соперника",()=>w.Nemesis=null);
        Foot($"Главный соперник: {enemy.Name}",true,(goal>=0?"Создать модель и обойти":"Создать новую модель",()=>StartMaker(ForRecord,goal>=0?1<<goal:0),can));
    }
}
