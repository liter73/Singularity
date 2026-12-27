using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// One studio at a glance: how its models have grown, where its servers stand, what it has learned and when to expect its next model.
public partial class Main {
    bool byNumbers; // the page of a studio shows all its figures instead
    // The months when the next large model may come. A studio knows its own month, the others are only talked about.
    (int From,int To)? Coming(Studio s){
        if(s!=Us)return Bare(s)?g.Rumour(s):null;
        if(Us.Models.Any(m=>m.Fresh&&m.Kind==Origin.New))return (g.Month,g.Month);
        return Us.Project is {Kind:Origin.New} p&&g.Road(Us,p).Sum() is var left&&double.IsFinite(left)?(g.Month+(int)Math.Ceiling(left),g.Month+(int)Math.Ceiling(left)):null;
    }
    string ComingSay(Studio s){
        if(s.Closed)return "Новых моделей больше не будет.";if(Coming(s) is not {} w)return s==Us?"Главная команда пока ничего не готовит.":"О новых моделях этой студии ничего не слышно.";
        if(s==Us)return w.From<=g.Month?"Новая модель готова и ждёт выпуска.":$"«{Us.Project.Name}» будет готова в {In(w.From)}.";
        return "Следующую большую модель ждут "+(w.To>=g.Last?"уже после конца партии.":w.From<=g.Month+1?$"со дня на день, самое позднее в {In(w.To)}.":w.From/12==w.To/12?$"с {MonthNames[w.From%12]} до {From(w.To)} года.":$"с {From(w.From)} до {From(w.To)} года.");
    }
    void Dossier(int id,int y){
        var s=g.Studios[id];Growth(s,id,y,Top+326);y=Top+374;
        // Its places on the map.
        var sites=s.Sites.Where(x=>x.MW>0).GroupBy(x=>x.State).ToArray();double mw=sites.Sum(q=>q.Sum(x=>x.MW));const float k=.3f;var at=new Vector2(midX,y+14);
        Put(bold,sites.Length==0?"Площадок нет":Count(s.Sites.Count(x=>x.MW>0),"площадка","площадки","площадок")+", "+Mega(mw),midX,y,16,ink);Country(at,k,track,panel);
        foreach(var q in sites.OrderByDescending(q=>q.Sum(x=>x.MW))){
            double sum=q.Sum(x=>x.MW);var c=at+UsaMap.Shapes.First(z=>z.Code==q.Key).Label*k;float r=(float)Math.Clamp(3+Math.Sqrt(sum)*.45,3.5,13);DrawCircle(c,r+1.4f,panel,true,-1,true);FirmDot(c.X,c.Y,r,id);
            if(pointer.DistanceTo(c)<r+4)hint=$"{States.Get(q.Key).Name}: {Mega(sum)}.";
        }
        if(sites.Length==0)Para("Её модели работают в облаке.",midX,y+226,292,14,dim);
        // Science, branch by branch. Secrets of the others stay secret.
        int x0=midX+324,w0=midW-324;bool Knows(Studio o,string code)=>o.Has(code)&&(o==Us||o!=s||!o.Secrets.Contains(code));
        Put(bold,$"Наука: {Science.Studies.Count(x=>Knows(s,x.Code))} из {Science.Studies.Length}",x0,y,16,ink);string first=s.Firsts.Count==0?"":"раньше всех "+Count(s.Firsts.Count,"работа","работы","работ");Put(sans,first,x0+w0-Len(sans,first,14),y,14,dim);int by=y+34;
        for(int b=0;b<Knobs.Groups.Length;b++){
            var all=OfBranch(b);if(all.Length==0)continue;double part=(double)all.Count(x=>Knows(s,x.Code))/all.Length,own=(double)all.Count(x=>Us.Has(x.Code))/all.Length;string v=all.Count(x=>Knows(s,x.Code)).ToString();
            Put(sans,Knobs.Groups[b],x0,by,14,ink);Put(mono,v,x0+w0-Len(mono,v,14),by,14,ink);float left=x0+104,wide=w0-104-34;Box(left,by-9,wide,9,track,track,4);if(part>0)Box(left,by-9,(float)Math.Max(6,wide*part),9,FirmTint(id),FirmTint(id),4);
            if(s!=Us)R((float)(left+wide*own)-1,by-13,2,17,ink);by+=27;
        }
        if(s!=Us)Para("Чёрточка показывает вашу лабораторию.",x0,by+2,w0,13,dim);
    }
    // Every model as a dot by its month and its size. The grey steps are the largest model of the world, the hollow band is the time of the next one.
    void Growth(Studio s,int id,int y,int bottom){
        var all=s.Made.Where(m=>m.Out>=0).ToArray();var heads=g.Generations(s).Select(x=>x.Flagship.Out>=0?x.Flagship:x.Front).ToHashSet();var wait=s.Closed?null:Coming(s);if(wait?.From>=g.Last)wait=null;
        Put(bold,"Как росли модели",midX,y-6,16,ink);float lx=midX+midW;var tint=FirmTint(id);
        foreach(var (text,kind) in new[]{("рекорд мира",0),("следующая",1),("остальные",2),("флагманы",3)}){
            if(kind==1&&wait==null)continue;lx-=Len(sans,text,13);Put(sans,text,lx,y-6,13,dim);lx-=16;if(kind==0)R(lx-2,y-11,13,2,sand);else if(kind==1)Box(lx,y-16,10,12,new Color(tint,.12f),tint,3);else FirmDot(lx+5,y-10,kind==3?5.5f:3.2f,id);lx-=14;
        }
        if(all.Length==0&&wait==null){Para(s.Closed?"Студия закрылась, не выпустив ни одной модели.":"Студия ещё не выпустила ни одной модели.",midX,y+40,midW,16,dim);return;}
        // The largest model of the world, month by month.
        var world=g.Studios.SelectMany(o=>o.Made.Where(m=>m.Out>=0).Select(m=>(At:m.Out,m.Design.Size))).Concat(g.Commons.Select(m=>(At:m.Made,m.Design.Size))).OrderBy(p=>p.At).ThenBy(p=>p.Size).ToArray();
        int first=Math.Max(0,Math.Min(all.Select(m=>m.Out).DefaultIfEmpty(g.Month).Min()-1,g.Month-12))/12*12,last=Math.Max(Math.Max(first+12,g.Month+1),(wait?.To??0)+1);
        double low=Math.Floor(Math.Log10(all.Select(m=>m.Design.Size).Append(world.Select(p=>p.Size).DefaultIfEmpty(1).Max()).Min())),high=Math.Ceiling(Math.Log10(world.Select(p=>p.Size).DefaultIfEmpty(1).Max()*1.05));if(high-low<2)low=high-2;
        const int side=66;float left=midX+side,width=midW-side-10,h=bottom-y-20;float X(double m)=>left+(float)(width*(m-first)/(last-first));float Y(double size)=>bottom-(float)(h*(Math.Log10(size)-low)/(high-low));
        int each=high-low>5?2:1;for(double e=low;e<=high+.01;e+=each){double size=Math.Pow(10,e);R(left,Y(size),width,1,e==low?sand:rule);string v=Params(size);Put(sans,v,left-10-Len(sans,v,13),Y(size)+5,13,dim);}Ticks(first,last,m=>X(m),left+width,bottom+20);
        if(wait is {} w){
            float a=X(Math.Max(w.From,g.Month)),z=Math.Max(X(w.To+1),a+10);Box(a,y+14,z-a,bottom-y-14,new Color(tint,.10f),new Color(tint,.75f),6);
            if(new Rect2(a,y+14,z-a,bottom-y-14).HasPoint(pointer))hint=ComingSay(s);
        }
        double record=0;float from=left;foreach(var (at,size) in world){if(size<=record)continue;float px=Math.Max(left,X(at));if(record>0){DrawLine(new(from,Y(record)),new(px,Y(record)),sand,2);DrawLine(new(px,Y(record)),new(px,Y(size)),sand,2);}record=size;from=px;}
        if(record>0)DrawLine(new(from,Y(record)),new(X(g.Month),Y(record)),sand,2);
        // Flagships of one family are one line.
        foreach(var q in heads.GroupBy(m=>m.Family)){var path=q.OrderBy(m=>m.Out).Select(m=>new Vector2(X(m.Out),Y(m.Design.Size))).ToArray();if(path.Length>1)DrawPolyline(path,new Color(tint,.55f),2.2f,true);}
        Model near=null;float close=12;
        foreach(var m in all.OrderBy(m=>heads.Contains(m))){var p=new Vector2(X(m.Out),Y(m.Design.Size));bool big=heads.Contains(m);DrawCircle(p,big?8:4.6f,panel,true,-1,true);FirmDot(p.X,p.Y,big?6.5f:3.4f,id);float d=pointer.DistanceTo(p);if(d<close){close=d;near=m;}}
        // Names of the flagships, the latest first, as long as they do not touch each other.
        var taken=new List<Rect2>();
        foreach(var m in heads.OrderByDescending(m=>m.Out)){
            float len=Len(bold,m.Name,13),px=X(m.Out);var spot=new Rect2(Math.Clamp(px-len/2,left+2,left+width-len),Y(m.Design.Size)-27,len,17);if(taken.Any(t=>t.Grow(4).Intersects(spot)))continue;taken.Add(spot);
            Box(spot.Position.X-4,spot.Position.Y,len+8,17,new Color(panel,.85f),new Color(panel,.85f),4);Put(bold,m.Name,spot.Position.X,spot.Position.Y+13,13,ink);
            if(spot.HasPoint(pointer))near=m;var it=m;Link(spot,"Модель студии: "+m.Name,()=>ShowMade(it));
        }
        if(near==null)return;var c=new Vector2(X(near.Out),Y(near.Design.Size));DrawArc(c,10,0,Mathf.Tau,24,ink,2,true);
        hint=$"{near.Name}: {Params(near.Design.Size)} параметров, {RoleOf(near)}, вышла в {In(near.Out)}. Средняя оценка в тестах {World.Mark(near):0}.";
        Link(new Rect2(c-new Vector2(10,10),new(20,20)),"Модель студии: "+near.Name,()=>ShowMade(near));
    }
    // From a studio to one of its models among all the models of the world.
    void ShowMade(Model m){OpenHall(StatsHall,CatalogTab);modelFilter=0;chosenKey=m;}
}
