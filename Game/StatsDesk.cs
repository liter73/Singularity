using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// Statistics: every figure of every studio and model. The screens draw what Domain/Stats.cs lists and know no figure by name.
public partial class Main {
    string statCode="share",sortBy="made",traitView="Обзор";
    bool wholeTime=true,sortUp;
    int litFirm=-1,modelFilter,branchView;
    Net chosenNet,pinnedNet;
    string Who(Firm f)=>f==w.Me?"Вы":f.Name;
    // The player is always copper, the studio under study blue, the rest stay in the background.
    Color FirmTint(Firm f)=>f==w.Me?copper:litFirm>=0&&litFirm<w.Firms.Count&&w.Firms[litFirm]==f?second:mark;
    void OpenGauge(string code,int firm=-1){Go(3);statCode=code;litFirm=firm>0?firm:-1;}
    void OpenStudio(int id){Go(3);rivalTab=0;compareFirm=Math.Clamp(id,0,w.Firms.Count-1);}
    // Buttons in a row that go on to the next line. Returns the first free line.
    int Chips(IEnumerable<(string Name,bool On,Action Act)> chips,int x0,int y,int right){
        int x=x0;
        foreach(var (name,on,act) in chips){int width=(int)Len(sans,name,15)+30;if(x+width>right&&x>x0){x=x0;y+=40;}Button(name,x,y,width,34,act,on);x+=width+6;}
        return y+40;
    }
    (Firm Firm,double Value)[] Ranks(Gauge g)=>w.Firms.Select(f=>(f,f.Closed?0:g.Read(w,f))).OrderBy(v=>v.f.Closed).ThenByDescending(v=>v.Item2).ToArray();

    void RatingTab(){
        var a=w.Me;var all=Figures.Firms.Where(w.Shown).ToArray();var g=all.FirstOrDefault(v=>v.Code==statCode)??all[0];var ranks=Ranks(g);
        List(w.Over?Fate_():"Показатели");
        foreach(string group in Figures.Groups){
            var here=all.Where(v=>v.Group==group).ToArray();int judged=here.Count(v=>!v.Plain);if(here.Length==0)continue;
            int first=here.Count(v=>!v.Plain&&Ranks(v)[0] is var top&&top.Firm==a&&top.Value>0);
            Item(group,"",first>0?$"Вы первые в {first} из {judged}":Count(here.Length,"показатель","показателя","показателей"),g.Group==group,()=>{statCode=here[0].Code;});
        }
        Mid(g.Name,g.About);
        var same=all.Where(v=>v.Group==g.Group).ToArray();
        int y=Chips(same.Select(v=>(v.Name,v==g,(Action)(()=>statCode=v.Code))),midX,Top+92,midX+midW)+4;
        Button("Год",midX+midW-190,Top+18,70,34,()=>wholeTime=false,!wholeTime);Button("Всё время",midX+midW-114,Top+18,114,34,()=>wholeTime=true,wholeTime);
        var lines=w.Firms.Select(f=>(Firm:f,Points:f.History(g).Where(p=>wholeTime||p.Month>=Math.Min(w.Period,w.Months)-13).ToArray())).Where(l=>l.Points.Length>1).ToArray();
        int bottom=Top+High-76;
        if(lines.Length>0)Lines(g,lines,y+14,bottom-28);
        else{Bars(ranks.Where(r=>!r.Firm.Closed).Select(r=>(Who(r.Firm),Math.Max(0,r.Value),Figures.Say(g.Unit,r.Value),r.Firm==a)).ToArray(),y+36,46,170);Put(sans,"График появится через два месяца.",midX,bottom,15,dim);}
        int place=1+ranks.Count(r=>r.Value>g.Read(w,a));var mine=a.History(g);double now=g.Read(w,a);
        var past=mine.Where(p=>p.Month<=Math.Min(w.Period,w.Months)-13).ToArray();
        Strip(("Сейчас у вас",Figures.Say(g.Unit,now),null),("Место",a.Closed||g.Plain?"—":$"{place}-е из {w.Firms.Count}",place==1&&now>0&&!g.Plain?cyan:(Color?)null),("Год назад",past.Length>0?Figures.Say(g.Unit,past[^1].Value):"—",null),("Лучший месяц",mine.Length>0?MonthName(mine.MaxBy(p=>p.Value).Month):"—",null));
        Live("Все студии");int lx=LiveX+14;
        foreach(var (f,value) in ranks){
            var box=new Rect2(lx,liveY,LiveW-28,38);bool on=f!=a&&FirmTint(f)==second,hover=box.HasPoint(pointer);int id=w.Firms.IndexOf(f);
            if(on||hover)Box(lx,liveY,LiveW-28,38,on?pick:over,on?copper:over,9);
            Dot(lx+14,liveY+19,5,FirmTint(f));string text=f.Closed?"закрылась":Figures.Say(g.Unit,value);
            Put(f==a?bold:sans,Who(f),lx+28,liveY+25,16,f.Closed?faint:ink);Put(mono,text,LiveX+LiveW-26-Len(mono,text,15),liveY+25,15,f.Closed?faint:ink);
            Link(box,"Линия: "+Who(f),()=>litFirm=f==a||litFirm==id?-1:id);liveY+=42;
        }
        liveY+=6;if(litFirm>0&&litFirm<w.Firms.Count)LiveLink("Всё о студии "+w.Firms[litFirm].Name,()=>OpenStudio(litFirm));else Say("Нажмите на студию, чтобы выделить её на графике.");
        if(g.Code=="share"&&!w.Over){var aim=Aim(a.Goal);if(liveY<Top+High-90)Say("Ваша цель: "+char.ToLower(aim.Name[0])+aim.Name[1..]+".");}
        Foot(w.Over?Fate_():a.Closed?"Студия закрылась":g.Plain?$"{g.Name}: {Figures.Say(g.Unit,now)}":$"{g.Name}: вы на {place}-м месте из {w.Firms.Count}",!a.Closed,w.Over?("Новая игра",()=>reset=true,true):("Всё о вашей студии",()=>OpenStudio(0),true));
    }
    // One line for every studio, names at the right end. The pointer shows the figures of a month.
    void Lines(Gauge g,(Firm Firm,(int Month,double Value)[] Points)[] lines,int y,int bottom){
        int first=lines.Min(l=>l.Points[0].Month),last=lines.Max(l=>l.Points[^1].Month);double top=lines.Max(l=>l.Points.Max(p=>p.Value)),low=Math.Min(0,lines.Min(l=>l.Points.Min(p=>p.Value)));
        // Points of tests start far from zero, so their axis does too.
        if(g.Unit=="б"){low=lines.SelectMany(l=>l.Points).Where(p=>p.Value>0).Select(p=>p.Value).DefaultIfEmpty(0).Min();low=Math.Floor((low-30)/50)*50;}
        double step=Nice((top-low)/4);top=Math.Max(low+step,Math.Ceiling(top/step)*step);low=Math.Floor(low/step)*step;
        const int side=66,names=104;float left=midX+side,width=midW-side-names,h=bottom-y;
        float X(int m)=>left+width*(m-first)/(float)Math.Max(1,last-first);float Y(double v)=>bottom-(float)(h*(Math.Clamp(v,low,top)-low)/(top-low));
        for(double v=low;v<=top+step/2;v+=step){R(left,Y(v),width,1,Math.Abs(v)<step/100?sand:rule);string s=Figures.Say(g.Unit=="$"?"":g.Unit,v);int size=13;while(size>10&&Len(sans,s,size)>side-8)size--;Put(sans,s,left-8-Len(sans,s,size),Y(v)+5,size,dim);}
        for(int m=first;m<=last;m++){
            bool year=Origin.AddMonths(m).Month==1;if(last-first>18?!year:(m-first)%2!=0)continue;
            string s=last-first>18?Origin.AddMonths(m).Year.ToString():MonthTick(m);if(X(m)+Len(sans,s,13)>left+width+20)continue;Put(sans,s,X(m),bottom+20,13,dim);
        }
        var ordered=lines.OrderBy(l=>l.Firm==w.Me?2:FirmTint(l.Firm)==second?1:0).ToArray();
        foreach(var (f,points) in ordered){
            var tint=FirmTint(f);bool strong=tint!=mark;var path=points.Where(p=>g.Unit!="б"||p.Value>0).Select(p=>new Vector2(X(p.Month),Y(p.Value))).ToArray();
            if(path.Length>1)DrawPolyline(path,strong?tint:new Color(tint,.6f),strong?3:1.6f,true);if(path.Length>0)Dot(path[^1].X,path[^1].Y,strong?4.5f:3,tint);
        }
        // Names move apart when lines end close to each other.
        var tags=lines.Where(l=>l.Points[^1].Month>=last-1).Select(l=>(l.Firm,At:Y(l.Points[^1].Value))).OrderBy(t=>t.At).ToArray();float free=y-10;
        var spots=new float[tags.Length];for(int i=0;i<tags.Length;i++){spots[i]=Math.Max(tags[i].At,free);free=spots[i]+17;}
        for(int i=tags.Length-1,limit=bottom+4;i>=0;i--){spots[i]=Math.Min(spots[i],limit);limit=(int)spots[i]-17;}
        for(int i=0;i<tags.Length;i++){var f=tags[i].Firm;bool strong=FirmTint(f)!=mark;Put(strong?bold:sans,Cut(sans,Who(f),names-14,14),left+width+12,spots[i]+5,14,strong?ink:dim);}
        if(!new Rect2(left-6,y-6,width+12,h+12).HasPoint(pointer))return;
        int month=first+(int)Math.Round((pointer.X-left)/width*(last-first));month=Math.Clamp(month,first,last);R(X(month),y,1,h,copper);
        var rows=lines.Select(l=>(l.Firm,Value:l.Points.Where(p=>p.Month==month).Select(p=>(double?)p.Value).FirstOrDefault())).Where(r=>r.Value!=null).OrderByDescending(r=>r.Value).ToArray();
        int bw=208,bh=38+rows.Length*22;float bx=X(month)+14+bw>left+width+names?X(month)-14-bw:X(month)+14,by=y+4;Box(bx,by,bw,bh,panel,edge,10);
        Put(bold,Capital(MonthName(month)),bx+12,by+22,14,ink);float line=by+44;
        foreach(var r in rows){Dot(bx+17,line-5,4,FirmTint(r.Firm));Put(sans,Who(r.Firm),bx+28,line,14,ink);string s=Figures.Say(g.Unit,r.Value.Value);Put(bold,s,bx+bw-12-Len(bold,s,14),line,14,ink);line+=22;}
    }
    static double Nice(double v){if(v<=0)return 1;double p=Math.Pow(10,Math.Floor(Math.Log10(v))),k=v/p;return Math.Max(k<=1?p:k<=2?2*p:k<=2.5?2.5*p:k<=5?5*p:10*p,p>=1?1:p);}

    void StudiosTab(){
        var a=w.Me;compareFirm=Math.Clamp(compareFirm,0,w.Firms.Count-1);List("Студии");
        for(int i=0;i<w.Firms.Count;i++){int k=i;var v=w.Firms[i];Item(i==0?"Ваша студия":v.Name,v.Closed?"закрылась":i>0&&w.Nemesis==v.Name?"соперник":"",i==0?v.Name=="Ваша студия"?"Все ваши числа":v.Name:Rivals.Find(v.Name)?.Title??"Студия",compareFirm==i,()=>compareFirm=k,v.Closed?gold:copper);}
        var f=w.Firms[compareFirm];var habit=Rivals.Find(f.Name);
        Mid(f==a?w.Labs?f.Name:"Ваша студия":f.Name,f.Closed?"Студия закрылась и больше не продаёт модели.":f==a?"Все числа вашей студии. Место показано среди всех студий.":habit?.Habit??"");
        var rows=Figures.Firms.Where(g=>w.Shown(g)&&!g.Code.StartsWith("niche",StringComparison.Ordinal)&&!g.Code.StartsWith("skill",StringComparison.Ordinal)||g.Code=="niches"&&w.Shown(g)).ToArray();
        int half=(rows.Length+1)/2,col=(midW-28)/2,top=Top+128,gap=Math.Min(42,(Top+High-16-top)/half);
        for(int i=0;i<rows.Length;i++){
            var g=rows[i];int x=midX+i/half*(col+28),y=top+i%half*gap;double v=g.Read(w,f);var box=new Rect2(x-6,y,col+12,gap);
            if(box.HasPoint(pointer))Box(x-6,y+1,col+12,gap-2,over,over,8);R(x,y+gap-1,col,1,rule);
            int place=1+w.Firms.Count(o=>o!=f&&!o.Closed&&g.Read(w,o)>v);string text=f.Closed?"—":Figures.Say(g.Unit,v);
            Put(sans,Cut(sans,g.Name,150,15),x,y+gap/2+5,15,ink);Spark(f.History(g),x+152,y+8,42,gap-16);
            Put(bold,text,x+col-36-Len(bold,text,15),y+gap/2+5,15,ink);if(!f.Closed&&v>0&&!g.Plain)Put(sans,place+"-е",x+col-Len(sans,place+"-е",14),y+gap/2+5,14,place==1?cyan:dim);
            Link(box,"График: "+g.Name,()=>OpenGauge(g.Code,w.Firms.IndexOf(f)));Tip(x-6,y,col+12,gap,g.About);
        }
        Live(f==a?"Где вы сильны":"Что о ней известно");
        var mine=f.Listings.Where(l=>(l.Bill??l.Last)?.Clients>0).OrderByDescending(l=>(l.Bill??l.Last).Clients).Take(4).ToArray();
        if(mine.Length>0)Rows("Клиенты в нишах",mine.Select(l=>(Niches.All[l.Niche].Name,Num((l.Bill??l.Last).Clients),w.Leader(l.Niche)==f?glow:(Color?)null)).ToArray());
        var best=w.Labs?Enumerable.Range(0,Niches.Skills.Length).Where(s=>w.Best(f,s)>0).OrderByDescending(s=>w.Best(f,s)).Take(4).ToArray():[];
        if(best.Length>0)Rows("Сила моделей",best.Select(s=>(Niches.Skills[s],Force(w.Best(f,s)),w.Crowns[s]?.Firm==f.Name?glow:(Color?)null)).ToArray());
        var news=f==a?[]:w.Log.AsEnumerable().Reverse().Where(l=>(l.Text.StartsWith(f.Name+" ")||l.Text.Contains("("+f.Name+")"))&&Story(l).Weight>0).Take(liveY<Top+260?2:1).ToArray();
        foreach(var n in news)if(liveY<Top+High-130){Say(Brief(n.At)+". "+Capital(Story(n).Text.Replace(f.Name+" ","")));liveY+=4;}
        if(mine.Length+best.Length+news.Length==0)Say(f==a?"Числа появятся, когда вы начнёте продавать.":"Студия только начинает.");
        if(f.Nets.Count>0)LiveLink(f==a?"Все ваши модели в таблице":"Модели студии",()=>{Go(3);rivalTab=3;modelFilter=f==a?1:3;chosenNet=null;});
        if(f!=a&&w.Labs&&!f.Closed&&w.Nemesis!=f.Name&&w.NemesisBlock(f.Name)==""&&liveY<Top+High-30)LiveLink("Сделать главным соперником",()=>w.Challenge(f.Name));
        Foot(f.Closed?"Студия закрылась":f==a?"Нажмите на число, чтобы увидеть его по месяцам":f.Revenue>a.Revenue?"Эта студия продаёт больше вас":"Вы продаёте больше",f.Closed||f.Revenue<=a.Revenue,w.Labs&&OpenAt(3)?("Сравнить модели",ShowRace,true):default);
    }
    // The shape of a history without numbers.
    void Spark((int Month,double Value)[] points,float x,float y,float width,float h){
        if(points.Length<3)return;if(points.Length>36)points=points[^36..];double top=points.Max(p=>p.Value),low=Math.Min(0,points.Min(p=>p.Value));if(top-low<=0)return;
        DrawPolyline(points.Select((p,i)=>new Vector2(x+width*i/(points.Length-1),y+h-(float)(h*(p.Value-low)/(top-low)))).ToArray(),mark,1.6f,true);
    }

    // The table of all models. Heads sort, a row opens the card, a second model can be put beside it.
    void ModelsTab(){
        var a=w.Me;var firm=w.Firms[Math.Clamp(compareFirm,0,w.Firms.Count-1)];if(modelFilter==3&&firm==a)modelFilter=1;
        var all=w.AllModels();var list=all.Where(m=>modelFilter switch{1=>m.Firm==a,2=>m.Firm.Listings.Any(l=>m.Firm.Nets[l.Net]==m.Net),3=>m.Firm==firm,_=>true}).ToArray();
        Mid("Все модели",all.Length==0?"Модели появятся после первого обучения.":$"{Count(all.Length,"модель","модели","моделей")} в мире. Нажмите на заголовок для сортировки.",true);
        var traits=Figures.Models.Where(w.Shown).ToArray();string[] overview=["size","strength","crowns","clients","sales","cost"];
        string[] views=["Обзор",..traits.Where(t=>t.Code!="made").Select(t=>t.Group).Distinct()];if(!views.Contains(traitView))traitView="Обзор";
        var columns=(traitView=="Обзор"?overview.Select(c=>Array.Find(traits,t=>t.Code==c)).Where(t=>t!=null):traits.Where(t=>t.Group==traitView&&t.Code!="made")).Prepend(Figures.Of("made")).Take(9).ToArray();
        void Filter(int id){modelFilter=id;scroll=0;}
        Chips(new[]{("Все",modelFilter==0,(Action)(()=>Filter(0))),("Мои",modelFilter==1,()=>Filter(1)),("В продаже",modelFilter==2,()=>Filter(2))}.Concat(modelFilter==3?[(firm.Name,true,()=>{})]:[]),midX,Top+92,midX+420);
        int right=views.Sum(v=>(int)Len(sans,v,15)+36);Chips(views.Select(v=>(v,traitView==v,(Action)(()=>traitView=v))),midX+midW-right+6,Top+92,midX+midW+10);
        const int nameW=190,firmW=110;int step=(midW-nameW-firmW)/columns.Length,y=Top+158;
        void Head(string name,string code,float x,float width,bool end){
            bool on=sortBy==code;string text=Cut(on?bold:sans,name,width-(on?16:4),14);float len=Len(on?bold:sans,text,14)+(on?14:0),at=end?x+width-len:x;var box=new Rect2(x,y-20,width,30);
            Put(on?bold:sans,text,at,y,14,on||box.HasPoint(pointer)?ink:dim);
            if(on){float cx=at+len-6,cy=y-5;DrawColoredPolygon(sortUp?[new(cx-4,cy+2),new(cx+4,cy+2),new(cx,cy-3)]:[new(cx-4,cy-2),new(cx+4,cy-2),new(cx,cy+3)],copper);}
            Link(box,"Сортировка: "+name,()=>{if(sortBy==code)sortUp=!sortUp;else{sortBy=code;sortUp=code is "name" or "firm";}scroll=0;});if(Len(sans,name,14)>width-4)Tip((int)x,y-20,(int)width,30,name);
        }
        Head("Модель","name",midX,nameW,false);Head("Студия","firm",midX+nameW,firmW,false);for(int i=0;i<columns.Length;i++)Head(columns[i].Name,columns[i].Code,midX+nameW+firmW+i*step+6,step-6,true);
        R(midX,y+12,midW,1,edge);y+=16;
        var by=Figures.Of(sortBy);
        IOrderedEnumerable<Made> sorted=sortBy=="name"?sortUp?list.OrderBy(m=>NetTitle(m.Net)):list.OrderByDescending(m=>NetTitle(m.Net)):sortBy=="firm"||by==null?sortUp?list.OrderBy(m=>Who(m.Firm)):list.OrderByDescending(m=>Who(m.Firm)):
            list.OrderBy(m=>double.IsNaN(by.Read(w,m.Firm,m.Net))).ThenBy(m=>by.Read(w,m.Firm,m.Net)*(sortUp?1:-1));
        var rows=sorted.ThenByDescending(m=>m.Net.Made).ToArray();
        const int per=9,h=38;int from=Turn(rows.Length,per,midX,Top+High-46);
        var best=columns.Select(t=>t.Unit=="б"||t.Code is "clients" or "sales"?all.Select(m=>t.Read(w,m.Firm,m.Net)).Where(v=>!double.IsNaN(v)).DefaultIfEmpty(0).Max():double.NaN).ToArray();
        if(chosenNet==null||all.All(m=>m.Net!=chosenNet))chosenNet=rows.FirstOrDefault()?.Net;if(pinnedNet!=null&&all.All(m=>m.Net!=pinnedNet))pinnedNet=null;
        foreach(var m in rows.Skip(from).Take(per)){
            var box=new Rect2(midX-10,y,midW+20,h);bool on=m.Net==chosenNet,mine=m.Firm==a;
            if(on||box.HasPoint(pointer))Box(midX-10,y+1,midW+20,h-2,on?pick:over,on?copper:over,8);else R(midX,y+h-1,midW,1,rule);
            Put(bold,Cut(bold,NetTitle(m.Net),nameW-12,15),midX,y+25,15,mine?copper:ink);Put(sans,Cut(sans,Who(m.Firm),firmW-8,15),midX+nameW,y+25,15,mine?copper:dim);
            for(int i=0;i<columns.Length;i++){double v=columns[i].Read(w,m.Firm,m.Net);string s=Cut(sans,Figures.Say(columns[i],v),step-8,15);bool top=v>0&&v==best[i];Put(top?bold:sans,s,midX+nameW+firmW+(i+1)*step-Len(top?bold:sans,s,15),y+25,15,top?cyan:double.IsNaN(v)?faint:ink);}
            Link(box,"Модель: "+NetTitle(m.Net),()=>chosenNet=m.Net);y+=h;
        }
        if(rows.Length==0)Cell("Здесь пока нет ни одной модели.",0,y+30,false,dim);
        Live(chosenNet==null?"Модель":NetTitle(chosenNet));var card=all.FirstOrDefault(m=>m.Net==chosenNet);
        if(card==null){Say("Выберите модель в таблице.");Foot("Моделей пока нет",true);return;}
        var pinned=pinnedNet!=null&&pinnedNet!=chosenNet?all.First(m=>m.Net==pinnedNet):null;
        if(pinned==null){
            Say($"{(card.Firm==a?"Ваша модель":card.Firm.Name)}, {NetName(card.Net.Plan).ToLower()}.");liveY+=4;
            Rows("",traits.Select(t=>(t,v:t.Read(w,card.Firm,card.Net))).Where(r=>!double.IsNaN(r.v)&&(r.v!=0||r.t.Text!=null)).Take(13).Select(r=>(r.t.Name,Figures.Say(r.t,r.v),(Color?)null)).ToArray());
        }else{
            var both=traits.Select(t=>(t,x:t.Read(w,card.Firm,card.Net),y:t.Read(w,pinned.Firm,pinned.Net))).Where(r=>!double.IsNaN(r.x)&&r.x!=0||!double.IsNaN(r.y)&&r.y!=0).Take(14).ToArray();
            Versus(NetTitle(card.Net),NetTitle(pinned.Net),both.Select(r=>(r.t.Name,Figures.Say(r.t,r.x),Figures.Say(r.t,r.y),r.t.Unit=="б"||r.t.Code is "clients" or "sales" or "crowns"?r.x>r.y||double.IsNaN(r.y)?1:r.x<r.y||double.IsNaN(r.x)?2:0:0)).ToArray());
        }
        var compare=pinnedNet==null?("Сравнить с другой",(Action)(()=>{pinnedNet=chosenNet;note="Теперь выберите вторую модель в таблице.";}),rows.Length>1):("Убрать сравнение",()=>pinnedNet=null,true);
        Foot(pinned!=null?"Сильная сторона отмечена зелёным":pinnedNet!=null?"Выберите вторую модель":Count(rows.Length,"модель","модели","моделей")+" в таблице",true,compare,card.Firm==a?("Открыть модель",()=>{int id=card.Id;Go(12);ownModel=a.Nets.Count-1-id;},true):("Всё о студии",()=>OpenStudio(w.Firms.IndexOf(card.Firm)),true));
    }
    // Two models line by line. Side says which one is better: 1, 2 or 0 for neither.
    void Versus(string first,string second,(string Name,string A,string B,int Side)[] rows){
        int x=LiveX+18,wide=LiveW-36,col=wide/2;
        for(int k=0;k<2;k++){string s=k==0?first:second;int size=Snug(bold,s,col-8,14);s=Cut(bold,s,col-8,size);Put(bold,s,k==0?x:x+wide-Len(bold,s,size),liveY+16,size,k==0?glow:ink);}
        liveY+=26;
        foreach(var r in rows){
            R(x,liveY,wide,1,edge);Put(sans,r.Name,x+(wide-Len(sans,r.Name,12))/2,liveY+14,12,dim);
            Put(mono,Cut(mono,r.A,col-6,14),x,liveY+28,14,r.Side==1?cyan:ink);string b=Cut(mono,r.B,col-6,14);Put(mono,b,x+wide-Len(mono,b,14),liveY+28,14,r.Side==2?cyan:ink);liveY+=35;
        }
    }

    // Who has learned what and when.
    void StudiesTab(){
        var a=w.Me;var firms=w.Firms.Where(f=>f==a||!f.Closed||f.Lab.Done.Any(d=>d>0)).ToArray();List("Ветки");
        for(int b=0;b<5;b++){int k=b;var row=Enumerable.Range(b*Topics.Row,Topics.Row);Item(Topics.Branches[b],$"{row.Count(a.Lab.Knows)} из {Topics.Row}",BranchAbout[b],branchView==b,()=>{branchView=k;topic=k*Topics.Row;});}
        Facts("Изучено всего",firms.OrderByDescending(f=>f.Lab.Done.Count(d=>d>0)).Take(4).Select(f=>(Who(f),$"{f.Lab.Done.Count(d=>d>0)} из {Topics.All.Length}")).ToArray());
        Mid("Кто что изучил","Когда закончено исследование. Цветом отмечены мировые открытия.");
        const int left=170;int step=(midW-left)/firms.Length,y=Top+132;Heads(Top+118,firms.Select((f,k)=>(Cut(sans,Who(f),step-4,14),left+(k+1)*step,true)).Prepend(("Исследование",0,false)).ToArray());
        if(topic/Topics.Row!=branchView||topic<0)topic=branchView*Topics.Row;
        for(int i=0;i<Topics.Row;i++){
            int id=branchView*Topics.Row+i;var box=new Rect2(midX-8,y,midW+16,58);bool on=topic==id;if(on||box.HasPoint(pointer))Box(midX-8,y+1,midW+16,56,on?pick:over,on?copper:over,9);else R(midX,y+57,midW,1,rule);
            Para(Topics.All[id].Name,midX,y+(Len(sans,Topics.All[id].Name,15)>left-24?25:35),left-20,15,ink);var found=w.Found.Find(d=>d.Id==id);
            for(int k=0;k<firms.Length;k++){
                var f=firms[k];bool first=found?.Firm==f.Name,now=f.Lab.Plan.Count>0&&f.Lab.Plan[0]==id&&!f.Closed;string s=f.Lab.Knows(id)?f.Lab.Done[id]<Day?"до старта":Origin.AddMinutes(f.Lab.Done[id]).ToString("MM.yy"):now?"учит":"—";
                float len=Len(first?bold:sans,s,14),x=midX+left+(k+1)*step-len;if(first)Box(x-7,y+15,len+14,27,copper,copper,8);Put(first?bold:sans,s,x,y+34,14,first?white:f.Lab.Knows(id)?ink:now?cyan:faint);
            }
            Link(box,"Тема: "+Topics.All[id].Name,()=>topic=id);y+=58;
        }
        var t=Topics.All[topic];Live(t.Name);var lead=w.Found.Find(d=>d.Id==topic);
        Stats(("Знают студий",firms.Count(f=>f.Lab.Knows(topic)).ToString(),null),("У вас",a.Lab.Knows(topic)?"изучено":a.Lab.Plan.Contains(topic)?"в очереди":"нет",a.Lab.Knows(topic)?cyan:null));
        Say(t.Gives);if(lead!=null)Say(lead.Firm==a.Name?"Вы изучили это первыми в мире.":$"Первой была студия {lead.Firm}, {MonthName(PeriodOf(lead.At))}.");
        int goal=topic;LiveLink("Открыть в «Науке»",()=>{Go(10);topic=goal;});
        Foot(a.Lab.Knows(topic)?"Метод вам известен":"Метод ещё не изучен",true);
    }
    // Every group and figure, both tables, the comparison, the way from a figure to a studio and back, and the two themes.
    async void StatsTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        // Some groups share their name with a category on the left, which is drawn first.
        async System.Threading.Tasks.Task PressLast(string name){await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);ClickAt(named.Last(b=>b.name==name).box.GetCenter());}
        w=Session.New(73).Race;opened=2;while(w.Period<50){Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));}pace=0;
        await Press("Статистика");Expect(page==3&&rivalTab==1,"rating opens first");
        foreach(string group in Figures.Groups){await PressLast(group);Expect(Figures.Find(statCode).Group==group,group);}
        await Press("Деньги");await Press("Доход за месяц");Expect(statCode=="income","figure");await Press("Год");Expect(!wholeTime,"last year");await Press("Всё время");
        await Press("Линия: OpenAI");Expect(litFirm==1,"line of a rival");await Press("Всё о студии OpenAI");Expect(rivalTab==0&&compareFirm==1,"studio");
        await Press("График: Всего продаж");Expect(rivalTab==1&&statCode=="sales"&&litFirm==1,"from a figure to its chart");
        await Press("Все модели");Expect(rivalTab==3,"models");await Press("Мои");Expect(chosenNet==null||w.AllModels().Any(m=>m.Net==chosenNet),"filter");
        await Press("Все");await Press("Сортировка: Сила");var strong=w.AllModels().Where(m=>m.Net.Power!=null).MaxBy(m=>Figures.Of("strength").Read(w,m.Firm,m.Net));
        await Press("Модель: "+NetTitle(strong.Net));Expect(chosenNet==strong.Net,"the strongest model is on the first page");
        await Press("Сравнить с другой");var other=w.AllModels().Where(m=>m.Net!=strong.Net&&m.Net.Power!=null).MaxBy(m=>Figures.Of("strength").Read(w,m.Firm,m.Net));
        await Press("Модель: "+NetTitle(other.Net));Expect(pinnedNet==strong.Net&&chosenNet==other.Net,"two models");await Press("Убрать сравнение");Expect(pinnedNet==null,"comparison closed");
        foreach(string view in new[]{"Устройство","Сила","Работа","Рынок"}){await PressLast(view);Expect(traitView==view,"columns: "+view);}
        await Press("Кто что изучил");await Press("Данные");Expect(branchView==1&&topic==Topics.Row,"branch");await Press("Открыть в «Науке»");Expect(page==10&&topic==Topics.Row,"to the laboratory");
        // Text must stay readable in both themes.
        await Press("Меню");await Press("Настройки");await Press("Тёмная");Expect(dusk,"dark theme");await Press("Готово");
        foreach(bool dark in new[]{true,false}){
            UseTheme(dark);
            foreach(var (name,text,back) in new[]{("ink on a panel",ink,panel),("ink on paper",ink,paper),("ink on the chosen row",ink,pick),("notes on a panel",dim,panel),("notes on the bar",dim,bar),("notes on the chosen row",dim,pick),
                ("good",cyan,panel),("bad",gold,panel),("a button",white,copper),("a link",copper,panel)})Expect(Contrast(text,back)>=4.5,$"{(dark?"dark":"light")}: {name} {Contrast(text,back):F1}");
            foreach(var tint in Series.Append(second).Append(mark))Expect(Contrast(tint,panel)>=3,$"{(dark?"dark":"light")}: line {tint.ToHtml(false)} {Contrast(tint,panel):F1}");
        }
        preview=false;UseTheme(true);KeepSettings();UseTheme(false);OpenAudio();Expect(dusk,"the theme is kept");preview=true;
        GD.Print("Figures, studios, models, studies and themes: "+ok);GetTree().Quit(ok?0:1);
    }
}
