using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// What a model can do and why, and the work of both teams.
public partial class Main {
    int examAt,mindAt; // the chosen test and the chosen ability
    // One test: tasks that people understand on the right, abilities behind the test below.
    void ExamPage(double[] scores,double[] minds,int y,int bottom){
        var all=Enumerable.Range(0,Talent.Count).Where(i=>scores[i]>0).ToArray();if(!all.Contains(examAt))examAt=all[0];int gap=Math.Min(34,(bottom-y)/all.Length);const int wide=190;
        foreach(int i in all){int k=i,ry=y-12+Array.IndexOf(all,i)*gap;var box=new Rect2(midX-6,ry,wide,gap-3);bool on=i==examAt,hover=box.HasPoint(pointer);if(on||hover)Box(midX-6,ry,wide,gap-3,on?pick:over,on?copper:over,6);Put(on?bold:sans,Talent.Names[i],midX+6,ry+gap/2f+4,15,ink);string v=scores[i].ToString("0");Put(mono,v,midX+wide-18-Len(mono,v,15),ry+gap/2f+4,15,on?ink:dim);Link(box,"Задачи: "+Talent.Names[i],()=>examAt=k);}
        int x=midX+wide+24,w=midW-wide-24,ey=y+4;Put(bold,"Какие задачи решает",x,ey,16,ink);ey+=30;
        foreach(var e in Rules.Exams[examAt]){double part=Rules.Solved(e,scores[examAt]);string v=part<.005?"почти никогда":part>.995?"почти всегда":"в "+part.ToString("P0",Ru)+" случаев";Put(sans,e.Name,x,ey,15,ink);Put(sans,v,x+w-Len(sans,v,14),ey,14,part>.5?cyan:dim);Box(x,ey+8,w,6,track,track,3);float len=(float)(w*part);if(len>=2)Box(x,ey+8,len,6,part>.5?leaf:mark,part>.5?leaf:mark,3);ey+=42;}
        ey+=14;Put(bold,"Что держит оценку",x,ey,16,ink);ey+=8;ey=Para("Тест проверяет несколько способностей сразу. Слабая тянет вниз сильнее, чем сильная вверх.",x,ey+18,w,14,dim)+8;
        var brakes=Rules.Brakes(examAt,minds);
        foreach(var (a,part) in Rules.Asks[examAt].Zip(brakes).OrderByDescending(q=>q.Second)){int k=a.Trait;var row=new Rect2(x-6,ey-17,w+12,27);if(row.HasPoint(pointer))Box(x-6,ey-17,w+12,27,over,over,6);Put(sans,Traits.Names[k],x,ey,15,ink);string v=minds[k].ToString("0"),share=part.ToString("P0",Ru)+" помех";Put(mono,v,x+w-110-Len(mono,v,15),ey,15,ink);Put(sans,share,x+w-Len(sans,share,14),ey,14,part>=brakes.Max()-1e-9?gold:dim);Link(row,"Способность: "+Traits.Names[k],()=>{mindAt=k;modelView=5;});ey+=28;}
    }
    // Abilities and the causes behind the chosen one.
    void MindPage(double[] minds,List<Part> parts,int y,int bottom){
        double most=minds.Max()*1.05;int gap=Math.Min(34,(bottom-y)/Traits.Count);const int wide=300;
        for(int i=0;i<Traits.Count;i++){
            int k=i,ry=y-12+i*gap;var box=new Rect2(midX-6,ry,wide,gap-3);bool on=i==mindAt,hover=box.HasPoint(pointer);if(on||hover)Box(midX-6,ry,wide,gap-3,on?pick:over,on?copper:over,6);float at=ry+gap/2f+4;
            Put(on?bold:sans,Traits.Names[i],midX+6,at,14,ink);Box(midX+146,at-9,100,8,track,track,3);if(minds[i]>0)Box(midX+146,at-9,(float)Math.Max(4,100*minds[i]/most),8,on?copper:mark,on?copper:mark,3);string v=minds[i].ToString("0");Put(mono,v,midX+wide-14-Len(mono,v,14),at,14,ink);Link(box,"Способность: "+Traits.Names[i],()=>mindAt=k);
            if(hover)hint=Traits.About[i];
        }
        int x=midX+wide+18,w=midW-wide-18,py=y+4;Put(bold,Traits.Names[mindAt],x,py,17,ink);py=Para(Traits.About[mindAt],x,py+24,w,14,dim)+10;
        Put(bold,"Из чего сложилась",x,py,15,ink);py+=26;Causes(parts,mindAt,x,w,ref py,(bottom-py)/25);
    }
    static (string Why,double Points)[] CausesOf(List<Part> parts,int trait)=>parts.Where(p=>p.Trait==trait).GroupBy(p=>p.Why).Select(q=>(Why:q.Key,Points:q.Sum(p=>p.Points))).OrderByDescending(q=>q.Why.StartsWith("Размер")).ThenByDescending(q=>Math.Abs(q.Points)).ToArray();
    void Causes(List<Part> parts,int trait,int x,int w,ref int y,int rows){
        var all=CausesOf(parts,trait);var shown=all.Take(all.Length>rows?rows-1:rows).ToArray();double rest=all.Skip(shown.Length).Sum(q=>q.Points);
        foreach(var (why,points) in shown.Concat(all.Length>shown.Length?[("Остальное",rest)]:[])){
            string v=why.StartsWith("Размер")?points.ToString("0"):points.ToString("+0;−0;0"),text=Cut(sans,why,w-Len(mono,v,14)-12,14);R(x,y+7,w,1,rule);Put(sans,text,x,y,14,dim);Put(mono,v,x+w-Len(mono,v,14),y,14,why.StartsWith("Размер")?ink:points<0?gold:cyan);if(text!=why)Tip(x,y-17,w,25,why);y+=25;}
    }

    // Stages of a training with the one thing that holds each of them back.
    static string Brake(Stage t,double power,double hands,bool grows=false){
        double time=1/t.Months,force=t.Work<=0?99:power/t.Work,crew=t.Labour<=0?99:hands/t.Labour;
        return time<=force+1e-9&&time<=crew+1e-9?t.Kind==Phase.Read?"быстрее эту модель не обучить":"идёт в полную силу":force<crew?(grows?"мало мощности: сегодня ":"мало мощности: ")+Pct(force/time)+" от нужной":$"мало инженеров: {hands:0} из {Math.Ceiling(t.Labour/t.Months):0}";
    }
    // The road is known for a work in progress: it counts the servers that will come on the way.
    int StageRows(IReadOnlyList<Stage> stages,double power,double hands,int y,int gap=44,double[] road=null){
        var span=road??World.Span(stages,power,hands);double all=0;for(int i=0;i<span.Length;i++)all+=double.IsInfinity(span[i])?12:span[i];
        double done=stages.Sum(s=>s.Done*s.Months),total=Math.Max(.1,all+done);float left=midX+168,room=midW-168-86;double at=0;
        for(int i=0;i<stages.Count;i++){
            var s=stages[i];double past=s.Done*s.Months,ahead=double.IsInfinity(span[i])?12:span[i];bool now=s.Done<1&&stages.Take(i).All(q=>q.Done>=1-1e-9)&&stages.Any(q=>q.Done>0);
            Put(now?bold:sans,Project.Names[(int)s.Kind],midX,y,15,s.Done>=1?dim:ink);float x0=left+(float)(room*at/total),w0=(float)(room*past/total),w1=(float)(room*ahead/total);
            Box(left,y-9,room,8,track,track,3);if(w0>1)Box(x0,y-9,w0,8,leaf,leaf,3);if(w1>1)Box(x0+w0,y-9,w1,8,now?copper:sand,now?copper:sand,3);at+=past+ahead;
            string v=s.Done>=1?"готово":double.IsInfinity(span[i])?"стоит":span[i].ToString("0.0",Ru)+" мес.";Put(mono,v,midX+midW-Len(mono,v,14),y,14,double.IsInfinity(span[i])?gold:s.Done>=1?dim:ink);
            if(gap>=35&&s.Done<1){string why=Brake(s,power,hands,road!=null);Put(sans,why,left,y+14,13,why.StartsWith("мало")?gold:dim);}Tip(midX,y-18,midW,gap,Project.About[(int)s.Kind]);y+=gap;
        }
        return y;
    }
    // Why the second team has not begun with its line.
    string PauseSay()=>Memo("pause",$"{g.Seed}|{g.Month}|{Us.Line.Count}|{Us.Project?.Line.Count}|{Us.Cash>0}|{Us.Side?.Name}|{Us.Project?.Name}",()=>g.Pause(Us));
    void StudioTeaching(){
        List("Две команды");
        void Team(string title,Project p){Item(title,p==null?"свободна":Pct(p.Part()),p?.Name??"Нет работы",p!=null&&p==shownProject,()=>shownSide=p==Us.Side,p==null?dim:copper,p!=null);}
        shownSide=Us.Side!=null&&(shownSide||Us.Project==null);var now=shownSide?Us.Side:Us.Project;shownProject=now;Team("Главная команда",Us.Project);Team("Вторая команда",Us.Side);
        Put(bold,"Очередь второй команды",ListX+18,listY+18,15,ink);listY+=30;var after=Us.Project?.Line??[];
        if(PauseSay() is {Length:>0} pause)listY=Para(pause,ListX+18,listY+8,ListW-36,14,pause.StartsWith("Ждёт денег")?gold:dim)+2;
        if(Us.Line.Count+after.Count==0)listY=Para("Пусто. Добавьте работу во вкладке «Поколения».",ListX+18,listY+12,ListW-36,14,dim);
        foreach(var (f,planned) in Us.Line.Select(f=>(f,false)).Concat(after.Select(f=>(f,true))).Take(Math.Clamp((Top+High-8-listY)/slim,1,8))){
            // Two generations may stand in one queue, so every work goes by the name of the future model.
            var one=f;var from=planned?null:Us.Models.Find(m=>m.Name==f.Base);string name=planned?NextName(f,Us.Project.Family,Us.Project.Gen):from==null?LineName(f):NextName(f,from.Family,from.Gen);
            Slim(name,"убрать",false,()=>{if(planned)Later(Us.Line,after.Where(f=>f!=one));else Later(Us.Line.Where(f=>f!=one));},dim,LineName(f)+". "+LineSay(f)+$" Основа: «{f.Base??Us.Project.Name}».");
        }
        if(now==null){Mid("Сейчас ничего не учится","Главная команда делает флагманы. Вторая делает из них модели поменьше, дообучает их и обновляет.");Live("С чего начать");LiveLink("Новая модель  ›",()=>OpenHall(ReleaseHall));LiveLink("Поколения  ›",()=>OpenHall(2,1));Foot(Status(),false,("Новая модель",()=>OpenHall(ReleaseHall),!g.Over));return;}
        var (power,hands)=g.Team(Us,now);var road=g.Road(Us,now);double left=road.Sum();var need=g.Needs(Us,now.Design,g.Guess(Us));
        Mid("«"+now.Name+"»",$"{Params(now.Design.Size)} параметров, начата в {In(now.Started)}. "+(double.IsInfinity(left)?"Работа стоит.":"Осталось "+Months(left)+"."));
        int y=StageRows(now.Stages,power,hands,Top+130,46,road)+4;
        if(need.Memory>g.Room(Us))y=Para($"Модели нужно {Dates.Short(need.Memory)} ТБ видеопамяти, а есть {Dates.Short(g.Room(Us))}. Пока памяти не хватит, обучение стоит.",midX,y,midW,15,gold)+8;
        var full=g.Scores(now,g.Guess(Us),now.Read);Put(bold,"Каких оценок ждём",midX,y+8,16,ink);string beside="рядом разница с лучшей моделью мира";Put(sans,beside,midX+midW-Len(sans,beside,13),y+8,13,dim);int rows_=(full.Count(v=>v>0)+1)/2;ScoreGrid(full,y+36,Math.Clamp((Top+High-88-y-36)/Math.Max(1,rows_),19,28));
        // Money that the work has taken so far, next to the whole way and to the last model of this kind.
        double whole=now.Book.Made+g.Estimate(Us,now.Stages,0,road).Sum();var old=Us.Models.Where(x=>x.Own&&x.Kind==now.Kind&&x.Tier==now.Tier&&x.Book.Made>0).MaxBy(x=>x.Made);
        Strip(("Уже потрачено",Usd(now.Book.Made),null),("Весь путь",Usd(whole),null),(old==null?"Прошлых ещё нет":"Прошлая стоила",old==null?"—":Usd(old.Book.Made),null),(old==null||old.Book.Took==0?"Идёт месяцев":"Прошлая шла",old==null||old.Book.Took==0?(g.Month-now.Started).ToString():Months(old.Book.Took),null));
        Live(shownSide?"Вторая команда":"Главная команда");
        Rows("",("Инженеров занято",Num((int)Math.Round(Math.Min(hands,now.Now is {} q?q.Labour/q.Months:0)))+" из "+Num((int)Us.Crew.Engineers),null),("Мощность",Petas(Math.Min(power,now.Now is {} z?z.Work/z.Months:0)),null),("Срывов",now.Failures.ToString(),null),("Риск срыва в месяц",need.Risk.ToString("0.#",Ru)+" %",need.Risk>10?peach:null));
        if(now.Kind!=Origin.Update&&now.Stages.Find(s=>s.Kind==Phase.Read) is {} read){
            LearnCurve(now,read);if(read.Done<1)LiveButton(Firm("hurry","Закончить обучение раньше",()=>g.Hurryup(Us,now),read.Done<.2?"рано":""));
        }
        Choice("Если обучение сорвётся",["К копии","Мягче","Дальше"],Us.Rescue,i=>Go(()=>g.Second(Us,i,Us.Ship)),!g.Over);
        Say(Us.Rescue switch{0=>$"Обучение вернётся к запасной копии и потеряет {Pct(Rules.Setback(now.Design))} сделанного.",1=>$"Обучение вернётся к копии и потеряет {Pct(Rules.Setback(now.Design))}, а темп станет ниже.",_=>$"Сделанное останется, но каждая способность упадёт на {World.Scar} очков."});
        Foot(Status(),true,("Готовить следующую модель",()=>OpenHall(ReleaseHall),!g.Over),("Нанять инженеров",()=>OpenHall(4,1),!g.Over));
    }
    // The average of the written tests while the model reads: what is measured already and what is still expected. Early months give more than late ones.
    void LearnCurve(Project p,Stage read){
        var line=Memo("learn",$"{p.Name}|{g.Seed}|{g.Month}|{p.Scars}|{p.Read}|{Us.Known.Sum():F3}",()=>{var bend=g.Guess(Us);return Enumerable.Range(1,20).Select(i=>g.Scores(p,bend,i/20d*p.Read).Take(Talent.Written).Average()).ToArray();});
        int x=LiveX+18,w=LiveW-36,h=142,y=liveY;Box(x,y,w,h,coal,edge,12);Put(bold,"Средняя оценка",x+13,y+24,15,ink);double done=Math.Clamp(read.Done,0,1),low=Math.Max(0,Math.Floor(line[0]/50)*50),top=Math.Max(low+10,line[^1]*1.02);
        float left=x+16,wide=w-32,floor=y+h-24,high=h-68;float X(double v)=>left+(float)(wide*v);float Y(double v)=>floor-(float)(high*Math.Clamp((v-low)/(top-low),0,1));double At(double v){double k=Math.Clamp(v*20-1,0,19);int i=(int)k;return i>=19?line[19]:line[i]+(line[i+1]-line[i])*(k-i);}
        R(left,floor,wide,1,edge);string now_=done<=0?"ещё не начата":done>=1?$"{line[^1]:0}":$"{At(done):0} из {line[^1]:0}";var how=done>0?mono:sans;int tall=done>0?15:13;Put(how,now_,x+w-13-Len(how,now_,tall),y+24,tall,done>0?mint:dim);
        for(int i=1;i<20;i++){bool past=(i+1)/20d<=done+1e-9;Vector2 a=new(X(i/20d),Y(line[i-1])),b=new(X((i+1)/20d),Y(line[i]));if(past)DrawLine(a,b,glow,3,true);else if(i%2==1)DrawLine(a,b,Evening(mark),2,true);}
        for(int i=4;i<=20;i+=4){bool past=i/20d<=done+1e-9;Dot(X(i/20d),Y(line[i-1]),past?4.5f:3.5f,past?copper:mark);}
        if(done is >0 and <1){R(X(done),Y(At(done)),1,floor-Y(At(done)),copper);string s=Pct(done);Put(sans,s,Math.Clamp(X(done)-Len(sans,s,12)/2,left,left+wide-Len(sans,s,12)),floor+16,12,dim);}else Put(sans,done>=1?"обучение закончено":"проверки через каждые 20 % текстов",left,floor+16,12,dim);
        Tip(x,y,w,h,"Модель проверяют через каждую пятую часть текстов. Первые месяцы дают больше, чем последние, поэтому обучение можно закончить раньше и выпустить модель слабее, зато быстрее.");liveY+=h+12;
    }
    bool shownSide;Project shownProject;
    // Expected marks in two columns, with the distance to the best model of the world.
    void ScoreGrid(double[] scores,int y,int gap=28){
        var all=Enumerable.Range(0,Talent.Count).Where(i=>scores[i]>0).ToArray();int col=(midW-28)/2,rows=(all.Length+1)/2;
        for(int i=0;i<all.Length;i++){int k=all[i],x=midX+i/rows*(col+28),ry=y+i%rows*gap;double best=Best(k),d=scores[k]-best;string v=scores[k].ToString("0"),say=best<=0?"первая":d.ToString("+0;−0;0");Put(sans,Talent.Names[k],x,ry,15,ink);Put(mono,v,x+col-76-Len(mono,v,15),ry,15,ink);Put(sans,say,x+col-Len(sans,say,14),ry,14,d>=0?cyan:dim);R(x,ry+8,col,1,rule);}
    }

    // The main model whose update would help most now.
    Model Ripest()=>Us.Models.Where(m=>m.Kind==Origin.New&&m.Out>=0&&!m.Off&&g.UpdateBlock(Us,m)=="").OrderByDescending(m=>m.Made).FirstOrDefault();
    void Dot_(float x,float y,float r,Color c){DrawCircle(new(x,y),r+1.6f,panel,true,-1,true);DrawCircle(new(x,y),r,c,true,-1,true);}
}
