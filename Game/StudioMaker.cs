using Godot;
using Singularity.Next;
using Talent=Singularity.Next.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// The maker of models: 31 settings, a drawing that answers "what if" and rows of versions to compare.
public partial class Main {
    Design plan=Design.Basic();
    int aim,group,knob=Knobs.Depth,gauge=-1,months=3;
    bool[] held=new bool[Knobs.Count];
    readonly List<(string Name,Design Plan)> versions=new();
    Model mentor; // the larger model that teaches the new one
    bool tutor; // the choice of a teacher is open
    const int Price=100,Term=101,Danger=102;

    void ResetPlan(){plan=Design.Basic();aim=0;group=0;knob=Knobs.Depth;gauge=-1;months=3;held=new bool[Knobs.Count];versions.Clear();memos.Clear();mentor=null;tutor=false;plan=plan.With(Knobs.Size,Math.Max(0,g.LargestSize(Us,plan,months)));}
    // Figures are counted again only when something behind them has changed.
    readonly Dictionary<string,(string Key,object Value)> memos=new();
    A Memo<A>(string slot,string key,Func<A> make){
        if(memos.TryGetValue(slot,out var m)&&m.Key==key)return (A)m.Value;
        var value=make();memos[slot]=(key,value);return value;
    }
    string PlanKey()=>$"{string.Join(",",plan.Set)}|{g.Seed}|{g.Month}|{aim}|{months}|{Us.Known.Sum():F4}|{Us.PF()*Us.Train:F3}|{g.TB(Us):F3}|{Us.Cash/100000}|{Us.Rented}|{string.Concat(held.Select(h=>h?1:0))}|{Us.Learned.Count}|{(mentor==null?-1:Us.Models.IndexOf(mentor)+mentor.Name)}";
    void SetPlan(int k,int level){plan=plan.With(k,Math.Clamp(level,0,Knobs.All[k].Levels.Length-1));note="";}
    void AimAt(int niche){aim=niche;gauge=-1;OpenHall(2,1);}
    static int[] Wanted(int niche)=>Enumerable.Range(0,Talent.Count).Where(i=>Market.Niches[niche].Needs[i]>0).OrderByDescending(i=>Market.Niches[niche].Needs[i]).ToArray();
    int Gauge()=>gauge<0?Wanted(aim)[0]:gauge;
    double Measure(Design d,double[] bend,int what){
        if(what<Talent.Count)return g.Scores(Us,d,bend,1,null,mentor)[what];
        var n=g.Needs(Us,d,bend,mentor);return what==Price?n.Load/1000*Market.Niches[aim].Usage*g.RentPrice():what==Term?n.Work/Math.Max(1e-9,Us.PF()*Us.Train):n.Risk;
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

    void PickForMe(){
        plan=Engineer.ForNiche(g,Us,plan,aim,months,held,mentor);
        note=g.TrainBlock(Us,plan,mentor) is "" or "Дождитесь конца обучения"?"Инженер подобрал настройки. Закреплённые значения он не трогал.":"Инженер сделал, что мог: "+g.TrainBlock(Us,plan,mentor)+".";
    }
    // The one change that would help the chosen buyers most.
    (int Knob,int Level,double Gain) Advice()=>Memo("advice",PlanKey(),()=>{
        var bend=g.Guess(Us);var n0=g.Needs(Us,plan,bend,mentor);double now=Engineer.Value(g,plan,g.Scores(Us,plan,bend,1,null,mentor),n0,aim);(int,int,double) best=(-1,0,.004);
        for(int k=1;k<Knobs.Count;k++){
            if(held[k])continue;
            foreach(int v in Us.Choices(k)){
                if(v==plan.Set[k])continue;var d=plan.With(k,v);if(Knobs.Sources.All(q=>d.Set[q]==0))continue;
                var n=g.Needs(Us,d,bend,mentor);if(!g.Fits(Us,d,n)||n.Work>n0.Work*1.03)continue;
                double gain=Engineer.Value(g,d,g.Scores(Us,d,bend,1,null,mentor),n,aim)-now;if(gain>best.Item3)best=(k,v,gain);
            }
        }
        return best;
    });
    string Block()=>g.TrainBlock(Us,plan,mentor);
    void Launch(){
        var home=Market.Niches[aim].Name.Split(' ')[0];int count=Us.Models.Count(m=>m.Name.StartsWith(home+"-"))+1;
        if(g.Start(Us,plan,home+"-"+count,mentor))note="Обучение началось.";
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
    void StudioTeaching(Project p){
        double rate=Us.PF()*Us.Train,left=(p.Need-p.Done)/Math.Max(1e-9,rate);var bend=g.Guess(Us);var need=g.Needs(Us,p.Design,bend);
        List("Идёт обучение");Facts("Модель",("Название",p.Name),("Размер",Params(p.Design.Size)),("Начато",Dates.Name(p.Started)),("Срывов",p.Failures.ToString()),("Риск за месяц",need.Risk.ToString("0.#",Ru)+" %"));
        Para("Пока модель учится, следующую можно готовить в конструкторе.",ListX+18,listY+20,ListW-36,15,dim);
        Mid("Учится «"+p.Name+"»",$"Каждый месяц обучение получает {Petas(rate)}. Осталось {Months(left)}.");
        Ring(midX+midW/2f,Top+320,130,p.Done/p.Need,(p.Done/p.Need).ToString("P0",Ru),"готово");
        Live("Если остановить сейчас");var early=g.Scores(p,bend,p.Done/p.Need);var full=g.Scores(p,bend,1);
        Twin("сейчас","в конце",Enumerable.Range(0,Talent.Count).Where(i=>full[i]>0).Select(i=>(Snip(Talent.Names[i]),early[i].ToString("0"),full[i].ToString("0"),(Color?)null,(Color?)null)).ToArray());
        Say("Недоученная модель слабее, зато мощность освободится раньше.");liveY+=10;
        Choice("Если обучение сорвётся",["К копии","Мягче","Дальше"],Us.Rescue,i=>Us.Rescue=i,!g.Over);
        Say(Us.Rescue switch{0=>$"Обучение вернётся к запасной копии и потеряет {Pct(Rules.Setback(p.Design))} сделанного.",1=>$"Обучение вернётся к копии и потеряет {Pct(Rules.Setback(p.Design))} сделанного, а темп станет ниже: срывов меньше, ждать дольше.",_=>$"Сделанное не пропадёт, но каждая оценка модели упадёт на {World.Scar} очков."});
        if(need.Memory>g.TB(Us))Say("Модель не помещается в видеопамять, обучение стоит. Верните серверы или аренду.",peach);
        Foot(Status(),true,Firm("finish","Остановить и выпустить",()=>g.Finish(Us),p.Done<p.Need*.2?"рано":""),("Открыть конструктор",()=>OpenHall(2,2),true));
    }
    // Two answers are enough here: who will buy and how long to wait. The engineer does the rest.
    void StudioQuick(){
        if(Us.Project is {} p){StudioTeaching(p);return;}
        List("Для кого модель");
        var open=Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Near(Us,i)).ToArray();
        int first=Turn(open.Length,10,ListX+16,Top+High-50);
        foreach(int i in open.Skip(first).Take(10))Slim(Market.Niches[i].Name,Lacks(i)!=null?"закрыто":g.Dawn(i)>g.Month?"скоро":Us.Offers.Any(o=>o.Niche==i)?"продаёте":"",i==aim,()=>{aim=i;gauge=-1;confirm="";},dim,Market.Niches[i].Buyers);
        var n=Market.Niches[aim];
        // Small models for devices learn from the largest model of the studio.
        mentor=n.Home>0&&Us.Has("distil")?Us.Models.Where(m=>m.Home==0&&m.Design.Size>20).MaxBy(m=>m.Design.Size):null;
        var best=Memo("quick",$"{g.Seed}|{g.Month}|{aim}|{months}|{Us.PF()*Us.Train:F3}|{g.TB(Us):F3}|{Us.Cash/100000}|{Us.Learned.Count}|{Us.Models.Count}",()=>Engineer.ForNiche(g,Us,Design.Basic(),aim,months,null,mentor));
        plan=best;var bend=g.Guess(Us);var score=g.Scores(Us,plan,bend,1,null,mentor);var need=g.Needs(Us,plan,bend,mentor);string block=Block();
        int y=Mid(Params(plan.Size)+" параметров","Инженер собрал модель для ниши «"+n.Name+"»."+(mentor==null?"":" Её будет учить «"+mentor.Name+"»."))+16;
        y=Math.Max(Inside(plan,y)+18,Top+340);ScoreBars(score.Select((v,i)=>n.Needs[i]>0||score.Count(q=>q>0)<=5?v:0).ToArray(),y,36);
        Live("Сколько ждать");
        SlideCard("Учить модель",Count(months,"месяц","месяца","месяцев"),1,12,1,months,v=>months=v);
        double fit=Suits(plan),price=Measure(plan,bend,Price);var lack=Lacks(aim);
        Rows("",("Подходит нише",Math.Max(0,fit).ToString("P0",Ru),fit<=0?peach:fit>=.5?mint:null),("Цена ответа",plan.Set[Knobs.Home]>0?"не платите":Reading(Price,price),null),("Срок",Reading(Term,need.Work/Math.Max(1e-9,Us.PF()*Us.Train)),null),
            ("Риск срыва в месяц",Reading(Danger,need.Risk),need.Risk>10?peach:null),("Людям и за права",Usd(need.Money),null));
        if(lack!=null){Say($"Сначала лаборатория должна изучить «{lack.Name}». Без этого такую модель не сделать.",peach);LiveLink("Открыть исследование  ›",()=>OpenStudy(lack.Code));}
        else if(fit<=0)Say("Этой мощности пока мало для ниши. Подождите дольше, добавьте серверы или выберите нишу попроще.",peach);
        else Say("Инженер знает только то, что студия уже измерила опытами. В конструкторе можно найти настройки лучше.");
        LiveLink("Открыть в конструкторе  ›",()=>OpenHall(2,2));
        Foot(lack!=null?$"Нужно исследование «{lack.Name}».":block==""?$"Модель будет готова {Wait(need.Work/(Us.PF()*Us.Train))}.":block+".",block==""&&lack==null,("Начать обучение",Launch,block==""&&lack==null));
    }

    void StudioMaker(){
        MakerList();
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
        string block=Block();var need=g.Needs(Us,plan,bend,mentor);
        Foot(block==""?$"Готова {Wait(need.Work/(Us.PF()*Us.Train))}, займёт {Us.Train.ToString("P0",Ru)} пула"+(need.Money>0?$", людям и за права {Usd(need.Money)}.":"."):block+".",block=="",
            ("Начать обучение",Launch,block==""),("Подобрать за меня",PickForMe,true),("Запомнить вариант",()=>{if(versions.Count>=3)versions.RemoveAt(0);char letter="БВГДЕЖЗИК".First(c=>versions.All(v=>v.Name!=c.ToString()));versions.Add((letter.ToString(),plan));},versions.All(v=>!v.Plan.Same(plan))));
    }
    void MakerList(){
        Panel(ListX,Top,ListW,High);int x=ListX+14,w=ListW-28,y=Top+12;var n=Market.Niches[aim];
        Box(x,y,w,50,coal,edge,11);Put(sans,"Для кого",x+48,y+20,13,dim);int size=Snug(bold,n.Name,w-92,15);Put(bold,Cut(bold,n.Name,w-92,size),x+48,y+39,size,ink);
        var choice=Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Near(Us,i)).ToArray();int here=Math.Max(0,Array.IndexOf(choice,aim));
        void To(int step){aim=choice[(here+step+choice.Length)%choice.Length];gauge=-1;}
        Button("‹",x+6,y+8,34,34,()=>To(-1));Button("›",x+w-40,y+8,34,34,()=>To(1));Tip(x+46,y,w-92,50,n.Buyers+". Важно: "+string.Join(", ",Wanted(aim).Select(i=>Talent.Names[i].ToLower()))+".");
        y+=58;
        for(int i=0;i<Knobs.Groups.Length;i++){
            int k=i;bool on=i==group;var box=new Rect2(x,y,w,32);bool hover=box.HasPoint(pointer);
            Box(x,y,w,32,on?navy:hover?over:panel,on||hover?copper:edge,9);Put(bold,Knobs.Groups[i],x+12,y+21,15,ink);
            string side=on?"":InShort(i);if(side!="")Put(sans,Cut(sans,side,w-120,13),x+w-10-Len(sans,Cut(sans,side,w-120,13),13),y+21,13,dim);
            Link(box,Knobs.Groups[i],()=>{group=k;tutor=false;knob=Enumerable.Range(0,Knobs.Count).First(q=>Knobs.All[q].Group==k);});if(!on)Tip(x,y,w,32,Knobs.GroupNotes[i]+": "+Summary(plan,i)+".");y+=37;
            if(!on)continue;
            foreach(int q in Enumerable.Range(0,Knobs.Count).Where(q=>Knobs.All[q].Group==i)){
                int z=q;bool open=Us.Choices(q).Length>1,mine=q==knob&&!tutor;var row=new Rect2(x+6,y,w-12,29);bool over_=row.HasPoint(pointer);
                if(mine||over_)Box(x+6,y,w-12,29,mine?pick:over,mine?copper:over,8);
                string value=open?Words(q):"закрыто";float wide=Math.Min(Len(bold,value,14),130);
                Put(sans,Cut(sans,Knobs.All[q].Name,w-46-wide,14),x+16,y+20,14,open?ink:faint);Put(open?bold:sans,Cut(open?bold:sans,value,130,14),x+w-16-wide,y+20,14,open?held[q]?copper:ink:faint);
                Link(row,Knobs.All[q].Name,()=>{knob=z;tutor=false;});if(!mine)Tip(x+6,y,w-12,29,Knobs.All[q].About);y+=31;
            }
            if(i==3&&Us.Has("distil")&&Teachers().Length>0){
                var row=new Rect2(x+6,y,w-12,29);if(tutor||row.HasPoint(pointer))Box(x+6,y,w-12,29,tutor?pick:over,copper,8);string value=mentor?.Name??"нет";float wide=Math.Min(Len(bold,value,14),130);
                Put(sans,"Учитель",x+16,y+20,14,ink);Put(bold,Cut(bold,value,130,14),x+w-16-wide,y+20,14,ink);Link(row,"Учитель",()=>tutor=true);if(!tutor)Tip(x+6,y,w-12,29,"Большая модель может учить маленькую. Ученик сильнее и учится быстрее.");y+=31;
            }
            y+=6;
        }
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
        Put(sans,"Варианты",midX,y,14,dim);for(int i=0;i<cols.Length;i++){string s=Cut(sans,GaugeName(cols[i]),86,13);Put(sans,s,midX+first+(i+1)*88-Len(sans,s,13),y,13,dim);}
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
        R(midX,y,midW,1,edge);string head=most<0?"Такую модель сейчас не обучить":"Самая большая модель сейчас: "+Params(Knobs.SizeOf(most));Put(bold,head,midX,y+22,15,ink);Put(sans,"Мешает: "+why,midX+midW-Len(sans,"Мешает: "+why,14),y+22,14,dim);
        var rows=new List<(string,int,string,Action)>{("Помещается",l.Memory,"Видеопамяти в пуле: "+Dates.Short(g.TB(Us))+" ТБ. Нажмите, чтобы добавить.",()=>OpenHall(3,2)),
            ($"Выучится за {months} мес.",l.Time,"Нажмите, чтобы прибавить месяц. После двенадцати счёт начнётся сначала.",()=>months=months%12+1),("Хватит текстов",l.Texts,"Очистка, повторное чтение и искусственные тексты двигают этот предел.",()=>{group=2;knob=Knobs.Volume;})};
        if(plan.Set[Knobs.Home]>0)rows.Add(("Влезет в устройство",l.Device,"Помогает сжатие. Устройства с каждым годом становятся больше.",()=>{group=5;knob=Knobs.Squeeze;}));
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
        if(k0>=0){Link(area,"Совет инженера",()=>{tutor=false;knob=k0;group=Knobs.All[k0].Group;SetPlan(k0,level);});if(hot)hint="Нажмите, чтобы принять совет.";}
    }
    void PreviewPlan(string[] args){
        foreach(var a in args){
            if(a.StartsWith("aim"))aim=int.Parse(a[3..]);
            if(a.StartsWith("knob")){knob=int.Parse(a[4..]);group=Knobs.All[knob].Group;}
            if(a.StartsWith("gauge"))gauge=int.Parse(a[5..]);
        }
        if(args.Contains("tuned")){PickForMe();note="";}
        if(args.Contains("kept")){versions.Add(("Б",plan.With(Knobs.Depth,Math.Max(0,plan.Set[Knobs.Depth]-3))));versions.Add(("В",plan.With(Knobs.Clean,1).With(Knobs.Care,8)));}
    }
}
