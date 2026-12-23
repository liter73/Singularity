using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// What a model can do and why, the families of models and the work of both teams.
public partial class Main {
    int modelView,examAt,mindAt; // the page of a model, the chosen test and the chosen ability
    string familyAt;
    static readonly string[] ModelViews={"Тесты","Задачи","Способности","Устройство"};
    void ModelPages(Model m,List<Part> parts){
        int x=midX;for(int i=0;i<ModelViews.Length;i++){int k=i,w=(int)Len(sans,ModelViews[i],14)+28;Button(ModelViews[i],x,Top+94,w,30,()=>modelView=k,k==modelView);x+=w+6;}
        int y=Top+158,bottom=Top+High-24;
        if(modelView==0){Put(sans,"Черта отмечает лучшую модель в мире.",midX,y-8,14,dim);int many=m.Scores.Count(v=>v>0);ScoreBars(m.Scores,y+24,Math.Min(38,(bottom-y-10)/Math.Max(1,many)));}
        else if(modelView==1)ExamPage(m.Scores,m.Minds,y,bottom);
        else if(modelView==2)MindPage(m.Minds,parts,y,bottom);
        else Inside(m.Design,y+6);
    }
    // One test: tasks that people understand on the right, abilities behind the test below.
    void ExamPage(double[] scores,double[] minds,int y,int bottom){
        var all=Enumerable.Range(0,Talent.Count).Where(i=>scores[i]>0).ToArray();if(!all.Contains(examAt))examAt=all[0];int gap=Math.Min(34,(bottom-y)/all.Length);const int wide=190;
        foreach(int i in all){int k=i,ry=y-12+Array.IndexOf(all,i)*gap;var box=new Rect2(midX-6,ry,wide,gap-3);bool on=i==examAt,hover=box.HasPoint(pointer);if(on||hover)Box(midX-6,ry,wide,gap-3,on?pick:over,on?copper:over,6);Put(on?bold:sans,Talent.Names[i],midX+6,ry+gap/2f+4,15,ink);string v=scores[i].ToString("0");Put(mono,v,midX+wide-18-Len(mono,v,15),ry+gap/2f+4,15,on?ink:dim);Link(box,"Задачи: "+Talent.Names[i],()=>examAt=k);}
        int x=midX+wide+24,w=midW-wide-24,ey=y+4;Put(bold,"Какие задачи решает",x,ey,16,ink);ey+=30;
        foreach(var e in Rules.Exams[examAt]){double part=Rules.Solved(e,scores[examAt]);string v=part<.005?"почти никогда":part>.995?"почти всегда":"в "+part.ToString("P0",Ru)+" случаев";Put(sans,e.Name,x,ey,15,ink);Put(sans,v,x+w-Len(sans,v,14),ey,14,part>.5?cyan:dim);Box(x,ey+8,w,6,track,track,3);float len=(float)(w*part);if(len>=2)Box(x,ey+8,len,6,part>.5?leaf:mark,part>.5?leaf:mark,3);ey+=42;}
        ey+=14;Put(bold,"Что держит оценку",x,ey,16,ink);ey+=8;ey=Para("Тест проверяет несколько способностей сразу. Слабая тянет вниз сильнее, чем сильная вверх.",x,ey+18,w,14,dim)+8;
        var brakes=Rules.Brakes(examAt,minds);
        foreach(var (a,part) in Rules.Asks[examAt].Zip(brakes).OrderByDescending(q=>q.Second)){int k=a.Trait;var row=new Rect2(x-6,ey-17,w+12,27);if(row.HasPoint(pointer))Box(x-6,ey-17,w+12,27,over,over,6);Put(sans,Traits.Names[k],x,ey,15,ink);string v=minds[k].ToString("0"),share=part.ToString("P0",Ru)+" помех";Put(mono,v,x+w-110-Len(mono,v,15),ey,15,ink);Put(sans,share,x+w-Len(sans,share,14),ey,14,part>=brakes.Max()-1e-9?gold:dim);Link(row,"Способность: "+Traits.Names[k],()=>{mindAt=k;modelView=2;});ey+=28;}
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
    static string Brake(Stage t,double power,double hands){
        double time=1/t.Months,force=t.Work<=0?99:power/t.Work,crew=t.Labour<=0?99:hands/t.Labour;
        return time<=force+1e-9&&time<=crew+1e-9?t.Kind==Phase.Read?"быстрее эту модель не обучить":"идёт в полную силу":force<crew?$"мало мощности: {Pct(force/time)} от нужной":$"мало инженеров: {hands:0} из {Math.Ceiling(t.Labour/t.Months):0}";
    }
    int StageRows(IReadOnlyList<Stage> stages,double power,double hands,int y,int gap=44){
        var span=World.Span(stages,power,hands);double all=0;for(int i=0;i<span.Length;i++)all+=double.IsInfinity(span[i])?12:span[i];
        double done=stages.Sum(s=>s.Done*s.Months),total=Math.Max(.1,all+done);float left=midX+150,room=midW-150-86;double at=0;
        for(int i=0;i<stages.Count;i++){
            var s=stages[i];double past=s.Done*s.Months,ahead=double.IsInfinity(span[i])?12:span[i];bool now=s.Done<1&&stages.Take(i).All(q=>q.Done>=1-1e-9)&&stages.Any(q=>q.Done>0);
            Put(now?bold:sans,Project.Names[(int)s.Kind],midX,y,15,s.Done>=1?dim:ink);float x0=left+(float)(room*at/total),w0=(float)(room*past/total),w1=(float)(room*ahead/total);
            Box(left,y-9,room,8,track,track,3);if(w0>1)Box(x0,y-9,w0,8,leaf,leaf,3);if(w1>1)Box(x0+w0,y-9,w1,8,now?copper:sand,now?copper:sand,3);at+=past+ahead;
            string v=s.Done>=1?"готово":double.IsInfinity(span[i])?"стоит":span[i].ToString("0.0",Ru)+" мес.";Put(mono,v,midX+midW-Len(mono,v,14),y,14,double.IsInfinity(span[i])?gold:s.Done>=1?dim:ink);
            if(gap>=35&&s.Done<1){string why=Brake(s,power,hands);Put(sans,why,left,y+14,13,why.StartsWith("мало")?gold:dim);}Tip(midX,y-18,midW,gap,Project.About[(int)s.Kind]);y+=gap;
        }
        return y;
    }
    void StudioTeaching(){
        List("Две команды");
        void Team(string title,Project p){Item(title,p==null?"свободна":Pct(p.Part()),p?.Name??"Ждёт работы",p!=null&&p==shownProject,()=>shownSide=p==Us.Side,p==null?dim:copper,p!=null);}
        shownSide=Us.Side!=null&&(shownSide||Us.Project==null);var now=shownSide?Us.Side:Us.Project;shownProject=now;Team("Главная команда",Us.Project);Team("Вторая команда",Us.Side);
        Put(bold,"Очередь второй команды",ListX+18,listY+18,15,ink);listY+=30;
        if(Us.Line.Count==0)listY=Para("Пусто. Добавьте работу во вкладке «Семейства».",ListX+18,listY+12,ListW-36,14,dim);
        foreach(var f in Us.Line.Take(6)){var one=f;Slim(FollowName(f),"убрать",false,()=>Us.Line.Remove(one),dim,FollowSay(f));}
        if(now==null){Mid("Сейчас ничего не учится","Главная команда делает большие модели. Вторая делает из них маленькие, дообученные и обновлённые.");Live("С чего начать");LiveLink("Новая модель  ›",()=>OpenHall(ReleaseHall));LiveLink("Семейства  ›",()=>OpenHall(2,1));Foot(Status(),false,("Новая модель",()=>OpenHall(ReleaseHall),!g.Over));return;}
        var (power,hands)=g.Team(Us,now);var span=g.Ahead(Us,now);double left=span.Sum();var need=g.Needs(Us,now.Design,g.Guess(Us));
        Mid("«"+now.Name+"»",$"{Params(now.Design.Size)} параметров, начата в {In(now.Started)}. "+(double.IsInfinity(left)?"Работа стоит.":"Осталось "+Months(left)+"."));
        int y=StageRows(now.Stages,power,hands,Top+134,52)+6;
        if(need.Memory>g.Room(Us))y=Para($"Модели нужно {Dates.Short(need.Memory)} ТБ видеопамяти, а есть {Dates.Short(g.Room(Us))}. Пока памяти не хватит, обучение стоит.",midX,y,midW,15,gold)+8;
        var early=g.Scores(now,g.Guess(Us),Math.Clamp(now.Stages.FirstOrDefault(s=>s.Kind==Phase.Read)?.Done??1,.05,1));var full=g.Scores(now,g.Guess(Us),now.Read);
        Put(bold,"Каких оценок ждём",midX,y+8,16,ink);ScoreGrid(full,y+38);
        Live(shownSide?"Вторая команда":"Главная команда");
        Rows("",("Инженеров занято",Num((int)Math.Round(Math.Min(hands,now.Now is {} q?q.Labour/q.Months:0)))+" из "+Num((int)Us.Crew.Engineers),null),("Мощность",Petas(Math.Min(power,now.Now is {} z?z.Work/z.Months:0)),null),("Срывов",now.Failures.ToString(),null),("Риск срыва в месяц",need.Risk.ToString("0.#",Ru)+" %",need.Risk>10?peach:null));
        if(now.Now is {Kind:Phase.Read} read){
            var keep=Enumerable.Range(0,Talent.Count).Where(i=>full[i]>0).OrderByDescending(i=>full[i]).Take(4).ToArray();
            Twin("сейчас","в конце",keep.Select(i=>(Snip(Talent.Names[i]),early[i].ToString("0"),full[i].ToString("0"),(Color?)null,(Color?)null)).ToArray());
            LiveButton(Firm("hurry","Закончить обучение раньше",()=>g.Hurryup(Us,now),read.Done<.2?"рано":""));
        }
        Choice("Если обучение сорвётся",["К копии","Мягче","Дальше"],Us.Rescue,i=>Us.Rescue=i,!g.Over);
        Say(Us.Rescue switch{0=>$"Обучение вернётся к запасной копии и потеряет {Pct(Rules.Setback(now.Design))} сделанного.",1=>$"Обучение вернётся к копии и потеряет {Pct(Rules.Setback(now.Design))}, а темп станет ниже.",_=>$"Сделанное останется, но каждая способность упадёт на {World.Scar} очков."});
        Foot(Status(),true,("Готовить следующую модель",()=>OpenHall(ReleaseHall),!g.Over),("Нанять инженеров",()=>OpenHall(4,1),!g.Over));
    }
    bool shownSide;Project shownProject;
    // Expected marks in two columns, with the distance to the best model of the world.
    void ScoreGrid(double[] scores,int y,int gap=28){
        var all=Enumerable.Range(0,Talent.Count).Where(i=>scores[i]>0).ToArray();int col=(midW-28)/2,rows=(all.Length+1)/2;
        for(int i=0;i<all.Length;i++){int k=all[i],x=midX+i/rows*(col+28),ry=y+i%rows*gap;double best=Best(k),d=scores[k]-best;string v=scores[k].ToString("0"),say=best<=0?"первая":d.ToString("+0;−0;0");Put(sans,Talent.Names[k],x,ry,15,ink);Put(mono,v,x+col-76-Len(mono,v,15),ry,15,ink);Put(sans,say,x+col-Len(sans,say,14),ry,14,d>=0?cyan:dim);R(x,ry+8,col,1,rule);}
    }

    // Families: one name, generations of it and everything made of them.
    string FollowName(Follow f)=>f.Kind switch{Origin.Update=>"Обновить «"+f.Base+"»",Origin.Tuned=>"Дообучить: "+Talent.Names[f.Skill].ToLower(),_=>Places_[f.Home]};
    static readonly string[] Places_={"Маленькая для облака","Для своих серверов","Для компьютера","Для ноутбука","Для телефона"};
    string FollowSay(Follow f)=>f.Kind switch{Origin.Update=>"Свежие тексты и новые уроки для той же модели.",Origin.Tuned=>"Уроки одного дела: оно растёт, остальные немного забываются.",_=>"Ученик большой модели, который работает "+Market.Where[f.Home]+"."}+(f.Base!=null?$" Основа: «{f.Base}».":"");
    // The main model whose update would help most now.
    Model Ripest()=>Us.Models.Where(m=>m.Kind==Origin.New&&m.Out>=0&&!m.Off&&g.UpdateBlock(Us,m)=="").OrderByDescending(m=>m.Made).FirstOrDefault();
    void StudioFamilies(){
        List("Семейства");var names=Us.Families.OrderByDescending(f=>Us.Models.Where(m=>m.Family==f.Name).Select(m=>m.Made).DefaultIfEmpty(0).Max()).ToArray();
        if(names.Length==0){Para("Семейство начинается с первой большой модели. Её имя вы дадите перед запуском.",ListX+18,listY+20,ListW-36,15,dim);Mid("Семейств пока нет","Одно имя, несколько поколений и модели вокруг каждого: маленькие, дообученные, обновлённые. К хорошему имени привыкают, и следующее поколение продаётся легче.");Live("С чего начать");LiveLink("Новая модель  ›",()=>OpenHall(ReleaseHall));return;}
        if(names.All(f=>f.Name!=familyAt))familyAt=names[0].Name;
        foreach(var f in names.Take(7)){var one=f;int live=Us.Models.Count(m=>m.Family==f.Name&&m.Live);Item(f.Name,"имя "+f.Repute.ToString("+0 %;−0 %;0 %",Ru),$"{Count(f.Gen,"поколение","поколения","поколений")}, в продаже {live}",f.Name==familyAt,()=>familyAt=one.Name,f.Repute>=0?cyan:gold);}
        var kin_=Us.Kin(familyAt);var all=Us.Models.Select((m,i)=>(M:m,Id:i)).Where(q=>q.M.Family==familyAt).ToArray();
        Mid("Семейство «"+familyAt+"»","Слева направо идёт время. Большие круги это главные модели поколений, маленькие сделаны из них.");
        FamilyTree(all,Top+128,Top+High-92);
        double income=all.Sum(q=>Us.Offers.Where(o=>o.Model==q.Id).Sum(o=>o.Income));var top=all.Where(q=>q.M.Kind==Origin.New).OrderByDescending(q=>q.M.Made).FirstOrDefault().M;
        Strip(("С какого года",Dates.Year(kin_.Since).ToString(),null),("Моделей",all.Length.ToString(),null),("Приносит в месяц",Usd(income),null),("Известность имени",kin_.Repute.ToString("+0 %;−0 %;0 %",Ru),kin_.Repute<0?gold:null));
        Live("Вторая команда");if(top==null){Say("Главной модели здесь ещё нет.");return;}
        Say($"Что сделать из «{top.Name}»");liveY+=8;int x=LiveX+18,w=LiveW-36;
        foreach(var f in Follows(top)){
            var one=f;string block=g.MakeBlock(Us,top,f);bool busy=block=="Вторая команда занята",queued=Us.Line.Any(q=>q==one),doing=Us.Side is {} side&&side.Parent==top.Name&&side.Kind==f.Kind&&(f.Kind is Origin.Update||f.Kind==Origin.Student&&side.Design.Set[Knobs.Home]==f.Home||f.Kind==Origin.Tuned&&side.Name.EndsWith(World.Label("",1,Origin.Tuned,0,f.Skill).Trim()));
            bool can=block==""||busy;var box=new Rect2(x,liveY,w,42);bool hover=(can||queued)&&box.HasPoint(pointer);Box(x,liveY,w,42,queued||doing?pick:hover?over:coal,hover?copper:edge,8);
            Put(bold,Cut(bold,FollowName(f with{Base=top.Name}).Replace("«"+top.Name+"»","тексты и уроки"),w-24,14),x+12,liveY+18,14,can||queued?ink:faint);Put(sans,Cut(sans,doing?"делают сейчас":queued?"в очереди, нажмите, чтобы убрать":block==""?"начать сейчас":busy?"поставить в очередь":block.ToLower(),w-24,13),x+12,liveY+35,13,doing||queued?glow:dim);
            if(!can&&!queued)Tip(x,liveY,w,42,block+".");
            if((can||queued)&&!doing&&!g.Over)Link(box,FollowName(f with{Base=top.Name}),()=>{if(Us.Line.Remove(one)){note="Работа убрана из очереди.";return;}if(block==""){note=g.Make(Us,top,one)?"Вторая команда взялась за работу.":"Сейчас это невозможно.";}else{Us.Line.Add(one);note="Работа добавлена в очередь второй команды.";}});
            liveY+=47;
        }
        liveY+=2;Choice("Модели второй команды",["Выпускать","Ждать меня"],Us.Ship?0:1,i=>Us.Ship=i==0,!g.Over);
        Foot(Us.Side==null?"Вторая команда свободна.":$"Вторая команда делает «{Us.Side.Name}», осталось {Months(g.Ahead(Us,Us.Side).Sum())}.",Us.Side!=null,("Новое поколение",()=>{releaseFamily=familyAt;OpenHall(ReleaseHall);},!g.Over),("Что учится",()=>OpenHall(2,2),true));
    }
    // Everything the second team can make of a main model.
    Follow[] Follows(Model top)=>new[]{new Follow(Origin.Update,0,0,top.Name)}.Concat(Enumerable.Range(0,Places_.Length).Where(h=>h<2||Us.Can(Knobs.Home,h)).Select(h=>new Follow(Origin.Student,h,0,top.Name)))
        .Concat(Enumerable.Range(0,Talent.Count).Where(i=>top.Scores[i]>0&&i is Talent.Code or Talent.Talk or Talent.Reason).Select(i=>new Follow(Origin.Tuned,0,i,top.Name))).Take(8).ToArray();
    void FamilyTree((Model M,int Id)[] all,int y,int bottom){
        if(all.Length==0)return;int first=all.Min(q=>q.M.Made)/12*12,last=Math.Max(first+18,g.Month+2);float left=midX+8,width=midW-20;float X(double m)=>left+(float)(width*(m-first)/(last-first));Ticks(first,last,m=>X(m),left+width,bottom+18);
        var gens=all.GroupBy(q=>q.M.Gen).OrderByDescending(q=>q.Key).ToArray();int lane=Math.Clamp((bottom-y)/gens.Length,34,110),fit=Math.Max(1,(bottom-y)/lane);(Model M,int Id)? near=null;float close=14;
        for(int i=0;i<Math.Min(gens.Length,fit);i++){
            var gen=gens[i].OrderBy(q=>q.M.Made).ToArray();float mid=y+lane*i+16;var main=gen.FirstOrDefault(q=>q.M.Kind==Origin.New);if(main.M==null)main=gen[0];float x0=X(main.M.Made);R(midX,y+lane*(i+1)-6,midW,1,rule);
            float end=X(gen.Max(q=>q.M.Made));DrawLine(new(x0,mid),new(Math.Max(end,x0+4),mid),sand,2);
            // Relatives hang under the line of their generation, so that names do not cover each other.
            var kin_=gen.Where(q=>q.M!=main.M).ToArray();int rows=Math.Clamp((lane-34)/20,1,3);
            for(int j=0;j<kin_.Length;j++){
                var q=kin_[j];float px=X(q.M.Made),ry=mid+20*(j%rows+1);string name=q.M.Name.StartsWith(familyAt)?q.M.Name[familyAt.Length..].Trim():q.M.Name;
                // A name is written only if the next model of its row leaves room for it.
                float room=j+rows<kin_.Length?X(kin_[j+rows].M.Made)-px-16:midX+midW-px-9;
                DrawLine(new(px,mid),new(px,ry-5),sand,1.5f);Dot_(px,ry-4,4.5f,q.M.Off?mark:second);if(lane>=50&&room>Len(sans,name,13))Put(sans,name,px+9,ry,13,q.M.Off?dim:ink);float d=pointer.DistanceTo(new(px,ry-4));if(d<close){close=d;near=q;}
            }
            Dot_(x0,mid,8,main.M.Off?mark:copper);string label=main.M.Name+", "+Params(main.M.Design.Size);float size=Len(bold,label,14);
            // Narrow rows have no room above the line: the name stands before the circle or after the last relative.
            if(lane>=50)Put(bold,label,Math.Min(x0+14,midX+midW-size),mid-9,14,ink);else Put(bold,label,x0-16-size>=midX?x0-16-size:Math.Max(end,x0)+16,mid+5,14,ink);{float d=pointer.DistanceTo(new(x0,mid));if(d<close){close=d;near=main;}}
        }
        if(gens.Length>fit){string more="Ранние поколения не поместились.";Put(sans,more,midX+midW-Len(sans,more,13),bottom-2,13,dim);}
        if(near is {} n){var m=n.M;hint=$"{m.Name}. {Params(m.Design.Size)} параметров, готова {Dates.Name(m.Made)}. Лучший тест: {Talent.Names[Array.IndexOf(m.Scores,m.Scores.Max())].ToLower()}, {m.Scores.Max():0}. Нажмите, чтобы открыть.";int id=n.Id;hit.Add((new Rect2(pointer-new Vector2(8,8),new(16,16)),()=>ShowModel(id)));}
    }
    void Dot_(float x,float y,float r,Color c){DrawCircle(new(x,y),r+1.6f,panel,true,-1,true);DrawCircle(new(x,y),r,c,true,-1,true);}
}
