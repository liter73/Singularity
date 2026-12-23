using Godot;
using Singularity.Next;
using Talent=Singularity.Next.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Studies of the campaign without orders: a tree of every branch, the lab, the race for discoveries
// and the two questions that stop the time.
public partial class Main {
    const int ScienceHall=6;
    int branch,studyOf;
    string study;
    static readonly (string Name,int Until)[] Ages={("2019–2020",24),("2021–2022",48),("2023",60),("2024",72),("после 2024",999)};
    static string Pct(double v)=>v.ToString("P0",Ru);
    void OpenStudy(string code){OpenHall(ScienceHall);study=code;branch=Science.Get(code).Branch;}
    static Study[] OfBranch(int id)=>Science.Studies.Where(x=>x.Branch==id).ToArray();
    // What the lab should do next, in the opinion of the engineer.
    Study NextStudy()=>Science.Studies.Where(x=>g.StudyBlock(Us,x)==""&&!Us.Queue.Contains(x.Code)&&(g.Published(x.Code)||x.From-g.Month<=12))
        .OrderByDescending(x=>x.Use/Math.Sqrt(x.Cost)*(g.Published(x.Code)?1:.6)*(1+Us.Reached.GetValueOrDefault(x.Code))).FirstOrDefault();

    // Places of the nodes: columns are years, a study stands beside the one it grows from.
    static readonly Dictionary<int,(string[] Heads,Dictionary<string,(int Col,int Row)> At,int Rows)> maps=new();
    static (string[] Heads,Dictionary<string,(int Col,int Row)> At,int Rows) Map(int id){
        if(maps.TryGetValue(id,out var ready))return ready;
        var all=OfBranch(id);int Age(Study x)=>Array.FindIndex(Ages,a=>x.From<a.Until);
        var used=all.Select(Age).Distinct().OrderBy(a=>a).ToList();var at=new Dictionary<string,(int Col,int Row)>();
        foreach(var x in all.OrderBy(x=>x.From)){
            int col=used.IndexOf(Age(x));var taken=at.Values.Where(p=>p.Col==col).Select(p=>p.Row).ToHashSet();
            int want=x.After.Where(at.ContainsKey).Select(a=>at[a].Row).DefaultIfEmpty(0).First();
            at[x.Code]=(col,Enumerable.Range(0,20).Where(r=>!taken.Contains(r)).OrderBy(r=>Math.Abs(r-want)).ThenBy(r=>r).First());
        }
        return maps[id]=(used.Select(a=>Ages[a].Name).ToArray(),at,at.Values.Max(p=>p.Row)+1);
    }
    static List<string> Lines(Font face,string text,int size,float width){
        var lines=new List<string>();
        foreach(var word in text.Split(' '))if(lines.Count>0&&Len(face,lines[^1]+" "+word,size)<=width)lines[^1]+=" "+word;else lines.Add(word);
        return lines;
    }

    void StudioScience(){
        if(study==null){study=(Us.Queue.FirstOrDefault()??NextStudy()?.Code)??Science.Studies[0].Code;branch=Science.Get(study).Branch;}
        List("Ветки");
        for(int i=0;i<Knobs.Groups.Length;i++){
            int k=i;var all=OfBranch(i);int done=all.Count(x=>Us.Has(x.Code));
            Item(Knobs.Groups[i],$"{done} из {all.Length}",Science.Notes[i],i==branch,()=>{branch=k;var here=OfBranch(k);study=(here.FirstOrDefault(x=>Us.Queue.Contains(x.Code))??here.FirstOrDefault(x=>g.StudyBlock(Us,x)=="")??here[0]).Code;},done==all.Length?cyan:dim);
        }
        Facts("Лаборатория",("Доля пула",Pct(Us.Trials())),("Изучено",$"{Us.Learned.Count} из {Science.Studies.Length}"));

        Mid(Knobs.Groups[branch],"");string side="Слева направо идут годы. Линии показывают, что из чего выросло.";Put(sans,side,midX+midW-Len(sans,side,14),Top+44,14,dim);
        var (heads,at,rows)=Map(branch);float wide=midW/(float)heads.Length;int high=Math.Min(98,(High-112)/rows),nodeW=(int)wide-14,nodeH=Math.Min(74,high-14),up=Top+100;
        for(int i=0;i<heads.Length;i++){float x=midX+i*wide;Put(bold,heads[i],x+2,Top+84,14,dim);if(i>0)R(x-8,Top+72,1,High-92,rule);}
        Rect2 Place_(string code){var (col,row)=at[code];return new(midX+col*wide,up+row*high,nodeW,nodeH);}
        foreach(bool lit in new[]{false,true})foreach(var x in OfBranch(branch))foreach(var need in x.After.Where(at.ContainsKey)){
            if((x.Code==study||need==study)!=lit)continue;
            var a=Place_(need);var b=Place_(x.Code);var color=lit?copper:Us.Has(need)?hedge:sand;float w=lit?3:2;
            if(at[need].Col==at[x.Code].Col){bool down=b.Position.Y>a.Position.Y;float cx=a.Position.X+nodeW/2f;DrawLine(new(cx,down?a.End.Y:a.Position.Y),new(cx,down?b.Position.Y:b.End.Y),color,w);continue;}
            float y0=a.GetCenter().Y,y1=b.GetCenter().Y,x0=a.End.X+5,x1=b.Position.X-6;
            if(at[x.Code].Col-at[need].Col==1){DrawLine(new(a.End.X,y0),new(x0,y0),color,w);DrawLine(new(x0,y0),new(x0,y1),color,w);DrawLine(new(x0,y1),new(b.Position.X,y1),color,w);continue;}
            // A long line runs between the rows, so that it does not seem to enter the studies on its way.
            float lane=b.Position.Y-7;DrawLine(new(a.End.X,y0),new(x0,y0),color,w);DrawLine(new(x0,y0),new(x0,lane),color,w);DrawLine(new(x0,lane),new(x1,lane),color,w);DrawLine(new(x1,lane),new(x1,y1),color,w);DrawLine(new(x1,y1),new(b.Position.X,y1),color,w);
        }
        var advice=NextStudy();foreach(var x in OfBranch(branch))StudyNode(x,Place_(x.Code),x==advice);
        StudyDetail(Science.Get(study));
    }
    void StudyNode(Study x,Rect2 box,bool advised){
        bool known=Us.Has(x.Code),free=!known&&g.StudyBlock(Us,x)=="",open=g.Published(x.Code),on=x.Code==study,hover=box.HasPoint(pointer);int place=Us.Queue.IndexOf(x.Code);
        int px=(int)box.Position.X,py=(int)box.Position.Y,w=(int)box.Size.X,h=(int)box.Size.Y;
        Box(px,py,w,h,known?meadow:place==0?pick:free?panel:coal,on||hover?copper:place>=0?glow:known?hedge:edge,10,on?3:1);
        int size=14;var lines=Lines(bold,x.Name,size,w-20);while(size>12&&(lines.Count>2||lines.Any(l=>Len(bold,l,size)>w-18))){size--;lines=Lines(bold,x.Name,size,w-20);}
        for(int i=0;i<Math.Min(h<66?2:3,lines.Count);i++)Put(bold,lines[i],px+10,py+20+i*(size+3),size,known||free||place>=0?ink:dim);
        double part=Us.Reached.GetValueOrDefault(x.Code);
        string state=known?Us.Firsts.Contains(x.Code)?"вы первые":"изучено":place==0?"идёт, "+Pct(part):place>0?"в очереди: "+(place+1):!free?"закрыто":open?"опубликовано":x.From<=g.Month+18?"будьте первым":"ещё рано";
        Put(sans,Cut(sans,state,w-20,13),px+10,py+h-9,13,known?cyan:place>=0||free&&!open?copper:dim);
        if(!known&&part>.01){Box(px+10,py+h-5,w-20,3,edge,edge,1);Box(px+10,py+h-5,(float)Math.Max(2,(w-20)*part),3,copper,copper,1);}
        if(advised){DrawCircle(new(px+w-4,py+4),9,copper,true,-1,true);Put(bold,"!",px+w-6,py+9,13,white);}
        Link(box,x.Name,()=>study=x.Code);Tip(px,py,w,h,(advised?"Совет инженера. ":"")+x.About);
    }
    // Everything a study gives, in the words of the maker.
    static (string Name,string Value)[] Gives(Study x){
        var rows=new List<(string,string)>();
        foreach(var o in x.Opens){var k=Knobs.All[o.Knob];rows.Add((k.Name,o.From==o.To?k.Levels[o.To].Name:(k.Smooth?"до ":"")+k.Levels[o.To].Name));}
        foreach(var (knob,known) in x.Sharp)rows.Add(("Вершина: "+Knobs.All[knob].Name.ToLower(),"видна на "+Pct(known)));
        void Factor(string name,double v){if(v!=1)rows.Add((name,(v-1).ToString("+0 %;−0 %",Ru)));}
        Factor("Нужно видеопамяти",x.Memory);Factor("Срок обучения",x.Work);Factor("Мощность на ответы",x.Load);Factor("Нужно текстов",x.Texts);Factor("Риск срыва",x.Risk);
        Factor("Текстов в мире",x.Library);Factor("Цена опытов",x.Trial);Factor("Цена дообучения",x.Tune);if(x.Lab!=1)rows.Add(("Скорость лаборатории","×"+x.Lab.ToString("0.#",Ru)));
        if(x.Trust>0)rows.Add(("Доверие","+"+Pct(x.Trust)));
        if(x.Gain.Length==Talent.Count)rows.Add(("Все оценки","+"+x.Gain[0].Points));else foreach(var (skill,points) in x.Gain)rows.Add((Talent.Names[skill],"+"+points));
        if(x.Code=="distil")rows.Add(("Учитель для модели","в конструкторе"));
        return rows.ToArray();
    }
    void StudyDetail(Study x){
        Panel(LiveX,Top,LiveW,High,true);liveY=Top+36;foreach(var line in Lines(serif,x.Name,20,LiveW-36)){Put(serif,line,LiveX+18,liveY,20,ink);liveY+=26;}
        liveY-=16;Say(x.About,ink);Say(x.Real);liveY+=12;
        Rows("Что даст",Gives(x).Take(6).Select(r=>(r.Name,r.Value,(Color?)mint)).ToArray());
        bool known=Us.Has(x.Code),open=g.Papers.TryGetValue(x.Code,out var paper);string block=g.StudyBlock(Us,x);double wait=g.StudyMonths(Us,x);int place=Us.Queue.IndexOf(x.Code);
        string who=open?paper.Studio==""?"учёные":paper.Studio==Us.Name?"вы":paper.Studio:Us.Secrets.Contains(x.Code)?"ваш секрет":x.Dream?"только догадки":"ещё никто";
        var rows=new List<(string,string,Color?)>{("Кто опубликовал",who,who is "вы" or "ваш секрет"?glow:null),(open?"Когда":"Мир откроет",open?Dates.Name(paper.Month):"в "+Dates.Year(x.From)+" году",null)};
        if(!known){rows.Add(("Нужно мощности",Dates.Short(g.StudyNeed(x))+" ПФ·мес.",null));rows.Add(("Срок",double.IsInfinity(wait)?"нет мощности":Months(wait),double.IsInfinity(wait)||wait>24?peach:null));}
        Rows("",rows.ToArray());
        if(known){if(Us.Secrets.Contains(x.Code)){Say($"Пока это знаете только вы. Каждый месяц секрет утекает с вероятностью {Pct(g.Leak(Us,x.Code))}.");LiveButton(("Опубликовать",()=>{if(g.Publish(Us,x.Code))note="Открытие опубликовано, доверие выросло.";},!g.Over));}
            var grown=Science.Studies.Where(y=>y.After.Contains(x.Code)).Take(3).ToArray();if(grown.Length>0){liveY+=10;Put(bold,"Что из этого вырастет",LiveX+18,liveY+12,15,ink);liveY+=30;foreach(var y in grown){var next=y;LiveLink(Cut(bold,y.Name,LiveW-60,15)+"  ›",()=>{study=next.Code;branch=next.Branch;});}}}
        else if(block!="")foreach(var need in x.After.Where(a=>!Us.Has(a)).Take(2)){string code=need;LiveLink("Сначала: "+Science.Get(need).Name+"  ›",()=>{study=code;branch=Science.Get(code).Branch;});}
        else if(!open)Say(Early(x)is {} niche?$"Кто первым выпустит такую модель, раньше срока откроет нишу «{niche}».":"Чужую работу повторить вчетверо дешевле, зато первого ждёт слава.");
        Foot(known?"Эта работа уже изучена.":block!=""?block+".":place==0?$"Лаборатория закончит {Wait(wait)}.":place>0?$"В очереди {place+1}-я.":$"Если начать сейчас, понадобится {Months(wait)}.",block==""||known,
            (known?null:"Изучать сейчас",()=>{if(g.Pursue(Us,x.Code)){note="Лаборатория взялась за работу.";}},block==""&&place!=0&&!g.Over),
            (known?null:place>=0?"Убрать из очереди":"В очередь",()=>{if(place>=0)g.Drop(Us,x.Code);else if(g.Pursue(Us,x.Code,false)){note="Работа добавлена в очередь.";}},(place>=0||block=="")&&!g.Over));
    }
    // A niche that this study could wake up before its time.
    string Early(Study x)=>Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Dawn(i)>g.Month+2&&(Engineer.Abilities.Any(a=>Market.Niches[i].Needs[a.Skill]>0&&x.Opens.Any(o=>o.Knob==a.Knob&&o.From<=a.Level&&a.Level<=o.To))||Market.Niches[i].Home>0&&x.Opens.Any(o=>o.Knob==Knobs.Home&&o.From<=Market.Niches[i].Home&&Market.Niches[i].Home<=o.To))).Select(i=>Market.Niches[i].Name).FirstOrDefault();

    void StudioLab(){
        var now=Us.Queue.Count>0?Science.Get(Us.Queue[0]):null;var advice=NextStudy();
        List("Очередь");
        foreach(var t in Us.Trial.Take(3))Slim("Опыт: "+Knobs.All[t.Knob].Name.ToLower(),Pct(t.Done/t.Need),false,()=>{knob=t.Knob;group=Knobs.All[knob].Group;OpenHall(2,2);},cyan,"Опыты идут раньше исследований.");
        for(int i=0;i<Math.Min(6,Us.Queue.Count);i++){var x=Science.Get(Us.Queue[i]);Item(x.Name,Pct(Us.Reached.GetValueOrDefault(x.Code)),i==0?"Готово "+Wait(g.StudyMonths(Us,x)):Knobs.Groups[x.Branch],i==0,()=>OpenStudy(x.Code),i==0?cyan:null);}
        if(advice!=null&&Us.Queue.Count<5)Item("Совет инженера","добавить",advice.Name,false,()=>{if(g.Pursue(Us,advice.Code,false))note="Работа добавлена в очередь.";},copper,!g.Over);
        Facts("Ваши открытия",("Раньше всех в мире",Us.Firsts.Count.ToString()),("Опубликовано",Us.Fame.ToString()),("Секретов",Us.Secrets.Count.ToString()));

        bool idle=now==null&&Us.Trial.Count==0;
        Mid(now?.Name??(Us.Trial.Count>0?"Идут опыты":Us.Learned.Count==Science.Studies.Length?"Всё изучено":"Лаборатория простаивает"),now?.About??(idle?"Выберите работу во вкладке «Исследования» или доверьте выбор самой лаборатории.":"Опыты уточняют настройки в конструкторе моделей."),false,idle&&Us.Learned.Count<Science.Studies.Length?gold:null);
        double part=now==null?Us.Trial.Count>0?Us.Trial[0].Done/Us.Trial[0].Need:0:Us.Reached.GetValueOrDefault(now.Code);Ring(midX+midW/2f,Top+262,104,part,Pct(part),idle?"ничего не изучаем":"готово");
        for(int b=0;b<6;b++){
            var all=OfBranch(b);int k=b,x=midX+b%3*(midW/3),y=Top+410+b/3*50;var area=new Rect2(x,y-16,midW/3-12,42);
            Put(area.HasPoint(pointer)?bold:sans,Knobs.Groups[b],x+2,y,15,ink);for(int i=0;i<all.Length;i++){var c=i<all.Count(q=>Us.Has(q.Code))?BranchInk[b%BranchInk.Length]:edge;Box(x+2+i*14,y+10,11,8,c,c,3);}
            Link(area,Knobs.Groups[b],()=>{branch=k;study=(all.FirstOrDefault(q=>g.StudyBlock(Us,q)=="")??all[0]).Code;OpenHall(ScienceHall);});
        }
        double have=Us.PF()*Us.Trials();
        Strip(("Мощность лаборатории",Petas(have),null),("Работы даются",Us.Craft.Lab>1?"вдвое быстрее":"как обычно",null),("Изучено",$"{Us.Learned.Count} из {Science.Studies.Length}",null));
        Live("Как она работает");
        SlideCard("Доля пула",Pct(Us.Trials()),0,60,1,(int)Math.Round(Us.Trials()*100),v=>{double serve=Math.Min(Us.Serve,1-v/100d);g.Divide(Us,Math.Max(0,1-v/100d-serve),serve);});
        Choice("Кто выбирает работы",["Лаборатория","Вы сами"],Us.Helper?0:1,i=>Us.Helper=i==0,!g.Over);
        Say(Us.Helper?"Когда ваша очередь кончается, лаборатория повторяет чужие публикации. Опередить мир можно, если выбирать работы самому.":"Новые работы начнутся, когда вы поставите их в очередь.");liveY+=10;
        if(Us.Secrets.Count>0){
            Rows("Секреты",Us.Secrets.Take(4).Select(c=>(Science.Get(c).Name,Pct(g.Leak(Us,c))+" в мес.",(Color?)null)).ToArray());
            Say("Числа показывают, как легко секрет утечёт. Нажмите, чтобы открыть работу и опубликовать её.");foreach(string c in Us.Secrets.Take(2)){string code=c;LiveLink(Cut(bold,Science.Get(c).Name,LiveW-60,15)+"  ›",()=>OpenStudy(code));}
        }
        Foot(idle?"Лаборатория свободна.":now==null?"Идут опыты.":$"«{now.Name}» закончится {Wait(g.StudyMonths(Us,now))}.",!idle,("Выбрать работу",()=>{OpenHall(ScienceHall);if(advice!=null){study=advice.Code;branch=advice.Branch;}},true));
    }

    void StudioPapers(){
        studyOf=Math.Clamp(studyOf,-1,g.Studios.Count-1);List("Кто открывал");
        Slim("Весь мир",g.Papers.Count.ToString(),studyOf==-1,()=>{studyOf=-1;scroll=0;});
        for(int i=0;i<g.Studios.Count;i++){int k=i;var s=g.Studios[i];Slim(i==0?"Ваша студия":s.Name,s.Fame.ToString(),studyOf==i,()=>{studyOf=k;scroll=0;},dim,"Опубликовано работ: "+s.Fame);}
        var all=g.Papers.Where(p=>studyOf<0||p.Value.Studio==g.Studios[studyOf].Name).OrderByDescending(p=>p.Value.Month).ThenBy(p=>p.Key).ToArray();
        Mid("Открытия мира","В вашей партии их делают в другом порядке, чем в настоящей истории.");const int per=10;int from=Turn(all.Length,per,midX,Top+High-46),y=Top+122;
        Heads(y,("Работа",0,false),("Кто опубликовал",350,false),("Когда",midW,true));y+=8;
        foreach(var (code,p) in all.Skip(from).Take(per)){
            var x=Science.Get(code);int early=x.From-p.Month;RowBox(y,38,x.Name,()=>OpenStudy(code));bool mine=p.Studio==Us.Name;
            Cell(x.Name,0,y+25,false,null,Us.Has(code),330);Cell(mine?"вы":p.Studio==""?"учёные":p.Studio,350,y+25,false,mine?copper:p.Studio==""?dim:null,mine,150);
            Cell(Dates.Name(p.Month),midW,y+25,true);if(early>0){string s="раньше на "+early+" мес.";Tip(midX,y,midW,38,$"В настоящей истории это случилось в {In(x.From)}, на {early} мес. позже.");Cell("−"+early,midW-128,y+25,true,cyan);}y+=38;
        }
        if(all.Length==0)Para("Здесь появятся опубликованные работы.",midX,y+30,midW,16,dim);
        Live("Гонка открытий");
        Rows("Первыми в мире",g.Studios.OrderByDescending(s=>s.Firsts.Count).Take(8).Select(s=>(s==Us?"Вы":s.Name,s.Firsts.Count.ToString(),s==Us?glow:(Color?)null)).ToArray());
        Say("Первый получает доверие покупателей и более высокую оценку инвесторов. Каждая публикация поднимает её на 3 %, всего до 45 %.");
        Foot($"Изучено {Us.Learned.Count} из {Science.Studies.Length}. Зелёное число показывает, на сколько месяцев мир обогнал историю.",true);
    }

    // Two things that cannot wait: a discovery nobody knows about and a training that has fallen apart.
    bool Undecided=>Studying&&!g.Over&&(Us.Ask!=null||Us.Project?.Broken==true);
    void StudioAsk(){
        overlay=true;hit.Clear();named.Clear();hint="";DrawRect(new Rect2(-192,0,1472,768),veil);
        const int w=620,x=226;
        void Ways(string title,string text,params (string Name,string About,Action Act)[] ways){
            var rows=ways.Select(v=>Lines(sans,v.About,15,w-100)).ToArray();int lines=Lines(sans,text,16,w-60).Count,h=104+lines*24+rows.Sum(r=>50+r.Count*21+10),y=Math.Max(40,384-h/2);
            Panel(x,y,w,h);Put(serif,Cut(serif,title,w-60,26),x+30,y+50,26,ink);int at=Para(text,x+30,y+84,w-60,16,dim)+2;
            for(int i=0;i<ways.Length;i++){
                var (name,_,act)=ways[i];int tall=50+rows[i].Count*21;var box=new Rect2(x+30,at,w-60,tall);bool hover=box.HasPoint(mouse);Box(x+30,at,w-60,tall,hover?pick:coal,hover?copper:edge,12);
                Put(bold,name,x+48,at+28,17,ink);for(int k=0;k<rows[i].Count;k++)Put(sans,rows[i][k],x+48,at+52+k*21,15,dim);Link(box,name,act);at+=tall+10;
            }
        }
        if(Us.Ask is {} code){
            var s=Science.Get(code);bool first=Us.Firsts.Contains(code);
            Ways(first?"Первое в мире открытие":"Чужой секрет раскрыт",$"Ваша лаборатория открыла «{s.Name}». "+(first?"Об этом больше никто не знает.":"Другая студия уже знает это, но молчит."),
                ("Опубликовать","Доверие +5 %, инвесторы оценят студию выше. Соперники повторят работу вчетверо дешевле.",()=>{g.Publish(Us,code);note="Открытие опубликовано.";SaveStudio();}),
                ("Держать в секрете",$"Преимущество останется у вас. Секрет может утечь: {Pct(.02)} в месяц, а с моделью на рынке {Pct(.07)}.",()=>{g.Keep(Us);note="Опубликовать можно позже, во вкладке «Исследования».";SaveStudio();}));
        }else{
            var p=Us.Project;double part=p.Done/p.Need,loss=Rules.Setback(p.Design);
            void Go_(int way,string say){g.Recover(Us,way);note=say;SaveStudio();}
            Ways("Обучение сорвалось",$"«{p.Name}» готова на {Pct(part)}, но числа внутри модели пошли вразнос. Запасные копии: {Knobs.All[Knobs.Backups].Levels[p.Design.Set[Knobs.Backups]].Name.ToLower()}.",
                ("Вернуться к копии",$"Останется {Pct(part*(1-loss))}. Срыв может повториться.",()=>Go_(0,"Обучение продолжается с запасной копии.")),
                ("Вернуться и сбавить темп",$"Останется {Pct(part*(1-loss))}, учиться дольше, зато спокойнее.",()=>Go_(1,"Темп снижен на две ступени.")),
                ("Продолжать как есть",$"Сделанное не пропадёт, но каждая оценка модели упадёт на {World.Scar} очков.",()=>Go_(2,"Обучение идёт дальше, но след останется.")));
        }
    }
}
