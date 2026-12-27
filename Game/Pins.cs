using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Cards that stay beside the open window: a niche, a model or a studio to look at while something else is decided.
public partial class Main {
    const int MostPins=3,PinX=1078,PinW=256;
    const float Tight=6/7f; // the window gives a seventh of its size to the cards
    enum Pinned{Niche,Model,Studio}
    readonly List<(Pinned What,int A,int B)> pins=new();
    void Pin(Pinned what,int a,int b=0){if(!pins.Remove((what,a,b))){if(pins.Count>=MostPins)pins.RemoveAt(0);pins.Add((what,a,b));}}
    void PinButton(Pinned what,int a,int b=0){
        bool on=pins.Contains((what,a,b));int x=midX+midW-142;Button(on?"Закреплено рядом":"Закрепить рядом",x,Top+20,142,32,()=>Pin(what,a,b),on);
        Tip(x,Top+20,142,32,on?"Нажмите, чтобы убрать карточку.":"Маленькая карточка останется рядом с любым окном, например пока вы собираете новую модель.");
    }
    // Where windows and the home screen stand while there are cards.
    void Stage(Vector2 at){if(pins.Count==0)Place(at);else Place(new Vector2(-32,14)+at,Tight);}
    void DrawPins(){
        int y=40,from=hit.Count;Place(Vector2.Zero);
        foreach(var p in pins.ToArray())y+=DrawPin(p,y)+10;
        // A window moved under the cards does not take their clicks.
        var own=hit.GetRange(from,hit.Count-from);hit.RemoveRange(from,own.Count);hit.InsertRange(0,own);
    }
    int DrawPin((Pinned What,int A,int B) p,int y){
        const int x=PinX,left=x+14,wide=PinW-28;bool making=hall==ReleaseHall;var mine=making?Planned():null;
        string title,about;var rows=new List<(string Name,string Value,Color? Tint)>();
        if(p.What==Pinned.Niche){
            var n=Market.Niches[p.A];title=n.Name;about=string.Join(", ",n.Needs.Select((v,i)=>(v,i)).Where(q=>q.v>0).OrderByDescending(q=>q.v).Select(q=>Talent.Names[q.i]+" "+Pct(q.v)));
            double floor=g.Floor(p.A,g.Month);bool open=g.Dawn(p.A)<=g.Month;rows.Add(("Нужно очков","от "+floor.ToString("0"),null));
            var best=g.Studios.Where(s=>!s.Closed&&s.Clients(p.A)>0).OrderByDescending(s=>s.Income(p.A)).Select(s=>(Studio:s,Offer:s.Offers.Where(o=>o.Niche==p.A).MaxBy(o=>o.Income))).FirstOrDefault();
            if(!open)rows.Add(("Откроется",From(g.Dawn(p.A)),null));
            else if(best.Studio!=null){rows.Add(("Лидер",best.Studio==Us?"вы":Called(best.Studio),null));rows.Add(("Очки лидера",Market.Points(n,best.Studio.Models[best.Offer.Model].Scores).ToString("0"),null));rows.Add(("Его цена",Tag(best.Offer.Price),null));}
            if(making){double points=mine.Home==n.Home?Market.Points(n,mine.Scores):0;rows.Add(("Новая модель",mine.Home==n.Home?points.ToString("0"):"не там",points>floor?cyan:gold));}
            else if(g.OnSale(Us).Where(m=>m.Home==n.Home).Select(m=>Market.Points(n,m.Scores)).DefaultIfEmpty(0).Max() is >0 and var own)rows.Add(("Ваши очки",own.ToString("0"),own>floor?cyan:gold));
        }else if(p.What==Pinned.Model){
            var m=g.Studios[p.A].Models[p.B];title=m.Name;about=$"{Params(m.Design.Size)} параметров, {Market.Where[m.Home]}";
            foreach(int i in Enumerable.Range(0,Talent.Count).Where(i=>m.Scores[i]>0||making&&mine.Scores[i]>0).OrderByDescending(i=>m.Scores[i]).Take(pins.Count>2?6:8)){
                double gap=making?mine.Scores[i]-m.Scores[i]:0;rows.Add((Talent.Names[i],m.Scores[i].ToString("0")+(making?gap.ToString("  +0;  −0;  =0"):""),!making?null:gap>0?cyan:gold));}
        }else{
            var s=g.Studios[p.A];title=g.Match==null?s.Name:Called(p.A);about=s.Closed?"Студия закрылась":$"{g.Place(s)}-е место за последний год";
            rows.Add(("Доля основателей",Usd(g.Stake(s)),null));rows.Add(("Выручка",Usd(s.Sales(1)),null));rows.Add(("Мощность",Petas(s.PF()),null));
            if(s.Models.Count>0){rows.Add(("Последняя модель",Params(s.Models[^1].Design.Size),null));rows.Add(("Клиентов",Dates.Short(s.Offers.Sum(o=>o.Clients)),null));}
        }
        int say=Lines(about,wide,14)*21,h=44+say+rows.Count*27+10;Box(x,y,PinW,h,panel,edge,14);
        int size=Snug(bold,title,wide-34,19);Put(bold,Cut(bold,title,wide-34,size),left,y+29,size,ink);
        Link(new Rect2(left,y+4,wide-34,36),"Карточка: "+title,()=>{if(p.What==Pinned.Niche)ShowNiche(p.A);else if(p.What==Pinned.Studio)ShowStudio(p.A);else if(p.A==g.Seat)ShowModel(p.B);else{OpenHall(StatsHall,CatalogTab);chosenKey=g.Studios[p.A].Models[p.B];}});
        int cx=x+PinW-38,cy=y+8;var close=new Rect2(cx,cy,30,28);var c=close.HasPoint(pointer)?copper:dim;DrawLine(new(cx+10,cy+9),new(cx+20,cy+19),c,2,true);DrawLine(new(cx+20,cy+9),new(cx+10,cy+19),c,2,true);Link(close,"Убрать карточку: "+title,()=>pins.Remove(p));
        Para(about,left,y+51,wide,14,dim);int at=y+44+say;
        foreach(var r in rows){R(left,at,wide,1,edge);Put(sans,Cut(sans,r.Name,wide-Len(mono,r.Value,14)-8,14),left,at+19,14,dim);Put(mono,r.Value,left+wide-Len(mono,r.Value,14),at+19,14,r.Tint??ink);at+=27;}
        return h;
    }
    static int Lines(string text,int width,int size){
        int lines=1;string line="";
        foreach(var word in text.Split(' ')){string longer=line==""?word:line+" "+word;if(line!=""&&Wide(longer,size)>width){lines++;line=word;}else line=longer;}
        return lines;
    }
}
