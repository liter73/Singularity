using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// How strong single models are in every task: by the date, the best of them, and the best model of every studio in all tasks.
public partial class Main {
    int task; // a test, or a niche counted from Talent.Count
    string taskView="По годам";
    sealed record Rated(int Firm,Model Model,string Author,double Value);
    string TaskName(int t)=>t<Talent.Count?Talent.Names[t]:Market.Niches[t-Talent.Count].Name;
    double Score(Model m,int t)=>t<Talent.Count?m.Scores[t]:m.Home!=Market.Niches[t-Talent.Count].Home?0:Market.Niches[t-Talent.Count].Needs.Select((v,i)=>v>0&&m.Scores[i]<=0).Any(v=>v)?0:Market.Points(Market.Niches[t-Talent.Count],m.Scores);
    // Firm is -1 for the free models that no studio of the campaign has made.
    Rated[] RatedBy(int t)=>g.Studios.SelectMany((s,i)=>s.Made.Where(m=>m.Out>=0).Select(m=>new Rated(i,m,Called(i),Score(m,t)))).Concat(g.Commons.Select(m=>new Rated(-1,m,m.Owner,Score(m,t)))).Where(r=>r.Value>0).ToArray();
    static int Shown(Model m)=>m.Owner!=null?m.Opened:m.Out;
    Color Tint(int firm)=>firm<0?(litFirm<0?mark:new Color(mark,.3f)):Shown(firm);
    void StudioTalents(){
        var tests=Enumerable.Range(0,Talent.Count).Where(i=>i<Talent.Written||g.Studios.Any(s=>s.Models.Any(m=>m.Out>=0&&m.Scores[i]>0))).ToArray();var niches=Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Dawn(i)<=g.Month).Select(i=>i+Talent.Count).ToArray();
        bool work=task>=Talent.Count;if(!(work?niches:tests).Contains(task))task=0;work=task>=Talent.Count;if(litFirm>=g.Studios.Count)litFirm=-1;
        List("Задача");int bx=ListX+14,half=(ListW-34)/2;Button("Тесты",bx,listY,half,32,()=>{task=0;scroll=0;},!work);Button("Ниши",bx+half+6,listY,half,32,()=>{task=niches[0];scroll=0;},work);listY+=42;
        slim=42;var here=work?niches:tests;int from=work?Turn(here.Length,10,ListX+16,Top+High-44):0;
        foreach(int t in here.Skip(from).Take(work?10:11)){int k=t;double mine=Us.Made.Where(m=>m.Out>=0).Select(m=>Score(m,k)).DefaultIfEmpty(0).Max(),best=RatedBy(k).Select(r=>r.Value).DefaultIfEmpty(0).Max();Slim(TaskName(t),mine>0?mine.ToString("0"):"",t==task,()=>task=k,mine>0&&mine>=best?cyan:dim,mine<=0?"Ваши модели этого не умеют":mine>=best?"Лучшая модель в мире ваша":"Ваш лучший результат. В мире лучший "+best.ToString("0"));}
        slim=48;var all=RatedBy(task);var top=all.OrderByDescending(r=>r.Value).ThenBy(r=>Shown(r.Model)).ToArray();
        Mid(taskView=="Все задачи"?"Лучшие модели студий":TaskName(task),taskView=="Все задачи"?"Самая сильная модель каждой студии в каждом тесте. Правее значит лучше.":work?"Каждая точка это модель. Черта показывает, сколько нужно покупателям сейчас.":"Каждая точка это одна модель. Ступени показывают мировой рекорд.");
        int y=Chips(new[]{"По годам","Лучшие модели","Все задачи"}.Select(v=>(v,taskView==v,(Action)(()=>taskView=v))),midX,Top+92,midX+midW)+10,bottom=Top+High-44;
        if(taskView=="Все задачи")TalentRows(tests,y,bottom+24);else if(all.Length==0)Para("Пока ни одна модель этого не умеет.",midX,y+30,midW,16,dim);else if(taskView=="Лучшие модели")TalentBars(top,y,bottom);else TalentYears(all,y,bottom);
        Live("Лучшие у студий");int lx=LiveX+14;var bests=top.GroupBy(r=>r.Firm).Select(q=>q.First()).OrderByDescending(r=>r.Value).ToArray();int tall=Math.Min(50,(Top+High-10-liveY)/Math.Max(1,bests.Length));
        foreach(var r in bests){
            int id=r.Firm;var box=new Rect2(lx,liveY,LiveW-28,tall-4);bool on=id>=0&&litFirm==id,hover=box.HasPoint(pointer);if(on||hover)Box(lx,liveY,LiveW-28,tall-4,on?pick:over,on?copper:over,9);
            float line=liveY+tall*.42f;if(id<0)Dot(lx+14,line-5,6,mark);else FirmDot(lx+14,line-5,6,id);string who=id<0?"Открытые модели мира":r.Author;Put(id==ownSeat?bold:sans,who,lx+28,line,Snug(id==ownSeat?bold:sans,who,LiveW-104,15),ink);Put(sans,Cut(sans,r.Model.Name,LiveW-120,13),lx+28,line+Math.Min(18,tall*.36f),13,dim);string s=r.Value.ToString("0");Put(mono,s,LiveX+LiveW-26-Len(mono,s,16),liveY+tall*.58f,16,ink);
            if(id>=0)Link(box,"Студия: "+r.Author,()=>litFirm=id==ownSeat||litFirm==id?-1:id);liveY+=tall;
        }
        if(top.Length==0)Say("Здесь пока никого нет.");
        int own=Array.FindIndex(top,r=>r.Firm==ownSeat);Foot(own<0?"У вас пока нет модели для этой задачи.":own==0?"Лучшая в мире модель для этой задачи ваша.":$"Ваша лучшая модель на {own+1}-м месте из {top.Length}.",own>=0,("Все модели таблицей",()=>OpenHall(StatsHall,CatalogTab),true));
    }
    void ModelHint(Rated r,int t)=>hint=$"{r.Model.Name}, {(r.Firm==ownSeat?"ваша модель":r.Author)}. {TaskName(t)}: {r.Value:0}. {Params(r.Model.Design.Size)} параметров, {In(Shown(r.Model))}.";
    void TalentYears(Rated[] all,int y,int bottom){
        double most=all.Max(r=>r.Value),least=all.Min(r=>r.Value);bool work=task>=Talent.Count;double need=work?g.Floor(task-Talent.Count,g.Month):0;if(work){most=Math.Max(most,need);least=Math.Min(least,need);}
        double step=Nice((most-least)/4+1),low=Math.Max(0,Math.Floor(least/step)*step),high=Math.Max(low+step,Math.Ceiling(most/step)*step);int first=Math.Min(all.Min(r=>Shown(r.Model)),Math.Max(0,g.Month-12))/12*12,last=Math.Max(first+6,g.Month);
        const int side=50;float left=midX+side,width=midW-side-16,h=bottom-y;float X(double m)=>left+(float)(width*(m-first)/(last-first));float Y(double v)=>bottom-(float)(h*(v-low)/(high-low));
        for(double v=low;v<=high+step/2;v+=step){R(left,Y(v),width,1,rule);string s=v.ToString("0");Put(sans,s,left-10-Len(sans,s,13),Y(v)+5,13,dim);}Ticks(first,last,m=>X(m),left+width,bottom+20);
        double record=0;float at=left;foreach(var r in all.OrderBy(r=>Shown(r.Model)).ThenBy(r=>r.Value)){if(r.Value<=record)continue;float px=X(Shown(r.Model));if(record>0)DrawLine(new(at,Y(record)),new(px,Y(record)),sand,2);if(record>0)DrawLine(new(px,Y(record)),new(px,Y(r.Value)),sand,2);record=r.Value;at=px;}
        DrawLine(new(at,Y(record)),new(left+width,Y(record)),sand,2);
        if(work){for(float px=left;px<left+width;px+=12)R(px,Y(need),7,2,gold);string s="нужно "+need.ToString("0");Put(sans,s,left+6,Y(need)-7,13,gold);}
        Rated near=null;float close=13;foreach(var r in all.OrderBy(r=>r.Firm==ownSeat?2:r.Firm==litFirm?1:0)){float px=X(Shown(r.Model)),py=Y(r.Value);DrawCircle(new(px,py),r.Firm==ownSeat?8.5f:7.5f,panel,true,-1,true);FirmDot(px,py,r.Firm==ownSeat?7:6,r.Firm,Tint(r.Firm));float d=pointer.DistanceTo(new(px,py));if(d<close){close=d;near=r;}}
        // Only the record of today and the best model of the player get a name.
        var named_=new List<Rated>{all.MaxBy(r=>r.Value)};var mine=all.Where(r=>r.Firm==ownSeat).MaxBy(r=>r.Value);if(mine!=null&&mine!=named_[0]&&Math.Abs(Y(mine.Value)-Y(named_[0].Value))>20)named_.Add(mine);
        foreach(var r in named_){float len=Len(bold,r.Model.Name,14),px=X(Shown(r.Model));float tx=px+14+len>left+width?px-14-len:px+14,ty=Y(r.Value)-13;Box(tx-5,ty-15,len+10,21,new Color(panel,.88f),new Color(panel,.88f),5);Put(bold,r.Model.Name,tx,ty,14,ink);}
        if(near!=null){DrawArc(new(X(Shown(near.Model)),Y(near.Value)),11,0,Mathf.Tau,24,ink,2,true);ModelHint(near,task);}
    }
    void TalentBars(Rated[] top,int y,int bottom){
        var rows=top.Take(12).ToList();var mine=top.FirstOrDefault(r=>r.Firm==ownSeat);if(mine!=null&&!rows.Contains(mine))rows[^1]=mine;int gap=Math.Min(40,(bottom+24-y)/rows.Count);double most=rows[0].Value,low=Math.Max(0,Math.Floor((rows[^1].Value-(most-rows[^1].Value)*.6-20)/50)*50);float left=midX+226,room=midW-226-60;y+=gap/2;
        foreach(var r in rows){
            var box=new Rect2(midX-6,y-gap/2f,midW+12,gap-2);if(box.HasPoint(pointer)){Box(midX-6,y-gap/2f,midW+12,gap-2,over,over,8);ModelHint(r,task);}
            string place=(Array.IndexOf(top,r)+1).ToString();Put(sans,place,midX+18-Len(sans,place,14),y+5,14,dim);Put(r.Firm==ownSeat?bold:sans,Cut(sans,r.Model.Name,108,15),midX+28,y+5,15,ink);Put(sans,Cut(sans,r.Author,76,13),midX+144,y+5,13,dim);
            float len=(float)Math.Max(4,room*(r.Value-low)/(most-low));Box(left,y-gap*.3f,len,gap*.6f,Tint(r.Firm),Tint(r.Firm),5);Put(bold,r.Value.ToString("0"),left+len+8,y+5,15,ink);y+=gap;
        }
        if(low>0)Put(sans,$"Полосы начинаются с {low:0} очков.",left,bottom+30,13,dim);
    }
    // Rows are tests, a dot is the best model of a studio.
    void TalentRows(int[] tests,int y,int bottom){
        var best=tests.ToDictionary(t=>t,t=>RatedBy(t).Where(r=>r.Firm>=0).GroupBy(r=>r.Firm).Select(q=>q.MaxBy(r=>r.Value)).ToArray());var values=best.Values.SelectMany(v=>v).Select(r=>r.Value).ToArray();if(values.Length==0){Para("Первые модели ещё не вышли.",midX,y+30,midW,16,dim);return;}
        double low=Math.Max(0,Math.Floor(values.Min()/50)*50),high=Math.Ceiling(values.Max()/50+.2)*50,step=Nice((high-low)/5);float left=midX+140,width=midW-160;int gap=Math.Min(48,(bottom-y-24)/tests.Length);float X(double v)=>left+(float)(width*(v-low)/(high-low));int end=y+gap*tests.Length;
        for(double v=low;v<=high+1e-6;v+=step){R(X(v),y,1,end-y,rule);string s=v.ToString("0");Put(sans,s,X(v)-Len(sans,s,13)/2,end+18,13,dim);}
        Rated near=null;int nearTask=0;float close=12;
        foreach(int t in tests){
            int k=t;float mid=y+gap/2f;var row=new Rect2(midX-6,y,midW+12,gap-1);Put(t==task?bold:sans,Talent.Names[t],midX,mid+5,15,ink);var dots=best[t];if(dots.Length>1){float a=X(dots.Min(r=>r.Value)),z=X(dots.Max(r=>r.Value));R(a,mid-1,z-a,2,edge);}
            foreach(var r in dots.OrderBy(r=>r.Firm==ownSeat?2:r.Firm==litFirm?1:0)){float px=X(r.Value);DrawCircle(new(px,mid),r.Firm==ownSeat?9.5f:8,panel,true,-1,true);FirmDot(px,mid,r.Firm==ownSeat?8:6.5f,r.Firm,Tint(r.Firm));float d=pointer.DistanceTo(new(px,mid));if(d<close){close=d;near=r;nearTask=t;}}
            Link(row,"Тест: "+Talent.Names[t],()=>{task=k;taskView="По годам";});y+=gap;
        }
        if(near!=null)ModelHint(near,nearTask);
    }
}
