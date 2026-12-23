using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Screens of the campaign.
public partial class Main {
    // A lower item for long lists.
    int slim=48;
    void Slim(string title,string right,bool on,Action act,Color? tint=null,string tip=""){
        int x=ListX+14,w=ListW-28;var box=new Rect2(x,listY,w,slim-6);bool hover=box.HasPoint(pointer);
        Box(x,listY,w,slim-6,on?pick:hover?over:panel,on||hover?copper:edge,11);
        int side=right==""?0:(int)Len(bold,right,14)+10,size=Snug(bold,title,w-24-side,15);
        float line=listY+slim/2f+2;
        if(side>0)Put(bold,right,x+w-side-2,line,14,tint??dim);
        Put(bold,Cut(bold,title,w-24-side,size),x+13,line,size,ink);Link(box,title,act);if(tip!="")Tip(x,listY,w,slim-6,tip);listY+=slim;
    }
    // Bars with a mark: how much there is and how much is needed.
    void Level(string name,string value,double share,int y,bool good=true,string tip=""){
        Put(sans,name,midX,y,16,ink);Put(bold,value,midX+midW-Len(bold,value,16),y,16,good?ink:gold);
        Box(midX,y+9,midW,10,edge,edge,5);float len=(float)(midW*Math.Clamp(share,0,1));if(len>=1)Box(midX,y+9,Math.Max(10,len),10,good?leaf:copper,good?leaf:copper,5);
        if(tip!="")Tip(midX,y-18,midW,40,tip);
    }
    bool Poor()=>Us.Owes>=0||g.Lasts(Us)<World.Worry;
    // How long the money lasts, in words.
    string Purse()=>Us.Owes>=0?"Долг банку надо вернуть за "+Months(g.GraceLeft(Us))+".":g.Lasts(Us) is var v&&double.IsInfinity(v)?"Доходы покрывают расходы.":"Денег хватит на "+Months(v)+", если ничего не менять.";
    double Best(int skill)=>g.Studios.SelectMany(s=>s.Models).Concat(g.Commons).Select(m=>m.Scores[skill]).DefaultIfEmpty(0).Max();

    void StudioHome(){
        List("Что сделать");
        void Advice(string title,string sub,Action act,Color? tint=null)=>Item(title,"",sub,false,act,tint);
        if(Us.Owes>=0)Advice("Вернуть долг банку",$"Осталось {Months(g.GraceLeft(Us))}, долг {Usd(-Us.Cash)}",()=>OpenHall(4),gold);
        else if(Poor())Advice("Денег хватит ненадолго","Примерно на "+Months(g.Lasts(Us)),()=>OpenHall(4),gold);
        foreach(var m in Us.Models.Where(m=>m.Out<0).Take(2))Advice("Выпустить модель",m.Name,()=>Present(m));
        if(Us.Project==null)Advice("Начать новую модель",Us.Models.Count==0?"С неё всё начинается":"Главная команда свободна",()=>OpenHall(ReleaseHall));
        if(Us.Project?.Now is {Kind:Phase.Read}&&g.Needs(Us,Us.Project.Design,g.Guess(Us)).Memory>g.Room(Us))Advice("Обучение стоит","Модель не помещается в видеопамять",()=>OpenHall(2,2));
        if(Us.Side==null&&Us.Line.Count==0&&Ripest() is {} ripe)Advice("Занять вторую команду","Обновить «"+ripe.Name+"»",()=>{familyAt=ripe.Family;OpenHall(2,1);});
        if(!Us.Helper&&Us.Queue.Count==0&&NextStudy() is {} idea)Advice("Занять исследователей",idea.Name,()=>OpenStudy(idea.Code));
        if(Us.Trial.Count==0&&Us.Models.Count>0&&Us.Known.Skip(1).Average()<.45&&listY<Top+330)Advice("Провести опыт","Он уточнит настройки моделей",()=>GoStep(2));
        if(Queue()>1)Advice("Клиенты ждут ответов","Им не хватает мощности",()=>OpenHall(3,2));
        if(!Us.Policy.On&&Us.Sites.Sum(x=>x.Free())*1000>Power.Machines[Power.Newest(g.Month,1)].KW&&Us.Cash>g.Price(Power.Newest(g.Month))*2)Advice("Докупить серверы","На площадках есть место",()=>OpenHall(3));
        if(g.RoundBlock(Us)=="")Advice("Позвать инвесторов","Студию оценивают в "+Usd(g.Valuation(Us)),()=>OpenHall(4,2));
        if(g.Leader==Us&&g.Alarm>.1)Advice("Вы далеко впереди","Соперники снижают цены и растут быстрее",()=>OpenHall(StatsHall));
        if(listY==Top+50){Para("Всё идёт по плану. Запустите время или присмотритесь к соперникам.",ListX+18,listY+20,ListW-36,15,dim);listY+=84;}
        // Where a rival has taken more buyers, the largest losses first.
        var lost=Us.Offers.Select(o=>(Mine:o,Top:g.Studios.Where(s=>s!=Us&&!s.Closed).SelectMany(s=>s.Offers.Where(x=>x.Niche==o.Niche).Select(x=>(Studio:s,Offer:x))).OrderByDescending(x=>x.Offer.Clients).FirstOrDefault())).
            Where(x=>x.Top.Offer?.Clients>x.Mine.Clients).OrderByDescending(x=>(x.Top.Offer.Clients-x.Mine.Clients)*x.Top.Offer.Price).Take((Top+High-listY-46)/slim).ToArray();
        if(lost.Length>0){
            Put(bold,"Где вас обходят",ListX+18,listY+24,16,ink);listY+=38;
            foreach(var x in lost){int k=x.Mine.Niche;double size=Math.Max(1,g.Size(k,g.Month));Slim(Market.Niches[k].Name,Pct(x.Mine.Clients/size)+" : "+Pct(x.Top.Offer.Clients/size),false,()=>ShowNiche(k),null,$"{Market.Niches[k].Name}: ваша доля и доля {x.Top.Studio.Name}. Нажмите, чтобы открыть нишу.");}
        }

        Mid("Выручка по месяцам","");
        var pages=Us.Pages.TakeLast(12).ToArray();
        if(pages.Length>0)Columns(pages.Select(p=>(double)p.Income).ToArray(),pages.Select(p=>MonthTick(p.Month)).ToArray(),Top+112,180,Usd);
        else Para("Первая выручка появится, когда вы обучите модель и начнёте её продавать.",midX,Top+130,midW,16,dim);
        Put(bold,"Новости",midX,Top+362,17,ink);int y=Top+392;
        foreach(var n in g.Notes.Where(Matters).TakeLast(5).Reverse()){
            Put(sans,Dates.Name(n.Month),midX,y,14,dim);string text=Cut(sans,n.Text,midW-130,15);Put(sans,text,midX+126,y,15,ink);
            if(text!=n.Text)Tip(midX,y-20,midW,30,n.Text);R(midX,y+12,midW,1,edge);y+=36;
        }
        Live("Сейчас");
        Stats(("Выручка",Usd(Us.Sales(1)),null),("Клиентов",Dates.Short(Us.Offers.Sum(o=>o.Clients)),null),("Мощность",Petas(Us.PF()),null),("Сотрудники",Num((int)Math.Round(Us.Crew.Engineers+Us.Crew.Researchers)),null),
            ("Доля в студии",Us.Owned.ToString("P0",Ru),null),("Доверие",Us.Trust.ToString("P0",Ru),null));
        var order=g.Ranking().Where(s=>!s.Closed).ToArray();int mine=Array.IndexOf(order,Us);
        Rows("Гонка: доля основателей за год",order.Select((s,i)=>(Text:$"{i+1}. {s.Name}",Sum:Usd(g.Standing(s)),Own:s==Us,At:i)).Where(r=>r.At<6||r.Own).Select(r=>(r.Text,r.Sum,r.Own?(Color?)glow:null)).ToArray());
    }
    // News for the home screen: the world, own affairs and what the rivals bring to the market. Deliveries are routine.
    bool Matters(Note n)=>n.Studio==""?!n.Quiet:n.Studio==Us.Name?!Routine(n):n.About==Topic.Release||n.Text.StartsWith("На рынок выходит");
    static bool Routine(Note n)=>n.About==Topic.Servers&&n.Quiet;

    // Who sells in a niche and why the models of the studio do or do not.
    void StudioMarket(){
        List("Ниши");var open=Enumerable.Range(0,Market.Niches.Length).Where(i=>GroupOf(i)==shelf).ToArray();
        slim=Math.Min(48,(Top+High-6-listY)/open.Length);foreach(int i in open){var o=Us.Offers.Find(x=>x.Niche==i);Slim(Market.Niches[i].Name,g.Dawn(i)>g.Month?"с "+Dates.Year(g.Dawn(i)):o==null?"":Dates.Short(o.Clients),i==nicheAt,()=>nicheAt=i,g.Dawn(i)>g.Month?dim:cyan,g.Dawn(i)>g.Month?"Ниша откроется в "+In(g.Dawn(i)):o==null?"Ваши модели сюда пока не подходят":"Ваших клиентов: "+Dates.Short(o.Clients));}
        slim=48;var n=Market.Niches[nicheAt];var mine=Us.Offers.Find(o=>o.Niche==nicheAt);
        string needs=string.Join(", ",n.Needs.Select((v,i)=>(v,i)).Where(p=>p.v>0).OrderByDescending(p=>p.v).Select(p=>Talent.Names[p.i].ToLower()+(p.v<1?"\u00a0"+Pct(p.v).Replace(' ','\u00a0'):"")));
        int y=Mid(n.Name,n.Buyers+". Важно: "+needs+".")+18;PinButton(Pinned.Niche,nicheAt);
        var offers=g.Studios.Where(s=>!s.Closed).SelectMany(s=>s.Offers.Where(o=>o.Niche==nicheAt).Select(o=>(s,o))).OrderByDescending(p=>p.o.Clients).ToArray();int step=offers.Length>8?34:38;
        Heads(y,("Студия и модель",20,false),("Подходит",midW-400,true),("Как платят",midW-290,true),("В месяц",midW-190,true),("Клиентов",midW-84,true),("Доля",midW,true));
        foreach(var (s,o) in offers){
            y+=step;if(s==Us)Box(midX-8,y-24,midW+16,step-4,pick,pick,8);Dot(midX+7,y-5,5,FirmTint(g.Studios.IndexOf(s)));string who=s==Us?"Вы":s.Name;
            Cell(who,20,y,false,null,true);string of=s.Models[o.Model].Name;if(of.StartsWith(s.Name))of="№ "+of[(s.Name.Length)..].Trim();float after=20+Len(bold,who,16)+10;if(midW-470-after>20)Cell(of,(int)after,y,false,dim,false,(int)(midW-470-after));
            Cell(Pct(g.Fit(nicheAt,s.Models[o.Model].Scores,g.Month)),midW-400,y,true);Cell(Paid[(int)o.Way],midW-290,y,true,dim);Cell(Tag(o.Price),midW-190,y,true);Cell(Dates.Short(o.Clients),midW-84,y,true);Cell(Pct(o.Share),midW,y,true);
        }
        if(offers.Length==0)Para(g.Dawn(nicheAt)>g.Month?"Ниша откроется в "+In(g.Dawn(nicheAt))+".":"Здесь пока никто не продаёт. Первый получит всех покупателей.",midX,y+40,midW,16,dim);
        if(g.FreeAt(nicheAt).Who is {} gift&&g.FreePart[nicheAt]>.005&&y+step<Top+High-80){y+=step;Cell("Сами, на открытой «"+gift.Model.Name+"»",20,y,false,dim,false,midW-320);Cell("0 $",midW-190,y,true,dim);Cell(Dates.Short(g.Size(nicheAt,g.Month)*g.FreePart[nicheAt]),midW-84,y,true,dim);Cell(Pct(g.FreePart[nicheAt]),midW,y,true,dim);Tip(midX,y-22,midW,30,"Эти покупатели обходятся бесплатной моделью и студиям не платят.");}
        Strip(("Нужно очков","от "+g.Floor(nicheAt,g.Month).ToString("0"),null),("Покупателей",Dates.Short(g.Size(nicheAt,g.Month)),null),("Через год",Dates.Short(g.Size(nicheAt,g.Month+12)),null),("Готовы платить","до "+Tag(n.Budget),null),("Ещё выбирают",Pct(Math.Max(0,1-offers.Sum(p=>p.o.Share)-g.FreePart[nicheAt])),null));

        if(g.Dawn(nicheAt)>g.Month){Live("Скоро");Say("Эта ниша откроется в "+In(g.Dawn(nicheAt))+". Модель для неё можно готовить заранее."+(Market.Waits(nicheAt)?$" Если первым выпустить модель на {World.Wake(nicheAt):0} очков, покупатели придут раньше, но не больше чем на год.":""));Prepare("Собрать модель заранее  ›");return;}
        Live("Ваши модели здесь");var live=g.OnSale(Us);
        if(mine!=null){
            var m=Us.Models[mine.Model];int at=mine.Model;Say("Продаётся сама",dim);Put(bold,Cut(bold,m.Name,LiveW-36,17),LiveX+18,liveY+14,17,ink);liveY+=34;
            Rows("",("Как платят",Market.Ways[(int)mine.Way].Name,null),("Клиент платит",Tag(mine.Price),null),("Клиентов",Dates.Short(mine.Clients),null),("Выручка",Usd(mine.Income),mint),("Займёт мощности",m.Home>0?"не занимает":Petas(g.LoadOf(Us,mine)),null));
            if(mine.Kit.Count>0){Say("Инструменты: "+string.Join(", ",mine.Kit.Select(c=>Tools.Get(c).Name.ToLower()))+".");liveY+=6;}
            LiveLink("Цены и способы продажи  ›",()=>{saleAt=0;ShowModel(at,4);});LiveLink("Инструменты модели  ›",()=>{saleAt=1;scroll=0;ShowModel(at,4);});
        }else if(live.Length==0)Say(Us.Models.Any(m=>m.Out<0)?"Готовая модель ещё не выпущена.":"У вас пока нет моделей в продаже.");
        else{
            double floor=g.Floor(nicheAt,g.Month);var near=live.Where(m=>m.Home==n.Home).OrderByDescending(m=>Market.Points(n,m.Scores)).FirstOrDefault();
            Say(near==null?"Этой нише нужна модель, которая работает "+Market.Where[n.Home]+".":$"Здесь нужно хотя бы {floor:0} очков, а у вашей лучшей модели {Market.Points(n,near.Scores):0}. Как только модель подойдёт, она начнёт продаваться сама.",peach);
        }
        if(live.Length>0&&liveY<Top+High-190)Rows("Очки ваших моделей",live.OrderByDescending(m=>m.Home==n.Home).ThenByDescending(m=>Market.Points(n,m.Scores)).Take(4).Select(m=>(m.Name,m.Home!=n.Home?"не там":Market.Points(n,m.Scores).ToString("0"),(Color?)(m.Home==n.Home&&Market.Points(n,m.Scores)>g.Floor(nicheAt,g.Month)?mint:peach))).ToArray());
        Prepare("Новый релиз для этой ниши  ›");
        Foot("Модели выходят в ниши сами, как только подходят покупателям.",true,("Релиз для этой ниши",()=>AimAt(nicheAt),!g.Over));
    }
    void Prepare(string text){if(Lacks(nicheAt) is {} lack){Say($"Для такой модели лаборатория должна изучить «{lack.Name}».");LiveLink("Открыть исследование  ›",()=>OpenStudy(lack.Code));}else LiveLink(text,()=>AimAt(nicheAt));}

    void StudioModels(){
        if(kin>0&&Us.Models.Count>0){modelAt=Math.Clamp(modelAt,0,Us.Models.Count-1);if(kin==4)SaleDesk(Us.Models[modelAt],false);else if(kin==3)StudioRelease();else StudioKin();return;}
        List("Мои модели");
        if(Us.Models.Count==0){Para("Здесь появятся модели, которые вы обучите.",ListX+18,listY+20,ListW-36,15,dim);Mid("Моделей пока нет","Первая модель займёт команду на несколько месяцев. Для неё хватит одного сервера.");Live("С чего начать");LiveLink("Новый релиз  ›",()=>OpenHall(ReleaseHall));return;}
        int first=Turn(Us.Models.Count,9,ListX+16,Top+High-50);modelAt=Math.Clamp(modelAt,0,Us.Models.Count-1);
        foreach(int i in Enumerable.Range(0,Us.Models.Count).Reverse().Skip(first).Take(9)){var q=Us.Models[i];Slim(q.Name,q.Out<0?"готова":q.Off?"снята":Params(q.Design.Size),i==modelAt,()=>modelAt=i,q.Out<0?copper:dim,q.Out<0?"Ждёт выпуска":q.Off?"Больше не продаётся":"");}
        var m=Us.Models[modelAt];Mid(m.Name,$"{(m.Out<0?"Готова, но ещё не выпущена":"Вышла в "+In(m.Out))}. {Params(m.Design.Size)} параметров."+(m.Kind==Origin.New?"":!m.Own?$" Взята у {m.Owner}.":m.Kind==Origin.Student?$" Её учила «{m.Parent}».":$" Сделана из «{m.Parent}»."));
        PinButton(Pinned.Model,0,modelAt);ModelPages(m,Memo("own",modelAt+"/"+Us.Models.Count,()=>{var list=new List<Part>();g.Truth(m,list);return list;}));
        var sold=Us.Offers.Where(o=>o.Model==modelAt).ToArray();Live("Где работает");int self=modelAt;
        if(sold.Length==0)Say(m.Out<0?"Модель готова. Выпустите её, и она сама выйдет на все рынки, где подходит.":m.Off?"Вы сняли её с продажи.":"Её никто не выбирает: она слаба для открытых ниш или у вас есть модель лучше.");
        else Rows("Клиенты",sold.OrderByDescending(o=>o.Clients).Take(m.Hoped==null?6:3).Select(o=>(Market.Niches[o.Niche].Name,Dates.Short(o.Clients),(Color?)null)).ToArray());
        if(m.Hoped!=null&&m.Out>=0){
            Rows("Через три месяца",("Прогноз",Usd(m.Hoped[1]),null),m.Came==null?("Итог будет","в "+In(m.Out+World.Check),null):("Вышло",Usd(m.Came[1]),m.Came[1]>=m.Hoped[1]*.85?mint:peach));
            if(m.Verdict!=null)Say(m.Verdict);liveY+=6;
        }
        if(sold.Length>0)Rows("",("Приносит в месяц",Usd(sold.Sum(o=>o.Income)),null),("Занимает мощности",Petas(sold.Sum(o=>g.LoadOf(Us,o))),null));
        if(m.Live&&m.Hoped==null)Rows("Цены",Enumerable.Range(0,4).Where(k=>m.Price[k]>0).Select(k=>(Capital(Paid[k]),Tariff(k,m.Price[k]).Replace(" в месяц","").Replace(" за копию",""),(Color?)null)).ToArray());
        LiveLink("Новый релиз на её основе  ›",()=>{plan=m.Design;mentor=null;GoStep(0);});
        Foot(m.Open!=Licence.Closed&&m.Own?$"Модель открыта, ею пользуются {Dates.Short(m.Fans)} разработчиков.":Status(),true,m.Out<0?("Выпустить",()=>Present(m),!g.Over):("Цены и продажа",()=>{saleAt=0;kin=4;},!g.Over),("Сделать потомка",()=>PlanKin(1,m),!g.Over),(m.Out<0?"Цены и продажа":m.Own&&m.Open==Licence.Closed?"Открыть миру":null,()=>{if(m.Out<0){saleAt=0;kin=4;}else kin=3;confirm="";},!g.Over));
    }


    static readonly string[] CostNames={"Клиенты","Инвесторы","Серверы","Стройка","Электричество","Залы и облако","Люди и офис","Реклама","Свободные часы","Проценты банку"};
    // Everything that would make the money last longer, with its sum.
    void Helps(){
        List(Us.Owes>=0?"Как вернуть долг":"Запас денег");
        listY=Para(Us.Owes>=0?$"Банк дал в долг до {Usd(Us.Limit)}. {Purse()} Иначе студия закроется. Каждый месяц банк берёт {Pct(World.Interest)} от долга.":Purse(),ListX+18,listY+18,ListW-36,15,Poor()?gold:ink)+6;
        void Way_(string title,string sub,Action act,bool on=true)=>Item(title,"",sub,false,act,null,on);
        foreach(var m in Us.Models.Where(m=>m.Out<0).Take(2))Way_("Выпустить «"+m.Name+"»","Пока её никто не покупает",()=>Present(m));
        string block=g.RoundBlock(Us);long sum=(long)(g.Valuation(Us)*.1/.9);Way_("Позвать инвесторов",block==""?$"{Usd(sum)} за 10 % студии":block,()=>OpenHall(4,2),block=="");
        if(Us.Rented+Us.Boost>0)Way_("Убавить облако",$"Стоит {Usd((Us.Rented+Us.Boost)*g.RentPrice())} в месяц",()=>OpenHall(3,3));
        Way_("Проверить команду",$"Зарплаты {Usd(World.Wages(Us,g.Month))} в месяц",()=>OpenHall(4,1));
        if(Us.Policy.On&&Poor())Way_("Остановить закупки","Правила автоматизации",()=>OpenHall(3,1));
        if(Us.Project==null)Way_("Начать новую модель","Старые модели со временем покупают хуже",()=>OpenHall(ReleaseHall));
    }
    void StudioBooks(){
        Helps();Mid("Доходы и расходы","Что осталось после ежемесячных расходов. Покупка серверов и стройка сюда не входят.");
        var pages=Us.Pages.TakeLast(18).ToArray();
        if(pages.Length==0){Para("Первый месяц ещё не закончился.",midX,Top+140,midW,16,dim);}
        else Columns(pages.Select(q=>(double)(q.Income-q.Running)).ToArray(),pages.Select(q=>MonthTick(q.Month)).ToArray(),Top+140,280,Usd);
        Strip(("Деньги",Usd(Us.Cash),null),("Через месяц",Usd(g.Forecast(Us)),Poor()?gold:null),("Люди и офис",Usd(g.Payroll(Us)),null),("Оценка студии",Usd(g.Valuation(Us)),null));
        Live("Прошлый месяц");if(pages.Length>0){
            Rows("",Enumerable.Range(0,CostNames.Length).Where(i=>i<(int)Costs.Bank||pages[^1].Sums[i]!=0).Select(i=>(CostNames[i],Usd(pages[^1].Sums[i]),(Color?)(pages[^1].Sums[i]<0?peach:pages[^1].Sums[i]>0?mint:null))).ToArray());
            var year=Us.Pages.TakeLast(12).ToArray();Rows("За последний год",("Выручка",Usd(year.Sum(q=>q.Income)),null),("Расходы",Usd(-year.Sum(q=>q.Running)),null),("Вложено",Usd(-year.Sum(q=>q.Sums[(int)Costs.Machines]+q.Sums[(int)Costs.Places])),null));
        }
    }
    void StudioInvestors(){
        long value=g.Valuation(Us);double share=shareAt/100d;long sum=(long)(value*share/(1-share));
        Mid("Инвесторы","Инвестор даёт деньги навсегда, но забирает часть студии. Чем дороже студия, тем меньше придётся отдать.",true);
        Ring(midX+midW/2f,Top+300,130,Us.Owned,Us.Owned.ToString("P0",Ru),"ваша доля");
        Strip(("Студию оценивают в",Usd(value),null),("Раундов прошло",Num(Us.Rounds),null),("Деньги сейчас",Usd(Us.Cash),null));
        Live("Новый раунд");SlideCard("Продать долю",share.ToString("P0",Ru),1,20,1,shareAt,v=>{shareAt=v;confirm="";});
        Rows("",("Получите",Usd(sum),mint),("Останется у вас",(Us.Owned*(1-share)).ToString("P1",Ru),null));
        string block=g.RoundBlock(Us);Say(block==""?"Следующий раунд будет возможен через девять месяцев.":block+".",block==""?null:peach);
        Foot(block==""?Status():block+".",block=="",Firm("raise","Продать за "+Usd(sum),()=>g.Raise(Us,share),block));
    }
}
