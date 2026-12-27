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
        foreach(var m in Ready().Take(2))Advice("Выпустить модель",m.Name,()=>Present(m));
        if(Us.Project==null){if(!g.Closing(Us))Advice("Начать новую модель",Us.Models.Count==0?"С неё всё начинается":"Главная команда свободна",()=>OpenHall(ReleaseHall));else if(!g.Over)Advice("Последнее поколение вышло",$"До конца партии {Months(g.Left)}",()=>OpenHall(2,1));}
        if(Us.Project?.Now is {Kind:Phase.Read}&&g.Needs(Us,Us.Project.Design,g.Guess(Us)).Memory>g.Room(Us))Advice("Обучение стоит","Модель не помещается в видеопамять",()=>OpenHall(2,2));
        if(Us.Side==null&&Us.Line.Count==0&&Ripest() is {} ripe)Advice("Занять вторую команду","Обновить «"+ripe.Name+"»",()=>ShowGen(ripe.Family,ripe.Gen,1));
        if(!Us.Helper&&Us.Queue.Count==0&&NextStudy() is {} idea)Advice("Занять исследователей",idea.Name,()=>OpenStudy(idea.Code));
        if(Us.Trial.Count==0&&Us.Models.Count>0&&Us.Known.Skip(1).Average()<.45&&listY<Top+330)Advice("Провести опыт","Он уточнит настройки моделей",()=>GoStep(2));
        if(Queue()>1)Advice("Клиенты ждут ответов","Им не хватает мощности",()=>OpenHall(3,3));
        if(!Us.Policy.On&&Us.Sites.Sum(x=>x.Free())*1000>Power.Machines[Power.Newest(g.Month,1)].KW&&Us.Cash>g.Price(Power.Newest(g.Month))*2)Advice("Докупить серверы","На площадках есть место",()=>OpenHall(3));
        if(g.RoundBlock(Us)==""&&g.Valuation(Us)>Us.Cash/2)Advice("Позвать инвесторов","Студию оценивают в "+Usd(g.Valuation(Us)),()=>OpenHall(4,2));
        if(g.Leader==Us&&g.Alarm>.1)Advice("Вы далеко впереди","Соперники снижают цены и растут быстрее",()=>OpenHall(StatsHall));
        if(listY==Top+50){Para(Online?"Всё идёт по плану. Когда закончите с решениями, нажмите «Готов».":"Всё идёт по плану. Запустите время или присмотритесь к соперникам.",ListX+18,listY+20,ListW-36,15,dim);listY+=84;}
        // Where a rival earns more, the largest losses first.
        var lost=Us.Offers.Select(o=>o.Niche).Distinct().Select(k=>(Niche:k,Mine:Us.Income(k),Top:g.Studios.Where(s=>s!=Us&&!s.Closed).MaxBy(s=>s.Income(k)))).Where(x=>x.Top?.Income(x.Niche)>x.Mine).
            OrderByDescending(x=>x.Top.Income(x.Niche)-x.Mine).Take(Math.Max(0,(Top+High-listY-46)/slim)).ToArray();
        if(lost.Length>0){
            Put(bold,"Где вас обходят",ListX+18,listY+24,16,ink);listY+=38;
            foreach(var x in lost){int k=x.Niche;double all=Math.Max(1,g.Studios.Sum(s=>s.Income(k)));Slim(Market.Niches[k].Name,Pct(x.Mine/all)+" : "+Pct(x.Top.Income(k)/all),false,()=>ShowNiche(k),null,$"{Market.Niches[k].Name}: ваша часть всех денег ниши и часть {Called(x.Top)}. Нажмите, чтобы открыть нишу.");}
        }

        Mid("Выручка по месяцам","");var last=Gadgets?g.Generations(Us).LastOrDefault()?.Front:Us.Models.Where(m=>m.Own&&m.Kind==Origin.New&&m.Out>=0).MaxBy(m=>m.Out);if(last?.Out<0)last=null;
        var pages=Us.Pages.TakeLast(12).ToArray();int y=last==null?Top+362:Top+388;
        if(pages.Length>0)Columns(pages.Select(p=>(double)p.Income).ToArray(),pages.Select(p=>MonthTick(p.Month)).ToArray(),last==null?Top+112:Top+82,last==null?180:122,Usd);
        else Para("Первая выручка появится, когда вы обучите модель и начнёте её продавать.",midX,Top+130,midW,16,dim);
        if(last!=null)LastCard(last,Top+252);
        Put(bold,"Новости",midX,y,17,ink);y+=30;
        foreach(var n in g.Notes.Where(Matters).TakeLast(last==null?5:4).Reverse()){
            Put(sans,Dates.Name(n.Month),midX,y,14,dim);string told=Told(n.Text),text=Cut(sans,told,midW-130,15);Put(sans,text,midX+126,y,15,ink);
            if(text!=told)Tip(midX,y-20,midW,30,told);R(midX,y+12,midW,1,edge);y+=36;
        }
        Live("Сейчас");
        Stats(("Выручка",Usd(Us.Sales(1)),null),("Клиентов",Dates.Short(Us.Offers.Sum(o=>o.Clients)),null),("Мощность",Petas(Us.PF()),null),("Сотрудники",Num((int)Math.Round(Us.Crew.Engineers+Us.Crew.Researchers)),null),
            (g.Mode==Mode.Alone?"Оценка студии":"Доля в студии",g.Mode==Mode.Alone?Usd(g.Valuation(Us)):Us.Owned.ToString("P0",Ru),null),("Доверие",Us.Trust.ToString("P0",Ru),null));
        var order=g.Ranking().Where(s=>!s.Closed).ToArray();int mine=Array.IndexOf(order,Us);
        Rows(g.Mode==Mode.Alone?"Гонка: стоимость за год":"Гонка: доля основателей за год",order.Select((s,i)=>(Text:$"{i+1}. {(g.Match==null?s.Name:Called(s))}",Sum:Usd(g.Standing(s)),Own:s==Us,At:i)).Where(r=>r.At<6||r.Own||g.Match!=null).Select(r=>(r.Text,r.Sum,r.Own?(Color?)glow:null)).ToArray());
    }
    // How the last large model does, and the change that would bring the most.
    void LastCard(Model m,int y){
        const int h=104;var grade=GradeOf(m);var tip=TipsOf(m).FirstOrDefault();int at=Us.Models.IndexOf(m);var box=new Rect2(midX,y,midW,62);bool hover=box.HasPoint(pointer);Box(midX,y,midW,h,panel,hover?copper:edge,13);
        float cx=midX+44,cy=y+h/2f,r=29;var tint=GradeTint(grade.Score);DrawArc(new(cx,cy),r,0,Mathf.Tau,48,track,8,true);DrawArc(new(cx,cy),r,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*grade.Score/100f,48,tint==ink?copper:tint,8,true);string score=grade.Score.ToString();Put(bold,score,cx-Len(bold,score,20)/2,cy+7,20,ink);
        int x=midX+90,w=midW-104;var b=m.Book;string word=grade.Early?grade.Word+", пока предварительно":grade.Word;Put(bold,Cut(bold,"«"+m.Name+"»",w-Len(bold,word,15)-20,17),x,y+27,17,ink);Put(bold,word,x+w-Len(bold,word,15),y+27,15,tint);
        Put(sans,Cut(sans,$"Создание {Usd(b.Made)}, за {Months(Math.Max(1,b.Income.Count))} заработала {Usd(b.Income.Sum()-b.Costs.Sum())}. {(b.Back>0?"Окупилась "+BackSay(b):b.Income.Count==0?"":b.Payback()>99?"Пока не окупается.":"Окупится "+BackSay(b))}",w,14),x,y+50,14,dim);
        Link(box,"Последний флагман",()=>{modelView=0;ShowModel(at);});R(x,y+62,w,1,edge);
        if(tip==null){Put(sans,m.Live?"Заметных улучшений инженер не видит.":"Модель снята с продажи.",x,y+86,14,dim);return;}
        string gain=$"+{Usd(tip.Gain)} в месяц  ›";var way=new Rect2(x-6,y+66,w+12,32);bool on=way.HasPoint(pointer);Put(sans,"Лучше всего поможет:",x,y+86,14,dim);float tx=x+Len(sans,"Лучше всего поможет:",14)+8,side=Len(bold,gain,14);
        Put(bold,Cut(bold,tip.What,x+w-side-14-tx,14),tx,y+86,14,ink);Put(bold,gain,x+w-side,y+86,14,on?deep:copper);Tip((int)way.Position.X,(int)way.Position.Y,(int)way.Size.X,32,tip.How);Link(way,"Лучший совет",()=>{modelView=1;ShowModel(at);});
    }
    // Models that can be released today. The small ones wait for their flagship.
    IEnumerable<Model> Ready()=>Us.Models.Where(m=>m.Fresh&&!World.Waits(Us,m));
    // News for the home screen: the world, own affairs and what the rivals bring to the market. Deliveries are routine.
    bool Matters(Note n)=>g.Heard(n)&&(n.Studio==""?!n.Quiet:n.Studio==Us.Name?!Routine(n):n.About==Topic.Release||n.Text.StartsWith("На рынок выходит"));
    static bool Routine(Note n)=>n.About==Topic.Servers&&n.Quiet;

    // Who sells in a niche and why the models of the studio do or do not. Three sorts of buyers are three small markets.
    void StudioMarket(){
        List("Ниши");var open=Enumerable.Range(0,Market.Niches.Length).Where(i=>GroupOf(i)==shelf&&g.Exists(i)).ToArray();
        slim=Math.Min(48,(Top+High-6-listY)/open.Length);
        foreach(int i in open){double had=Us.Clients(i);bool closed=g.Dawn(i)>g.Month;Slim(Market.Niches[i].Name,closed?"с "+Dates.Year(g.Dawn(i)):had<=0?"":Usd(Us.Income(i)),i==nicheAt,()=>nicheAt=i,closed?dim:cyan,closed?"Ниша откроется в "+In(g.Dawn(i)):had<=0?"Ваши модели сюда пока не подходят":$"Ваших клиентов: {Dates.Short(had)}, доход {Usd(Us.Income(i))} в месяц");}
        slim=48;int id=nicheAt;var n=Market.Niches[id];bool dawned=g.Dawn(id)<=g.Month;
        string needs=string.Join(", ",n.Needs.Select((v,i)=>(v,i)).Where(p=>p.v>0).OrderByDescending(p=>p.v).Select(p=>Talent.Names[p.i].ToLower()+(p.v<1?"\u00a0"+Pct(p.v).Replace(' ','\u00a0'):"")));
        int y=Mid(n.Name,n.Buyers+". Важно: "+needs+".")+16;PinButton(Pinned.Niche,id);
        Put(bold,buyers<0?"Кто продаёт":Market.Sorts[buyers].Name+" покупатели",midX,y+12,16,ink);BuyerChips(midX+midW,y-9);y+=48;
        var firms=g.Studios.Select((s,i)=>(Studio:s,Id:i,Clients:s.Clients(id),Income:s.Income(id))).Where(r=>!r.Studio.Closed&&r.Clients>0).OrderByDescending(r=>r.Income).ToArray();
        int bottom=Top+High-84,low=firms.Length>8?8:0,step=Math.Clamp((bottom-y-low)/(Math.Max(firms.Length,1)+1),24,36);double all=Math.Max(1,g.Size(id,g.Month));
        void Who(Studio s,int firm,int line,string of,int room){
            if(s==Us)Box(midX-8,line-step/2-6,midW+16,step-2,pick,pick,8);FirmDot(midX+7,line-5,5,firm);string who=Called(firm);Cell(who,20,line,false,null,true);
            if(of.StartsWith(s.Name+" "))of=of[(s.Name.Length+1)..] is var rest&&char.IsDigit(rest[0])?"№ "+rest:rest;float after=20+Len(bold,who,16)+10;if(room-after>24)Cell(of,(int)after,line,false,dim,false,(int)(room-after));
        }
        if(!dawned)Para("Ниша откроется в "+In(g.Dawn(id))+".",midX,y,midW,16,dim);
        else if(buyers<0){
            int[] at=[304,382,512];double[] most=Enumerable.Range(0,3).Select(k=>g.Studios.Max(s=>s.Share(id,k))).ToArray();
            Heads(y,[("Студия и модель",20,false),..Enumerable.Range(0,3).Select(k=>(Market.Sorts[k].Name,at[k],true)),("Доля",570,true),("Доход",midW,true)]);y+=low;
            foreach(var r in firms.Where(r=>r.Studio==Us||r.Clients>=.005*all)){
                y+=step;var main=r.Studio.Offers.Where(o=>o.Niche==id).MaxBy(o=>o.Income);Who(r.Studio,r.Id,y,r.Studio.Models[main.Model].Name,224);
                for(int k=0;k<3;k++){double part=r.Studio.Share(id,k);bool top=part>0&&part>=most[k]-1e-9;Cell(part<.005?"—":Pct(part),at[k],y,true,part<.005?faint:top?cyan:null,top);}
                Cell(Pct(r.Clients/all),570,y,true,dim);Cell(Usd(r.Income),midW,y,true);
                Tip(midX,y-20,midW,step-2,string.Join(" ",Enumerable.Range(0,3).Where(k=>r.Studio.At(id,k)?.Clients>0).Select(k=>Sells(r.Studio,id,k))));
            }
        }else{
            int k=buyers;double size=Math.Max(1,g.Size(id,k,g.Month));Heads(y,("Студия и модель",20,false),("Подходит",midW-400,true),("Как платят",midW-290,true),("В месяц",midW-190,true),("Клиентов",midW-84,true),("Доля",midW,true));y+=low;
            foreach(var (s,o,firm,had) in firms.Where(r=>r.Studio.At(id,k)?.Clients>0).Select(r=>(r.Studio,r.Studio.At(id,k),r.Id,Buyers(r.Studio,id,k))).Where(p=>p.Item1==Us||p.Item4>=.005*size).OrderByDescending(p=>p.Item4)){
                y+=step;var m=s.Models[o.Model];Who(s,firm,y,m.Name,midW-470);Cell(Pct(g.Fit(id,k,m.Scores,g.Month)/Market.Sorts[k].Cap),midW-400,y,true);Cell(Paid[(int)o.Way],midW-290,y,true,dim);Cell(Tag(o.Price),midW-190,y,true);Cell(Dates.Short(had),midW-84,y,true);Cell(Pct(had/size),midW,y,true);Tip(midX,y-20,midW,step-2,Sells(s,id,k));
            }
        }
        if(dawned&&(buyers<0?firms.Length==0:firms.All(r=>!(r.Studio.At(id,buyers)?.Clients>0))))Para("Здесь пока никто не продаёт. Первый получит всех покупателей.",midX,y+40,midW,16,dim);
        double free=buyers<0?g.Free(id):g.FreePart[id*3+buyers],crowd=buyers<0?g.Size(id,g.Month):g.Size(id,buyers,g.Month);
        if(dawned&&free>.005&&(buyers<0?g.FreeAt(id):g.FreeAt(id,buyers)).Who is {} gift&&y+step<=bottom+8){y+=step;Cell("Сами, на открытой «"+gift.Model.Name+"»",20,y,false,dim,false,midW-320);Cell(Dates.Short(crowd*free),midW-84,y,true,dim);Cell(Pct(free),midW,y,true,dim);Tip(midX,y-22,midW,30,"Эти покупатели обходятся бесплатной моделью и студиям не платят.");}
        double floor=buyers<0?g.Floor(id,Market.Thrifty,g.Month):g.Floor(id,buyers,g.Month),taken=firms.Sum(r=>buyers<0?r.Clients:Buyers(r.Studio,id,buyers))/Math.Max(1,crowd);
        Strip(("Нужно очков","от "+floor.ToString("0"),null),("Покупателей",Dates.Short(crowd),null),("Через год",Dates.Short(buyers<0?g.Size(id,g.Month+12):g.Size(id,buyers,g.Month+12)),null),("Готовы платить","до "+Tag(buyers<0?Market.Budget(id,Market.Keen):Market.Budget(id,buyers)),null),("Ещё выбирают",Pct(Math.Max(0,1-taken-free)),null));

        if(!dawned){Live("Скоро");Say("Эта ниша откроется в "+In(g.Dawn(id))+". Модель для неё можно готовить заранее."+(Market.Waits(id)?$" Если первым выпустить модель на {World.Wake(id):0} очков, покупатели придут раньше, но не больше чем на год.":""));Prepare("Собрать модель заранее  ›");return;}
        Live("Ваши модели здесь");if(!Mine(id)){Prepare("");Foot("Сюда продают только облачные модели.",true);return;}var live=g.OnSale(Us);NicheOwn(id,live);var best=Us.Offers.Where(o=>o.Niche==id&&o.Clients>0).MaxBy(o=>o.Income);
        if(best!=null){
            int m=best.Model;Rows("",("Доход в месяц",Usd(Us.Income(id)),mint),("Место в нише",1+firms.Count(r=>r.Income>Us.Income(id))+"-е",null),("Займёт мощности",n.Home>0?"не занимает":Petas(Us.Offers.Where(o=>o.Niche==id).Sum(o=>g.LoadOf(Us,o))),null));
            if(best.Kit.Count>0){Say("Инструменты: "+string.Join(", ",best.Kit.Select(c=>Tools.Get(c).Name.ToLower()))+".");liveY+=6;}
            LiveLink("Что улучшить  ›",()=>{modelView=1;ShowModel(m);});LiveLink("Цены и способы продажи  ›",()=>{saleAt=0;ShowModel(m,4);});
        }else if(live.Length==0)Say(Us.Models.Any(m=>m.Fresh)?"Готовая модель ещё не выпущена.":"У вас пока нет моделей в продаже.");
        else Say("Как только модель подойдёт покупателям, она начнёт продаваться здесь сама.");
        Prepare("Новый релиз для этой ниши  ›");
        Foot("Модели выходят в ниши сами, как только подходят покупателям.",true,("Релиз для этой ниши",()=>AimAt(nicheAt),!g.Over));
    }
    static double Buyers(Studio s,int niche,int sort)=>s.Offers.Where(o=>o.Niche==niche&&o.Sort==sort).Sum(o=>o.Clients);
    // Which models of a studio one sort of buyers has: the main one first.
    string Sells(Studio s,int niche,int sort){
        var all=s.Offers.Where(o=>o.Niche==niche&&o.Sort==sort&&o.Clients>0).OrderByDescending(o=>o.Clients).ToArray();double sum=all.Sum(o=>o.Clients);
        return $"{Market.Sorts[sort].Name}: {string.Join("; ",all.Take(3).Select(o=>$"«{s.Models[o.Model].Name}»{(all.Length>1?" "+Pct(o.Clients/sum):"")}, {Paid[(int)o.Way]}, {Tag(o.Price)} в месяц"))}.";
    }
    // Every sort of buyers of a niche: which own models they take, or what the best one lacks.
    void NicheOwn(int id,Model[] live){
        const int h=57;int x=LiveX+18,w=LiveW-36;var n=Market.Niches[id];Box(x,liveY,w,h*3+4,coal,edge,12);
        var near=live.Where(m=>m.Home==n.Home&&!n.Needs.Where((v,i)=>v>0&&m.Scores[i]<=0).Any()).MaxBy(m=>Market.Points(n,m.Scores));
        for(int k=0;k<3;k++){
            int sort=k,y=liveY+2+h*k;if(k>0)R(x+13,y,w-26,1,edge);var o=Us.At(id,k);bool sold=o?.Clients>0;var all=Us.Offers.Where(q=>q.Niche==id&&q.Sort==k&&q.Clients>0).ToArray();Put(bold,Market.Sorts[k].Name,x+13,y+23,15,buyers==k?glow:ink);
            string v=sold?Usd(all.Sum(q=>q.Income)):"",sub=all.Length>1?$"«{Us.Models[o.Model].Name}» и ещё {all.Length-1}: {Dates.Short(all.Sum(q=>q.Clients))} клиентов":sold?$"«{Us.Models[o.Model].Name}», {Dates.Short(o.Clients)} по {Tag(o.Price)}":near==null?n.Home>0&&live.All(m=>m.Home!=n.Home)?"Нужна модель, которая работает "+Market.Where[n.Home]:"Ваши модели не умеют того, что здесь нужно":
                g.Floor(id,k,g.Month)-Market.Points(n,near.Scores) is >0 and var lack?$"«{near.Name}» не хватает {Math.Ceiling(lack):0} б.":"Выбирают соперников";
            if(sold)Put(mono,v,x+w-13-Len(mono,v,15),y+23,15,mint);Put(sans,Cut(sans,sub,w-26,13),x+13,y+43,13,sold?dim:peach);if(sold)Tip(x,y,w,h,Sells(Us,id,k));else if(Len(sans,sub,13)>w-26)Tip(x,y,w,h,sub);Link(new Rect2(x,y,w,h),"Покупатели: "+Market.Sorts[k].Name,()=>buyers=buyers==sort?-1:sort);
        }
        liveY+=h*3+16;
    }
    void Prepare(string text){if(!Mine(nicheAt)){Say("В этой партии студия продаёт только модели для устройств, поэтому сюда ей не попасть.");return;}if(Lacks(nicheAt) is {} lack){Say($"Для такой модели лаборатория должна изучить «{lack.Name}».");LiveLink("Открыть исследование  ›",()=>OpenStudy(lack.Code));}else LiveLink(text,()=>AimAt(nicheAt));}

    void StudioModels(){
        if(kin>0&&Us.Models.Count>0){modelAt=Math.Clamp(modelAt,0,Us.Models.Count-1);if(kin==4)SaleDesk(Us.Models[modelAt],false);else if(kin==3)StudioRelease();else StudioKin();return;}
        List("Мои модели");
        if(Us.Models.Count==0){Para("Здесь появятся модели, которые вы обучите.",ListX+18,listY+20,ListW-36,15,dim);Mid("Моделей пока нет","Первая модель займёт команду на несколько месяцев. Для неё хватит одного сервера.");Live("С чего начать");LiveLink("Новый релиз  ›",()=>OpenHall(ReleaseHall));return;}
        modelAt=Math.Clamp(modelAt,0,Us.Models.Count-1);var shown=Enumerable.Range(0,Us.Models.Count).Reverse().Where(i=>every||!Us.Models[i].Off||Us.Models[i].Mentor&&Us.Models[i].Made>g.Month-24||i==modelAt).ToArray();
        int half=(ListW-34)/2;for(int i=0;i<2;i++){bool all_=i==1;Button(all_?"Все":"В продаже",ListX+14+i*(half+6),listY,half,30,()=>every=all_,every==all_);}listY+=40;
        int first=Turn(shown.Length,9,ListX+16,Top+High-50);
        foreach(int i in shown.Skip(first).Take(9)){int k=i;var q=Us.Models[i];int mark_=q.Out<0?0:GradeOf(q).Score;Slim(q.Name,q.Mentor?"учитель":q.Out<0?"готова":q.Off?"снята":mark_.ToString(),i==modelAt,()=>modelAt=k,q.Mentor?dim:q.Out<0?copper:q.Off?dim:GradeTint(mark_),q.Mentor?"Не продаётся, учит маленькие модели":q.Out<0?World.Waits(Us,q)?"Выйдет вместе с флагманом":"Ждёт выпуска":$"{Params(q.Design.Size)}, вышла в {In(q.Out)}. Доход за последний месяц {Usd(q.Live?q.Book.Income.LastOrDefault():0)}.");}
        var m=Us.Models[modelAt];Mid(m.Name,$"{(m.Mentor?"Её не продают: она учит маленькие модели":m.Out<0?"Готова, но ещё не выпущена":"Вышла в "+In(m.Out))}. {Params(m.Design.Size)} параметров."+(m.Kind==Origin.New?"":!m.Own?$" Взята у {m.Owner}.":m.Kind==Origin.Student?$" Её учила «{m.Parent}».":$" Сделана из «{m.Parent}»."));
        PinButton(Pinned.Model,g.Seat,modelAt);ModelPages(m,Memo("own",modelAt+"/"+Us.Models.Count,()=>{var list=new List<Part>();g.Truth(m,list);return list;}));
        ModelMoney(m);if(m.Mentor&&m.Own&&!g.Over)LiveLink("Что из неё сделать  ›",()=>ShowGen(m.Family,m.Gen,1));if(m.Kind==Origin.New&&!g.Over&&Us.Project==null)LiveLink("Новый релиз на её основе  ›",()=>{plan=m.Design;mentor=null;GoStep(0);});
        Foot(m.Open!=Licence.Closed&&m.Own?$"Модель открыта, ею пользуются {Dates.Short(m.Fans)} разработчиков.":m.Fresh&&World.Waits(Us,m)?"Модель выйдет вместе со своим флагманом.":Status(),true,m.Mentor?(null,()=>{},false):m.Out<0?("Выпустить",()=>Present(m),!g.Over&&!World.Waits(Us,m)):("Цены и продажа",()=>{saleAt=0;kin=4;},!g.Over),("Сделать потомка",()=>PlanKin(1,m),!g.Over),(m.Mentor?null:m.Out<0?"Цены и продажа":m.Own&&m.Open==Licence.Closed?"Открыть миру":null,()=>{if(m.Out<0){saleAt=0;kin=4;}else kin=3;confirm="";},!g.Over));
    }
    bool every; // the list shows models that are no longer on sale


    static readonly string[] CostNames={"Клиенты","Инвесторы","Серверы","Стройка","Электричество","Залы и облако","Люди и офис","Реклама","Свободные часы","Проценты банку","Сделки"};
    // Everything that would make the money last longer, with its sum.
    void Helps(){
        List(Us.Owes>=0?"Как вернуть долг":"Запас денег");
        listY=Para(Us.Owes>=0?$"Банк дал в долг до {Usd(Us.Limit)}. {Purse()} Иначе студия закроется. Каждый месяц банк берёт {Pct(World.Interest)} от долга.":Purse(),ListX+18,listY+18,ListW-36,15,Poor()?gold:ink)+6;
        void Way_(string title,string sub,Action act,bool on=true)=>Item(title,"",sub,false,act,null,on);
        foreach(var m in Ready().Take(2))Way_("Выпустить «"+m.Name+"»","Пока её никто не покупает",()=>Present(m));
        string block=g.RoundBlock(Us);long sum=(long)(g.Valuation(Us)*.1/.9);if(!g.Bound(Us,Mode.Alone))Way_("Позвать инвесторов",block==""?$"{Usd(sum)} за 10 % студии":block,()=>OpenHall(4,2),block=="");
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
            if(g.Royalty(Us) is >0 and var fee)Say($"Из выручки {Usd(fee)} приносят открытые модели{(OpenLab?": помощь компаниям и разработчики, которые строят на них своё дело":": крупные компании платят за них по лицензии")}.",ink);var year=Us.Pages.TakeLast(12).ToArray();Rows("За последний год",("Выручка",Usd(year.Sum(q=>q.Income)),null),("Расходы",Usd(-year.Sum(q=>q.Running)),null),("Вложено",Usd(-year.Sum(q=>q.Sums[(int)Costs.Machines]+q.Sums[(int)Costs.Places])),null));
        }
    }
    void StudioInvestors(){
        long value=g.Valuation(Us);double share=shareAt/100d;long sum=(long)(value*share/(1-share));
        bool whole=g.Bound(Us,Mode.Alone);
        Mid("Инвесторы",whole?"В этой партии их нет. Оценка студии всё равно важна: по ней считают место среди соперников.":"Инвестор даёт деньги навсегда, но забирает часть студии. Чем дороже студия, тем меньше придётся отдать.",true);
        Ring(midX+190,Top+300,120,Us.Owned,Us.Owned.ToString("P0",Ru),"ваша доля");Merits(midX+410,Top+190,midW-450);
        Strip(("Студию оценивают в",Usd(value),null),(whole?"Место в гонке":"Раундов прошло",whole?g.Place(Us)+"-е":Num(Us.Rounds),null),("Деньги сейчас",Usd(Us.Cash),null));
        if(whole){WholeStudio();return;}
        Live("Новый раунд");SlideCard("Продать долю",share.ToString("P0",Ru),1,20,1,shareAt,v=>{shareAt=v;confirm="";});
        Rows("",("Получите",Usd(sum),mint),("Останется у вас",(Us.Owned*(1-share)).ToString("P1",Ru),null));
        // Players buy parts of each other too.
        var partners=g.Players.Where(s=>s!=Us&&s.Holdings.GetValueOrDefault(g.Seat)>0).Select(s=>(Called(s),s.Holdings[g.Seat].ToString("P1",Ru),(Color?)null)).ToArray();if(partners.Length>0)Rows("Игроки владеют вашей студией",partners);
        var parts=Us.Holdings.Where(h=>h.Value>0&&!g.Studios[h.Key].Closed).Select(h=>(Called(h.Key)+", "+h.Value.ToString("P1",Ru),Usd(g.Valuation(g.Studios[h.Key])*h.Value),(Color?)mint)).ToArray();if(parts.Length>0)Rows("Ваши доли у игроков",parts);
        string block=g.RoundBlock(Us);Say(block==""?"Следующий раунд будет возможен через девять месяцев.":block+".",block==""?null:peach);
        Foot(block==""?Status():block+".",block=="",Firm("raise","Продать за "+Usd(sum),()=>g.Raise(Us,share),block));
    }
}
