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
    double Best(int skill)=>g.Studios.SelectMany(s=>s.Models).Concat(g.Commons).Select(m=>m.Scores[skill]).DefaultIfEmpty(0).Max();

    void StudioHome(){
        List("Что сделать");
        void Advice(string title,string sub,Action act,Color? tint=null)=>Item(title,"",sub,false,act,tint);
        int newest=Power.Newest(g.Month);var renew=g.RenewPlan(Us);
        if(g.Forecast(Us)<0)Advice("Не хватит денег","Меньше чем через месяц",()=>OpenHall(4,1));
        foreach(var m in Us.Models.Where(m=>m.Out<0).Take(2))Advice("Выпустить модель",m.Name,()=>Present(m));
        if(Us.Project==null)Advice("Начать новый релиз",Us.Models.Count==0?"С неё всё начинается":"Сейчас ничего не учится",()=>OpenHall(ReleaseHall));
        if(!Us.Helper&&Us.Queue.Count==0&&Us.Trials()>.01&&NextStudy() is {} idea)Advice("Занять лабораторию",idea.Name,()=>OpenStudy(idea.Code));
        else if(Us.Trials()<.01&&Us.Learned.Count<Science.Studies.Length)Advice("Дать мощность лаборатории","Без неё нет открытий",()=>OpenHall(ScienceHall,1));
        if(Us.Trial.Count==0&&Us.Trials()>.02&&Us.Models.Count>0&&listY<Top+330)Advice("Провести опыт","Он уточнит настройки моделей",()=>GoStep(2));
        if(Queue()>1)Advice("Клиенты ждут ответов","Им не хватает мощности",()=>OpenHall(3));
        if(renew.Count>0&&Us.Machines.Any(b=>b.Machine<newest)&&Us.Cash>renew.Cost)Advice("Обновить серверы",$"Есть {Power.Machines[newest].Name}",()=>{machineAt=newest;OpenHall(3,1);});
        if(g.RoundBlock(Us)=="")Advice("Позвать инвесторов","Студию оценивают в "+Usd(g.Valuation(Us)),()=>OpenHall(4,1));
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
        Stats(("Выручка",Usd(Us.Sales(1)),null),("Клиентов",Dates.Short(Us.Offers.Sum(o=>o.Clients)),null),("Мощность",Petas(Us.PF()),null),("Видеопамять",Dates.Short(g.TB(Us))+" ТБ",null),
            ("Доля в студии",Us.Owned.ToString("P0",Ru),null),("Доверие",Us.Trust.ToString("P0",Ru),null));
        var order=g.Ranking().Where(s=>!s.Closed).ToArray();int mine=Array.IndexOf(order,Us);
        Rows("Гонка: доля основателей за год",order.Select((s,i)=>(Text:$"{i+1}. {s.Name}",Sum:Usd(g.Standing(s)),Own:s==Us,At:i)).Where(r=>r.At<6||r.Own).Select(r=>(r.Text,r.Sum,r.Own?(Color?)glow:null)).ToArray());
    }
    // News for the home screen: the world, own affairs and what the rivals bring to the market. Deliveries are routine.
    bool Matters(Note n)=>n.Studio==""?!n.Quiet:n.Studio==Us.Name?!Routine(n):n.About==Topic.Release||n.Text.StartsWith("На рынок выходит");
    static bool Routine(Note n)=>n.Text.StartsWith("Серверы доставлены");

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
        if(Us.Models.Count==0){Para("Здесь появятся модели, которые вы обучите.",ListX+18,listY+20,ListW-36,15,dim);Mid("Моделей пока нет","Обучите первую: для начала хватит одного сервера.");Live("С чего начать");LiveLink("Новый релиз  ›",()=>OpenHall(ReleaseHall));return;}
        int first=Turn(Us.Models.Count,9,ListX+16,Top+High-50);modelAt=Math.Clamp(modelAt,0,Us.Models.Count-1);
        foreach(int i in Enumerable.Range(0,Us.Models.Count).Reverse().Skip(first).Take(9)){var q=Us.Models[i];Slim(q.Name,q.Out<0?"готова":q.Off?"снята":Params(q.Design.Size),i==modelAt,()=>modelAt=i,q.Out<0?copper:dim,q.Out<0?"Ждёт выпуска":q.Off?"Больше не продаётся":"");}
        var m=Us.Models[modelAt];Mid(m.Name,$"{(m.Out<0?"Готова, но ещё не выпущена":"Вышла в "+In(m.Out))}. {Params(m.Design.Size)} параметров."+(m.Kind==Origin.New?"":!m.Own?$" Взята у {m.Owner}.":m.Kind==Origin.Student?$" Её учила «{m.Parent}».":$" Сделана из «{m.Parent}»."));
        PinButton(Pinned.Model,0,modelAt);int y=Top+118;Put(bold,"Оценки в тестах",midX,y,17,ink);Put(sans,"черта отмечает лучшую модель в мире",midX+160,y,14,dim);y+=38;
        int many=m.Scores.Count(v=>v>0),each=many>8?20:many>5?25:30;ScoreBars(m.Scores,y,each);Inside(m.Design,y+many*each+12);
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
        var parts=Memo("own",modelAt+"/"+Us.Models.Count,()=>{var list=new List<Part>();g.Truth(m,list);return list;});
        int strong=Array.IndexOf(m.Scores,m.Scores.Max()),lines=Math.Min(6,(Top+High-14-liveY-36)/29-1);if(lines>0)Reasons(parts,strong,lines);
        Foot(m.Open!=Licence.Closed&&m.Own?$"Модель открыта, ею пользуются {Dates.Short(m.Fans)} разработчиков.":Status(),true,m.Out<0?("Выпустить",()=>Present(m),!g.Over):("Цены и продажа",()=>{saleAt=0;kin=4;},!g.Over),("Сделать потомка",()=>PlanKin(1,m),!g.Over),(m.Out<0?"Цены и продажа":m.Own&&m.Open==Licence.Closed?"Открыть миру":null,()=>{if(m.Out<0){saleAt=0;kin=4;}else kin=3;confirm="";},!g.Over));
    }


    void StudioPool(){
        List("Из чего пул");
        foreach(var b in Us.Machines.GroupBy(b=>b.Machine).OrderByDescending(b=>b.Key))Slim(Power.Machines[b.Key].Name,Petas(b.Sum(z=>z.Count)*Power.Machines[b.Key].PF),false,()=>{machineAt=b.Key;OpenHall(3,1);},ink,"Штук: "+b.Sum(z=>z.Count));
        if(Us.LeasedPF()>0)Slim("Договоры с облаком",Petas(Us.LeasedPF()),false,()=>OpenHall(3,2),ink);
        if(Us.Rented>0)Slim("Аренда на месяц",Petas(Us.Rented),false,()=>OpenHall(3,2),ink);
        foreach(var c in Us.Coming)Slim("Едет: "+Power.Machines[c.Machine].Name,Dates.Name(c.Due).Split(' ')[0],false,()=>OpenHall(3,1));
        Facts("Всего",("Мощность",Petas(Us.PF())),("Видеопамять",Dates.Short(g.TB(Us))+" ТБ"),("Электричество",$"{Dates.Short(Us.Draw())} из {Dates.Short(Us.Site())} МВт"));
        Mid("Общий пул: "+Petas(Us.PF()),"Все серверы работают вместе. Обучение готовит новые модели, клиенты приносят деньги, лаборатория ведёт исследования и опыты.");
        float at=midX;int y=Top+150;
        foreach(var (name,share,color) in new[]{("Обучение",Us.Train,copper),("Клиенты",Us.Serve,leaf),("Лаборатория",Us.Trials(),second)}){
            float w=(float)(midW*share);if(w>14)Box(at,y,w-5,64,color,color,12);string text=name+" "+share.ToString("P0",Ru);
            if(w>Len(bold,text,16)+24)Put(bold,text,at+14,y+38,16,white);else if(w>24)Tip((int)at,y,(int)w,64,text);at+=w;
        }
        double have=Us.PF()*Us.Serve,q=Queue();
        Level("Клиентам нужно",$"{Petas(Us.Busy)} из {Petas(have)}",Us.Busy/Math.Max(1e-9,have),y+122,q<=1,"Если мощности меньше, чем нужно, ответы замедляются и часть клиентов уходит.");
        Para(q>1?"Мощности не хватает: клиенты ждут ответов и уходят, доверие падает.":Us.Busy==0?"Клиентов пока нет, поэтому почти всю мощность можно отдать обучению и лаборатории.":q>.85?"Почти всё занято. Новым клиентам может не хватить.":"Запаса хватает.",midX,y+172,midW,16,q>1?gold:dim);
        if(Us.Project is {} p)Level("Обучение «"+p.Name+"»",Months((p.Need-p.Done)/Math.Max(1e-9,Learning())),p.Done/p.Need,y+240);
        else Para($"Сейчас ничего не учится, поэтому свободную мощность берёт лаборатория. Следующий релиз получит {Pct(Us.Plan)} пула.",midX,y+240,midW,16,dim);
        Para(Us.Queue.Count>0?$"Лаборатория изучает «{Science.Get(Us.Queue[0]).Name}», закончит {Wait(g.StudyMonths(Us,Science.Get(Us.Queue[0])))}.":Us.Trial.Count>0?"Идут опыты: "+string.Join(", ",Us.Trial.Select(t=>Knobs.All[t.Knob].Name.ToLower()))+".":"Лаборатория свободна. Работу ей выбирают в разделе «Наука».",midX,y+290,midW,16,dim);
        Strip(("Свои серверы",Petas(Us.OwnPF()),null),("Аренда и договоры",Petas(Us.Rented+Us.LeasedPF()),null),("Свет и аренда в месяц",Usd(Us.Pages.Count==0?0:-(Us.Pages[^1].Sums[(int)Costs.Current]+Us.Pages[^1].Sums[(int)Costs.Rent])),null));
        Live("Разделить пул");
        if(Us.Project!=null)SlideCard("Обучению",Pct(Us.Train),0,100,1,(int)Math.Round(Us.Train*100),v=>g.Divide(Us,v/100d,Math.Min(Us.Serve,1-v/100d)));
        else SlideCard("Следующему релизу",Pct(Us.Plan),0,100,1,(int)Math.Round(Us.Plan*100),v=>Us.Plan=v/100d);
        SlideCard("Клиентам",Pct(Us.Serve),0,100,1,(int)Math.Round(Us.Serve*100),v=>g.Divide(Us,Math.Min(Us.Train,1-v/100d),v/100d));
        Rows("",("Обучению",Petas(Us.PF()*Us.Train)+(Us.Boost>0?" и облако "+Petas(Us.Boost):""),null),("Клиентам",Petas(have),q>1?peach:null),("Лаборатории",Petas(Us.PF()*Us.Trials()),null));
        double enough=Math.Clamp(Us.Busy*1.15/Math.Max(1e-9,Us.PF()),0,1);
        LiveButton(("Клиентам с запасом",()=>g.Divide(Us,Math.Min(Us.Train,1-enough),enough),true));
        LiveLink("Купить серверы  ›",()=>OpenHall(3,1));LiveLink("Арендовать мощность  ›",()=>OpenHall(3,2));
    }
    void StudioShop(){
        List("Серверы");int newest=Power.Newest(g.Month);machineAt=Math.Clamp(machineAt,0,Math.Min(newest+1,Power.Machines.Length-1));
        for(int i=0;i<=Math.Min(newest+1,Power.Machines.Length-1);i++){int k=i;var z=Power.Machines[i];Item(z.Name,z.From>g.Month?"скоро":Petas(z.PF),z.From>g.Month?"с "+From(z.From):Usd(g.Price(i)),i==machineAt,()=>{machineAt=k;batchCount=1;confirm="";});}
        var m=Power.Machines[machineAt];bool ready=m.From<=g.Month;
        Mid(m.Name,ready?"Сколько стоит один петафлопс у разных поколений. Заводы одни на всех: студия получает не больше шестой части выпуска, а при большом спросе цена растёт.":"Поступит в продажу в "+In(m.From)+".");
        int count=newest+1;Columns(Enumerable.Range(0,count).Select(i=>g.Price(i)/Power.Machines[i].PF).ToArray(),Enumerable.Range(0,count).Select(i=>Power.Machines[i].Name.Replace("Vera Rubin ","")).ToArray(),Top+130,220,Usd,Math.Min(machineAt,newest));
        var own=Us.Machines.Select((b,i)=>(b,i)).Where(z=>z.b.Machine==machineAt).ToArray();
        Put(bold,own.Length==0?"Таких серверов у вас нет":$"У вас таких: {own.Sum(z=>z.b.Count)}",midX,Top+418,16,ink);
        if(own.Length>0){long back=own.Sum(z=>Power.Resale(z.b,g.Month));var (text,act,on)=Firm("sell","Продать все за "+Usd(back),()=>{bool done=true;foreach(var z in own.Reverse())done&=g.Sell(Us,z.i);return done;},Us.Machines.Count>own.Length||Us.Rented+Us.LeasedPF()>0?"":"последние");Button(text,midX,Top+434,340,40,act,false,on);}
        Strip(("Мощность",Petas(m.PF),null),("Видеопамять",Dates.Short(m.TB)+" ТБ",null),("Электричество",Dates.Short(m.KW)+" кВт",null),("Наценка",Pct(Power.Rise*g.Rush()),g.Rush()>.5?gold:null));
        Live("Покупка");int fits=ready?g.Fits(Us,machineAt):0;batchCount=Math.Clamp(batchCount,1,Math.Max(1,fits));
        Func<int,int> At=k=>fits<=60?k:(int)Math.Round(Math.Pow(fits,k/60d));int steps=Math.Min(60,Math.Max(2,fits)),now=fits<=60?batchCount:(int)Math.Round(Math.Log(batchCount)/Math.Log(fits)*60);
        SlideCard("Сколько",Num(batchCount),fits<=60?1:0,steps,1,now,v=>{batchCount=Math.Clamp(At(v),1,Math.Max(1,fits));confirm="";},fits>1);
        Rows("",("Цена",Usd((double)g.Price(machineAt)*batchCount),null),("Добавит",Petas(m.PF*batchCount),null),("Память",Dates.Short(m.TB*batchCount)+" ТБ",null),("Доставка",Months(Power.Lead(batchCount)),null),("Вам ещё продадут",Num(ready?g.Allowed(Us,machineAt):0)+" шт.",null));
        string block=g.BuyBlock(Us,machineAt,batchCount);
        if(block.Contains("электричества")){Say(block+".",peach);LiveLink("Открыть места  ›",()=>OpenHall(3,3));}
        var renew=g.RenewPlan(Us);
        if(renew.Count>0){Say($"Всё старое можно сразу сменить на {Power.Machines[newest].Name}: {Num(renew.Count)} шт., {(renew.Cost>=0?"доплата ":"останется ")}{Usd(Math.Abs(renew.Cost))}.");LiveButton(Firm("renew","Обновить всё",()=>g.Renew(Us),renew.Cost>Us.Cash?"деньги":""));}
        Foot(block==""?Status():block+".",block=="",Firm("buy","Купить за "+Usd((double)g.Price(machineAt)*batchCount),()=>g.Buy(Us,machineAt,batchCount),block));
    }
    // Rent runs from nothing to the limit of the cloud on a stretched scale.
    double Scale(int at,double limit)=>at==0?0:Math.Round(limit*Math.Pow(at/100d,3),limit<1000?1:0);
    static int Unscale(double value,double limit)=>(int)Math.Round(Math.Pow(Math.Clamp(value/limit,0,1),1/3d)*100);
    void StudioCloud(){
        double price=g.RentPrice(),lease=g.Vacant(Us),limit=lease+Us.Rented;
        List("Договоры");
        if(Us.Leases.Count==0)Para("Договоров пока нет. Они дешевле аренды, но платить нужно два года.",ListX+18,listY+20,ListW-36,15,dim);
        foreach(var l in Us.Leases.TakeLast(8))Item(Petas(l.PF),"","до "+From(l.Until)+", "+Usd(l.Monthly)+" в месяц",false,()=>{});
        Mid("Облако","Аренду можно менять каждый месяц. Договор дешевле на 30 %, но действует два года. Облако одно на всех, поэтому студия получает не больше шестой его части.");
        double own=g.Price(Power.Newest(g.Month))/Power.Machines[Power.Newest(g.Month)].PF;
        Bars([("Аренда на месяц",price*24,Usd(price*24),true),("Договор на два года",g.LeasePrice(1000)/1000d*24,Usd(g.LeasePrice(1000)/1000d*24),false),
            ("Свой новый сервер",own+Power.Machines[Power.Newest(g.Month)].KW/Power.Machines[Power.Newest(g.Month)].PF*Power.Current*24,Usd(own+Power.Machines[Power.Newest(g.Month)].KW/Power.Machines[Power.Newest(g.Month)].PF*Power.Current*24),false)],Top+176,58,210);
        Put(sans,"Сколько стоит один петафлопс за два года.",midX,Top+134,15,dim);
        if(g.Shortage()>1)Para("Серверов не хватает на всех, поэтому аренда сейчас дороже обычного.",midX,Top+372,midW,16,gold);
        Strip(("Петафлопс в месяц",Usd(price),null),("Ещё дадут вам",Petas(lease),null),("Занято у облаков",g.Crowding().ToString("P0",Ru),null));
        Live("Аренда на месяц");
        SlideCard("Мощность",Petas(Us.Rented),0,100,1,Unscale(Us.Rented,limit),v=>g.Rent(Us,Scale(v,limit)));
        Rows("",("Платить в месяц",Usd(Us.Rented*price),null));
        double pf=Math.Max(.1,Scale(leaseAt,lease));Put(serif,"Договор",LiveX+18,liveY+22,20,ink);liveY+=36;
        SlideCard("Мощность",Petas(pf),1,100,1,leaseAt,v=>{leaseAt=v;confirm="";});
        Rows("",("Платить в месяц",Usd(g.LeasePrice(pf)),null),("За два года",Usd(g.LeasePrice(pf)*24d),null));
        LiveButton(Firm("lease","Подписать",()=>g.Sign(Us,pf),lease<=0?"предел":""));
    }
    void StudioPlaces(){
        List("Места");placeAt=Math.Clamp(placeAt,0,Power.Places.Length-1);
        for(int i=0;i<Power.Places.Length;i++){int k=i;var z=Power.Places[i];int have=Us.Places.Count(b=>b==i);Item(z.Name,have>0?"есть":z.From>g.Month?"позже":"",Dates.Short(z.MW)+" МВт",i==placeAt,()=>{placeAt=k;confirm="";},cyan);}
        var p=Power.Places[placeAt];Mid("Электричество",$"Серверам нужны место и ток. Сейчас занято {Dates.Short(Us.Draw())} из {Dates.Short(Us.Site())} МВт.");
        double used=Us.Draw()/Us.Site();Ring(midX+midW/2f,Top+290,120,used,used.ToString("P0",Ru),"занято");
        var w=Us.Building.FirstOrDefault();if(w!=null)Put(bold,$"Строится: {Power.Places[w.Place].Name.ToLower()}, готово в {In(w.Due)}",midX,Top+470,16,copper);
        Live(p.Name);Say(p.About+".");liveY+=10;
        Rows("",("Мощность подвода",Dates.Short(p.MW)+" МВт",null),("Цена",p.Price==0?"уже ваш":Usd(p.Price),null),("Строить",p.Months==0?"не нужно":Months(p.Months),null),
            ("Вместит "+Power.Machines[Power.Newest(g.Month)].Name.Split(' ')[^1],Num((int)(p.MW*1000/Power.Machines[Power.Newest(g.Month)].KW)),null));
        string block=placeAt==0?"":g.BuildBlock(Us,placeAt);
        if(placeAt==0)return;
        Foot(block==""?Status():block+".",block=="",Firm("build","Построить за "+Usd(p.Price),()=>g.Build(Us,placeAt),block));
    }

    static readonly string[] CostNames={"Клиенты","Инвесторы","Серверы","Стройка","Электричество","Аренда","Люди и офис","Реклама"};
    void StudioBooks(){
        Mid("Доходы и расходы","Что осталось после ежемесячных расходов. Покупка серверов и стройка сюда не входят.",true);
        var pages=Us.Pages.TakeLast(18).ToArray();
        if(pages.Length==0){Para("Первый месяц ещё не закончился.",midX,Top+140,midW,16,dim);}
        else Columns(pages.Select(q=>(double)(q.Income-q.Running)).ToArray(),pages.Select(q=>MonthTick(q.Month)).ToArray(),Top+140,280,Usd);
        Strip(("Деньги",Usd(Us.Cash),null),("Через месяц",Usd(g.Forecast(Us)),g.Forecast(Us)<0?gold:null),("Люди и офис",Usd(g.Payroll(Us)),null),("Оценка студии",Usd(g.Valuation(Us)),null));
        Live("Прошлый месяц");if(pages.Length>0){
            Rows("",Enumerable.Range(0,CostNames.Length).Select(i=>(CostNames[i],Usd(pages[^1].Sums[i]),(Color?)(pages[^1].Sums[i]<0?peach:pages[^1].Sums[i]>0?mint:null))).ToArray());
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
