using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// What the statistics show. The drawings of the rating, the cards and the table of models are in StatsDesk.cs.
public partial class Main {
    int newsOf=-1,shareGroup;
    // How the screens call a studio: the own one, another player by the nickname, a rival by its name.
    string Called(int id)=>id==g.Seat?"Вы":g.Match is {} m&&id<m.Players?NickAt(id):g.Studios[id].Name;
    string Called(Studio s)=>Called(g.Studios.IndexOf(s));
    string Called(string studio)=>g.Studios.FindIndex(s=>s.Name==studio) is >=0 and var i?Called(i):studio;
    // News call studios by their names. Players know each other by nicknames, so these take their place, except inside the names of models.
    string Told(string text){
        if(g?.Match!=null)for(int i=0;i<g.Match.Players;i++)if(i!=g.Seat&&text.Contains(g.Studios[i].Name)){string nick=NickAt(i);text=System.Text.RegularExpressions.Regex.Replace(text,$@"(?<![«\w]){System.Text.RegularExpressions.Regex.Escape(g.Studios[i].Name)}(?![\w»])",_=>nick);}
        return text;
    }
    // What only the owner sees when the books of a match are closed.
    static readonly HashSet<string> inner=["running","profit","cash","spent","ads","staff","minds","hands","unit","busy","load","learn","bill","score","cost","gain","total","back"];
    bool Seen(string code)=>!inner.Contains(code)||g.Studios.All(Bare);
    void ShowStudio(int id){OpenHall(StatsHall,FirmTab);rivalAt=Math.Clamp(id,0,g.Studios.Count-1);}
    Board StudioBoard()=>new(){Groups=Measures.Groups,Names=g.Studios.Select((s,i)=>Called(i)).ToArray(),Closed=g.Studios.Select(s=>s.Closed).ToArray(),
        All=Measures.All.Where(m=>g.Shown(m)&&Seen(m.Code)).Select(m=>m.Code=="share"&&g.Mode==Mode.Alone?new Metric(m.Code,m.Group,Worth(),m.Unit,"Сколько стоит вся студия. В этой партии место считают по этой сумме.",m.Plain):new Metric(m.Code,m.Group,m.Name,m.Unit,m.About,m.Plain)).ToArray(),Now=(i,m)=>Measures.Find(m.Code).Read(g,g.Studios[i]),Past=(i,m)=>g.Studios[i].History(Measures.Find(m.Code)),
        Say=Measures.Say,Last=g.Month-1,Card=ShowStudio,Gauge=(code,id)=>{OpenHall(5);statCode=code;litFirm=id!=g.Seat?id:-1;}};
    void StudioRating()=>Rating(StudioBoard());

    void StudioCard(){
        rivalAt=Math.Clamp(rivalAt,0,g.Studios.Count-1);List("Студии");
        int half=(ListW-34)/2;for(int i=0;i<2;i++){bool all_=i==1;Button(all_?"Все числа":"Досье",ListX+14+i*(half+6),listY,half,30,()=>byNumbers=all_,byNumbers==all_);}listY+=40;slim=Math.Min(48,(Top+High-6-listY)/g.Studios.Count);
        for(int i=0;i<g.Studios.Count;i++){int k=i;var v=g.Studios[i];Slim(i==g.Seat?"Ваша студия":Called(i),v.Closed?"закрылась":Usd(v.Sales(1)),rivalAt==i,()=>rivalAt=k,v.Closed?gold:dim,v.Closed?"":"Выручка за месяц");}
        slim=48;var s=g.Studios[rivalAt];int came=s.Pages.Count>0?s.Pages[0].Month:g.Month;
        int under=Mid(s.Name,s.Closed?"Студия закрылась в "+In(s.Pages[^1].Month+1)+": закончились деньги.":(s==Us?g.Match!=null?"Ваша студия.":$"Ваша студия работает с {From(Starts.Of(g.Mode).From)} года. Условия партии: «{Starts.Of(g.Mode).Name}».":g.Match is {} m_&&rivalAt<m_.Players?$"Студия игрока {NickAt(rivalAt)}.":Bot.Of(s)?.About??"")+(byNumbers?" Место показано среди всех студий.":""));
        PinButton(Pinned.Studio,rivalAt);if(byNumbers){var b=StudioBoard();Card(b,rivalAt,b.All.Where(m=>!Measures.Shelves.Contains(m.Group)&&m.Group!=Measures.Tests).ToArray());}else Dossier(rivalAt,under+20);
        Live(s==Us?"Где вы сильны":"Что о ней известно");if(s!=Us)Say($"На рынке с {Since(came)}.");Say(ComingSay(s),ink);liveY+=8;
        var where=s.Offers.Where(o=>o.Clients>0).GroupBy(o=>o.Niche).Select(q=>(Niche:q.Key,Sum:q.Sum(o=>o.Income))).OrderByDescending(q=>q.Sum).Take(4).ToArray();
        if(where.Length>0)Rows("На чём зарабатывает",where.Select(q=>(Market.Niches[q.Niche].Name,Usd(q.Sum),(Color?)null)).ToArray());
        if(s.Models.Count>0)Rows("Лучшие оценки в тестах",Talent.Names.Select((n,i)=>(n,v:s.Models.Max(m=>m.Scores[i]),i)).Where(r=>r.v>0).OrderByDescending(r=>r.v>=Best(r.i)).ThenByDescending(r=>r.v).Take(large?4:5).Select(r=>(r.n,r.v.ToString("0"),r.v>=Best(r.i)?glow:(Color?)null)).ToArray());
        else Say("Студия ещё не выпустила ни одной модели.");
        int id=rivalAt;if(s.Models.Count>0)LiveLink(s==Us?"Все ваши модели":"Все её модели",()=>{OpenHall(StatsHall,CatalogTab);modelFilter=id==g.Seat?1:3;chosenKey=null;});
        LiveLink(s==Us?"Что происходило в студии":"Что с ней происходило",()=>{OpenHall(StatsHall,NewsTab);newsOf=id;});
        Foot(byNumbers?"Нажмите на число, чтобы увидеть его по месяцам.":"Нажмите на модель, чтобы открыть её в списке всех моделей.",true);
    }
    static readonly string[] SinceMonth={"января","февраля","марта","апреля","мая","июня","июля","августа","сентября","октября","ноября","декабря"};
    static string Since(int month)=>SinceMonth[month%12]+" "+Dates.Year(month)+" года";

    void StudioCatalog(){
        var models=Measures.Models;rivalAt=Math.Clamp(rivalAt,0,g.Studios.Count-1);
        Catalog(new(){Firms=g.Studios.Select((s,i)=>Called(i)).ToArray(),Overview=["tier","size","top","score","income","total"],
            Columns=models.Select(t=>new Column(t.Code,t.Group,t.Name,t.Unit,t.About,t.Good,t.Text!=null)).ToArray(),
            All=g.Studios.SelectMany((s,i)=>s.Models.Select(m=>new Entry(i,m,m.Name,$"{(i==g.Seat?"Ваша модель":Called(i))}, {Params(m.Design.Size)} параметров.{Roots(m)}",s.Offers.Any(o=>s.Models[o.Model]==m),m.Made,models.Select(t=>inner.Contains(t.Code)&&!Bare(s)?double.NaN:t.Read(g,s,m)).ToArray()))).ToArray(),
            Say=(t,v)=>Measures.Say(models[t],v),Open=m=>{int at=Us.Models.IndexOf((Model)m.Key);OpenHall(2);modelAt=at;},Card=ShowStudio,Firm=rivalAt});
    }

    static string Roots(Model m)=>m.Kind==Origin.New||m.Parent==null?"":m.Kind==Origin.Student?$" Её учила «{m.Parent}».":$" Сделана из «{m.Parent}».";

    // Who has learned what and when. Secrets of the rivals stay secret.
    void StudioStudies(){
        var ids=Enumerable.Range(0,g.Studios.Count).Where(i=>i==g.Seat||!g.Studios[i].Closed).ToArray();study??=Science.Studies[0].Code;branch=Science.Get(study).Branch;
        bool Knows(int i,string code)=>g.Studios[i].Has(code)&&(i==g.Seat||!g.Studios[i].Secrets.Contains(code));
        Mid("Кто что изучил","Цветом отмечено, кто открыл работу всему миру.",true);int across=Knobs.Groups.Sum(n=>(int)Len(sans,n,15)+36);
        Chips(Knobs.Groups.Select((n,k)=>(n,k==branch,(Action)(()=>study=OfBranch(k)[0].Code))),midX+midW-across+6,Top+18,midX+midW+10);
        const int left=250;var all=OfBranch(branch);int step=(midW-left)/ids.Length,y=Top+126,h=Math.Min(46,(Top+High-12-y)/all.Length);
        Heads(Top+114,ids.Select((i,k)=>(Cut(sans,Called(i),step-6,14),left+(k+1)*step,true)).Prepend(("Работа",0,false)).ToArray());
        foreach(var x in all){
            string code=x.Code;var box=new Rect2(midX-8,y,midW+16,h);bool on=study==code;if(on||box.HasPoint(pointer))Box(midX-8,y+1,midW+16,h-2,on?pick:over,on?copper:over,8);else R(midX,y+h-1,midW,1,rule);
            float mid=y+h/2f;int fit=Snug(sans,x.Name,left-8,15);Put(sans,Cut(sans,x.Name,left-8,fit),midX,mid+5,fit,g.Published(code)||Us.Has(code)?ink:dim);
            for(int k=0;k<ids.Length;k++){
                var s=g.Studios[ids[k]];bool known=Knows(ids[k],code),opened=g.Papers.GetValueOrDefault(code)?.Studio==s.Name,now=!known&&s.Queue.FirstOrDefault()==code&&(ids[k]==g.Seat||g.Published(code));
                string text=known?s.LearnedAt.TryGetValue(code,out int at)?$"{at%12+1:00}.{Dates.Year(at)%100:00}":"да":now?"учит":"—";
                float len=Len(opened?bold:sans,text,14),px=midX+left+(k+1)*step-len;if(opened)Box(px-6,mid-12,len+12,24,copper,copper,7);
                Put(opened?bold:sans,text,px,mid+5,14,opened?onAccent:known?ink:now?cyan:faint);
            }
            Link(box,"Работа: "+x.Name,()=>study=code);y+=h;
        }
        var t=Science.Get(study);bool open=g.Papers.TryGetValue(study,out var paper);Live(Cut(bold,t.Name,LiveW-36,20));
        Stats(("Знают студий",ids.Count(i=>Knows(i,study)).ToString(),null),("У вас",Us.Has(study)?"изучено":Us.Queue.Contains(study)?"в очереди":"нет",Us.Has(study)?cyan:null));
        Say(t.About);
        Say(!open?Us.Secrets.Contains(study)?"Вы это уже знаете, но мир ещё нет.":t.Dream?"Такой работы ещё нет, это догадка игры.":$"Ещё не опубликовано. Учёные откроют это в {Dates.Year(t.From)} году.":
            paper.Studio==""?$"Опубликовали учёные, {Dates.Name(paper.Month)}.":paper.Studio==Us.Name?$"Опубликовали вы, {Dates.Name(paper.Month)}.":$"Опубликовала студия {paper.Studio}, {Dates.Name(paper.Month)}.");
        liveBelow=34;Rows("Изучено всего",ids.Select(i=>(i,n:Science.Studies.Count(x=>Knows(i,x.Code)))).OrderByDescending(v=>v.n).Select(v=>(Called(v.i),$"{v.n} из {Science.Studies.Length}",v.i==g.Seat?glow:(Color?)null)).ToArray());liveBelow=0;
        string goal=study;LiveLink("Открыть в «Науке»",()=>OpenStudy(goal));
        Foot(Us.Has(study)?"Эта работа вам известна":"Вы её ещё не изучили",true);
    }

    void StudioShares(){
        var world=Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Dawn(i)<=g.Month).ToArray();if(world.All(i=>GroupOf(i)!=shareGroup))shareGroup=0;var open=world.Where(i=>GroupOf(i)==shareGroup).ToArray();var ids=Enumerable.Range(0,g.Studios.Count).Where(i=>!g.Studios[i].Closed).ToArray();
        double Clients(int s,int niche)=>g.Studios[s].Clients(niche);
        // Clients of eleven studios do not fit into the cells of a match, their parts of the niche do.
        bool tight=ids.Length>8;Mid("Кто где продаёт",tight?"Доля каждой студии среди всех покупателей ниши.":"Чем гуще цвет клетки, тем больше доля студии в нише.",true);
        var groups=Enumerable.Range(0,3).Where(k=>world.Any(i=>GroupOf(i)==k)).ToArray();int across=groups.Sum(k=>(int)Len(sans,Measures.Shelves[k],15)+36);
        if(groups.Length>1)Chips(groups.Select(k=>(Measures.Shelves[k],k==shareGroup,(Action)(()=>shareGroup=k))),midX+midW-across+6,Top+18,midX+midW+10);
        Heat(ids.Select(Called).ToArray(),ids.IndexOf(g.Seat),open.Select(n=>(Market.Niches[n].Name,ids.Select(i=>tight?Clients(i,n)/Math.Max(1,g.Size(n,g.Month)):Clients(i,n)).ToArray(),(Action)(()=>ShowNiche(n)))).ToArray(),v=>!tight?Dates.Short(v):v<.005?"<1 %":Pct(v));
        Live("Где есть место");
        var free=world.Select(n=>(n,left:Math.Max(0,g.Size(n,g.Month)-ids.Sum(i=>Clients(i,n))))).Select(v=>(v.n,v.left,money:v.left*Market.Niches[v.n].Budget)).OrderByDescending(v=>v.money).ToArray();
        Stats(("Ваши клиенты",Dates.Short(Us.Offers.Sum(o=>o.Clients)),null),("Вы первые","в "+Measures.Find("first").Read(g,Us),null),("Студий",ids.Length.ToString(),null),("Покупателей",Dates.Short(world.Sum(n=>g.Size(n,g.Month))),null));
        Rows("Ещё без модели",free.Take(5).Select(v=>(Market.Niches[v.n].Name,Dates.Short(v.left),(Color?)null)).ToArray());
        if(free.Length>0)LiveLink($"Открыть «{Market.Niches[free[0].n].Name}»",()=>ShowNiche(free[0].n));
        Say("Сверху ниши, где свободные покупатели могли бы заплатить больше всего.");
        Foot("Нажмите на строку, чтобы открыть нишу",true);
    }

    // News, fresh ones first. Every laboratory learns the same works sooner or later: in the common list one line tells who did.
    const string Learned="Лаборатория освоила: ";
    Note[] Chronicle(){
        var all=g.Notes.Where(g.Heard).Reverse();
        if(newsOf>=0)return all.Where(n=>n.Studio==g.Studios[newsOf].Name).ToArray();if(newsOf==-2)return all.Where(n=>n.Studio=="").ToArray();
        return all.Where(n=>!Routine(n)&&(n.Studio==""||n.Studio==Us.Name||n.About is not (Topic.Model or Topic.Servers))).GroupBy(n=>n.Text.StartsWith(Learned)?n.Text:$"{n.Month}|{n.Studio}|{n.Text}").Select(q=>{
            var n=q.First();var who=q.Select(x=>Called(x.Studio)).Distinct().Reverse().ToArray();
            return who.Length<2?n:n with{Studio="",Text=n.Text[Learned.Length..].TrimEnd('.')+" освоили: "+string.Join(", ",who)+"."};}).ToArray();
    }
    void StudioNews(){
        if(newsOf>=g.Studios.Count)newsOf=-1;List("О ком");slim=Math.Min(48,(Top+High-8-listY)/(g.Studios.Count+2));
        Slim("Все новости","",newsOf==-1,()=>{newsOf=-1;scroll=0;});Slim("Рынок и техника","",newsOf==-2,()=>{newsOf=-2;scroll=0;});
        for(int i=0;i<g.Studios.Count;i++){int k=i;Slim(i==g.Seat?"Ваша студия":Called(i),"",newsOf==i,()=>{newsOf=k;scroll=0;});}slim=48;
        var notes=Memo("news",$"{g.Seed}|{g.Notes.Count}|{newsOf}|{Us.Name}",Chronicle);
        Mid("Хроника","Что происходило на рынке и в студиях, новое сверху.");const int per=9;int from=Turn(notes.Length,per,midX,Top+High-46),y=Top+128;
        foreach(var n in notes.Skip(from).Take(per)){
            Put(sans,Dates.Name(n.Month),midX,y,14,dim);bool named=n.Studio!=""&&newsOf<0;float x=midX+128;
            if(named){string who=Called(n.Studio);Put(bold,who,x,y,15,n.Studio==Us.Name?copper:ink);x+=Len(bold,who,15)+12;}
            string all=named&&n.Text.StartsWith(n.Studio+" ")?n.Text[(n.Studio.Length+1)..]:Told(n.Text),text=Cut(sans,all,midX+midW-x,15);Put(sans,text,x,y,15,ink);if(text!=all)Tip(midX,y-24,midW,36,Told(n.Text));R(midX,y+15,midW,1,rule);y+=42;
        }
        if(notes.Length==0)Para("Пока ничего не произошло.",midX,y,midW,16,dim);
        Live("За всю партию");
        Stats(("Моделей в мире",g.Studios.Sum(s=>s.Models.Count).ToString(),null),("Студий",g.Studios.Count.ToString(),null),("Закрылось",g.Studios.Count(s=>s.Closed).ToString(),null),("Раундов у вас",Us.Rounds.ToString(),null));
        var giants=g.Studios.SelectMany(s=>s.Models.Select(m=>(s,m))).OrderByDescending(p=>p.m.Design.Size).Take(5).ToArray();
        if(giants.Length>0)Rows("Крупнейшие модели",giants.Select(p=>(p.m.Name,Params(p.m.Design.Size),p.s==Us?glow:(Color?)null)).ToArray());
        Foot(Count(notes.Length,"запись","записи","записей")+" в хронике",true);
    }
}
