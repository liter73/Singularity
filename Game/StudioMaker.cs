using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// The release of a model, step by step: architecture, texts, training, lessons, sale and the start.
// Every setting has a drawing that answers "what if", and whole versions can be compared.
public partial class Main {
    Design plan=Design.Basic();
    int aim,knob=Knobs.Size,gauge=-1,months=3;
    bool[] held=new bool[Knobs.Count];
    readonly List<(string Name,Design Plan)> versions=new();
    Model mentor; // the larger model that teaches the new one
    bool unfold; // settings that wait for a study are shown too
    bool tutor,force; // the choice of a teacher or of the power is open
    int stepMax; // the furthest step the player has reached
    string releaseName="";
    static int StepOf(int k)=>Knobs.All[k].Group switch{2=>1,3=>2,4=>3,_=>0};
    static readonly int[][] StepGroups=[[0,1,5],[2],[3],[4]];
    // What does not let the player go on from a step.
    string StepBlock(int step){
        if(step==1&&Knobs.Sources.All(k=>plan.Set[k]==0))return "Выберите хотя бы один вид текстов";
        if(step is 3 or 4)return "";
        var n=g.Needs(Us,plan,g.Guess(Us),mentor);
        if(step==0)return n.Device>Rules.DeviceRoom(plan.Set[Knobs.Home],g.Month)?"Не помещается в устройство: уменьшите размер или сожмите модель":
            n.Memory>g.TB(Us)+(g.Vacant(Us)+Us.Boost)*g.CloudTB()?"Такую модель не вместит даже всё облако":"";
        if(step==1)return n.Texts>g.Library(Us)?"В мире не хватит текстов: уменьшите размер или объём":"";
        string block=Block();return block=="Дождитесь конца обучения"?"":block;
    }
    // The furthest step that is open now. A mistake on an early step closes the later ones.
    int Reached(){for(int i=0;i<stepMax;i++)if(StepBlock(i)!="")return i;return stepMax;}
    void GoStep(int step){stepMax=Math.Max(stepMax,step);tutor=false;force=step==2;if(step<4)knob=Enumerable.Range(0,Knobs.Count).First(q=>StepOf(q)==step);OpenHall(ReleaseHall,step);}
    void ShowKnob(int k){int step=StepOf(k);stepMax=Math.Max(stepMax,step);OpenHall(ReleaseHall,step);tutor=force=false;knob=k;}
    const int Price=100,Term=101,Danger=102;

    void ResetPlan(){plan=Design.Basic();aim=0;knob=Knobs.Size;gauge=-1;stepMax=0;aimed=false;releaseName="";planPrice=new double[4];planAuto=true;planDeal=Licence.Closed;planBarred=new();saleAt=0;force=false;months=3;held=new bool[Knobs.Count];versions.Clear();memos.Clear();mentor=null;tutor=false;plan=plan.With(Knobs.Size,Math.Max(0,g.LargestSize(Us,plan,months)));}
    // Figures are counted again only when something behind them has changed.
    readonly Dictionary<string,(string Key,object Value)> memos=new();
    A Memo<A>(string slot,string key,Func<A> make){
        if(memos.TryGetValue(slot,out var m)&&m.Key==key)return (A)m.Value;
        var value=make();memos[slot]=(key,value);return value;
    }
    string PlanKey()=>$"{string.Join(",",plan.Set)}|{g.Seed}|{g.Month}|{aim}|{months}|{Us.Known.Sum():F4}|{g.Force(Us):F3}|{g.Vacant(Us):F3}|{Us.Cash/100000}|{Us.Rented}|{string.Concat(held.Select(h=>h?1:0))}|{Us.Learned.Count}|{(mentor==null?-1:Us.Models.IndexOf(mentor)+mentor.Name)}";
    void SetPlan(int k,int level){plan=plan.With(k,Math.Clamp(level,0,Knobs.All[k].Levels.Length-1));note="";}
    void AimAt(int niche){aim=niche;aimed=true;gauge=-1;if(plan.Set[Knobs.Home]!=Market.Niches[niche].Home&&Us.Can(Knobs.Home,Market.Niches[niche].Home))plan=plan.With(Knobs.Home,Market.Niches[niche].Home);GoStep(0);note=$"Цель релиза: «{Market.Niches[niche].Name}».";}
    bool aimed; // the player has chosen the main buyers
    // Buyers with the most money among those the present plan can please.
    int BestAim(){
        var scores=g.Scores(Us,plan,g.Guess(Us),1,null,null);
        return Enumerable.Range(0,Market.Niches.Length).Where(i=>Market.Niches[i].Home==0&&g.Dawn(i)<=g.Month+3&&Lacks(i)==null).MaxBy(i=>g.Size(i,g.Month+9)*Market.Niches[i].Budget*Math.Max(.01,g.Fit(i,scores,g.Month+4)));
    }
    static int[] Wanted(int niche)=>Enumerable.Range(0,Talent.Count).Where(i=>Market.Niches[niche].Needs[i]>0).OrderByDescending(i=>Market.Niches[niche].Needs[i]).ToArray();
    int Gauge()=>gauge<0?Wanted(aim)[0]:gauge;
    double Measure(Design d,double[] bend,int what){
        if(what<Talent.Count)return g.Scores(Us,d,bend,1,null,mentor)[what];
        var n=g.Needs(Us,d,bend,mentor);return what==Price?n.Load/1000*Market.Niches[aim].Usage*g.RentPrice():what==Term?n.Work/Math.Max(1e-9,g.Force(Us)):n.Risk;
    }
    // The study without which nobody can serve a niche.
    Study Lacks(int niche){
        var n=Market.Niches[niche];int gate=Us.Can(Knobs.Home,n.Home)?-1:Science.Gate(Knobs.Home,n.Home);
        if(gate<0)foreach(var (skill,k,level) in Engineer.Abilities)if(n.Needs[skill]>0&&!Us.Can(k,level)&&!Us.Choices(k).Any(v=>Rules.Has(Design.Basic().With(k,v),skill))){gate=Science.Gate(k,level);break;}
        return gate<0?null:Science.Studies[gate];
    }
    static string Reading(int what,double v)=>what==Term&&v is >0 and <.05?"<0,1 мес.":what<Talent.Count?v.ToString("0"):what==Price?v.ToString(v<1?"0.###":"0.##",Ru)+" $":what==Term?(v>99?">99":v.ToString("0.#",Ru))+" мес.":v.ToString("0.#",Ru)+" %";
    static string GaugeName(int what)=>what<Talent.Count?Talent.Names[what]:what==Price?"Цена ответа":what==Term?"Срок":"Риск срыва";
    double Suits(Design d)=>Math.Clamp((Market.Points(Market.Niches[aim],g.Scores(Us,d,g.Guess(Us),1,null,mentor))-g.Floor(aim,g.Month))/Market.Niches[aim].Span,-1,1.5)*
        (d.Set[Knobs.Home]==Market.Niches[aim].Home?1:0);

    // The engineer does one step or everything. Locked settings stay as they are.
    void PickForMe(bool all=true){
        int step=shelf;plan=Engineer.ForNiche(g,Us,plan,aim,months,all?held:held.Select((h,k)=>h||StepOf(k)!=step).ToArray(),mentor);string block=Block();
        note=block is not ("" or "Дождитесь конца обучения")?"Инженер сделал, что мог: "+block+".":all?"Инженер собрал весь релиз. Проверьте его и начинайте обучение.":"Инженер подобрал настройки этого этапа. Закреплённые он не трогал.";
        if(all&&block is "" or "Дождитесь конца обучения"){string kept=note;planAuto=true;stepMax=5;OpenHall(ReleaseHall,5);note=kept;}
    }
    // The one change that would help the chosen buyers most.
    (int Knob,int Level,double Gain) Advice()=>Memo("advice",PlanKey()+shelf,()=>{
        var bend=g.Guess(Us);var n0=g.Needs(Us,plan,bend,mentor);double now=Engineer.Value(g,plan,g.Scores(Us,plan,bend,1,null,mentor),n0,aim);(int,int,double) best=(-1,0,.004);
        for(int k=1;k<Knobs.Count;k++){
            if(held[k]||StepOf(k)!=shelf)continue;
            foreach(int v in Us.Choices(k)){
                if(v==plan.Set[k])continue;var d=plan.With(k,v);if(Knobs.Sources.All(q=>d.Set[q]==0))continue;
                var n=g.Needs(Us,d,bend,mentor);if(!g.Fits(Us,d,n)||n.Work>n0.Work*1.03)continue;
                double gain=Engineer.Value(g,d,g.Scores(Us,d,bend,1,null,mentor),n,aim)-now;if(gain>best.Item3)best=(k,v,gain);
            }
        }
        return best;
    });
    string Block()=>g.TrainBlock(Us,plan,mentor);
    string FreshName(){
        if(releaseName!=""&&Us.Models.All(m=>m.Name!=releaseName))return releaseName;
        string home=Market.Niches[aim].Name.Split(' ')[0];int count=1;while(Us.Models.Any(m=>m.Name==home+"-"+count)||Us.Project?.Name==home+"-"+count)count++;return home+"-"+count;
    }
    void BeginRelease(){
        var m=Planned();if(!g.Start(Us,plan,FreshName(),mentor)){note=Block()+".";return;}
        var p=Us.Project;p.Price=(double[])m.Price.Clone();p.Auto=planAuto;p.Barred=planBarred.ToList();p.Open=planDeal;
        releaseName="";planBarred=new();planDeal=Licence.Closed;versions.Clear();mentor=null;stepMax=0;aimed=false;OpenHall(2,1);note="Обучение началось. Следующий релиз уже можно готовить.";
    }

    // Rows with a bar for every test the model takes. The mark shows the best model of the world.
    void ScoreBars(double[] scores,int y,int step,double[] before=null){
        double most=Math.Max(scores.Max(),Enumerable.Range(0,Talent.Count).Where(i=>scores[i]>0).Select(Best).DefaultIfEmpty(0).Max())*1.06;
        for(int i=0;i<Talent.Count;i++){
            if(scores[i]<=0)continue;
            float left=midX+150,room=midW-300,best=(float)Best(i);Put(sans,Talent.Names[i],midX,y,16,ink);Box(left,y-14,(float)Math.Max(4,room*scores[i]/most),18,copper,copper,5);
            if(best>0)R((float)(left+room*best/most),y-19,2,28,ink);
            string v=scores[i].ToString("0"),gap=best==0?"первая":(scores[i]-best).ToString("+0;−0;0");
            Put(bold,v,midX+midW-100-Len(bold,v,16),y,16,ink);Put(sans,gap,midX+midW-Len(sans,gap,14),y,14,scores[i]>=best?cyan:dim);y+=step;
        }
    }
    // Why a test has this score: the strongest reasons first, everything small is left out.
    void Reasons(List<Part> parts,int skill,int count){
        var rows=parts.Where(p=>p.Skill==skill&&p.Why!="Размер модели").GroupBy(p=>p.Why).Select(q=>(Why:q.Key,Points:q.Sum(p=>p.Points))).Where(q=>Math.Abs(q.Points)>=1).OrderByDescending(q=>Math.Abs(q.Points)).Take(count).ToArray();
        double size=parts.Where(p=>p.Skill==skill&&p.Why=="Размер модели").Sum(p=>p.Points);
        Rows("Из чего сложилось: "+Talent.Names[skill].ToLower(),rows.Select(q=>(q.Why,q.Points.ToString("+0;−0"),(Color?)(q.Points<0?peach:mint))).Prepend(("Размер модели",size.ToString("0"),null)).ToArray());
    }
    string Words(int k)=>Words(plan,k);
    static string Words(Design d,int k)=>Knobs.All[k].Levels[d.Set[k]].Name;
    static string Summary(Design plan,int id){
        string Words(int k)=>Main.Words(plan,k);
        string[] senses=new[]{Knobs.Images,Knobs.Voice,Knobs.Video,Knobs.Act}.Where(k=>plan.Set[k]>0).Select(k=>Knobs.All[k].Name.ToLower()+": "+Words(k).ToLower()).ToArray();
        return id switch{
            0=>$"{Words(0)} параметров, {Words(1)}, внимание: {(Words(2) is "Полное" or "Скользящее окно"?Words(2).ToLower():Words(2))}, {(plan.Set[3]==0?"без экспертов":"эксперты: "+Words(3))}, память {Words(4)}",
            1=>senses.Length==0?"только текст":string.Join(", ",senses),
            2=>string.Join(", ",Knobs.Sources.Where(k=>plan.Share(k)>=.1).OrderByDescending(plan.Share).Select(k=>$"{Knobs.All[k].Name.ToLower()} {plan.Share(k).ToString("P0",Ru)}"))+$", очистка {Words(Knobs.Clean)}",
            3=>$"темп {Words(Knobs.Pace)}, {Words(Knobs.Optimizer)}, {Words(Knobs.Digits)}, копии {Words(Knobs.Backups).ToLower()}",
            4=>$"оценки людей: {Words(Knobs.Raters)}, задачи: {Words(Knobs.Tasks)}, размышления: {Words(Knobs.Thinking)}, осторожность: {Words(Knobs.Care)}",
            _=>$"{Words(Knobs.Squeeze).ToLower()}, работает {Market.Where[plan.Set[Knobs.Home]]}"};
    }

    // What a model is made of, one line for every group of settings.
    int Inside(Design d,int y){for(int i=0;i<Knobs.Groups.Length;i++){Put(bold,Knobs.Groups[i],midX,y,15,ink);y=Para(Summary(d,i),midX+120,y,midW-120,15,dim)+12;}return y;}
    void StudioTeaching(){
        if(Us.Project is not {} p){List("Обучение");Para("Здесь видно, как учится следующая модель.",ListX+18,listY+20,ListW-36,15,dim);Mid("Сейчас ничего не учится","Соберите новый релиз: архитектура, данные, обучение, доводка и продажа.");Live("С чего начать");LiveLink("Новый релиз  ›",()=>OpenHall(ReleaseHall));Foot(Status(),false,("Новый релиз",()=>OpenHall(ReleaseHall),!g.Over));return;}
        double rate=Learning(),left=(p.Need-p.Done)/Math.Max(1e-9,rate);var bend=g.Guess(Us);var need=g.Needs(Us,p.Design,bend);
        List("Идёт обучение");Facts("Модель",("Название",p.Name),("Размер",Params(p.Design.Size)),("Начато",Dates.Name(p.Started)),("Срывов",p.Failures.ToString()),("Риск за месяц",need.Risk.ToString("0.#",Ru)+" %"));
        Para("Пока модель учится, следующую можно готовить в окне «Релиз».",ListX+18,listY+20,ListW-36,15,dim);
        Mid("Учится «"+p.Name+"»",$"Каждый месяц обучение получает {Petas(rate)}"+(Us.Boost>0?$", из них {Petas(Us.Boost)} из облака":"")+$". Осталось {Months(left)}.");
        Ring(midX+midW/2f,Top+320,130,p.Done/p.Need,(p.Done/p.Need).ToString("P0",Ru),"готово");
        Live("Если остановить сейчас");var early=g.Scores(p,bend,p.Done/p.Need);var full=g.Scores(p,bend,1);
        Twin("сейчас","в конце",Enumerable.Range(0,Talent.Count).Where(i=>full[i]>0).Select(i=>(Snip(Talent.Names[i]),early[i].ToString("0"),full[i].ToString("0"),(Color?)null,(Color?)null)).ToArray());
        Say("Недоученная модель слабее, зато мощность освободится раньше.");liveY+=10;
        Choice("Если обучение сорвётся",["К копии","Мягче","Дальше"],Us.Rescue,i=>Us.Rescue=i,!g.Over);
        Say(Us.Rescue switch{0=>$"Обучение вернётся к запасной копии и потеряет {Pct(Rules.Setback(p.Design))} сделанного.",1=>$"Обучение вернётся к копии и потеряет {Pct(Rules.Setback(p.Design))} сделанного, а темп станет ниже: срывов меньше, ждать дольше.",_=>$"Сделанное не пропадёт, но каждая оценка модели упадёт на {World.Scar} очков."});
        if(need.Memory>g.Vacant(Us))Say("Модель не помещается в видеопамять, обучение стоит. Верните серверы или аренду.",peach);
        Foot(Status(),true,Firm("finish","Закончить сейчас",()=>g.Finish(Us),p.Done<p.Need*.2?"рано":""),("Готовить следующий релиз",()=>OpenHall(ReleaseHall),true));
    }
    // The steps on top of the window. A closed step says what comes first.
    void DrawSteps(int y){
        var names=Halls[ReleaseHall].Tabs;int open=Reached(),w=218,x=(int)Frame.Position.X+22;
        for(int i=0;i<names.Length;i++){
            int k=i;bool on=i==shelf,can=i<=open,done=i<open;var box=new Rect2(x,y,w-6,35);bool hover=can&&box.HasPoint(pointer);
            if(on||hover)Box(x,y+1,w-6,33,on?pick:over,on?copper:over,10);
            var tint=on?copper:done?leaf:can?mark:edge;DrawCircle(new(x+21,y+17.5f),11,tint,true,-1,true);
            if(done&&!on){DrawLine(new(x+16,y+18),new(x+20,y+22),white,2.2f,true);DrawLine(new(x+20,y+22),new(x+27,y+13),white,2.2f,true);}
            else{string n=(i+1).ToString();Put(bold,n,x+21-Len(bold,n,14)/2,y+22.5f,14,can?white:dim);}
            Put(on?bold:sans,names[i],x+40,y+23,16,can?ink:faint);if(i<names.Length-1)Put(sans,"›",x+w-20,y+23,16,faint);
            if(can)Link(box,names[i],()=>{if(k!=shelf)GoStep(k);});else Tip(x,y,w-6,35,$"Сначала закончите этап «{names[open]}» и нажмите «Дальше».");x+=w;
        }
    }
    void StudioMaker(){
        shelf=Math.Min(shelf,Reached());
        if(shelf==4){SaleDesk(Planned(),true);return;}
        if(shelf==5){ReleaseCheck();return;}
        MakerList();if(force){MakerPower();return;}
        var knobNow=Knobs.All[knob];int level=plan.Set[knob];var bend=g.Guess(Us);string state=PlanKey();bool open=Us.Choices(knob).Length>1;
        Mid(" ",tutor?"Большая модель показывает маленькой, как отвечать. Ученик перенимает часть её силы и учится в два с половиной раза быстрее.":knobNow.About);
        int room=midW-206;string title=tutor?"Учитель: "+(mentor?.Name??"нет"):knobNow.Name+": "+(knobNow.Levels[level].Name is var word&&char.IsUpper(word[0])&&word.Length>1&&char.IsUpper(word[1])?word:word.ToLower());int size=28;while(size>17&&Len(serif,title,size)>room)size--;
        Put(serif,Cut(serif,title,room,size),midX,Top+45,size,ink);
        var levels=Us.Choices(knob);int at=Array.IndexOf(levels,level);
        if(!tutor){Button("‹",midX+midW-196,Top+20,40,34,()=>SetPlan(knob,levels[at-1]),false,at>0);Button("›",midX+midW-152,Top+20,40,34,()=>SetPlan(knob,levels[at+1]),false,at>=0&&at<levels.Length-1);
        Button(held[knob]?"Закреплено":"Закрепить",midX+midW-106,Top+20,106,34,()=>held[knob]=!held[knob],held[knob]);Tip(midX+midW-106,Top+20,106,34,"Инженер не тронет закреплённое значение, когда будет подбирать остальные.");}
        // What the drawing measures.
        var gauges=Wanted(aim).Take(3).Concat([Price,Term,Danger]).ToArray();if(gauge>=0&&!gauges.Contains(gauge))gauges=gauges.Prepend(gauge).ToArray();
        int x=midX,what=Gauge();foreach(int m in gauges){int w=(int)Len(sans,GaugeName(m),14)+26;if(x+w>midX+midW)break;int k=m;Button(GaugeName(m),x,Top+112,w,30,()=>gauge=k,m==what);x+=w+6;}
        if(tutor)MakerTeacher(what,bend);
        else if(!open){
            var key=Science.Next(knob,Us.Has);Para($"Эту настройку откроет исследование «{key.Name}».",midX,Top+190,midW,17,ink);Button("Открыть исследование  ›",midX,Top+206,240,38,()=>OpenStudy(key.Code));
            int y=Top+286;foreach(var l in knobNow.Levels.Where(l=>l.About!="").Take(5)){Put(bold,l.Name,midX,y,15,ink);y=Para(l.About,midX+170,y,midW-170,15,dim)+10;}
        }else if(knobNow.Smooth)MakerCurve(levels,what,state);else MakerChoice(what,bend);
        MakerVersions(bend,what);MakerLimits(state);MakerResult(bend,state);
        StepFoot();
    }
    void StepFoot(){
        string block=StepBlock(shelf);var names=Halls[ReleaseHall].Tabs;
        Foot(block!=""?block+".":shelf switch{0=>"Архитектура готова. Дальше выберите тексты.",1=>"Тексты выбраны. Дальше дайте релизу мощность.",2=>$"Обучение займёт {Months(g.MonthsFor(Us,plan,mentor))}.",3=>"Доводка настроена. Дальше выберите, как продавать модель.",_=>"Цены можно менять и после выпуска."},block=="",
            ("Дальше: "+names[shelf+1].ToLower()+"  ›",()=>GoStep(shelf+1),block==""&&!g.Over),("Собрать всё за меня",()=>PickForMe(),!g.Over),(shelf<4?"Подобрать этап":null,()=>PickForMe(false),true));
    }
    // Power of this release: a part of the pool, the cloud for the time of the training and how long to wait.
    void MakerPower(){
        double pf=g.Force(Us),rent=g.RentPrice(),limit=g.Vacant(Us)+Us.Boost,wait=g.MonthsFor(Us,plan,mentor);bool busy=Us.Project!=null;
        int y=Mid("Мощность релиза: "+Petas(pf),"Обучение берёт долю общего пула. Если её мало, облако добавит мощность только на время этого обучения.")+4,col=(midW-14)/2;
        void Bar(int x,int at,string title,string value,int max,int now,Action<int> set,bool on,string say,int min=0){
            Box(x,at,col,92,coal,edge,12);Put(bold,title,x+14,at+26,16,on?ink:faint);Put(mono,value,x+col-14-Len(mono,value,17),at+27,17,on?ink:faint);
            if(on)Slider(x+22,at+50,col-44,min,max,1,now,set);else Box(x+22,at+47,col-44,6,edge,edge,3);Put(sans,Cut(sans,say,col-28,13),x+14,at+80,13,dim);
        }
        double part=Us.Plan,left=Math.Max(0,1-part);
        Bar(midX,y,"Доля пула",Pct(part),100,(int)Math.Round(part*100),v=>Us.Plan=v/100d,true,part+Us.Serve>1?$"Клиентам останется {Pct(left)} вместо {Pct(Us.Serve)}.":$"Это {Petas(Us.PF()*part)} из {Petas(Us.PF())}.");
        Bar(midX+col+14,y,"Облако для обучения",Petas(Us.Boost),100,Unscale(Us.Boost,Math.Max(.01,limit)),v=>g.Lend(Us,Scale(v,limit)),!busy&&limit>.05,busy?"Занято нынешним обучением.":Us.Boost>0?$"{Usd(Us.Boost*rent)} в месяц, пока модель учится.":"Не арендуется.");
        Bar(midX,y+104,"Учить не дольше",Count(months,"месяц","месяца","месяцев"),12,months,v=>months=v,true,"По этому сроку считается самая большая модель.",1);
        int bx=midX+col+14,by=y+104;Box(bx,by,col,92,coal,edge,12);Put(bold,"Срок обучения",bx+14,by+26,16,ink);string term=Months(wait);Put(mono,term,bx+col-14-Len(mono,term,17),by+27,17,wait>months?gold:cyan);
        Put(sans,wait>months?"Дольше, чем вы хотели: добавьте мощность.":"Укладывается в выбранный срок.",bx+14,by+54,14,dim);
        if(limit>.05&&!busy&&wait>months&&!double.IsInfinity(wait)){double add=Math.Min(limit,g.Needs(Us,plan,g.Guess(Us),mentor).Work/months*1.02-Us.PF()*part);if(add>0){string text="Добрать в облаке до срока  ›";var link=new Rect2(bx+10,by+62,Len(bold,text,14)+8,24);Put(bold,text,bx+14,by+79,14,link.HasPoint(pointer)?deep:copper);Link(link,text,()=>g.Lend(Us,add));}}
        // The largest model for every term.
        y+=228;Put(bold,"Самая большая модель с этой мощностью",midX,y,16,ink);
        int[] terms=[1,2,3,4,6,9,12];var most=Memo("terms",PlanKey()+Us.Plan,()=>terms.Select(t=>g.LargestSize(Us,plan,t,mentor)).ToArray());
        double Tall(int v)=>v<0?0:v+12;Columns(most.Select(Tall).ToArray(),terms.Select(t=>t+" мес.").ToArray(),y+34,Math.Max(60,Top+518-52-y-34),v=>v<=0?"нет":Params(Knobs.SizeOf((int)v-12)),Math.Max(0,Array.FindLastIndex(terms,t=>t<=months)));
        for(int i=0;i<terms.Length;i++){int k=i;var zone=new Rect2(midX+midW/(float)terms.Length*i,y+10,midW/(float)terms.Length,Top+502-y);if(most[i]>=0)Link(zone,"Размер на "+terms[i]+" мес.",()=>{plan=plan.With(Knobs.Size,most[k]);months=terms[k];note="Размер модели изменён.";});Tip((int)zone.Position.X,(int)zone.Position.Y,(int)zone.Size.X,(int)zone.Size.Y,most[i]<0?"За это время не выучить даже самую маленькую модель.":"Нажмите, чтобы поставить этот размер и срок.");}
        var bend=g.Guess(Us);MakerLimits(PlanKey());MakerResult(bend,PlanKey());StepFoot();
    }
    // The last look before the training.
    void ReleaseCheck(){
        var m=Planned();var need=g.Needs(Us,plan,g.Guess(Us),mentor);double wait=need.Work/Math.Max(1e-9,g.Force(Us));string name=FreshName(),block=Block();
        List("Проверка");string[] says=[$"{Params(plan.Size)}, {Words(Knobs.Home).ToLower()}",InShort(2),Petas(g.Force(Us))+", "+Months(wait),InShort(4),string.Join(", ",Enumerable.Range(0,4).Where(k=>m.Price[k]>0).Select(k=>Tariff(k,m.Price[k])))];
        for(int i=0;i<5;i++){int k=i;Item(Halls[ReleaseHall].Tabs[i],"",says[i],false,()=>GoStep(k),null,true,"Вернуться: "+Halls[ReleaseHall].Tabs[i]);}
        Mid("«"+name+"»","Так будет выглядеть модель. Нажмите на этап слева, если хотите что-то изменить.");Button("Другое название",midX+midW-160,Top+18,160,34,()=>Ask("Как назвать модель?",name,24,"Название увидят покупатели и соперники.",v=>Us.Models.Any(q=>q.Name==v.Trim())?"Такая модель у вас уже есть":v.Trim()==""?"Введите название":"",v=>releaseName=v.Trim()));
        int y=Inside(plan,Top+118)+20;Put(bold,"Ожидаемые оценки",midX,y,17,ink);Put(sans,"черта отмечает лучшую модель в мире",midX+Len(bold,"Ожидаемые оценки",17)+14,y,14,dim);int many=m.Scores.Count(v=>v>0);ScoreBars(m.Scores,y+32,Math.Min(30,(Top+High-20-y-32)/Math.Max(1,many)));
        Live("Что получится");var look=Sales(m,true);
        Rows("Обучение",("Срок",Months(wait),wait>months+1?peach:null),("Мощность",Petas(g.Force(Us)),null),("Облако за всё время",Usd(Us.Boost*g.RentPrice()*Math.Ceiling(Math.Min(99,wait))),null),("Людям и за права",Usd(need.Money),null),("Риск срыва в месяц",need.Risk.ToString("0.#",Ru)+" %",need.Risk>10?peach:null));
        Rows("Продажа через год",("Ниш, где купят",look.Count(l=>l.Later>0).ToString(),null),("Клиентов",Dates.Short(look.Sum(l=>l.Later)),null),("Выручка в месяц",Usd(look.Sum(l=>l.Later*l.Pick.Pay)),mint));
        Say("Прогноз верен, пока соперники не выпустили ничего нового. Когда модель будет готова, вы выберете, выпустить её тихо или громко.");
        Foot(block==""?$"Модель будет готова {Wait(wait)}.":block+".",block=="",("Начать обучение",BeginRelease,block==""&&!g.Over),("Назад",()=>GoStep(4),true));
    }
    void MakerList(){
        Panel(ListX,Top,ListW,High);int x=ListX+14,w=ListW-28,y=Top+12;var n=Market.Niches[aim];
        Box(x,y,w,50,coal,edge,11);Put(sans,"Главные покупатели",x+48,y+20,13,dim);int size=Snug(bold,n.Name,w-92,15);Put(bold,Cut(bold,n.Name,w-92,size),x+48,y+39,size,ink);
        var choice=Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Near(Us,i)).ToArray();int here=Math.Max(0,Array.IndexOf(choice,aim));
        void To(int step){aimed=true;aim=choice[(here+step+choice.Length)%choice.Length];gauge=-1;}
        Button("‹",x+6,y+8,34,34,()=>To(-1));Button("›",x+w-40,y+8,34,34,()=>To(1));Tip(x+46,y,w-92,50,"По ним считаются советы и подбор. Продаваться модель будет везде, где подходит. "+n.Buyers+". Важно: "+string.Join(", ",Wanted(aim).Select(i=>Talent.Names[i].ToLower()))+".");
        y+=58;
        // Settings without a choice wait below in one line.
        bool Shut(int q)=>Us.Choices(q).Length<2;var step=Enumerable.Range(0,Knobs.Count).Where(q=>StepOf(q)==shelf).ToArray();var closed=step.Where(Shut).ToArray();
        var groups=StepGroups[shelf].Where(i=>unfold||step.Any(q=>Knobs.All[q].Group==i&&!Shut(q))).ToArray();int rows=unfold?step.Length+1:step.Length-closed.Length,line=rows>10?28:33;
        void Row(string name,string value,bool open,bool mine,bool locked,string tip,Action act){
            var row=new Rect2(x,y,w,line-2);bool lit=row.HasPoint(pointer);if(mine||lit)Box(x,y,w,line-2,mine?pick:over,mine?copper:over,8);
            float wide=Math.Min(Len(bold,value,14),134),at=y+line/2f+4;var face=open?bold:sans;
            Put(sans,Cut(sans,name,w-34-wide,14),x+10,at,14,open?ink:faint);Put(face,Cut(face,value,134,14),x+w-10-wide,at,14,open?locked?copper:ink:faint);
            Link(row,name,act);if(!mine)Tip(x,y,w,line-2,tip);y+=line;
        }
        if(shelf==2){Row("Мощность релиза",Petas(g.Force(Us)),true,force,false,"Доля пула и облако для этого обучения.",()=>{force=true;tutor=false;});
            if(Us.Has("distil")&&Teachers().Length>0)Row("Учитель",mentor?.Name??"нет",true,tutor,false,"Большая модель может учить маленькую. Ученик сильнее и учится быстрее.",()=>{tutor=true;force=false;});y+=8;}
        foreach(int i in groups){
            if(groups.Length>1){Put(bold,i==1?"Умения":Knobs.Groups[i],x+10,y+16,13,copper);y+=24;}
            foreach(int q in Enumerable.Range(0,Knobs.Count).Where(q=>Knobs.All[q].Group==i&&(unfold||!Shut(q)))){
                int z=q;bool open=!Shut(q);Row(Knobs.All[q].Name,open?Words(q):"закрыто",open,q==knob&&!tutor&&!force,held[q],Knobs.All[q].About,()=>{knob=z;tutor=force=false;});
            }
        }
        if(closed.Length>0){
            y+=6;var row=new Rect2(x,y,w,30);bool lit=row.HasPoint(pointer);Box(x,y,w,30,lit?over:coal,lit?copper:edge,8);
            Put(bold,"Откроется с наукой",x+10,y+20,14,lit?ink:dim);string much=(unfold?"скрыть ":"ещё ")+(unfold?"":closed.Length.ToString());Put(sans,much,x+w-10-Len(sans,much,14),y+20,14,dim);Link(row,"Откроется с наукой",()=>unfold=!unfold);y+=38;
            if(!unfold&&shelf!=1)y=Para(string.Join(", ",closed.Select((q,i)=>i==0?Knobs.All[q].Name:Knobs.All[q].Name.ToLower()))+".",x+10,y+12,w-20,14,dim);
        }
        if(shelf==1){y+=12;Put(bold,"Состав текстов",x+10,y+14,14,ink);y+=26;foreach(int q in Knobs.Sources.Where(q=>plan.Share(q)>0).OrderByDescending(plan.Share)){string v=Pct(plan.Share(q));Put(sans,Knobs.All[q].Name,x+10,y+13,13,dim);Put(bold,v,x+w-10-Len(bold,v,13),y+13,13,ink);Box(x+10,y+19,w-20,6,track,track,3);Box(x+10,y+19,(float)Math.Max(6,(w-20)*plan.Share(q)),6,copper,copper,3);y+=33;}}
    }
    void MentorAt(Model m){mentor=m;if(m!=null)plan=plan.With(Knobs.Size,Math.Min(plan.Set[Knobs.Size],Math.Max(0,g.LargestSize(Us,plan,months,m))));note="";}
    // A larger model as a teacher: what every one of them would give.
    // Models of the studio and the free models of the world that are larger than any of them.
    Model[] Teachers(){var own=Us.Models.Where(m=>m.Design.Size>1&&g.Teaches(Us,m)).ToArray();double top=own.Select(m=>m.Scores.Max()).DefaultIfEmpty(0).Max();return own.Concat(g.Library().Where(x=>x.Studio!=Us&&x.Model.Open==Licence.Free&&x.Model.Design.Size>1).Select(x=>x.Model).Where(m=>m.Scores.Max()>top).OrderByDescending(m=>m.Scores.Max()).Take(2)).Distinct().ToArray();}
    void MakerTeacher(int what,double[] bend){
        int y=Top+152;double now=Measure(plan,bend,what);var kept=mentor;
        foreach(var m in Teachers().OrderByDescending(m=>m.Made).Take(4).OrderByDescending(m=>m.Design.Size).Prepend(null)){
            var one=m;bool on=m==kept;mentor=m;var d=m==null?plan:plan.With(Knobs.Size,Math.Min(plan.Set[Knobs.Size],World.Below(m)));double v=Measure(d,bend,what);mentor=kept;
            var box=new Rect2(midX,y,midW,41);bool hover=box.HasPoint(pointer);Box(midX,y,midW,41,on?pick:hover?over:panel,on||hover?copper:edge,10);
            Put(bold,m?.Name??"Без учителя",midX+14,y+18,15,ink);Put(sans,m==null?"Модель учится только на текстах.":$"{Params(m.Design.Size)}. Ученик может быть не больше {Params(Knobs.SizeOf(World.Below(m)))}.",midX+14,y+35,13,dim);
            string s=Reading(what,v);Put(bold,s,midX+midW-14-Len(bold,s,16),y+(on?26:18),16,ink);
            if(!on){string gap=what<Talent.Count?(v-now).ToString("+0;−0;0"):now<=0?"":(v/now-1).ToString("+0 %;−0 %;0 %",Ru);Put(sans,gap,midX+midW-14-Len(sans,gap,13),y+35,13,Math.Abs(v-now)<1e-9?dim:v>now==what<Talent.Count?cyan:gold);}
            Link(box,"Учитель: "+(m?.Name??"нет"),()=>MentorAt(one));y+=47;
        }
    }
    string InShort(int id)=>id switch{0=>Words(0),1=>new[]{6,7,8,9}.Count(k=>plan.Set[k]>0) is var c&&c==0?"только текст":Count(c,"умение","умения","умений"),2=>Knobs.All[Knobs.Sources.MaxBy(plan.Share)].Name.ToLower(),
        3=>Words(Knobs.Optimizer)+", "+Words(Knobs.Digits),4=>plan.Set[Knobs.Raters]+plan.Set[Knobs.Tasks]+plan.Set[Knobs.Thinking]==0?"нет":"люди "+plan.Set[Knobs.Raters]+", задачи "+plan.Set[Knobs.Tasks],_=>Words(Knobs.Home).ToLower()};

    // The figure at every level of a setting. The band shows where the truth can be until the studio measures it.
    void MakerCurve(int[] levels,int what,string state){
        int y=Top+158,h=150;float left=midX+44,wide=midW-54;
        var shown=levels.Length>70?levels.Where(i=>i%4==0||i==levels[^1]).ToArray():levels;
        var line=Memo("curve",state+"|"+knob+"|"+what,()=>{
            var bend=g.Guess(Us);var (low,high)=g.Doubt(Us,knob);
            return shown.Select(v=>{
                var d=plan.With(knob,v);double mid=Measure(d,bend,what),min=mid,max=mid;
                for(int i=0;i<=4;i++){var b=(double[])bend.Clone();b[knob]=low+(high-low)*i/4;double m=Measure(d,b,what);min=Math.Min(min,m);max=Math.Max(max,m);}
                return (Low:min,Mid:mid,High:max);
            }).ToArray();
        });
        double top=line.Max(p=>p.High),bottom=line.Min(p=>p.Low);if(what>=Talent.Count)top=Math.Min(top,Math.Max(line[Nearest(shown,plan.Set[knob])].Mid*6,line.Min(p=>p.Mid)*8));
        double pad=Math.Max((top-bottom)*.08,what<Talent.Count?4:top*.05+1e-6);top+=pad;bottom=Math.Max(0,bottom-pad);
        float X(int i)=>left+(shown.Length==1?0:wide*i/(shown.Length-1));
        float Y(double v)=>(float)(y+h-h*Math.Clamp((v-bottom)/(top-bottom),0,1));
        for(int i=0;i<=3;i++){double v=bottom+(top-bottom)*i/3;R(left,Y(v),wide,1,rule);string s=what<Talent.Count?v.ToString("0"):what==Price?v.ToString("0.##",Ru):v.ToString("0.#",Ru);Put(sans,s,left-8-Len(sans,s,13),Y(v)+4,13,dim);}
        var fog=new Color(wheat,.38f);
        for(int i=0;i+1<shown.Length;i++){
            Vector2 a=new(X(i),Y(line[i].High)),b=new(X(i+1),Y(line[i+1].High)),c=new(X(i+1),Y(line[i+1].Low)),e=new(X(i),Y(line[i].Low));
            if(e.Y-a.Y>.6f&&c.Y-b.Y>.6f)DrawColoredPolygon([a,b,c,e],fog);else if(e.Y-a.Y>.6f)DrawColoredPolygon([a,b,e],fog);else if(c.Y-b.Y>.6f)DrawColoredPolygon([a,b,c],fog);
        }
        for(int i=0;i+1<shown.Length;i++)DrawLine(new(X(i),Y(line[i].Mid)),new(X(i+1),Y(line[i+1].Mid)),copper,3,true);
        int here=Nearest(shown,plan.Set[knob]),peak=Enumerable.Range(0,shown.Length).MaxBy(i=>line[i].Mid);
        if(what<Talent.Count&&peak!=here){for(float q=Y(line[peak].Mid)+8;q<y+h;q+=8)R(X(peak),q,2,4,cyan);DrawCircle(new(X(peak),Y(line[peak].Mid)),6,panel,true,-1,true);DrawArc(new(X(peak),Y(line[peak].Mid)),6,0,Mathf.Tau,24,cyan,3,true);}
        R(X(here)-1,Y(line[here].Mid),2,y+h-Y(line[here].Mid),ink);DrawCircle(new(X(here),Y(line[here].Mid)),8,panel,true,-1,true);DrawCircle(new(X(here),Y(line[here].Mid)),6,copper,true,-1,true);
        if(line.Max(p=>p.High)-line.Min(p=>p.Low)<(what<Talent.Count?.5:1e-6)){string none=$"На показатель «{GaugeName(what)}» это решение не влияет.";Put(sans,none,left+(wide-Len(sans,none,15))/2,y+30,15,dim);}
        // Names under the axis, as many as fit.
        float free=-999;for(int i=0;i<shown.Length;i++){string s=Knobs.All[knob].Levels[shown[i]].Name.Replace(" слоёв","").Replace(" слоя","").Replace(" нормы","").Replace(" слов","").Replace(" группы","").Replace(" групп","");float w=Len(sans,s,13),px=Math.Clamp(X(i)-w/2,midX,midX+midW-w);if(px<free||shown.Length>70&&i%10!=0)continue;Put(i==here?bold:sans,s,px,y+h+19,13,i==here?ink:dim);free=px+w+10;}
        float cell=wide/Math.Max(1,shown.Length-1);
        for(int i=0;i<shown.Length;i++){
            int v=shown[i],k=i;var zone=new Rect2(X(i)-cell/2,y-6,cell,h+30);Link(zone,Knobs.All[knob].Name+" → "+Knobs.All[knob].Levels[v].Name,()=>SetPlan(knob,v));
            if(zone.HasPoint(pointer)&&k!=here){DrawCircle(new(X(i),Y(line[i].Mid)),5,sand,true,-1,true);hint=$"{Knobs.All[knob].Levels[v].Name}. {GaugeName(what)}: {Reading(what,line[i].Mid)}{(what<Talent.Count?$", сейчас {Reading(what,line[here].Mid)}":"")}. Нажмите, чтобы поставить.";}
        }
        // How well the peak is known.
        int ny=y+h+36;string say=knob==Knobs.Size?"Щёлкните по графику, чтобы поставить размер.":what>=Talent.Count?"Щёлкните по графику, чтобы поставить значение.":Us.Known[knob]>.95?"Вершина измерена точно.":$"Жёлтая полоса: где может быть правда. Изучено {Us.Known[knob].ToString("P0",Ru)}.";
        Put(sans,Cut(sans,say,midW-220,14),midX,ny+20,14,dim);
        if(Science.Next(knob,Us.Has) is {} next){string more=$"Дальше: «{next.Name}»  ›";var link=new Rect2(midX-4,ny+24,Len(bold,more,14)+8,22);Put(bold,more,midX,ny+40,14,link.HasPoint(pointer)?deep:copper);Link(link,"Дальше по настройке",()=>OpenStudy(next.Code));}
        if(knob!=Knobs.Size){
            string block=g.TrialBlock(Us,knob);double wait=g.TrialWork(Us,plan)/Math.Max(1e-9,Us.PF()*Us.Trials());bool running=Us.Trial.Any(t=>t.Knob==knob);
            Button(running?"Опыт идёт":"Пробный запуск",midX+midW-190,ny,190,32,()=>{if(g.Try(Us,plan,knob))note="Опыт начался. Он закончится "+Wait(wait)+".";},false,block==""&&!g.Over);
            Tip(midX+midW-190,ny,190,32,block!=""?block+".":$"Маленькая копия модели измерит, где вершина. Опыт закончится {Wait(wait)} и возьмёт мощность из доли опытов.");
        }
    }
    static int Nearest(int[] levels,int v)=>Enumerable.Range(0,levels.Length).MinBy(i=>Math.Abs(levels[i]-v));
    // Technologies side by side with the figure that each of them gives.
    void MakerChoice(int what,double[] bend){
        var all=Knobs.All[knob].Levels;int y=Top+152,step=all.Length>4?45:52;double now=Measure(plan,bend,what);
        for(int i=0;i<all.Length;i++){
            int k=i;var l=all[i];bool known=Us.Can(knob,i),on=plan.Set[knob]==i;var box=new Rect2(midX,y,midW,step-6);bool hover=known&&box.HasPoint(pointer);
            Box(midX,y,midW,step-6,on?pick:hover?over:panel,on||hover?copper:edge,10);
            Put(bold,char.ToUpper(l.Name[0])+l.Name[1..],midX+14,y+(l.About==""?step/2:step/2-6),15,known?ink:faint);if(l.About!="")Put(sans,Cut(sans,l.About,midW-170,13),midX+14,y+step-14,13,known?dim:faint);
            if(!known){string code=Science.Studies[Science.Gate(knob,i)].Code;Put(bold,"исследовать  ›",midX+midW-14-Len(bold,"исследовать  ›",14),y+26,14,box.HasPoint(pointer)?copper:dim);Link(box,l.Name,()=>OpenStudy(code));Tip(midX,y,midW,step-6,$"Откроет исследование «{Science.Get(code).Name}».");}
            else{
                double v=on?now:Measure(plan.With(knob,i),bend,what);string s=Reading(what,v);Put(bold,s,midX+midW-14-Len(bold,s,16),y+(on?step/2:step/2-5),16,ink);
                if(!on){double gap=v-now;string d=what<Talent.Count?gap.ToString("+0;−0;0"):now<=0?"":(v/now-1).ToString("+0 %;−0 %;0 %",Ru);Put(sans,d,midX+midW-14-Len(sans,d,13),y+step-13,13,Math.Abs(gap)<1e-9?dim:gap>0==what<Talent.Count?cyan:gold);}
                Link(box,l.Name,()=>SetPlan(knob,k));if(Len(sans,l.About,13)>midW-170)Tip(midX,y,midW,step-6,l.About);
            }
            y+=step;
        }
    }
    void MakerVersions(double[] bend,int what){
        int y=Top+408;var skills=Wanted(aim).Take(2).ToList();if(what<Talent.Count&&!skills.Contains(what))skills[^1]=what;
        int[] cols=[..skills,Price,Term,Danger];int first=midW-cols.Length*88;
        Put(sans,"Варианты",midX,y,14,dim);int aside=midX+(int)Len(sans,"Варианты",14)+10;if(versions.All(v=>!v.Plan.Same(plan))){var keep=new Rect2(aside-4,y-17,Len(bold,"запомнить",14)+8,24);Put(bold,"запомнить",aside,y,14,keep.HasPoint(pointer)?deep:copper);Link(keep,"Запомнить вариант",()=>{if(versions.Count>=3)versions.RemoveAt(0);char letter="БВГДЕЖЗИК".First(c=>versions.All(v=>v.Name!=c.ToString()));versions.Add((letter.ToString(),plan));});}for(int i=0;i<cols.Length;i++){string s=Cut(sans,GaugeName(cols[i]),80,13);Put(sans,s,midX+first+(i+1)*88-Len(sans,s,13),y,13,dim);}
        R(midX,y+7,midW,1,edge);y+=26;var now=cols.Select(c=>Measure(plan,bend,c)).ToArray();
        void Line(string name,Design d,bool mine,Action act){
            if(mine)Box(midX-8,y-17,midW+16,24,pick,pick,7);Put(bold,name,midX,y,14,ink);
            if(!mine){string gap=Differs(d);Put(sans,Cut(sans,gap,first-40,13),midX+20,y,13,dim);Tip(midX,y-17,first-10,24,"Отличия: "+gap+". Нажмите, чтобы вернуться к этому варианту.");}
            for(int i=0;i<cols.Length;i++){double v=mine?now[i]:Measure(d,bend,cols[i]);string s=Reading(cols[i],v);bool better=cols[i]<Talent.Count?v>now[i]+.5:v<now[i]*.99,worse=cols[i]<Talent.Count?v<now[i]-.5:v>now[i]*1.01;Put(bold,s,midX+first+(i+1)*88-Len(bold,s,14),y,14,mine?ink:better?cyan:worse?gold:ink);}
            if(!mine)Link(new Rect2(midX-8,y-17,midW+16,24),"Вариант "+name,act);y+=25;
        }
        Line("Сейчас",plan,true,null);
        foreach(var v in versions.ToArray())Line(v.Name,v.Plan,false,()=>plan=v.Plan);
        if(versions.Count==0)Put(sans,"Запомните вариант, поменяйте что-нибудь и сравните.",midX,y,14,dim);
    }
    static string Snip(string s)=>s.Length>9?s[..7]+".":s;
    string Differs(Design d){
        var list=Enumerable.Range(0,Knobs.Count).Where(k=>d.Set[k]!=plan.Set[k]).ToArray();
        return list.Length==0?"такой же":string.Join(", ",list.Take(3).Select(k=>$"{Knobs.All[k].Name.ToLower()} {Knobs.All[k].Levels[d.Set[k]].Name}"))+(list.Length>3?$" и ещё {list.Length-3}":"");
    }
    void MakerLimits(string state){
        var l=Memo("limits",state,()=>g.Limits(Us,plan,months,mentor));int free=Math.Min(Math.Min(l.Memory,l.Time),Math.Min(l.Texts,l.Device)),most=Math.Min(free,World.Below(mentor)),now=plan.Set[Knobs.Size],y=Top+518;
        string why=mentor!=null&&World.Below(mentor)<free?"ученик меньше учителя":most==l.Device&&l.Device<Knobs.SizeSteps?"не помещается в устройство":most==l.Memory?"мало видеопамяти":most==l.Time?"мало мощности для обучения":"в мире мало текстов";
        R(midX,y,midW,1,edge);string head=most<0?"Такую модель сейчас не обучить":"Самая большая модель сейчас: "+Params(Knobs.SizeOf(most));bool grow=most>=0&&most!=now;var tap=new Rect2(midX-4,y+7,Len(bold,head,15)+8,22);Put(bold,head,midX,y+22,15,grow?tap.HasPoint(pointer)?deep:copper:ink);if(grow){Link(tap,"Самый большой размер",()=>SetPlan(Knobs.Size,most));Tip(midX-4,y+7,(int)tap.Size.X,22,"Нажмите, чтобы поставить этот размер.");}string bar=Cut(sans,"Мешает: "+why,midW-Len(bold,head,15)-16,14);Put(sans,bar,midX+midW-Len(sans,bar,14),y+22,14,dim);
        var rows=new List<(string,int,string,Action)>{("Помещается",l.Memory,"Видеопамяти у релиза: "+Dates.Short(g.Vacant(Us))+" ТБ. Облако на этапе «Обучение» добавит ещё.",()=>GoStep(2)),
            ($"Выучится за {months} мес.",l.Time,"Нажмите, чтобы прибавить месяц. После двенадцати счёт начнётся сначала.",()=>months=months%12+1),("Хватит текстов",l.Texts,"Очистка, повторное чтение и искусственные тексты двигают этот предел.",()=>ShowKnob(Knobs.Volume))};
        if(plan.Set[Knobs.Home]>0)rows.Add(("Влезет в устройство",l.Device,"Помогает сжатие. Устройства с каждым годом становятся больше.",()=>ShowKnob(Knobs.Squeeze)));
        float w=(midW-14f*(rows.Count-1))/rows.Count,x=midX;
        foreach(var (name,limit,tip,act) in rows){
            string v=limit<0?"нет":limit>=Knobs.SizeSteps?"любая":Params(Knobs.SizeOf(limit));bool bad=now>limit;
            Put(sans,Cut(sans,name,w-Len(bold,v,13)-6,13),x,y+42,13,dim);Put(bold,v,x+w-Len(bold,v,13),y+42,13,bad?gold:ink);
            Box(x,y+49,w,8,track,track,4);double part=Math.Clamp((now+1d)/(limit+1d),0,1);if(limit>=0)Box(x,y+49,(float)Math.Max(8,w*part),8,bad?gold:leaf,bad?gold:leaf,4);
            Link(new Rect2(x,y+28,w,34),name,act);Tip((int)x,y+28,(int)w,34,tip);x+=w+14;
        }
    }
    void MakerResult(double[] bend,string state){
        var (score,parts)=Memo("result",state,()=>{var list=new List<Part>();return (g.Scores(Us,plan,bend,1,list,mentor),list);});
        Live(Params(plan.Size));double fit=Suits(plan);bool home=plan.Set[Knobs.Home]==Market.Niches[aim].Home;
        int x=LiveX+18,w=LiveW-36,what=Gauge();string f=home?Math.Max(0,fit).ToString("P0",Ru):"не то место";
        Put(sans,"Подходит нише",x,liveY+8,15,dim);Put(mono,f,x+w-Len(mono,f,17),liveY+9,17,fit<=0||!home?peach:mint);Tip(x,liveY-10,w,26,home?"Сколько пользы видит покупатель. При нуле модель не купят, 100 % хватает для всего, что ему нужно.":"Эта ниша ждёт модель, которая работает "+Market.Where[Market.Niches[aim].Home]+".");
        var look=Sales(Planned(),true);string where=$"{look.Count} из {Enumerable.Range(0,Market.Niches.Length).Count(i=>g.Dawn(i)<=g.Month)}";liveY+=24;Put(sans,"Подойдёт нишам",x,liveY+8,15,dim);Put(mono,where,x+w-Len(mono,where,17),liveY+9,17,look.Count==0?peach:ink);Tip(x,liveY-10,w,26,look.Count==0?"Пока модель слаба для всех покупателей.":"Здесь модель начнёт продаваться сама: "+string.Join(", ",look.Take(8).Select(l=>Market.Niches[l.Niche].Name))+".");
        liveY+=22;double most=score.Max()*1.05;int seen=score.Count(v=>v>0);int step=seen>8?22:25;
        for(int i=0;i<Talent.Count;i++){
            bool wanted=Market.Niches[aim].Needs[i]>0;if(score[i]<=0&&!wanted)continue;
            int k=i;var row=new Rect2(x-6,liveY,w+12,step);bool on=i==what;if(on||row.HasPoint(pointer))Box(x-6,liveY,w+12,step,on?pick:over,on?pick:over,6);
            Put(wanted?bold:sans,Talent.Names[i],x,liveY+17,14,wanted?ink:dim);
            Box(x+108,liveY+step/2-3,w-154,7,track,track,3);if(score[i]>0){var c=wanted?mint:mark;Box(x+108,liveY+step/2-3,(float)Math.Max(6,(w-154)*score[i]/most),7,c,c,3);}
            string v=score[i]<=0?"нет":score[i].ToString("0");Put(mono,v,x+w-Len(mono,v,14),liveY+17,14,score[i]<=0?peach:wanted?mint:ink);Link(row,"Оценка: "+Talent.Names[i],()=>gauge=k);liveY+=step;
        }
        liveY+=8;int about=what<Talent.Count&&score[what]>0?what:Array.IndexOf(score,score.Max());
        Reasons(parts,about,Math.Clamp((Top+High-14-liveY-94-53)/29-1,1,5));
        var (k0,level,gain)=Advice();int left=Top+High-14-liveY;
        if(left<90)return;
        string text=k0<0?"Заметных улучшений не видно. Уточните вершины пробными запусками.":$"{Knobs.All[k0].Name}: поставьте «{Knobs.All[k0].Levels[level].Name}». Польза для ниши {gain.ToString("+0.0 %",Ru)}.";
        const int high=92;var area=new Rect2(x,liveY,w,high);bool hot=k0>=0&&area.HasPoint(pointer);Box(x,liveY,w,high,hot?pick:coal,glow,11);
        Put(bold,"Совет инженера",x+12,liveY+21,14,glow);int end=Para(text,x+12,liveY+41,w-24,14,ink);
        if(k0>=0){Link(area,"Совет инженера",()=>{tutor=force=false;knob=k0;SetPlan(k0,level);});if(hot)hint="Нажмите, чтобы принять совет.";}
    }
    void PreviewPlan(string[] args){
        foreach(var a in args){
            if(a.StartsWith("aim"))aim=int.Parse(a[3..]);
            if(a.StartsWith("knob"))ShowKnob(int.Parse(a[4..]));
            if(a.StartsWith("gauge"))gauge=int.Parse(a[5..]);
        }
        if(args.Contains("tuned")){plan=Engineer.ForNiche(g,Us,plan,aim,months,held,mentor);stepMax=5;}foreach(var a in args)if(a.StartsWith("step"))GoStep(a[4]-'0');
        if(args.Contains("kept")){versions.Add(("Б",plan.With(Knobs.Depth,Math.Max(0,plan.Set[Knobs.Depth]-3))));versions.Add(("В",plan.With(Knobs.Clean,1).With(Knobs.Care,8)));}
    }
}
