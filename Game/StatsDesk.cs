using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// Statistics: every figure of every studio and model. The screens draw what Domain/Stats.cs lists and know no figure by name.
public partial class Main {
    string statCode="share",sortBy="made",traitView="Обзор";
    bool sortUp;
    int litFirm=-1,modelFilter,branchView;
    object chosenKey,pinnedKey;
    // A figure and the studios as the screens see them. Studio 0 is the player. Each campaign fills its own board.
    sealed record Metric(string Code,string Group,string Name,string Unit,string About,bool Plain);
    sealed class Board {
        public string[] Groups,Names;
        public bool[] Closed;
        public Metric[] All;
        public Func<int,Metric,double> Now;
        public Func<int,Metric,(int Month,double Value)[]> Past;
        public Func<string,double,string> Say;
        public int Last; // the month closed most recently
        public string Title="Показатели",Goal="";
        public bool Over;
        public Action<string,int> Gauge; // opens a figure with the line of a studio
        public Action<int> Card;
        public Action Restart;
    }
    Board OldBoard()=>new(){Groups=Figures.Groups,Names=w.Firms.Select((f,i)=>i==0?"Вы":f.Name).ToArray(),Closed=w.Firms.Select(f=>f.Closed).ToArray(),
        All=Figures.Firms.Where(w.Shown).Select(g=>new Metric(g.Code,g.Group,g.Name,g.Unit,g.About,g.Plain)).ToArray(),Now=(i,m)=>Figures.Find(m.Code).Read(w,w.Firms[i]),Past=(i,m)=>w.Firms[i].History(Figures.Find(m.Code)),
        Say=Figures.Say,Last=Math.Min(w.Period,w.Months)-1,Title=w.Over?Fate_():"Показатели",Over=w.Over,Gauge=OpenGauge,Card=OpenStudio,Restart=()=>reset=true,
        Goal=w.Over?"":Aim(w.Me.Goal) is var aim?"Ваша цель: "+char.ToLower(aim.Name[0])+aim.Name[1..]+".":""};
    string Who(Firm f)=>f==w.Me?"Вы":f.Name;
    // The player is always copper, the studio under study blue, the rest stay in the background.
    Color FirmTint(int id)=>id==0?copper:litFirm==id?second:mark;
    void OpenGauge(string code,int firm=-1){Go(3);statCode=code;litFirm=firm>0?firm:-1;}
    void OpenStudio(int id){Go(3);rivalTab=0;compareFirm=Math.Clamp(id,0,w.Firms.Count-1);}
    // Buttons in a row that go on to the next line. Returns the first free line.
    int Chips(IEnumerable<(string Name,bool On,Action Act)> chips,int x0,int y,int right){
        int x=x0;
        foreach(var (name,on,act) in chips){int width=(int)Len(sans,name,15)+30;if(x+width>right&&x>x0){x=x0;y+=40;}Button(name,x,y,width,34,act,on);x+=width+6;}
        return y+40;
    }
    static (int Id,double Value)[] Ranks(Board b,Metric m)=>b.Names.Select((_,i)=>(Id:i,Value:b.Closed[i]?0:b.Now(i,m))).OrderBy(v=>b.Closed[v.Id]).ThenByDescending(v=>v.Value).ToArray();

    void RatingTab()=>Rating(OldBoard());
    // How many months the chart shows, 0 for all of them.
    int span;
    void Rating(Board b){
        var g=b.All.FirstOrDefault(v=>v.Code==statCode)??b.All[0];var ranks=Ranks(b,g);int firms=b.Names.Length;if(litFirm>=firms)litFirm=-1;
        List(b.Title);
        foreach(string group in b.Groups){
            var here=b.All.Where(v=>v.Group==group).ToArray();int judged=here.Count(v=>!v.Plain);if(here.Length==0)continue;
            int first=here.Count(v=>!v.Plain&&Ranks(b,v)[0] is var top&&top.Id==0&&top.Value>0);
            if(b.All.Select(v=>v.Group).Distinct().Count()>7){Slim(group,first>0?$"{first} из {judged}":"",g.Group==group,()=>{statCode=here[0].Code;},cyan,first>0?$"Вы первые в {first} из {judged}":"");continue;}
            Item(group,"",first>0?$"Вы первые в {first} из {judged}":Count(here.Length,"показатель","показателя","показателей"),g.Group==group,()=>{statCode=here[0].Code;});
        }
        Mid(g.Name,g.About);
        int y=Chips(b.All.Where(v=>v.Group==g.Group).Select(v=>(v.Name,v==g,(Action)(()=>statCode=v.Code))),midX,Top+92,midX+midW)+4;
        (string Name,int Months)[] spans=b.Last>40?[("Год",12),("3 года",36),("Всё время",0)]:[("Год",12),("Всё время",0)];if(spans.All(v=>v.Months!=span))span=0;
        int right=midX+midW;foreach(var (name,months) in spans.Reverse()){int width=(int)Len(sans,name,15)+36;right-=width;Button(name,right,Top+18,width,34,()=>span=months,span==months);right-=6;}
        var lines=Enumerable.Range(0,firms).Select(i=>(Id:i,Points:b.Past(i,g).Where(p=>span==0||p.Month>=b.Last-span).ToArray())).Where(l=>l.Points.Length>1).ToArray();
        int bottom=Top+High-76;double now=b.Now(0,g);
        if(lines.Any(l=>l.Points.Any(p=>p.Value!=0)))Lines(b,g,lines,y+14,bottom-28);
        else if(ranks.Any(r=>r.Value!=0)){Bars(ranks.Where(r=>!b.Closed[r.Id]).Select(r=>(b.Names[r.Id],Math.Max(0,r.Value),b.Say(g.Unit,r.Value),r.Id==0)).ToArray(),y+36,46,170);Put(sans,"График появится через два месяца.",midX,bottom,15,dim);}
        else Put(sans,"Здесь пока у всех ноль.",midX,y+36,16,dim);
        int place=1+ranks.Count(r=>r.Value>now);var mine=b.Past(0,g);var past=mine.Where(p=>p.Month<=b.Last-12).ToArray();
        Strip(("Сейчас у вас",b.Say(g.Unit,now),null),("Место",b.Closed[0]||g.Plain?"—":$"{place}-е из {firms}",place==1&&now>0&&!g.Plain?cyan:(Color?)null),("Год назад",past.Length>0?b.Say(g.Unit,past[^1].Value):"—",null),(g.Plain?"Самый большой месяц":"Лучший месяц",mine.Length>0?MonthName(mine.MaxBy(p=>p.Value).Month):"—",null));
        Live("Все студии");int lx=LiveX+14;
        foreach(var (id,value) in ranks){
            var box=new Rect2(lx,liveY,LiveW-28,38);bool on=id>0&&litFirm==id,hover=box.HasPoint(pointer),shut=b.Closed[id];
            if(on||hover)Box(lx,liveY,LiveW-28,38,on?pick:over,on?copper:over,9);
            Dot(lx+14,liveY+19,5,FirmTint(id));string text=shut?"закрылась":b.Say(g.Unit,value);
            Put(id==0?bold:sans,b.Names[id],lx+28,liveY+25,16,shut?faint:ink);Put(mono,text,LiveX+LiveW-26-Len(mono,text,15),liveY+25,15,shut?faint:ink);
            Link(box,"Линия: "+b.Names[id],()=>litFirm=id==0||litFirm==id?-1:id);liveY+=42;
        }
        liveY+=6;if(litFirm>0){int lit=litFirm;LiveLink("Всё о студии "+b.Names[lit],()=>b.Card(lit));}else Say("Нажмите на студию, чтобы выделить её на графике.");
        if(g.Code=="share"&&b.Goal!=""&&liveY<Top+High-90)Say(b.Goal);
        Foot(b.Over?b.Title:b.Closed[0]?"Студия закрылась":g.Plain?$"{g.Name}: {b.Say(g.Unit,now)}":$"{g.Name}: вы на {place}-м месте из {firms}",!b.Closed[0],b.Over&&b.Restart!=null?("Новая игра",b.Restart,true):("Всё о вашей студии",()=>b.Card(0),true));
    }
    // One line for every studio, names at the right end. The pointer shows the figures of a month.
    void Lines(Board b,Metric g,(int Id,(int Month,double Value)[] Points)[] lines,int y,int bottom){
        int first=lines.Min(l=>l.Points[0].Month),last=lines.Max(l=>l.Points[^1].Month);double top=lines.Max(l=>l.Points.Max(p=>p.Value)),low=Math.Min(0,lines.Min(l=>l.Points.Min(p=>p.Value)));
        // Points of tests start far from zero, so their axis does too.
        if(g.Unit=="б"){low=lines.SelectMany(l=>l.Points).Where(p=>p.Value>0).Select(p=>p.Value).DefaultIfEmpty(0).Min();low=Math.Max(0,Math.Floor((low-30)/50)*50);}
        double step=Nice((top-low)/4);top=Math.Max(low+step,Math.Ceiling(top/step-1e-9)*step);low=Math.Floor(low/step)*step;
        const int side=66,names=104;float left=midX+side,width=midW-side-names,h=bottom-y;
        float X(int m)=>left+width*(m-first)/(float)Math.Max(1,last-first);float Y(double v)=>bottom-(float)(h*(Math.Clamp(v,low,top)-low)/(top-low));
        for(double v=low;v<=top+step/2;v+=step){R(left,Y(v),width,1,Math.Abs(v)<step/100?sand:rule);string s=Math.Abs(v)<step/100?"0":b.Say(g.Unit=="$"?"":g.Unit,v);int size=13;while(size>10&&Len(sans,s,size)>side-8)size--;Put(sans,s,left-8-Len(sans,s,size),Y(v)+5,size,dim);}
        bool years=last-first>18;int skip=last-first>84?2:1;
        for(int m=first;m<=last;m++){
            var date=Origin.AddMonths(m);if(years?date.Month!=1||(date.Year-2019)%skip!=0:(m-first)%2!=0)continue;
            string s=years?date.Year.ToString():MonthTick(m);if(X(m)+Len(sans,s,13)>left+width+20)continue;Put(sans,s,X(m),bottom+20,13,dim);
        }
        foreach(var (id,points) in lines.OrderBy(l=>l.Id==0?2:l.Id==litFirm?1:0)){
            var tint=FirmTint(id);bool strong=tint!=mark;var path=points.Where(p=>g.Unit!="б"||p.Value>0).Select(p=>new Vector2(X(p.Month),Y(p.Value))).ToArray();
            if(path.Length>1)DrawPolyline(path,strong?tint:new Color(tint,.6f),strong?3:1.6f,true);if(path.Length>0)Dot(path[^1].X,path[^1].Y,strong?4.5f:3,tint);
        }
        // Names move apart when lines end close to each other.
        var tags=lines.Where(l=>l.Points[^1].Month>=last-1).Select(l=>(l.Id,At:Y(l.Points[^1].Value))).OrderBy(t=>t.At).ToArray();float free=y-10;
        var spots=new float[tags.Length];for(int i=0;i<tags.Length;i++){spots[i]=Math.Max(tags[i].At,free);free=spots[i]+17;}
        for(int i=tags.Length-1,limit=bottom+4;i>=0;i--){spots[i]=Math.Min(spots[i],limit);limit=(int)spots[i]-17;}
        for(int i=0;i<tags.Length;i++){int id=tags[i].Id;bool strong=FirmTint(id)!=mark;Put(strong?bold:sans,Cut(sans,b.Names[id],names-14,14),left+width+12,spots[i]+5,14,strong?ink:dim);}
        if(!new Rect2(left-6,y-6,width+12,h+12).HasPoint(pointer))return;
        int month=first+(int)Math.Round((pointer.X-left)/width*(last-first));month=Math.Clamp(month,first,last);R(X(month),y,1,h,copper);
        var rows=lines.Select(l=>(l.Id,Value:l.Points.Where(p=>p.Month==month).Select(p=>(double?)p.Value).FirstOrDefault())).Where(r=>r.Value!=null).OrderByDescending(r=>r.Value).ToArray();
        int bw=208,bh=38+rows.Length*22;float bx=X(month)+14+bw>left+width+names?X(month)-14-bw:X(month)+14,by=y+4;Box(bx,by,bw,bh,panel,edge,10);
        Put(bold,Capital(MonthName(month)),bx+12,by+22,14,ink);float line=by+44;
        foreach(var r in rows){Dot(bx+17,line-5,4,FirmTint(r.Id));Put(sans,b.Names[r.Id],bx+28,line,14,ink);string s=b.Say(g.Unit,r.Value.Value);Put(bold,s,bx+bw-12-Len(bold,s,14),line,14,ink);line+=22;}
    }
    // Two columns of figures of one studio: name, shape of the history, value and place. A press opens the chart.
    void Card(Board b,int id,Metric[] rows){
        int half=(rows.Length+1)/2,col=(midW-28)/2,top=Top+128,gap=Math.Min(42,(Top+High-16-top)/half);bool shut=b.Closed[id];
        for(int i=0;i<rows.Length;i++){
            var g=rows[i];int x=midX+i/half*(col+28),y=top+i%half*gap;double v=b.Now(id,g);var box=new Rect2(x-6,y,col+12,gap);
            if(box.HasPoint(pointer))Box(x-6,y+1,col+12,gap-2,over,over,8);R(x,y+gap-1,col,1,rule);
            int place=1+Enumerable.Range(0,b.Names.Length).Count(o=>o!=id&&!b.Closed[o]&&b.Now(o,g)>v);string text=shut?"—":b.Say(g.Unit,v);
            Put(sans,Cut(sans,g.Name,150,15),x,y+gap/2+5,15,ink);float room=Math.Min(42,x+col-36-Len(bold,text,15)-8-(x+152));if(room>=16)Spark(b.Past(id,g),x+152,y+8,room,gap-16);
            Put(bold,text,x+col-36-Len(bold,text,15),y+gap/2+5,15,ink);if(!shut&&v>0&&!g.Plain)Put(sans,place+"-е",x+col-Len(sans,place+"-е",14),y+gap/2+5,14,place==1?cyan:dim);
            Link(box,"График: "+g.Name,()=>b.Gauge(g.Code,id));Tip(x-6,y,col+12,gap,g.About);
        }
    }
    static double Nice(double v){if(v<=0)return 1;double p=Math.Pow(10,Math.Floor(Math.Log10(v))),k=v/p;return Math.Max(k<=1?p:k<=2?2*p:k<=2.5?2.5*p:k<=5?5*p:10*p,p>=1?1:p);}

    void StudiosTab(){
        var a=w.Me;compareFirm=Math.Clamp(compareFirm,0,w.Firms.Count-1);List("Студии");
        for(int i=0;i<w.Firms.Count;i++){int k=i;var v=w.Firms[i];Item(i==0?"Ваша студия":v.Name,v.Closed?"закрылась":i>0&&w.Nemesis==v.Name?"соперник":"",i==0?v.Name=="Ваша студия"?"Все ваши числа":v.Name:Rivals.Find(v.Name)?.Title??"Студия",compareFirm==i,()=>compareFirm=k,v.Closed?gold:copper);}
        var f=w.Firms[compareFirm];var habit=Rivals.Find(f.Name);
        Mid(f==a?w.Labs?f.Name:"Ваша студия":f.Name,f.Closed?"Студия закрылась и больше не продаёт модели.":f==a?"Все числа вашей студии. Место показано среди всех студий.":habit?.Habit??"");
        var b=OldBoard();Card(b,compareFirm,b.All.Where(g=>g.Code=="niches"||!g.Code.StartsWith("niche",StringComparison.Ordinal)&&!g.Code.StartsWith("skill",StringComparison.Ordinal)).ToArray());
        Live(f==a?"Где вы сильны":"Что о ней известно");
        var mine=f.Listings.Where(l=>(l.Bill??l.Last)?.Clients>0).OrderByDescending(l=>(l.Bill??l.Last).Clients).Take(4).ToArray();
        if(mine.Length>0)Rows("Клиенты в нишах",mine.Select(l=>(Niches.All[l.Niche].Name,Num((l.Bill??l.Last).Clients),w.Leader(l.Niche)==f?glow:(Color?)null)).ToArray());
        var best=w.Labs?Enumerable.Range(0,Niches.Skills.Length).Where(s=>w.Best(f,s)>0).OrderByDescending(s=>w.Best(f,s)).Take(4).ToArray():[];
        if(best.Length>0)Rows("Сила моделей",best.Select(s=>(Niches.Skills[s],Force(w.Best(f,s)),w.Crowns[s]?.Firm==f.Name?glow:(Color?)null)).ToArray());
        var news=f==a?[]:w.Log.AsEnumerable().Reverse().Where(l=>(l.Text.StartsWith(f.Name+" ")||l.Text.Contains("("+f.Name+")"))&&Story(l).Weight>0).Take(liveY<Top+260?2:1).ToArray();
        foreach(var n in news)if(liveY<Top+High-130){Say(Brief(n.At)+". "+Capital(Story(n).Text.Replace(f.Name+" ","")));liveY+=4;}
        if(mine.Length+best.Length+news.Length==0)Say(f==a?"Числа появятся, когда вы начнёте продавать.":"Студия только начинает.");
        if(f.Nets.Count>0)LiveLink(f==a?"Все ваши модели в таблице":"Модели студии",()=>{Go(3);rivalTab=3;modelFilter=f==a?1:3;chosenKey=null;});
        if(f!=a&&w.Labs&&!f.Closed&&w.Nemesis!=f.Name&&w.NemesisBlock(f.Name)==""&&liveY<Top+High-30)LiveLink("Сделать главным соперником",()=>w.Challenge(f.Name));
        Foot(f.Closed?"Студия закрылась":f==a?"Нажмите на число, чтобы увидеть его по месяцам":f.Revenue>a.Revenue?"Эта студия продаёт больше вас":"Вы продаёте больше",f.Closed||f.Revenue<=a.Revenue,w.Labs&&OpenAt(3)?("Сравнить модели",ShowRace,true):default);
    }
    // The shape of a history without numbers.
    void Spark((int Month,double Value)[] points,float x,float y,float width,float h){
        if(points.Length<3)return;if(points.Length>36)points=points[^36..];double top=points.Max(p=>p.Value),low=Math.Min(0,points.Min(p=>p.Value));if(top-low<=0)return;
        DrawPolyline(points.Select((p,i)=>new Vector2(x+width*i/(points.Length-1),y+h-(float)(h*(p.Value-low)/(top-low)))).ToArray(),mark,1.6f,true);
    }

    // Models of the world as the table sees them. Key is the model itself. Good marks figures where more is better, Worded those that are words.
    sealed record Column(string Code,string Group,string Name,string Unit,string About,bool Good,bool Worded);
    sealed record Entry(int Firm,object Key,string Title,string About,bool Sold,int Made,double[] Values);
    sealed class Album {
        public string[] Firms,Overview;
        public Column[] Columns; // the first one is the date
        public Entry[] All;
        public Func<int,double,string> Say;
        public Action<Entry> Open;
        public Action<int> Card;
        public int Firm; // the studio that the third filter keeps
        public string OpenName="Открыть модель";
    }
    void ModelsTab(){
        var traits=Figures.Models.Where(w.Shown).ToArray();compareFirm=Math.Clamp(compareFirm,0,w.Firms.Count-1);
        Catalog(new(){Firms=w.Firms.Select(Who).ToArray(),Overview=["size","strength","crowns","clients","sales","cost"],
            Columns=traits.Select(t=>new Column(t.Code,t.Group,t.Name,t.Unit,t.About,t.Unit=="б"||t.Code is "clients" or "sales" or "crowns",t.Text!=null)).ToArray(),
            All=w.AllModels().Select(m=>new Entry(w.Firms.IndexOf(m.Firm),m.Net,NetTitle(m.Net),$"{(m.Firm==w.Me?"Ваша модель":m.Firm.Name)}, {NetName(m.Net.Plan).ToLower()}.",m.Firm.Listings.Any(l=>m.Firm.Nets[l.Net]==m.Net),m.Net.Made,traits.Select(t=>t.Read(w,m.Firm,m.Net)).ToArray())).ToArray(),
            Say=(t,v)=>Figures.Say(traits[t],v),Open=m=>{Go(12);ownModel=w.Me.Nets.Count-1-w.Me.Nets.IndexOf((Net)m.Key);},Card=OpenStudio,Firm=compareFirm});
    }
    // The table of all models. Heads sort, a row opens the card, a second model can be put beside it.
    void Catalog(Album c){
        var all=c.All;if(modelFilter==3&&c.Firm==0)modelFilter=1;var list=all.Where(m=>modelFilter switch{1=>m.Firm==0,2=>m.Sold,3=>m.Firm==c.Firm,_=>true}).ToArray();
        Mid("Все модели",all.Length==0?"Модели появятся после первого обучения.":$"{Count(all.Length,"модель","модели","моделей")} в мире. Нажмите на заголовок для сортировки.",true);
        string[] views=["Обзор",..c.Columns.Skip(1).Select(t=>t.Group).Distinct()];if(!views.Contains(traitView))traitView="Обзор";
        int[] columns=[0,..traitView=="Обзор"?c.Overview.Select(o=>Array.FindIndex(c.Columns,t=>t.Code==o)).Where(t=>t>0):Enumerable.Range(1,c.Columns.Length-1).Where(t=>c.Columns[t].Group==traitView).Take(8)];
        void Filter(int id){modelFilter=id;scroll=0;}
        Chips([("Все",modelFilter==0,()=>Filter(0)),modelFilter==3?(c.Firms[c.Firm],true,()=>{}):("Мои",modelFilter==1,()=>Filter(1)),("В продаже",modelFilter==2,()=>Filter(2))],midX,Top+92,midX+420);
        int right=views.Sum(v=>(int)Len(sans,v,15)+36);Chips(views.Select(v=>(v,traitView==v,(Action)(()=>traitView=v))),midX+midW-right+6,Top+92,midX+midW+10);
        const int nameW=180,firmW=104;int step=(midW-nameW-firmW)/columns.Length,y=Top+158;
        void Head(string name,string code,float x,float width,bool end){
            bool on=sortBy==code;string text=Cut(on?bold:sans,name,width-(on?16:4),14);float len=Len(on?bold:sans,text,14)+(on?14:0),at=end?x+width-len:x;var box=new Rect2(x,y-20,width,30);
            Put(on?bold:sans,text,at,y,14,on||box.HasPoint(pointer)?ink:dim);
            if(on){float cx=at+len-6,cy=y-5;DrawColoredPolygon(sortUp?[new(cx-4,cy+2),new(cx+4,cy+2),new(cx,cy-3)]:[new(cx-4,cy-2),new(cx+4,cy-2),new(cx,cy+3)],copper);}
            Link(box,"Сортировка: "+name,()=>{if(sortBy==code)sortUp=!sortUp;else{sortBy=code;sortUp=code is "name" or "firm";}scroll=0;});if(Len(sans,name,14)>width-4)Tip((int)x,y-20,(int)width,30,name);
        }
        Head("Модель","name",midX,nameW,false);Head("Студия","firm",midX+nameW,firmW,false);for(int i=0;i<columns.Length;i++)Head(c.Columns[columns[i]].Name,c.Columns[columns[i]].Code,midX+nameW+firmW+i*step+6,step-6,true);
        R(midX,y+12,midW,1,edge);y+=16;
        int by=Array.FindIndex(c.Columns,t=>t.Code==sortBy);
        IOrderedEnumerable<Entry> Words(Func<Entry,string> text)=>sortUp?list.OrderBy(text):list.OrderByDescending(text);
        var sorted=sortBy=="name"?Words(m=>m.Title):by<0?Words(m=>c.Firms[m.Firm]):list.OrderBy(m=>double.IsNaN(m.Values[by])).ThenBy(m=>m.Values[by]*(sortUp?1:-1));
        var rows=sorted.ThenByDescending(m=>m.Made).ToArray();
        const int per=9,h=38;int from=Turn(rows.Length,per,midX,Top+High-46);
        var best=columns.Select(t=>c.Columns[t].Good?all.Select(m=>m.Values[t]).Where(v=>!double.IsNaN(v)).DefaultIfEmpty(0).Max():double.NaN).ToArray();
        if(all.All(m=>m.Key!=chosenKey))chosenKey=rows.FirstOrDefault()?.Key;if(all.All(m=>m.Key!=pinnedKey))pinnedKey=null;
        foreach(var m in rows.Skip(from).Take(per)){
            var box=new Rect2(midX-10,y,midW+20,h);bool on=m.Key==chosenKey,mine=m.Firm==0;
            if(on||box.HasPoint(pointer))Box(midX-10,y+1,midW+20,h-2,on?pick:over,on?copper:over,8);else R(midX,y+h-1,midW,1,rule);
            Put(bold,Cut(bold,m.Title,nameW-12,15),midX,y+25,15,mine?copper:ink);Put(sans,Cut(sans,c.Firms[m.Firm],firmW-8,15),midX+nameW,y+25,15,mine?copper:dim);
            for(int i=0;i<columns.Length;i++){double v=m.Values[columns[i]];string full=c.Say(columns[i],v),s=Cut(sans,full,step-8,15);bool top=v>0&&v==best[i];Put(top?bold:sans,s,midX+nameW+firmW+(i+1)*step-Len(top?bold:sans,s,15),y+25,15,top?cyan:double.IsNaN(v)?faint:ink);if(s!=full)Tip(midX+nameW+firmW+i*step,y,step,h,full);}
            Link(box,"Модель: "+m.Title,()=>chosenKey=m.Key);y+=h;
        }
        if(rows.Length==0)Cell("Здесь пока нет ни одной модели.",0,y+30,false,dim);
        var card=all.FirstOrDefault(m=>m.Key==chosenKey);Live(card?.Title??"Модель");
        if(card==null){Say("Выберите модель в таблице.");Foot("Моделей пока нет",true);return;}
        var pinned=pinnedKey!=null&&pinnedKey!=chosenKey?all.First(m=>m.Key==pinnedKey):null;var every=Enumerable.Range(0,c.Columns.Length);
        bool Has(double v)=>!double.IsNaN(v)&&v!=0;
        if(pinned==null){
            Say(card.About);liveY+=4;
            Rows("",every.Where(t=>Has(card.Values[t])||c.Columns[t].Worded&&card.Values[t]==0&&c.Say(t,0)!="нет").OrderBy(t=>c.Columns[t].Unit=="б").Take(16).Select(t=>(c.Columns[t].Name,c.Say(t,card.Values[t]),(Color?)null)).ToArray());
        }else{
            var both=every.Where(t=>Has(card.Values[t])||Has(pinned.Values[t]));int room=(Top+High-10-liveY-26)/35;if(both.Count()>room)both=both.OrderByDescending(t=>c.Columns[t].Good).Take(room).Order();
            Versus(card.Title,pinned.Title,both.Select(t=>(c.Columns[t].Name,c.Say(t,card.Values[t]),c.Say(t,pinned.Values[t]),!c.Columns[t].Good?0:card.Values[t]>pinned.Values[t]||double.IsNaN(pinned.Values[t])?1:card.Values[t]<pinned.Values[t]||double.IsNaN(card.Values[t])?2:0)).ToArray());
        }
        var compare=pinnedKey==null?("Сравнить с другой",(Action)(()=>{pinnedKey=chosenKey;note="Теперь выберите вторую модель в таблице.";}),rows.Length>1):("Убрать сравнение",()=>pinnedKey=null,true);
        Foot(pinned!=null?"Сильная сторона отмечена зелёным":pinnedKey!=null?"Выберите вторую модель":Count(rows.Length,"модель","модели","моделей")+" в таблице",true,compare,card.Firm==0?(c.OpenName,()=>c.Open(card),true):("Всё о студии",()=>c.Card(card.Firm),true));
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
        w=Session.New(73).Race;opened=2;while(w.Period<50){Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));}pace=0;
        await Press("Статистика");Expect(page==3&&rivalTab==1,"rating opens first");
        foreach(string group in Figures.Groups){await PressLast(group);Expect(Figures.Find(statCode).Group==group,group);}
        await Press("Деньги");await Press("Доход за месяц");Expect(statCode=="income","figure");await Press("Год");Expect(span==12,"last year");await Press("Всё время");
        await Press("Линия: OpenAI");Expect(litFirm==1,"line of a rival");await Press("Всё о студии OpenAI");Expect(rivalTab==0&&compareFirm==1,"studio");
        await Press("График: Всего продаж");Expect(rivalTab==1&&statCode=="sales"&&litFirm==1,"from a figure to its chart");
        await Press("Все модели");Expect(rivalTab==3,"models");await Press("Мои");Expect(chosenKey==null||w.AllModels().Any(m=>(object)m.Net==chosenKey),"filter");
        await Press("Все");await Press("Сортировка: Сила");var strong=w.AllModels().Where(m=>m.Net.Power!=null).MaxBy(m=>Figures.Of("strength").Read(w,m.Firm,m.Net));
        await Press("Модель: "+NetTitle(strong.Net));Expect(chosenKey==strong.Net,"the strongest model is on the first page");
        await Press("Сравнить с другой");var other=w.AllModels().Where(m=>m.Net!=strong.Net&&m.Net.Power!=null).MaxBy(m=>Figures.Of("strength").Read(w,m.Firm,m.Net));
        await Press("Модель: "+NetTitle(other.Net));Expect(pinnedKey==strong.Net&&chosenKey==other.Net,"two models");await Press("Убрать сравнение");Expect(pinnedKey==null,"comparison closed");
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
