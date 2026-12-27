using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// The line-up of a generation: what the second team makes of the large model, what every one of them costs and what it brings.
public partial class Main {
    readonly List<Follow> planLine=new(); // models that come after the large one, always in the order of the list
    bool lineAuto=true; // the engineer chooses them
    // One forecast a frame, so that the window never stands still. What is counted stays until the plan changes.
    readonly Dictionary<string,Preview> foreseen=new();
    string foreseenOf="";
    int counts;
    Preview Foreseen(IEnumerable<Follow> line){
        string of=PlanKey()+"|"+FamilyName();if(of!=foreseenOf){foreseen.Clear();foreseenOf=of;}
        var list=line.ToArray();string key=string.Join(";",list.Select(f=>$"{f.Tier}.{f.Kind}.{f.Skill}"));
        if(foreseen.TryGetValue(key,out var known))return known;if(counts<=0)return null;
        counts--;return foreseen[key]=g.Foresee(Us,plan,FamilyName(),list);
    }
    Follow[] LineOptions()=>mentor!=null?[]:Memo("options",PlanKey(),()=>g.Options(Us,plan).ToArray());
    IEnumerable<Follow> With(Follow f)=>LineOptions().Where(x=>x==f||planLine.Contains(x));
    IEnumerable<Follow> Without(Follow f)=>planLine.Where(x=>x!=f);
    // Every model that returns its price in a year. Null while the engineer is still counting.
    List<Follow> Advised(){
        var line=new List<Follow>();var was=Foreseen(line);if(was==null)return null;
        foreach(var f in LineOptions()){var now=Foreseen(line.Append(f));if(now==null)return null;if(g.Worthy(was,now)){line.Add(f);was=now;}}
        return line;
    }
    void SetLine(IEnumerable<Follow> line){var list=LineOptions().Where(line.Contains).ToArray();if(planLine.SequenceEqual(list))return;planLine.Clear();planLine.AddRange(list);}
    // Allowed is the number of forecasts for this frame. A button that goes on with the result asks for all of them.
    void LineUp(int allowed=1){counts=allowed;if(lineAuto){if(Advised() is {} line)SetLine(line);}else SetLine(planLine.ToArray());}
    void Toggle(Follow f){bool on=planLine.Contains(f);lineAuto=false;SetLine(on?Without(f).ToArray():With(f).ToArray());}

    // Why a place of the generation is closed, and the study that opens it.
    (string Say,string Study) LineLock(Tier t){
        var p=Tiers.Of(t);if(plan.Set[Knobs.Home]!=0)return ("Из модели для устройства меньшие не делают","");
        if(!Us.Has("distil"))return ("Нужно исследование «"+Science.Get("distil").Name+"»","distil");
        if(!Us.Can(Knobs.Home,p.Home)){var x=Science.Studies[Science.Gate(Knobs.Home,p.Home)];return ("Нужно исследование «"+x.Name+"»",x.Code);}
        var niches=Enumerable.Range(0,Market.Niches.Length).Where(i=>Market.Niches[i].Home==p.Home).ToArray();int first=niches.Min(i=>g.Dawn(i));
        return first>g.Month+2*Rules.Reading(plan.Size)?("Первые покупатели придут в "+In(first),""):("Флагман для этого слишком мал","");
    }
    string LineName(Follow f)=>f.Kind switch{Origin.Student=>Tiers.Of(f.Tier).Name,Origin.Update=>"Обновление",_=>(f.Tier==Tier.Flagship?"Дообучить":Tiers.Of(f.Tier).Name)+": "+Talent.Names[f.Skill].ToLower()};
    // The name that a model of the line will get.
    string NextName(Follow f,string family,int gen)=>World.Label(family,gen,f.Kind==Origin.Tuned&&f.Tier==Tier.Flagship?"":Tiers.Word(Us.Name,f.Tier),f.Kind,f.Skill);
    string LineSay(Follow f)=>f.Kind switch{Origin.Student=>Tiers.Of(f.Tier).About,Origin.Update=>$"Та же модель со свежими текстами и новыми уроками. Выходит не раньше чем через {World.Ripe} месяцев после флагмана.",_=>"Уроки одного дела: оно растёт, остальное немного забывается."};
    // Two numbers of months: what a model costs against what it adds to the profit of the whole generation.
    static double Return(Preview with,Preview without){double cost=with.Cost-without.Cost,gain=with.Profit-without.Profit;return gain<=0?double.PositiveInfinity:cost/gain;}
    static string Returned(double months)=>months>99?"нет":Math.Max(1,Math.Ceiling(months)).ToString("0")+" мес.";

    void StudioLine(){
        LineUp();if(mentor!=null){LinePupil();return;}
        string name=World.Label(FamilyName(),g.NextGen(Us,FamilyName()));var now=Foreseen(planLine);
        List("Поколение «"+name+"»");
        int lead=listY;Item("Как советует инженер","","Успеет выйти и окупиться",lineAuto,()=>lineAuto=true);Tip(ListX+14,lead,ListW-28,62,"Инженер берёт модель, если она выйдет не позже чем через год после флагмана и вернёт свою цену за год продаж.");
        Item(Teaching?"Только учитель":"Только флагман","",Teaching?"Продавать будет нечего":"Одна модель на все кошельки",!lineAuto&&planLine.Count==0,()=>{lineAuto=false;SetLine([]);});
        Item("Всё, что возможно","","Займёт вторую команду надолго",!lineAuto&&planLine.Count==LineOptions().Length,()=>{lineAuto=false;SetLine(LineOptions());});
        LineOrder(now);
        int y=Mid("Линейка",Busy()>0?BusySay():Teaching?"Учителя не продают. Как только он прочитает тексты, вторая команда начнёт делать из него модели для устройств, и деньги принесут они.":"Флагман открывает поколение. Пока команда его доводит, вторая команда делает из него модели для других кошельков и других устройств.")+16;
        Heads(y,("Модель",32,false),("Размер",268,true),("Выйдет",358,true),("Создание",462,true),("В месяц",568,true),("Окупится",midW-6,true));y+=16;const int h=33;
        void Row(string title,string size,Follow f,Berth b,bool on,string back,Color? tint,string tip,Action act){
            var box=new Rect2(midX-8,y,midW+16,h);bool hover=act!=null&&box.HasPoint(pointer);if(on||hover)Box(midX-8,y+1,midW+16,h-3,on?pick:over,on?copper:over,8);else R(midX,y+h-1,midW,1,rule);
            float at=y+h/2f;Box(midX+4,at-8,15,15,on?copper:panel,on?copper:act!=null?mark:edge,4,2);if(on){DrawLine(new(midX+8,at),new(midX+11,at+3),onAccent,2,true);DrawLine(new(midX+11,at+3),new(midX+16,at-4),onAccent,2,true);}
            int line=y+22;Put(on?bold:sans,title,midX+32,line,Snug(on?bold:sans,title,size==""?230:144,16),ink);Cell(size,268,line,true,dim);
            if(b==null)Cell("считаем",midW-6,line,true,faint);
            else{Cell(Due(b.Wait),358,line,true,dim);Cell(Usd(b.Cost),462,line,true);Cell(Usd(b.Income),568,line,true);Cell(back,midW-6,line,true,tint,true);}
            if(act!=null)Link(box,"Линейка: "+title,act);Tip(midX-8,y,midW+16,h,tip);y+=h;
        }
        var top=now?.Berths[0];bool teach=Teaching;Row(teach?"Учитель":"Флагман",Params(plan.Size),null,top,true,top==null?"":teach?"—":Returned(top.Back),!teach&&top?.Back>24?gold:null,teach?"Остаётся в студии и учит остальных. Его цену возвращает всё поколение.":Tiers.Of(Tier.Flagship).About+(top==null?"":$" Через три месяца её будут брать {Dates.Short(top.Clients)} клиентов."),null);
        void Head(string text){Put(bold,text,midX,y+18,13,copper);y+=25;}
        void Option(Follow f){
            bool on=planLine.Contains(f);var with=Foreseen(With(f));var without=Foreseen(Without(f));var b=with?.Berths.Find(x=>x.What==f);double back=with==null||without==null?0:Return(with,without);
            // A model that earns well may still come too late, and then the engineer leaves it out.
            string late=b==null?"":b.Wait>=g.Left?" До конца партии она не выйдет.":!on&&b.Wait>with.Berths[0].Wait+12?" Инженер её не берёт: она выйдет больше чем через год после флагмана, а второй команде пора заняться следующим поколением.":"";
            Row(LineName(f),b!=null&&f.Kind==Origin.Student?Params(b.Design.Size):"",f,with==null||without==null?null:b,on,Returned(back),back<=12?cyan:back>24?gold:null,
                (b==null?"":$"«{b.Name}». ")+LineSay(f)+(with==null||without==null?"":$" Прибыль всего поколения {(with.Profit>=without.Profit?"вырастет":"упадёт")} на {Usd(Math.Abs(with.Profit-without.Profit))} в месяц: часть покупателей такая модель забирает у других ваших моделей."+late),g.Over?null:()=>Toggle(f));
        }
        Head(teach?"Модели для устройств":"Меньшие модели и модели для устройств");
        foreach(var t in Enum.GetValues<Tier>().Skip(1).Where(t=>!Gadgets||!Tiers.Cloud(t))){
            var f=LineOptions().FirstOrDefault(x=>x.Kind==Origin.Student&&x.Tier==t);if(f!=null){Option(f);continue;}
            var (why,code)=LineLock(t);var box=new Rect2(midX-8,y,midW+16,h);bool open=code!="",hover=open&&box.HasPoint(pointer);if(hover)Box(midX-8,y+1,midW+16,h-3,over,over,8);R(midX,y+h-1,midW,1,rule);Box(midX+4,y+h/2f-8,15,15,panel,edge,4,2);
            Cell(Tiers.Of(t).Name,32,y+22,false,faint,false,158);string say=why+(open?"  ›":"");Put(sans,say,midX+midW-6-Len(sans,say,14),y+22,14,hover?copper:faint);Tip(midX-8,y,midW+16,h,Tiers.Of(t).About);if(open)Link(box,"Линейка: "+Tiers.Of(t).Name,()=>OpenStudy(code));y+=h;
        }
        Head(teach?"Версии для одного дела":"Особые версии флагмана");foreach(var f in LineOptions().Where(f=>f.Kind!=Origin.Student))Option(f);
        LineSum(now);StepFoot();
    }
    static string When(int month)=>MonthTick(month)+" "+Dates.Year(month);
    // Months before the team that would make this model is free, and the day when a plan made today comes true.
    int Busy(){var p=mentor==null?Us.Project:Us.Side;return p==null?0:Memo("busy",$"{g.Seed}|{g.Month}|{p.Name}|{Us.Crew.Engineers}",()=>g.Road(Us,p).Sum() is var left&&double.IsFinite(left)?(int)Math.Ceiling(left):0);}
    string Due(double wait)=>double.IsFinite(wait)?When(g.Month+Busy()+(int)Math.Ceiling(wait)):"—";
    string BusySay()=>Busy() is >0 and var months?$"Работа начнётся через {Months(months)}, когда команда закончит «{(mentor==null?Us.Project:Us.Side).Name}». Все сроки посчитаны с того дня.":"";
    // Releases of the generation one after another.
    void LineOrder(Preview p){
        listY+=6;Put(bold,"Порядок выхода",ListX+18,listY+16,15,ink);listY+=30;if(p==null)return;
        foreach(var b in p.Berths.OrderBy(b=>b.Wait).Take((Top+High-14-listY)/26)){
            string at=Due(b.Wait);bool big=b.What.Kind==Origin.New;Dot(ListX+24,listY+7,big?5.5f:4,big?copper:second);
            Put(big?bold:sans,Cut(big?bold:sans,b.Name,ListW-56-Len(sans,at,14),14),ListX+38,listY+12,14,ink);Put(sans,at,ListX+ListW-18-Len(sans,at,14),listY+12,14,dim);listY+=26;
        }
    }
    // Money of the whole generation and who brings it.
    void LineSum(Preview p){
        Live("Всё поколение");if(p==null){Say("Инженер считает прогноз.");return;}
        double ready=p.Berths[0].Wait,rights=p.Berths.Sum(b=>b.Spent[Book.Rights]),left=Left(ready,rights);
        Stats(("Создание",Usd(p.Cost),null),("Доход в месяц",Usd(p.Income),mint),("Прибыль в месяц",Usd(p.Profit),p.Profit<0?peach:null),("Окупится за",Returned(p.Back),p.Back>24?peach:null));
        Tip(LiveX+18,liveY-136,(LiveW-36)/2,60,"Сюда входит доля серверов и зарплат, пока команды заняты этим поколением. Отдельно платить нужно только за оценщиков, права и рекламу.");
        (string,string,Color?)[] costs=[..Enumerable.Range(0,4).Select(i=>(Book.Names[i],Usd(p.Berths.Sum(b=>b.Spent[i])),(Color?)null)),..Busy()>0?[]:new[]{("Денег к выпуску",double.IsFinite(ready)?Usd(left):"—",left<0?peach:(Color?)null)}];
        // A long generation gives up lines of the income, never the money.
        Shares("Кто приносит доход",p.Berths.Where(b=>b.Income>0).OrderByDescending(b=>b.Income).Select(b=>(b.Name,b.Income)).ToArray(),Math.Clamp((Top+High-8-liveY-105-29*costs.Length)/30,3,6));
        Rows("На что уйдут деньги",costs);
        var last=g.Generations(Us).LastOrDefault();if(last!=null&&last.Made>0&&liveY<Top+High-76)Say($"Прошлое поколение «{World.Label(last.Family,last.Gen)}» стоило {Usd(last.Made)} и принесло {Usd(last.Income)}.");
    }
    // Parts of a whole as bars with names, the largest first. The rest goes into the last line.
    void Shares(string title,(string Name,double Value)[] rows,int most){
        double all=rows.Sum(r=>r.Value);if(all<=0)return;if(rows.Length>most)rows=[..rows.Take(most-1),("Остальные",rows.Skip(most-1).Sum(r=>r.Value))];
        int x=LiveX+18,w=LiveW-36,h=36+rows.Length*30+4;Box(x,liveY,w,h,coal,edge,12);Put(bold,title,x+13,liveY+24,15,ink);int y=liveY+36;
        foreach(var (name,value) in rows){string v=Pct(value/all);Put(sans,Cut(sans,name,w-80,14),x+13,y+12,14,dim);Put(mono,v,x+w-13-Len(mono,v,14),y+12,14,ink);Box(x+13,y+18,w-26,5,track,track,2);Box(x+13,y+18,(float)Math.Max(4,(w-26)*value/all),5,mint,mint,2);y+=30;}
        liveY+=h+12;
    }
    // A pupil that the player builds by hand joins the generation of its teacher.
    void LinePupil(){
        var tier=World.TierOf(plan,mentor);var gen=mentor.Own?g.Generations(Us).Find(x=>x.Family==mentor.Family&&x.Gen==mentor.Gen):null;var look=Sales(Planned(),true);
        List("Место в поколении");foreach(var t in Enum.GetValues<Tier>().Skip(1)){var p=Tiers.Of(t);bool here=t==tier;Slim(p.Name,gen?.Models.Any(m=>m.Tier==t&&!m.Off)==true?"есть":"",here,()=>note=here?"Сюда попадёт новая модель.":"Место зависит от размера и от того, где модель работает.",here?copper:dim,p.About);}
        int y=Mid("Ученик модели «"+mentor.Name+"»",$"Он встанет на место «{Tiers.Of(tier).Name.ToLower()}». {Tiers.Of(tier).About}")+20;
        if(gen==null)Para("Учитель взят со стороны, поэтому ученик начнёт с чистого листа внутри вашего семейства.",midX,y+10,midW,16,dim);else{Put(bold,"Что уже есть в этом поколении",midX,y,16,ink);GenTable(Us,gen.Models,y+28,9);}
        Live("Что даст ученик");Rows("Через три месяца",("Клиентов",Dates.Short(look.Sum(l=>l.Third)),null),("Доход в месяц",Usd(look.Sum(l=>l.Third*l.Pick.Pay)),mint),("Ниш",look.Where(l=>l.Third>0).Select(l=>l.Niche).Distinct().Count().ToString(),null));
        Say("Если на этом месте уже стоит ваша модель, ученик заберёт её покупателей.");StepFoot();
    }
}
