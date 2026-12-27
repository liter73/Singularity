using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Generations: one number, one large model and everything made of it. The own ones with their money, and the race with the rivals.
public partial class Main {
    string genAt="",raceAt="";
    int genView;
    static readonly string[] GenViews={"Модели и деньги","Что добавить"};
    static string GenName(Generation x)=>World.Label(x.Family,x.Gen);
    static Color GradeTint(int score)=>score>=62?cyan:score>=45?ink:gold;
    string BooksKey()=>$"{g.Seed}|{g.Month}|{Us.Name}|{Us.Models.Count}|{Us.Models.Count(m=>m.Out>=0)}|{Us.Models.Count(m=>m.Off)}";
    (Generation Gen,Grade Grade)[] Gens(Studio s)=>Memo("gens"+g.Studios.IndexOf(s),BooksKey()+"|"+s.Models.Count(m=>m.Out>=0),()=>g.Generations(s).Select(x=>(x,g.Judge(s,x))).ToArray());
    // What a model is in its generation, in a word or two.
    static string RoleOf(Model m)=>m.Kind switch{Origin.New=>m.Mentor?"учитель":m.Home>0?Tiers.Of(Tiers.At(m.Home)).Name.ToLower():"флагман",Origin.Update=>"обновление",Origin.Tuned=>m.Trade>=0?(m.Tier==Tier.Flagship?"":Tiers.Of(m.Tier).Name.ToLower()+", ")+Talent.Names[m.Trade].ToLower():"дообучена",Origin.Recast=>"другая форма",_=>Tiers.Of(m.Tier).Name.ToLower()};
    static string BackSay(Book b){double v=b.Payback();return b.Back>0?$"за {b.Back} мес.":b.Income.Count==0?"рано":v>99?"нет":$"через {Math.Max(1,Math.Ceiling(v-b.Income.Count))} мес.";}

    void ShowGen(string family,int gen,int view=0){OpenHall(2,1);genAt=family+"|"+gen;genView=view;}
    void StudioGens(){
        var all=Gens(Us);List("Поколения");
        if(all.Length==0){
            Para(Us.Project is {} p?$"Первое откроет «{p.Name}», когда команда закончит работу.":"Поколение начинается с флагмана. Его имя вы дадите перед запуском.",ListX+18,listY+20,ListW-36,15,dim);
            Mid("Поколений пока нет","Одно имя, один номер и модели вокруг него: флагман, модели поменьше для тех, кто считает деньги, версии для устройств и для одного дела. К хорошему имени привыкают, и следующее поколение продаётся легче.");
            Live("С чего начать");LiveLink("Новая модель  ›",()=>OpenHall(ReleaseHall));return;
        }
        string Key(Generation x)=>x.Family+"|"+x.Gen;if(all.All(x=>Key(x.Gen)!=genAt))genAt=Key(all[^1].Gen);const int per=6;int from=Turn(all.Length,per,ListX+16,Top+High-50);
        foreach(var (one,mark_) in all.Reverse().Skip(from).Take(per))Item(GenName(one),mark_.Score.ToString(),$"{When(one.From)}, {Count(one.Models.Count,"модель","модели","моделей")}, {(one.Profit>0?"+":"")}{Usd(one.Profit)}",Key(one)==genAt,()=>genAt=Key(one),GradeTint(mark_.Score));
        var (now,grade)=all.First(x=>Key(x.Gen)==genAt);var kin_=Us.Kin(now.Family);var top=now.Flagship;int live=now.Models.Count(m=>m.Live);
        Mid("Поколение «"+GenName(now)+"»",$"Вышло в {In(now.From)}, в продаже {live} из {now.Models.Count(m=>!m.Mentor)}. Имя «{now.Family}»: {(kin_?.Repute??0).ToString("+0 %;−0 %;0 %",Ru)}.");
        int right=midX+midW;for(int i=GenViews.Length-1;i>=0;i--){int k=i,w=(int)Len(sans,GenViews[i],14)+26;right-=w;Button(GenViews[i],right,Top+18,w,32,()=>genView=k,k==genView);right-=6;}
        if(genView==1)GenMore(top,now.Front,Top+116);
        else{
            int y=GenTable(Us,now.Models,Top+126,8)+30;Put(bold,"Сколько вернулось на вложенный доллар",midX,y,16,ink);string say="по месяцам после выхода";Put(sans,say,midX+midW-Len(sans,say,13),y,13,dim);ReturnChart(all.Select(x=>x.Gen).Where(x=>x.Made>0).TakeLast(6).ToArray(),now,y+18,Top+High-34);
        }
        Live($"{grade.Word}: {grade.Score} из 100");if(grade.Early)Say("Оценка предварительная: с выхода прошло меньше трёх месяцев.");GradeBars(grade);
        if(genView==0){
            Rows("Деньги поколения",("Создание",Usd(now.Made),null),("Доход",Usd(now.Income),null),("Ответы и поддержка",Usd(now.Costs),null),("Итог",Usd(now.Profit),now.Profit<0?peach:mint));
            if(liveY<Top+High-40)LiveLink("Сравнить с соперниками  ›",()=>{raceAt=g.Seat+"|"+Key(now);OpenHall(StatsHall,RaceTab);});
        }else{
            Choice("Модели второй команды",["Выпускать","Ждать меня"],Us.Ship?0:1,i=>Go(()=>g.Second(Us,Us.Rescue,i==0)),!g.Over);Say(Us.Side is {} side?$"Сейчас она делает «{side.Name}», осталось {Months(g.Road(Us,side).Sum())}.":PauseSay() is {Length:>0} pause?pause:"Вторая команда свободна.");
        }
        bool last=Us.Project==null&&!g.Over&&g.Closing(Us);
        Foot(Us.Project is {} next?$"{(next.Mentor?"Учитель":"Флагман")} «{next.Name}» будет готов {Wait(g.Road(Us,next).Sum())}.":last?$"До конца партии {Months(g.Left)}: новое поколение уже не успеть, а это можно дополнить и обновить.":"Главная команда свободна и может начать новое поколение.",Us.Project!=null||last,
            last?("Что добавить",()=>genView=1,genView!=1):("Новое поколение",()=>{releaseFamily=now.Family;OpenHall(ReleaseHall);},!g.Over),("Что учится",()=>OpenHall(2,2),true));
    }
    // Models of one generation line by line. Returns the first free line.
    int GenTable(Studio s,List<Model> models,int y,int most){
        Heads(y,("Модель",0,false),("Размер",midW-404,true),("Вышла",midW-318,true),("Создание",midW-218,true),("В месяц",midW-120,true),("Окупилась",midW,true));y+=14;
        foreach(var m in models.OrderBy(m=>m.Kind==Origin.New?0:1).ThenByDescending(m=>m.Live).ThenByDescending(m=>m.Book.Income.LastOrDefault()).Take(most)){
            int id=s.Models.IndexOf(m);RowBox(y,29,"Модель: "+m.Name,id<0?null:s==Us?()=>ShowModel(id):()=>{OpenHall(StatsHall,CatalogTab);modelFilter=0;chosenKey=m;});bool big=m.Kind==Origin.New;string name=Cut(big?bold:sans,m.Name,140,16),role=RoleOf(m);
            Cell(name,0,y+20,false,m.Live?null:dim,big,146);float after=Len(big?bold:sans,name,16)+10;if(after+Len(sans,role,13)<midW-404-Len(sans,Params(m.Design.Size),16)-8)Put(sans,role,midX+after,y+20,13,dim);
            Cell(Params(m.Design.Size),midW-404,y+20,true,dim);Cell(m.Out<0?"—":When(m.Out),midW-318,y+20,true,dim);Cell(Usd(m.Book.Made),midW-218,y+20,true);if(m.Mentor){Cell("не продаётся",midW,y+20,true,dim);y+=29;continue;}Cell(m.Live?Usd(m.Book.Income.LastOrDefault()):"снята",midW-120,y+20,true,m.Live?null:dim);Cell(BackSay(m.Book),midW,y+20,true,m.Book.Back>0?cyan:m.Book.Payback()>99&&m.Book.Income.Count>0?gold:dim);y+=29;
        }
        if(models.Count>most){Put(sans,$"и ещё {models.Count-most}",midX,y+18,14,dim);y+=24;}
        return y;
    }
    // Every generation as a line: money that has come back for every dollar of its creation. One means that it has paid for itself.
    void ReturnChart(Generation[] all,Generation lit,int y,int bottom){
        var lines=all.Select(x=>{var b=x.Sum();double sum=0,made=Math.Max(1,b.Made);return (Gen:x,Points:b.Income.Select((v,i)=>sum+=(v-b.Costs[i])/made).Prepend(0).ToArray());}).ToArray();
        int last=Math.Max(12,Math.Min(48,lines.Max(l=>l.Points.Length-1)));double top=Math.Max(1.5,lines.Max(l=>l.Points.Take(last+1).Max())),step=Nice(top/4);top=Math.Ceiling(top/step-1e-9)*step;const int side=44,names=96;float left=midX+side,width=midW-side-names,h=bottom-y;
        float X(double m)=>left+(float)(width*m/last);float Y(double v)=>bottom-(float)(h*Math.Clamp(v/top,0,1));
        for(double v=0;v<=top+step/2;v+=step){R(left,Y(v),width,1,v==0?sand:rule);string s=v==0?"0":"×"+v.ToString("0.##",Ru);Put(sans,s,left-8-Len(sans,s,13),Y(v)+5,13,dim);}
        for(int m=0;m<=last;m+=last>24?12:last>12?6:3){string s=m==0?"выход":m+" мес.";Put(sans,s,X(m)-(m==0?0:Len(sans,s,13)/2),bottom+19,13,dim);}
        for(float x=left;x<left+width;x+=10)R(x,Y(1),6,2,cyan);
        var ends=new List<(string Name,float At,bool On)>();
        foreach(var l in lines.OrderBy(l=>ReferenceEquals(l.Gen,lit)||l.Gen.Family==lit.Family&&l.Gen.Gen==lit.Gen?1:0)){
            bool on=l.Gen.Family==lit.Family&&l.Gen.Gen==lit.Gen;var path=l.Points.Take(last+1).Select((v,i)=>new Vector2(X(i),Y(v))).ToArray();if(path.Length>1)DrawPolyline(path,on?copper:sand,on?3.4f:2,true);Dot(path[^1].X,path[^1].Y,on?5:3.5f,on?copper:mark);ends.Add((GenName(l.Gen),path[^1].Y,on));
        }
        var tags=ends.OrderBy(e=>e.At).ToArray();float free=y-4;var spots=new float[tags.Length];for(int i=0;i<tags.Length;i++){spots[i]=Math.Max(tags[i].At,free);free=spots[i]+16;}for(int i=tags.Length-1,limit=bottom;i>=0;i--){spots[i]=Math.Min(spots[i],limit);limit=(int)spots[i]-16;}
        for(int i=0;i<tags.Length;i++)Put(tags[i].On?bold:sans,Cut(sans,tags[i].Name,names-12,13),left+width+10,spots[i]+5,13,tags[i].On?ink:dim);
        if(!new Rect2(left-4,y-4,width+8,h+8).HasPoint(pointer))return;int at=Math.Clamp((int)Math.Round((pointer.X-left)/width*last),0,last);R(X(at),y,1,h,copper);
        hint=$"{(at==0?"В день выхода":"Через "+Months(at)+" после выхода")}. "+string.Join(", ",lines.Where(l=>l.Points.Length>at).Reverse().Select(l=>$"{GenName(l.Gen)}: ×{l.Points[at].ToString("0.##",Ru)}"))+".";
    }
    // Four things a grade is made of, with their reasons.
    void GradeBars(Grade grade){
        int x=LiveX+18,w=LiveW-36,from=liveY,y=liveY+22;var rows=grade.Bars.Select(b=>(b,Lines(b.Why,w-26,13))).ToArray();int h=12+rows.Sum(r=>38+r.Item2*18);Box(x,from,w,h,coal,edge,12);
        foreach(var (b,lines) in rows){
            Put(bold,b.Name,x+13,y,15,ink);string v=b.Name=="Ожидания"&&b.Value==0&&grade.Early?"—":b.Value.ToString();Put(mono,v,x+w-13-Len(mono,v,15),y,15,b.Value>=62?mint:b.Value<45&&v!="—"?peach:ink);
            Box(x+13,y+6,w-26,5,track,track,2);if(b.Value>0)Box(x+13,y+6,Math.Max(4,(w-26)*b.Value/100f),5,b.Value>=45?mint:peach,b.Value>=45?mint:peach,2);int end=y+26;Para(b.Why,x+13,end,w-26,13,dim);y+=38+lines*18;
        }
        liveY+=h+12;
    }

    // Everything the second team can make of a finished flagship: what is there, what is on the way and what is still missing.
    void GenMore(Model top,Model front,int y){
        if(top.Kind!=Origin.New){Para($"У этого поколения нет своего {(Gadgets?"учителя":"флагмана")}, поэтому добавить к нему нечего.",midX,y+20,midW,16,dim);return;}
        var tips=TipsOf(front);const int h=42;
        foreach(var f in Follows(top)){
            var one=f;string block=g.MakeBlock(Us,top,f);bool busy=block=="Вторая команда занята",queued=Us.Line.Contains(f),doing=Us.Side is {} side&&side.Family==top.Family&&side.Gen==top.Gen&&side.Kind==f.Kind&&(f.Kind==Origin.Update||side.Tier==f.Tier&&(f.Kind==Origin.Student||side.Trade==f.Skill));
            var have=Us.Models.FindLast(m=>m!=top&&m.Family==top.Family&&m.Gen==top.Gen&&m.Kind==f.Kind&&!m.Off&&(f.Kind==Origin.Update||m.Tier==f.Tier&&(f.Kind==Origin.Student||m.Trade==f.Skill)));
            bool can=!doing&&!g.Over&&(queued||have==null&&(block==""||busy));var box=new Rect2(midX-8,y,midW+16,h);bool hover=(can||have!=null)&&box.HasPoint(pointer);if(queued||doing||hover)Box(midX-8,y+1,midW+16,h-3,queued||doing?pick:over,queued||doing?copper:over,8);R(midX,y+h-1,midW,1,rule);
            Put(bold,LineName(f),midX+4,y+18,15,have!=null||can||doing?ink:faint);Put(sans,Cut(sans,LineSay(f),midW-250,13),midX+4,y+34,13,have!=null||can||doing?dim:faint);
            double gain=f.Kind==Origin.Student?tips.Where(t=>t.Place==f.Tier).Sum(t=>t.Gain):f.Kind==Origin.Update?tips.Where(t=>t.What.StartsWith("Обновление")).Sum(t=>t.Gain):0;
            string state=have!=null?$"«{have.Name}», {(have.Out<0?"ждёт выпуска":Usd(have.Book.Income.LastOrDefault())+" в месяц")}":doing?"делают сейчас":queued?"в очереди":block==""||busy?gain>0?"+"+Usd(gain)+" в месяц":"почти не прибавит":"";
            string act=have!=null?"открыть  ›":doing?"":queued?"убрать":block==""?"начать  ›":busy?"в очередь  ›":Cut(sans,block.ToLower(),220,13);
            Put(have!=null||queued||doing?sans:bold,state,midX+midW-4-Len(have!=null||queued||doing?sans:bold,state,14),y+18,14,have!=null||doing||queued?dim:gain>0?cyan:dim);Put(sans,act,midX+midW-4-Len(sans,act,13),y+34,13,can||have!=null?hover?deep:copper:faint);
            Tip(midX-8,y,midW+16,h,LineSay(f)+(!can&&!doing&&have==null?" "+block+".":""));int at=have==null?-1:Us.Models.IndexOf(have);
            if(have!=null)Link(box,LineName(f),()=>ShowModel(at));
            else if(can)Link(box,LineName(f),()=>{if(Us.Line.Contains(one)){Later(Us.Line.Where(f=>f!=one));note="Работа убрана из очереди.";return;}if(block==""){note=Go(()=>g.Make(Us,top,one))?"Вторая команда взялась за работу.":"Сейчас это невозможно.";}else{Later(Us.Line.Append(one));note="Работа добавлена в очередь второй команды.";}});
            y+=h;
        }
    }
    Follow[] Follows(Model top)=>top.Mentor?[..Enum.GetValues<Tier>().Where(t=>!Tiers.Cloud(t)).Select(t=>new Follow(t,Origin.Student,0,top.Name)),..Memo("follows",$"{BooksKey()}|{top.Name}|{Us.Learned.Count}",()=>g.Options(Us,top.Design)).Where(f=>f.Kind==Origin.Tuned).Select(f=>f with{Base=top.Name})]:
        [..Enum.GetValues<Tier>().Skip(1).Select(t=>new Follow(t,Origin.Student,0,top.Name)),..World.Trades.Where(i=>top.Scores[i]>0).Select(i=>new Follow(Tier.Flagship,Origin.Tuned,i,top.Name)),new(Tier.Flagship,Origin.Update,0,top.Name)];

    // The race: a line for every studio, a bar for every generation from its flagship to the next one.
    void StudioRace(){
        var rows=g.Studios.Select((s,i)=>(Studio:s,Id:i,Gens:Gens(s).Where(x=>x.Gen.Models.Any(m=>m.Kind==Origin.New)).ToArray())).Where(r=>r.Gens.Length>0).ToArray();
        Mid("Гонка поколений","Полоса тянется от выхода флагмана до следующего. Чем темнее цвет, тем выше оценка. Точки снизу это остальные модели.",true);
        if(rows.Length==0){Para("Ни одна студия ещё не выпустила флагман.",midX,Top+150,midW,16,dim);Live("Пока пусто");Say("Первая полоса появится с первым выпуском.");return;}
        string Key(int id,Generation x)=>$"{id}|{x.Family}|{x.Gen}";var every=rows.SelectMany(r=>r.Gens.Select(x=>(r.Id,r.Studio,x.Gen,x.Grade))).ToArray();if(every.All(x=>Key(x.Id,x.Gen)!=raceAt)){var own=every.Where(x=>x.Id==g.Seat).ToArray();var one=own.Length>0?own[^1]:every.MaxBy(x=>x.Gen.From);raceAt=Key(one.Id,one.Gen);}
        const int side=112;int first=every.Min(x=>Born(x.Gen))/12*12,last=Math.Max(first+12,g.Month+1),y=Top+130,h=Math.Min(56,(Top+High-52-y)/rows.Length);float left=midX+side,width=midW-side;float X(double m)=>left+(float)(width*(m-first)/(last-first));
        // Many studios make low rows: the bar keeps the height of its label and the points move closer to the rule.
        bool low=h<42;int barY=low?2:5,barH=low?h-14:h-24,dotY=low?h-8:h-12;
        foreach(var r in rows){
            Put(r.Id==g.Seat?bold:sans,Cut(sans,Called(r.Id),side-12,15),midX,y+h/2f+2,15,r.Studio.Closed?faint:ink);R(midX,y+h-3,midW,1,rule);
            for(int i=0;i<r.Gens.Length;i++){
                var (x,mark_)=r.Gens[i];string key=Key(r.Id,x);float x0=X(Born(x)),x1=i+1<r.Gens.Length?X(Born(r.Gens[i+1].Gen))-2:X(r.Studio.Closed?r.Studio.Pages[^1].Month:g.Month)-1;x1=Math.Max(x1,x0+3);bool on=key==raceAt;
                var fill=coolest.Lerp(warmest,mark_.Score/100f);var text=Contrast(ink,fill)>=Contrast(white,fill)?ink:white;Box(x0,y+barY,x1-x0,barH,fill,on?ink:fill,5,2);
                string label=$"{GenName(x)}, {mark_.Score}",brief=mark_.Score.ToString();if(Len(bold,label,13)>x1-x0-10)label=Len(bold,brief,13)<=x1-x0-6?brief:"";if(label!="")Put(bold,label,x0+5,y+barY+barH/2f+5,13,text);
                foreach(var m in x.Models)if(m.Kind!=Origin.New&&m.Out>=first)Dot(X(m.Out),y+dotY,2.6f,mark);
                var box=new Rect2(x0,y+2,x1-x0,h-8);Link(box,"Поколение: "+GenName(x),()=>raceAt=key);if(box.HasPoint(pointer))hint=$"{GenName(x)}, {(g.Match==null?r.Studio.Name:Called(r.Studio))}. {Head(x.Flagship)} {Params(x.Flagship.Design.Size)}, {(x.Flagship.Mentor?"первая модель вышла":"вышел")} в {In(Born(x))}. {mark_.Word}, {mark_.Score} из 100."+(x.Flagship.Book.Reign>0?$" Сильнейшая модель мира: {Months(x.Flagship.Book.Reign)}.":"");
            }
            y+=h;
        }
        Ticks(first,last,m=>X(m),left+width,y+18);
        var now=every.First(x=>Key(x.Id,x.Gen)==raceAt);bool mine=now.Id==g.Seat;var top=now.Gen.Flagship;
        bool bare=Bare(now.Studio);Live(GenName(now.Gen)+": "+now.Grade.Score);Say($"{now.Grade.Word}. {(mine?"Ваше поколение":Called(now.Id))}, {Count(now.Gen.Models.Count,"модель","модели","моделей")}.");liveY+=4;GradeBars(bare?now.Grade:now.Grade with{Bars=now.Grade.Bars.Select(b=>b.Name=="Деньги"?b with{Why="Этот игрок держит книги закрытыми."}:b).ToArray()});
        Rows("",(Head(top),Params(top.Design.Size),null),(mine?"Создание":"Создание, оценка",bare?Usd(now.Gen.Made):"закрыто",null),("Доход",Usd(now.Gen.Income),null),("Итог",bare?Usd(now.Gen.Profit):"закрыто",!bare?null:now.Gen.Profit<0?peach:mint),("Сильнейшая в мире",top.Book.Reign==0?"не была":top.Book.Reign+" мес.",null));
        int id=now.Id;var gen=now.Gen;Foot(mine?"Ваше поколение. Подробности во вкладке «Поколения».":bare?"Затраты соперника посчитали аналитики, доход виден по рынку.":"Книги этого игрока закрыты, доход виден по рынку.",true,mine?("Открыть поколение",()=>ShowGen(gen.Family,gen.Gen),true):("Всё о студии",()=>ShowStudio(id),true));
    }
}
