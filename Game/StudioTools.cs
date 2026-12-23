using Godot;
using Singularity.Next;
using Talent=Singularity.Next.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Tools of models: what a model can do for buyers besides talking.
public partial class Main {
    bool bench,kitHand; // the middle of the market shows tools; the player has chosen them
    List<string> kit=new();
    int kitMate=-1,toolAt;
    // The offer on the screen starts from the one on sale or from the choice of the engineer.
    void DraftKit(Offer mine,Model m){
        bool same=mine!=null&&Us.Models[mine.Model]==m;kitHand=same&&mine.Hand;
        kit=same?mine.Kit.ToList():g.BestKit(nicheAt,m);kitMate=same?mine.Mate:g.BestMate(Us,nicheAt,m);
    }
    bool SameKit(Offer o)=>o.Hand==kitHand&&o.Mate==kitMate&&o.Kit.Count==kit.Count&&kit.All(o.Kit.Contains);
    static string Plus(double v)=>v.ToString("+0 %;−0 %;0 %",Ru);
    // A row with a tick: a tool or a helper that can be switched on.
    void TickRow(int y,int h,string name,bool on,string block,string first,string second,string third,string tip,Action act){
        bool free=on||block=="";var box=new Rect2(midX-8,y,midW+16,h);bool hover=free&&box.HasPoint(pointer);
        if(on||hover)Box(midX-8,y+1,midW+16,h-2,on?pick:over,on?copper:over,8);
        float mid=y+h/2f;Box(midX+4,mid-8,16,16,on?copper:panel,on?copper:free?mark:edge,5,2);
        if(on){DrawLine(new(midX+8,mid),new(midX+11,mid+4),white,2,true);DrawLine(new(midX+11,mid+4),new(midX+17,mid-4),white,2,true);}
        int line=(int)mid+6;Cell(name,32,line,false,free?ink:faint,on,250);
        if(free){Cell(first,midW-270,line,true,dim);Cell(second,midW-130,line,true,cyan);Cell(third,midW-6,line,true,dim);}
        else{string why=Cut(sans,block,midW-300,14);Put(sans,why,midX+midW-6-Len(sans,why,14),line,14,faint);}
        Tip(midX-8,y,midW+16,h,tip+(free||block==""?"":" "+block+"."));if(free)Link(box,"Инструмент: "+name,act);
    }
    void KitBench(Model m,int y){
        var all=Tools.All.Where(t=>Tools.Worth(t,nicheAt)>0&&t.From<=g.Month+12).OrderByDescending(t=>Tools.Worth(t,nicheAt)).ToArray();int room=Tools.Room(m.Design);
        if(all.Length==0){Para("Этим покупателям хватает самих ответов: инструменты здесь не нужны.",midX,y+30,midW,16,dim);return;}
        Heads(y,("Инструмент",32,false),("Владеет",midW-270,true),("К цене",midW-130,true),("Мощность",midW-6,true));y+=16;
        int step=Math.Min(36,(Top+High-84-y)/(all.Length+1));
        foreach(var t in all){
            var one=t;bool on=kit.Contains(t.Code);string block=Tools.Block(m.Design,t,g.Month);if(block==""&&!on&&kit.Count>=room)block="Все места заняты";
            double skill=Tools.Skill(t,m.Scores);if(block==""&&!on&&skill<=0)block="Модель слаба в тесте «"+Talent.Names[t.Skill]+"»";
            TickRow(y,step,t.Name,on,block,Pct(skill/1.2),Plus(Tools.Worth(t,nicheAt)*skill),Plus(t.Load),t.About,()=>{if(!kit.Remove(one.Code))kit.Add(one.Code);kitHand=true;});y+=step;
        }
        if(m.Home==0){
            int mate=kitMate>=0?kitMate:g.BestMate(Us,nicheAt,m);double part=mate<0?0:World.Spare(nicheAt,m,Us.Models[mate]);
            TickRow(y,step,"Помощник на устройстве",kitMate>=0&&part>0,part>0?"":"Нужна своя маленькая модель для устройств",part>0?Us.Models[mate].Name is var name?Cut(sans,name,120,16):"":"","",Plus(-part),
                "Маленькая модель на устройстве покупателя сама отвечает на простые вопросы. Облаку достаются только сложные.",()=>{kitMate=kitMate>=0?-1:mate;kitHand=true;});
        }
    }
    double KitPower(Model m)=>World.KitLoad(kit)*(1-(kitMate>=0&&kitMate<Us.Models.Count?World.Spare(nicheAt,m,Us.Models[kitMate]):0));

    // Every tool there is: what it does, who pays for it and which models can hold it.
    void StudioTools(){
        List("Инструменты");toolAt=Math.Clamp(toolAt,0,Tools.All.Length-1);const int per=10;int from=Turn(Tools.All.Length,per,ListX+16,Top+High-50);
        foreach(int i in Enumerable.Range(0,Tools.All.Length).OrderBy(i=>Tools.All[i].From).Skip(from).Take(per)){
            var z=Tools.All[i];int k=i,used=Us.Offers.Count(o=>o.Kit.Contains(z.Code));
            Slim(z.Name,z.From>g.Month?"с "+Dates.Year(z.From):used>0?used.ToString():"",i==toolAt,()=>toolAt=k,z.From>g.Month?dim:cyan,z.From>g.Month?"Появится в "+In(z.From):used>0?"Работает в ваших нишах: "+used:"Вы его пока не используете");
        }
        var t=Tools.All[toolAt];int y=Mid(t.Name,t.About)+4;y=Para(t.Real,midX,y,midW,14,faint)+22;
        // Buyers.
        Put(bold,"Кто за него платит",midX,y,17,ink);y+=10;
        var buyers=t.For.OrderByDescending(f=>f.Worth).Take(7).ToArray();double most=buyers[0].Worth;
        foreach(var (niche,worth) in buyers){
            int k=niche;var o=Us.Offers.Find(q=>q.Niche==niche);bool open=g.Dawn(niche)<=g.Month;RowBox(y,31,Market.Niches[niche].Name,()=>{ShowNiche(k);bench=true;});
            Cell(Market.Niches[niche].Name,0,y+21,false,open?null:dim,o?.Kit.Contains(t.Code)==true,220);Box(midX+230,y+9,(float)((midW-420)*worth/most),13,copper,copper,5);
            Cell("до "+Plus(worth*1.2),midW-110,y+21,true,cyan);Cell(!open?"с "+Dates.Year(g.Dawn(niche)):o==null?"":o.Kit.Contains(t.Code)?"включён":"продаёте",midW,y+21,true,dim);y+=31;
        }
        y+=34;Put(bold,"Ваши модели",midX,y,17,ink);y+=10;
        var models=Us.Models.AsEnumerable().Reverse().Take(Math.Max(1,(Top+High-24-y)/31)).ToArray();
        if(models.Length==0)Para("Сначала обучите модель.",midX,y+24,midW,16,dim);
        foreach(var m in models){
            string block=Tools.Block(m.Design,t,g.Month);int at=Us.Models.IndexOf(m);RowBox(y,31,"Модель: "+m.Name,()=>{modelAt=at;OpenHall(2);});Cell(m.Name,0,y+21,false,null,block=="",240);
            string say=block==""?"владеет на "+Pct(Tools.Skill(t,m.Scores)/1.2):block;say=Cut(sans,say,midW-260,15);Put(sans,say,midX+midW-Len(sans,say,15),y+21,15,block==""?cyan:dim);y+=31;
        }
        Live("Что для него нужно");
        var needs=new List<(string,string,Color?)>{("Сильный тест",Talent.Names[t.Skill],null),("Хватает","от "+Math.Max(0,t.Level-77).ToString("0")+" очков",null)};
        foreach(var (k,level) in t.Set)needs.Add((Knobs.All[k].Name,Knobs.All[k].Levels[level].Name,Us.Can(k,level)?mint:peach));
        if(t.Memory>0)needs.Add(("Память","от "+Knobs.All[Knobs.Context].Levels[t.Memory].Name,Us.Can(Knobs.Context,t.Memory)?mint:peach));
        needs.Add(("Мощность на ответы",Plus(t.Load),null));Rows("",needs.ToArray());
        var gate=t.Set.Append((Knobs.Context,t.Memory)).Where(q=>!Us.Can(q.Item1,q.Item2)).Select(q=>Science.Gate(q.Item1,q.Item2)).Where(q=>q>=0).Take(2).Select(q=>Science.Studies[q]).ToArray();
        foreach(var x in gate)LiveLink(Cut(bold,"Изучить «"+x.Name+"»",LiveW-60,15)+"  ›",()=>OpenStudy(x.Code));
        if(gate.Length==0)foreach(var (k,_) in t.Set.Take(1))LiveLink("Настроить в конструкторе  ›",()=>{knob=k;group=Knobs.All[k].Group;tutor=false;OpenHall(2,2);});
        var firms=g.Studios.Where(s=>s!=Us&&!s.Closed).Select(s=>(s.Name,Count:s.Offers.Count(o=>o.Kit.Contains(t.Code)))).Where(s=>s.Count>0).OrderByDescending(s=>s.Count).Take(5).ToArray();
        Rows("У соперников",firms.Length==0?[("Пока ни у кого","",null)]:firms.Select(s=>(s.Name,"ниш: "+s.Count,(Color?)null)).ToArray());
        Say("Число мест для инструментов зависит от настройки «Действия»: без неё два, дальше четыре и шесть. Каждый инструмент немного замедляет ответы.");
        Foot(t.From>g.Month?$"Появится в {In(t.From)}.":"Инструменты включают на рынке, для каждой ниши отдельно.",true,("Открыть рынок",()=>{int n=Us.Offers.Select(o=>o.Niche).Where(i=>Tools.Worth(t,i)>0).DefaultIfEmpty(t.For[0].Niche).First();ShowNiche(n);bench=true;},true));
    }
}
