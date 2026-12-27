using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Tools of models: what a model can do for buyers besides talking.
public partial class Main {
    int toolAt;
    static string Plus(double v)=>v.ToString("+0 %;−0 %;0 %",Ru);
    // A row with a tick: a tool or a helper that can be switched on.
    void TickRow(int y,int h,string name,bool on,string block,string first,string second,string third,string tip,Action act){
        bool free=on||block=="";var box=new Rect2(midX-8,y,midW+16,h);bool hover=free&&box.HasPoint(pointer);
        if(on||hover)Box(midX-8,y+1,midW+16,h-2,on?pick:over,on?copper:over,8);
        float mid=y+h/2f;Box(midX+4,mid-8,16,16,on?copper:panel,on?copper:free?mark:edge,5,2);
        if(on){DrawLine(new(midX+8,mid),new(midX+11,mid+4),onAccent,2,true);DrawLine(new(midX+11,mid+4),new(midX+17,mid-4),onAccent,2,true);}
        int line=(int)mid+6;Cell(name,32,line,false,free?ink:faint,on,250);
        if(free){Cell(first,midW-270,line,true,dim);Cell(second,midW-130,line,true,cyan);Cell(third,midW-6,line,true,dim);}
        else{string why=Cut(sans,block,midW-300,14);Put(sans,why,midX+midW-6-Len(sans,why,14),line,14,faint);}
        Tip(midX-8,y,midW+16,h,tip+(free||block==""?"":" "+block+"."));if(free)Link(box,"Инструмент: "+name,act);
    }
    // Niches where a tool earns.
    static int Kits(Studio s,Tool t)=>s.Offers.Where(o=>o.Clients>0&&o.Kit.Contains(t.Code)).Select(o=>o.Niche).Distinct().Count();
    // Every tool there is: what it does, who pays for it and which models can hold it.
    void StudioTools(){
        List("Инструменты");toolAt=Math.Clamp(toolAt,0,Tools.All.Length-1);const int per=10;int from=Turn(Tools.All.Length,per,ListX+16,Top+High-50);
        foreach(int i in Enumerable.Range(0,Tools.All.Length).OrderBy(i=>Tools.All[i].From).Skip(from).Take(per)){
            var z=Tools.All[i];int k=i,used=Kits(Us,z);
            Slim(z.Name,z.From>g.Month?"с "+Dates.Year(z.From):used>0?used.ToString():"",i==toolAt,()=>toolAt=k,z.From>g.Month?dim:cyan,z.From>g.Month?"Появится в "+In(z.From):used>0?"Работает в ваших нишах: "+used:"Вы его пока не используете");
        }
        var t=Tools.All[toolAt];int y=Mid(t.Name,t.About)+4;y=Para(t.Real,midX,y,midW,14,faint)+22;
        // Buyers.
        Put(bold,"Кто за него платит",midX,y,17,ink);y+=10;
        var buyers=t.For.Where(f=>g.Exists(f.Niche)).OrderByDescending(f=>f.Worth).Take(7).ToArray();double most=buyers[0].Worth;
        foreach(var (niche,worth) in buyers){
            int k=niche;var o=Us.Offers.Where(q=>q.Niche==niche).ToArray();bool works=o.Any(q=>q.Kit.Contains(t.Code)),open=g.Dawn(niche)<=g.Month;RowBox(y,31,Market.Niches[niche].Name,()=>ShowNiche(k));
            Cell(Market.Niches[niche].Name,0,y+21,false,open?null:dim,works,220);Box(midX+230,y+9,(float)((midW-420)*worth/most),13,copper,copper,5);
            Cell("до "+Plus(worth*1.2),midW-110,y+21,true,cyan);Cell(!open?"с "+Dates.Year(g.Dawn(niche)):o.Length==0?"":works?"работает":"не берут",midW,y+21,true,dim);y+=31;
        }
        y+=34;Put(bold,"Ваши модели",midX,y,17,ink);y+=10;
        var models=Us.Models.AsEnumerable().Reverse().Take(Math.Max(1,(Top+High-24-y)/31)).ToArray();
        if(models.Length==0)Para("Сначала обучите модель.",midX,y+24,midW,16,dim);
        foreach(var m in models){
            string block=Tools.Block(m.Design,t,g.Month);int at=Us.Models.IndexOf(m);RowBox(y,31,"Модель: "+m.Name,()=>{saleAt=1;scroll=0;ShowModel(at,4);});Cell(m.Name,0,y+21,false,null,block=="",240);
            string say=block==""?m.Barred.Contains(t.Code)?"выключен":"владеет на "+Pct(Tools.Skill(t,m.Scores)/1.2):block;say=Cut(sans,say,midW-260,15);Put(sans,say,midX+midW-Len(sans,say,15),y+21,15,block==""?cyan:dim);y+=31;
        }
        Live("Что для него нужно");
        var needs=new List<(string,string,Color?)>{("Сильный тест",Talent.Names[t.Skill],null),("Хватает","от "+Math.Max(0,t.Level-77).ToString("0")+" очков",null)};
        foreach(var (k,level) in t.Set)needs.Add((Knobs.All[k].Name,Knobs.All[k].Levels[level].Name,Us.Can(k,level)?mint:peach));
        if(t.Memory>0)needs.Add(("Память","от "+Knobs.All[Knobs.Context].Levels[t.Memory].Name,Us.Can(Knobs.Context,t.Memory)?mint:peach));
        needs.Add(("Мощность на ответы",Plus(t.Load),null));Rows("",needs.ToArray());
        var gate=t.Set.Append((Knobs.Context,t.Memory)).Where(q=>!Us.Can(q.Item1,q.Item2)).Select(q=>Science.Gate(q.Item1,q.Item2)).Where(q=>q>=0).Take(2).Select(q=>Science.Studies[q]).ToArray();
        foreach(var x in gate)LiveLink(Cut(bold,"Изучить «"+x.Name+"»",LiveW-60,15)+"  ›",()=>OpenStudy(x.Code));
        if(gate.Length==0)foreach(var (k,_) in t.Set.Take(1))LiveLink("Настроить в новом релизе  ›",()=>ShowKnob(k));
        var firms=g.Studios.Where(s=>s!=Us&&!s.Closed).Select(s=>(Name:Called(s),Count:Kits(s,t))).Where(s=>s.Count>0).OrderByDescending(s=>s.Count).Take(5).ToArray();
        Rows("У соперников",firms.Length==0?[("Пока ни у кого","",null)]:firms.Select(s=>(s.Name,"ниш: "+s.Count,(Color?)null)).ToArray());
        Say("Число мест для инструментов зависит от настройки «Действия»: без неё два, дальше четыре и шесть. Каждый инструмент немного замедляет ответы.");
        Foot(t.From>g.Month?$"Появится в {In(t.From)}.":"Модели сами берут полезные инструменты. Выключить лишний можно в настройках продажи модели.",true);
    }
}
