using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// Statistics: every figure of every studio and model. The screens draw what Domain/Stats.cs lists and know no figure by name.
public partial class Main {
    string statCode="share",sortBy="made",traitView="Обзор";
    bool sortUp;
    int litFirm=-1,modelFilter;
    object chosenKey,pinnedKey;
    // A figure and the studios as the screens see them. The place of the player is ownSeat: the first one, in a match any of the first four.
    sealed record Metric(string Code,string Group,string Name,string Unit,string About,bool Plain);
    sealed class Board {
        public string[] Groups,Names;
        public bool[] Closed;
        public Metric[] All;
        public Func<int,Metric,double> Now;
        public Func<int,Metric,(int Month,double Value)[]> Past;
        public Func<string,double,string> Say;
        public int Last; // the month closed most recently
        public Action<string,int> Gauge; // opens a figure with the line of a studio
        public Action<int> Card;
    }
    // Every studio keeps its colour on every chart. When one is chosen, the others step back.
    // The own studio is copper on every computer, so in a match the first colour changes places with the own one.
    static int ownSeat;
    // Eight colours for ten studios, or thirteen in a match: the last ones share a colour with another rival, never with a player, and are told apart by a ring and a broken line.
    static Color FirmTint(int id)=>Series[id==ownSeat?0:id==0?ownSeat:Twin_(id)?4+id%4:id];
    static bool Twin_(int id)=>id>=Series.Length;
    // The thirteenth studio is the third one with its colour: a point stands inside its ring.
    static bool Third(int id)=>id>=Series.Length+4;
    void FirmDot(float x,float y,float r,int id,Color? tint=null){Dot(x,y,r,tint??FirmTint(id));if(Twin_(id))Dot(x,y,r*(Third(id)?.66f:.5f),panel);if(Third(id))Dot(x,y,r*.33f,tint??FirmTint(id));}
    void FirmLine(Vector2[] path,int id,Color tint,float width){
        if(!Twin_(id)){DrawPolyline(path,tint,width,true);return;}
        float dash=Third(id)?3:8,gap=Third(id)?4:5,gone=0;
        for(int i=1;i<path.Length;i++){
            float all=path[i-1].DistanceTo(path[i]),at=0;
            while(at<all){float place=gone%(dash+gap),step=Math.Min(all-at,place<dash?dash-place:dash+gap-place);if(place<dash)DrawLine(path[i-1].Lerp(path[i],at/all),path[i-1].Lerp(path[i],(at+step)/all),tint,width,true);at+=Math.Max(step,.01f);gone+=Math.Max(step,.01f);}
        }
    }
    bool Lit(int id)=>litFirm<0||id==ownSeat||id==litFirm;
    Color Shown(int id)=>Lit(id)?FirmTint(id):new Color(FirmTint(id),.25f);
    // Buttons in a row that go on to the next line. Returns the first free line.
    int Chips(IEnumerable<(string Name,bool On,Action Act)> chips,int x0,int y,int right){
        int x=x0;
        foreach(var (name,on,act) in chips){int width=(int)Len(sans,name,15)+30;if(x+width>right&&x>x0){x=x0;y+=40;}Button(name,x,y,width,34,act,on);x+=width+6;}
        return y+40;
    }
    static (int Id,double Value)[] Ranks(Board b,Metric m)=>b.Names.Select((_,i)=>(Id:i,Value:b.Closed[i]?0:b.Now(i,m))).OrderBy(v=>b.Closed[v.Id]).ThenByDescending(v=>v.Value).ToArray();

    // How many months the chart shows, 0 for all of them.
    int span;
    // Ways to draw a figure. Layers and the circle need figures that add up to a whole.
    string kind="Линии";
    static bool Whole(Metric m)=>m.Unit is not ("б" or "парам.")&&(m.Unit!="%"||m.Code=="part")&&m.Code is not ("profit" or "cash" or "first" or "tools");
    void Rating(Board b){
        var g=b.All.FirstOrDefault(v=>v.Code==statCode)??b.All[0];var ranks=Ranks(b,g);int firms=b.Names.Length;if(litFirm>=firms)litFirm=-1;
        List("Показатели");int groups=b.All.Select(v=>v.Group).Distinct().Count();slim=Math.Min(48,(High-66)/Math.Max(1,groups));
        foreach(string group in b.Groups){
            var here=b.All.Where(v=>v.Group==group).ToArray();int judged=here.Count(v=>!v.Plain);if(here.Length==0)continue;
            int first=here.Count(v=>!v.Plain&&Ranks(b,v)[0] is var top&&top.Id==ownSeat&&top.Value>0);
            if(groups>7){Slim(group,first>0?$"{first} из {judged}":"",g.Group==group,()=>{statCode=here[0].Code;},cyan,first>0?$"Вы первые в {first} из {judged}":"");continue;}
            Item(group,"",first>0?$"Вы первые в {first} из {judged}":Count(here.Length,"показатель","показателя","показателей"),g.Group==group,()=>{statCode=here[0].Code;});
        }
        slim=48;Mid(g.Name,g.About);
        int y=Chips(b.All.Where(v=>v.Group==g.Group).Select(v=>(v.Name,v==g,(Action)(()=>statCode=v.Code))),midX,Top+92,midX+midW)+4;
        (string Name,int Months)[] spans=b.Last>40?[("Год",12),("3 года",36),("Всё время",0)]:[("Год",12),("Всё время",0)];if(spans.All(v=>v.Months!=span))span=0;
        int right=midX+midW;foreach(var (name,months) in spans.Reverse()){int width=(int)Len(sans,name,15)+36;right-=width;Button(name,right,Top+18,width,34,()=>span=months,span==months);right-=6;}
        var lines=Enumerable.Range(0,firms).Select(i=>(Id:i,Points:b.Past(i,g).Where(p=>span==0||p.Month>=b.Last-span).ToArray())).Where(l=>l.Points.Length>1).ToArray();
        int bottom=Top+High-76;double now=b.Now(ownSeat,g);
        bool whole=Whole(g)&&ranks.All(r=>r.Value>=0);string[] kinds=whole?["Линии","Слои","Столбцы","Круг","Места"]:["Линии","Столбцы","Места"];string shape=kinds.Contains(kind)?kind:"Линии";
        Put(sans,"Вид графика",midX,y+20,14,dim);y=Chips(kinds.Select(v=>(v,v==shape,(Action)(()=>kind=v))),midX+(int)Len(sans,"Вид графика",14)+14,y-2,midX+midW)+2;
        bool some=lines.Any(l=>l.Points.Any(p=>p.Value!=0));var alive=ranks.Where(r=>!b.Closed[r.Id]).ToArray();
        if(some&&shape=="Линии")Lines(b,g,lines,y+14,bottom-28);else if(some&&shape=="Слои")Layers(b,g,lines,y+14,bottom-28);else if(some&&shape=="Места")Places(b,g,lines,y+14,bottom-28);
        else if(alive.Any(r=>r.Value>0)&&shape=="Круг")Circle(b,g,alive.Where(r=>r.Value>0).ToArray(),y,bottom);
        else if(alive.Any(r=>r.Value!=0)){FirmBars(b,g,alive,y+30,Math.Min(48,(bottom-y-40)/alive.Length));if(!some)Put(sans,"График по месяцам появится через два месяца.",midX,bottom-6,14,dim);}
        else Put(sans,"Здесь пока у всех ноль.",midX,y+36,16,dim);
        int place=1+ranks.Count(r=>r.Value>now);var mine=b.Past(ownSeat,g);var past=mine.Where(p=>p.Month<=b.Last-12).ToArray();
        Strip(("Сейчас у вас",b.Say(g.Unit,now),null),("Место",b.Closed[ownSeat]||g.Plain?"—":$"{place}-е из {firms}",place==1&&now>0&&!g.Plain?cyan:(Color?)null),("Год назад",past.Length>0?b.Say(g.Unit,past[^1].Value):"—",null),(g.Plain?"Самый большой месяц":"Лучший месяц",mine.Length>0?Dates.Name(mine.MaxBy(p=>p.Value).Month):"—",null));
        Live("Все студии");int lx=LiveX+14,tall=Math.Min(42,(Top+High-66-liveY)/Math.Max(1,ranks.Length));
        foreach(var (id,value) in ranks){
            var box=new Rect2(lx,liveY,LiveW-28,tall-4);bool on=id!=ownSeat&&litFirm==id,hover=box.HasPoint(pointer),shut=b.Closed[id];float mid=liveY+tall/2f-2;
            if(on||hover)Box(lx,liveY,LiveW-28,tall-4,on?pick:over,on?copper:over,9);
            FirmDot(lx+14,mid,6,id);string text=shut?"закрылась":b.Say(g.Unit,value);
            Put(id==ownSeat?bold:sans,b.Names[id],lx+28,mid+6,16,shut?faint:ink);Put(mono,text,LiveX+LiveW-26-Len(mono,text,15),mid+6,15,shut?faint:ink);
            Link(box,"Линия: "+b.Names[id],()=>litFirm=id==ownSeat||litFirm==id?-1:id);liveY+=tall;
        }
        liveY+=6;if(litFirm>=0){int lit=litFirm;LiveLink("Всё о студии "+b.Names[lit],()=>b.Card(lit));}else Say("Нажмите на студию, чтобы выделить её на графике.");
        Foot(b.Closed[ownSeat]?"Студия закрылась":g.Plain?$"{g.Name}: {b.Say(g.Unit,now)}":$"{g.Name}: вы на {place}-м месте из {firms}",!b.Closed[ownSeat],("Всё о вашей студии",()=>b.Card(ownSeat),true));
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
            if(years?m%12!=0||m/12%skip!=0:(m-first)%2!=0)continue;
            string s=years?Dates.Year(m).ToString():MonthTick(m);if(X(m)+Len(sans,s,13)>left+width+20)continue;Put(sans,s,X(m),bottom+20,13,dim);
        }
        foreach(var (id,points) in lines.OrderBy(l=>l.Id==ownSeat?2:l.Id==litFirm?1:0)){
            var tint=Shown(id);bool strong=id==ownSeat||id==litFirm;var path=points.Where(p=>g.Unit!="б"||p.Value>0).Select(p=>new Vector2(X(p.Month),Y(p.Value))).ToArray();
            if(path.Length>1)FirmLine(path,id,tint,strong?3.4f:2);if(path.Length>0)FirmDot(path[^1].X,path[^1].Y,strong?5:3.5f,id,tint);
        }
        Tags(b,lines.Where(l=>l.Points[^1].Month>=last-1).Select(l=>(l.Id,Y(l.Points[^1].Value))),left+width+12,y,bottom,names);
        if(!new Rect2(left-6,y-6,width+12,h+12).HasPoint(pointer))return;
        int month=first+(int)Math.Round((pointer.X-left)/width*(last-first));month=Math.Clamp(month,first,last);R(X(month),y,1,h,copper);
        var rows=lines.Select(l=>(l.Id,Value:l.Points.Where(p=>p.Month==month).Select(p=>(double?)p.Value).FirstOrDefault())).Where(r=>r.Value!=null).OrderByDescending(r=>r.Value).ToArray();
        int bw=208,bh=38+rows.Length*22;float bx=X(month)+14+bw>left+width+names?X(month)-14-bw:X(month)+14,by=y+4;Box(bx,by,bw,bh,panel,edge,10);
        Put(bold,Capital(Dates.Name(month)),bx+12,by+22,14,ink);float line=by+44;
        foreach(var r in rows){FirmDot(bx+17,line-5,4,r.Id);Put(sans,b.Names[r.Id],bx+28,line,14,ink);string s=b.Say(g.Unit,r.Value.Value);Put(bold,s,bx+bw-12-Len(bold,s,14),line,14,ink);line+=22;}
    }
    // Names at the right end move apart when lines end close to each other.
    void Tags(Board b,IEnumerable<(int Id,float At)> ends,float x,int y,int bottom,int names){
        var tags=ends.OrderBy(t=>t.At).ToArray();float free=y-10;var spots=new float[tags.Length];
        for(int i=0;i<tags.Length;i++){spots[i]=Math.Max(tags[i].At,free);free=spots[i]+17;}
        for(int i=tags.Length-1,limit=bottom+4;i>=0;i--){spots[i]=Math.Min(spots[i],limit);limit=(int)spots[i]-17;}
        for(int i=0;i<tags.Length;i++){int id=tags[i].Id;bool strong=id==ownSeat||id==litFirm;Put(strong?bold:sans,Cut(sans,b.Names[id],names-14,14),x,spots[i]+5,14,strong?ink:dim);}
    }
    void Ticks(int first,int last,Func<int,float> x,float right,int y){
        bool years=last-first>18;int skip=last-first>84?2:1;
        for(int m=first;m<=last;m++){if(years?m%12!=0||m/12%skip!=0:(m-first)%2!=0)continue;string s=years?Dates.Year(m).ToString():MonthTick(m);if(x(m)+Len(sans,s,13)>right+20)continue;Put(sans,s,x(m),y,13,dim);}
    }
    // Months as columns, studios as layers in them: how the whole grows and who holds it.
    void Layers(Board b,Metric g,(int Id,(int Month,double Value)[] Points)[] lines,int y,int bottom){
        int first=lines.Min(l=>l.Points[0].Month),last=lines.Max(l=>l.Points[^1].Month),count=last-first+1;const int side=66,names=104;float left=midX+side,width=midW-side-names,step=width/count,h=bottom-y;
        var sums=new double[count];foreach(var l in lines)foreach(var p in l.Points)sums[p.Month-first]+=Math.Max(0,p.Value);double each=Nice(sums.Max()/4),top=Math.Max(each,Math.Ceiling(sums.Max()/each-1e-9)*each);
        for(double v=0;v<=top+each/2;v+=each){float at=bottom-(float)(h*v/top);R(left,at,width,1,v==0?sand:rule);string s=v==0?"0":b.Say(g.Unit=="$"?"":g.Unit,v);int size=13;while(size>10&&Len(sans,s,size)>side-8)size--;Put(sans,s,left-8-Len(sans,s,size),at+5,size,dim);}
        var floor=new double[count];var ends=new List<(int,float)>();
        foreach(var (id,points) in lines.OrderBy(l=>l.Id)){
            foreach(var (month,value) in points){
                int i=month-first;if(value<=0)continue;float low=bottom-(float)(h*floor[i]/top);floor[i]+=value;float high=bottom-(float)(h*floor[i]/top);
                DrawRect(new Rect2(left+i*step,high,Math.Max(1,step-(step>5?1:0)),Math.Max(.5f,low-high-(low-high>3?1.5f:0))),Shown(id));if(month>=last&&low-high>1)ends.Add((id,(low+high)/2));
            }
        }
        Tags(b,ends,left+width+12,y,bottom,names);Ticks(first,last,m=>left+(m-first)*step,left+width,bottom+20);
        if(!new Rect2(left,y,width,h).HasPoint(pointer))return;int now=Math.Clamp((int)((pointer.X-left)/step),0,count-1)+first;
        Reading_(b,g,lines,now,left+(now-first+.5f)*step,y,left+width+names,sums[now-first]);
    }
    // The place of every studio month by month.
    void Places(Board b,Metric g,(int Id,(int Month,double Value)[] Points)[] lines,int y,int bottom){
        int first=lines.Min(l=>l.Points[0].Month),last=lines.Max(l=>l.Points[^1].Month),most=lines.Length;const int side=44,names=104;float left=midX+side,width=midW-side-names;y+=6;
        float X(int m)=>left+width*(m-first)/(float)Math.Max(1,last-first);float Y(int place)=>y+(bottom-y-6)*(place-1)/(float)Math.Max(1,most-1);
        for(int i=1;i<=most;i++){R(left,Y(i),width,1,rule);string s=i+"-е";Put(sans,s,left-10-Len(sans,s,13),Y(i)+5,13,dim);}
        var tables=lines.ToDictionary(l=>l.Id,l=>l.Points.ToDictionary(p=>p.Month,p=>p.Value));var ends=new List<(int,float)>();
        var order=Enumerable.Range(first,last-first+1).ToDictionary(m=>m,m=>tables.Where(t=>t.Value.ContainsKey(m)).OrderByDescending(t=>t.Value[m]).ThenBy(t=>t.Key).Select(t=>t.Key).ToList());
        foreach(var l in lines.OrderBy(l=>l.Id==ownSeat?2:l.Id==litFirm?1:0)){
            var path=l.Points.Where(p=>order[p.Month].Contains(l.Id)).Select(p=>new Vector2(X(p.Month),Y(order[p.Month].IndexOf(l.Id)+1))).ToArray();if(path.Length==0)continue;
            bool strong=l.Id==ownSeat||l.Id==litFirm;if(path.Length>1)FirmLine(path,l.Id,Shown(l.Id),strong?5:3);FirmDot(path[^1].X,path[^1].Y,strong?7:5.5f,l.Id,Shown(l.Id));if(l.Points[^1].Month>=last-1)ends.Add((l.Id,path[^1].Y));
        }
        Tags(b,ends,left+width+14,y,bottom,names);Ticks(first,last,X,left+width,bottom+20);
        if(!new Rect2(left-6,y-6,width+12,bottom-y+12).HasPoint(pointer))return;int now=Math.Clamp(first+(int)Math.Round((pointer.X-left)/width*(last-first)),first,last);Reading_(b,g,lines,now,X(now),y,left+width+names,double.NaN);
    }
    // Figures of the month under the pointer.
    void Reading_(Board b,Metric g,(int Id,(int Month,double Value)[] Points)[] lines,int month,float x,int y,float right,double sum){
        R(x,y,1,Top+High-104-y,copper);var rows=lines.Select(l=>(l.Id,Value:l.Points.Where(p=>p.Month==month).Select(p=>(double?)p.Value).FirstOrDefault())).Where(r=>r.Value!=null).OrderByDescending(r=>r.Value).ToArray();
        int bw=208,bh=38+rows.Length*22+(double.IsNaN(sum)?0:24);float bx=x+14+bw>right?x-14-bw:x+14,by=y+4;Box(bx,by,bw,bh,panel,edge,10);Put(bold,Capital(Dates.Name(month)),bx+12,by+22,14,ink);float line=by+44;
        void Row(string name,string s,Font face){Put(face,name,bx+28,line,14,ink);Put(bold,s,bx+bw-12-Len(bold,s,14),line,14,ink);line+=22;}
        foreach(var r in rows){FirmDot(bx+17,line-5,4,r.Id);Row(b.Names[r.Id],b.Say(g.Unit,r.Value.Value),sans);}if(!double.IsNaN(sum))Row("Все вместе",b.Say(g.Unit,sum),bold);
    }
    // Who holds what part now.
    void Circle(Board b,Metric g,(int Id,double Value)[] rows,int y,int bottom){
        double all=rows.Sum(r=>r.Value);float cx=midX+midW/2f,cy=(y+bottom)/2f-6,r=Math.Min(150,(bottom-y)/2f-50),at=-Mathf.Pi/2;
        foreach(var (id,value) in rows){
            float turn=(float)(value/all*Mathf.Tau),gap=rows.Length>1?Math.Min(.02f,turn*.2f):0;DrawArc(new(cx,cy),r,at+gap/2,at+turn-gap/2,Math.Max(3,(int)(turn*30)),Shown(id),46,true);
            float mid=at+turn/2,dx=Mathf.Cos(mid),dy=Mathf.Sin(mid);
            if(value/all>=.035){string s=b.Names[id]+" "+Pct(value/all);float len=Len(id==ownSeat?bold:sans,s,15),px=cx+dx*(r+40);Put(id==ownSeat?bold:sans,s,dx<0?px-len:px,cy+dy*(r+40)+5,15,ink);}
            var to=pointer-new Vector2(cx,cy);float angle=Mathf.PosMod(to.Angle()-at,Mathf.Tau);if(Math.Abs(to.Length()-r)<26&&angle<turn)hint=$"{b.Names[id]}: {b.Say(g.Unit,value)}, это {Pct(value/all)}.";at+=turn;
        }
        string total=b.Say(g.Unit,all);int size=Snug(bold,total,(r-30)*2,30);Put(bold,total,cx-Len(bold,total,size)/2,cy+6,size,ink);Put(sans,"у всех вместе",cx-Len(sans,"у всех вместе",14)/2,cy+28,14,dim);
    }
    void FirmBars(Board b,Metric g,(int Id,double Value)[] rows,int y,int gap){
        double most=Math.Max(1e-9,rows.Max(r=>Math.Abs(r.Value)));float left=midX+130,room=midW-250;
        foreach(var (id,value) in rows){
            float len=(float)(room*Math.Abs(value)/most);Put(id==ownSeat?bold:sans,Cut(sans,b.Names[id],120,16),midX,y+5,16,ink);if(len>0)Box(left,y-gap*.32f,Math.Max(3,len),gap*.64f,Shown(id),Shown(id),(int)Math.Min(5,len/2));
            Put(bold,b.Say(g.Unit,value),left+Math.Max(3,len)+10,y+5,15,value<0?gold:ink);y+=gap;
        }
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
    static string Capital(string s)=>s==""?s:char.ToUpper(s[0])+s[1..];
    static double Nice(double v){if(v<=0)return 1;double p=Math.Pow(10,Math.Floor(Math.Log10(v))),k=v/p;return Math.Max(k<=1?p:k<=2?2*p:k<=2.5?2.5*p:k<=5?5*p:10*p,p>=1?1:p);}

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
    // The table of all models. Heads sort, a row opens the card, a second model can be put beside it.
    void Catalog(Album c){
        var all=c.All;if(modelFilter==3&&c.Firm==ownSeat)modelFilter=1;var list=all.Where(m=>modelFilter switch{1=>m.Firm==ownSeat,2=>m.Sold,3=>m.Firm==c.Firm,_=>true}).ToArray();
        Mid("Все модели",all.Length==0?"Модели появятся после первого обучения.":$"{Count(all.Length,"модель","модели","моделей")} в мире. Нажмите на заголовок для сортировки.",true);
        string[] views=["Обзор",..c.Columns.Skip(1).Select(t=>t.Group).Distinct()];if(!views.Contains(traitView))traitView="Обзор";
        int[] columns=[0,..traitView=="Обзор"?c.Overview.Select(o=>Array.FindIndex(c.Columns,t=>t.Code==o)).Where(t=>t>0):Enumerable.Range(1,c.Columns.Length-1).Where(t=>c.Columns[t].Group==traitView).Take(8)];
        void Filter(int id){modelFilter=id;scroll=0;}
        Chips([("Все",modelFilter==0,()=>Filter(0)),modelFilter==3?(c.Firms[c.Firm],true,()=>{}):("Мои",modelFilter==1,()=>Filter(1)),("В продаже",modelFilter==2,()=>Filter(2))],midX,Top+92,midX+midW);
        int right=views.Sum(v=>(int)Len(sans,v,15)+36),filters=new[]{"Все",modelFilter==3?c.Firms[c.Firm]:"Мои","В продаже"}.Sum(v=>(int)Len(sans,v,15)+36),row=Top+(filters+right>midW?14:92);Chips(views.Select(v=>(v,traitView==v,(Action)(()=>traitView=v))),midX+midW-right+6,row,midX+midW+10);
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
            var box=new Rect2(midX-10,y,midW+20,h);bool on=m.Key==chosenKey,mine=m.Firm==ownSeat;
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
        Foot(pinned!=null?"Сильная сторона отмечена зелёным":pinnedKey!=null?"Выберите вторую модель":Count(rows.Length,"модель","модели","моделей")+" в таблице",true,compare,card.Firm==ownSeat?(c.OpenName,()=>c.Open(card),true):("Всё о студии",()=>c.Card(card.Firm),true));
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

    // Rows of niches, columns of studios. A denser colour means a larger part of the row.
    void Heat(string[] names,int mine,(string Name,double[] Values,Action Open)[] rows,Func<double,string> say){
        int left=250,step=(midW-left)/names.Length,y=Top+128,h=Math.Min(56,(Top+High-16-y)/Math.Max(1,rows.Length));
        Heads(Top+114,names.Select((n,k)=>(Cut(sans,n,step-10,14),left+(k+1)*step-14,true)).Prepend(("Ниша",0,false)).ToArray());
        foreach(var (name,values,open) in rows){
            double all=values.Sum(),most=Math.Max(.4*all,values.Max());RowBox(y,h,name,open);Cell(name,0,y+h/2+6,false,null,true,left-10);
            for(int k=0;k<values.Length;k++){if(values[k]<=0)continue;var tint=coolest.Lerp(warmest,(float)(values[k]/most));Box(midX+left+k*step+3,y+3,step-6,h-7,tint,tint,7);Cell(say(values[k]),left+(k+1)*step-14,y+h/2+6,true,Contrast(ink,tint)>=Contrast(white,tint)?ink:white,k==mine);}
            y+=h;
        }
    }
}
