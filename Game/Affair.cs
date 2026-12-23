using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// An event with a choice takes the home screen until the player decides or puts it off.
public partial class Main {
    int way=-1;
    bool putOff,decided;
    Affair known;
    static string MonthName(int month){var d=Origin.AddMonths(month);return new[]{"январь","февраль","март","апрель","май","июнь","июль","август","сентябрь","октябрь","ноябрь","декабрь"}[d.Month-1]+" "+d.Year;}
    void Decision(){
        var e=w.Case;var ways=w.Ways(e);if(way>=ways.Length||way>=0&&ways[way].Block!="")way=-1;
        List("Нужно решение");Item(Affairs.Titles[e.Kind],"","До "+DayOf(Month(w.Period+1)-Day),true,()=>{});
        if(advice.Title!=null&&advice.Next!=null)Item(advice.Title,"","Можно заняться и этим",false,advice.Act,null,true,advice.Next);
        foreach(var item in Waiting()){if(listY>520)break;Item(item.Title,"",item.Sub,false,item.Act,null,true,item.Next);}
        int y=Mid(Affairs.Titles[e.Kind],w.CaseText(e))+14;
        int room=Top+High-92-y,h=Math.Min(112,(room-(ways.Length-1)*12)/ways.Length);
        for(int i=0;i<ways.Length;i++){
            int k=i;var v=ways[i];bool on=i==way,free=v.Block=="";var box=new Rect2(midX,y,midW,h);bool hover=free&&box.HasPoint(pointer);
            Box(midX,y,midW,h,on?pick:hover?over:panel,on||hover?copper:edge,12,on?2:1);
            float cy=y+h/2f;DrawArc(new(midX+28,cy),9,0,Mathf.Tau,28,on?copper:sand,2,true);if(on)Dot(midX+28,cy,5,copper);
            int rows=Wide(v.Effect,15)>midW-76?2:1,up=y+(h-24-rows*22)/2;
            string side=!free?v.Block:i==Affairs.Quiet[e.Kind]?"если не решить":"";
            Put(sans,side,midX+midW-16-Len(sans,side,14),up+19,14,free?dim:gold);
            Put(bold,v.Name,midX+54,up+20,18,free?ink:new Color("a5998b"));Para(v.Effect,midX+54,up+45,midW-76,15,free?dim:new Color("b3a899"));
            if(free)Link(box,v.Name,()=>way=k);
            y+=h+12;
        }
        var a=w.Me;
        Strip(("Решить до",DayOf(Month(w.Period+1)-Day),null),("Деньги после выбора",way<0?"—":Cash(a.Cash-Spend(e,way)),way>=0&&a.Cash-Spend(e,way)<a.Commitments()?gold:null),("Останется к 1-му числу",Cash(a.Forecast(w.Period)-(way<0?0:Spend(e,way))),a.Forecast(w.Period)-(way<0?0:Spend(e,way))<0?gold:null));
        Live("Что известно");
        Stats(("Доверие",Percent(Faith(e.Niche)),null),("Слава",$"{a.Lab.Fame:F0} из 100",null));
        var facts=CaseFacts(e);if(facts.Length>0)Rows(e.Niche>=0?Niches.All[e.Niche].Name:"Подробности",facts);
        if(w.Story.Count>0){var last=w.Story[^1];Rows("Прошлое решение",(last.Took,Brief(Month(last.Month)),null));Say(last.After);LiveLink("Все решения",()=>decided=true);}
        else Say("Последствия написаны на каждом варианте. Самые важные решения вспомнит финал партии.");
        Foot(way<0?"Выберите вариант. Если не успеть, сработает помеченный":"Можно решить сейчас",way>=0,("Решить",()=>{if(w.Resolve(way)){way=-1;known=null;Opened_();}},way>=0),("Позже",()=>putOff=true,true));
    }
    void Opened_(){past=-1;if(w.Over)Go(7);else decided=true;}
    static string Percent(double x)=>$"{x*100:F0} из 100";
    double Faith(int niche)=>niche>=0?w.Me.Trust[niche]:w.Me.Listings.Count>0?w.Me.Listings.Average(l=>w.Me.Trust[l.Niche]):w.Me.Trust.Average();
    // Money an option takes at once. Monthly payments are named on the option.
    int Spend(Affair e,int k)=>w.Cost(e,k);
    (string,string,Color?)[] CaseFacts(Affair e){
        var a=w.Me;var list=new List<(string,string,Color?)>();
        if(e.Niche>=0&&a.Listings.Find(l=>l.Niche==e.Niche) is {} l&&(l.Bill??l.Last) is {} b){
            list.Add(("Клиенты",Num(b.Clients),null));list.Add(("Прибыль в месяц",DeltaCash(b.Profit),Tone(b.Profit)));list.Add(("Ваша цена",l.Price+" $",null));
            if(e.Kind==Affairs.War)list.Add(("Цена "+e.Who,e.Id+" $",gold));
        }
        switch(e.Kind){
            case Affairs.Leak:{var on=a.Listings.Where(x=>x.Net==e.Id).ToArray();list.Add(("Модель",a.Nets[e.Id].Name??"",null));list.Add(("Продаётся в нишах",on.Length.ToString(),null));list.Add(("Клиенты",Num(on.Sum(x=>(x.Bill??x.Last)?.Clients??0)),null));break;}
            case Affairs.Chips:if(a.Run!=null){list.Add(("Модель",a.Run.Name??"",null));list.Add(("Готова",Brief(Month(a.Run.Due)),null));list.Add(("Уже вложено",Cash(a.Run.Paid),null));}break;
            case Affairs.Poach:if(a.Team.Find(c=>c.Person.Id==e.Id) is {} c){list.Add((c.Person.Title,Count(c.Person.Years,"год опыта","года опыта","лет опыта"),null));list.Add(("Зарплата",Cash(c.Salary),null));list.Add(("Людей в студии",a.Team.Count.ToString(),null));}break;
            case Affairs.Buyout:list.Add(("Ваша доля",$"{a.Ownership*100:F0} %",null));list.Add(("Её цена сейчас",Short(a.FounderValue()),null));list.Add(("До конца партии",Often(w.Months-w.Period),null));break;
            case Affairs.Rescue:if(w.Firms.Find(f=>f.Name==e.Who) is {} f){list.Add(("Продажи за всё время",Short(f.Revenue),null));list.Add(("Моделей",f.Nets.Count.ToString(),null));}break;
            case Affairs.Open:list.Add(("Модель",a.Nets[e.Id].Name??"",null));list.Add(("Обучена",MonthName(a.Nets[e.Id].Made),null));break;
            case Affairs.Idea:list.Add(("Уже сделано",$"{a.Lab.Part[e.Id]*100:F0} %",null));list.Add(("Обычным путём",Often(w.MonthsLeft(a,e.Id)),null));break;
        }
        return list.ToArray();
    }
    // What came of it. Stays until the player goes on. Earlier decisions open from the list.
    int past=-1;
    void Outcome(){
        int at=past>=0&&past<w.Story.Count?past:w.Story.Count-1;var v=w.Story[at];var a=w.Me;
        List("Ваши решения");
        for(int i=w.Story.Count-1;i>=0&&listY<Top+High-70;i--){int k=i;var x=w.Story[i];Item(x.Title,"",MonthName(x.Month)+", "+x.Took.ToLower(),i==at,()=>past=k);}
        int y=Mid(v.Title,v.Late?"Решение не было принято вовремя, поэтому сработал осторожный вариант.":"Вы приняли решение, и вот что вышло.")+34;
        y=Para(v.Took,midX,y,midW,27,ink);Para(v.After,midX,y-2,Math.Min(midW,620),18,ink);
        if(w.Trail.Count>2){Put(bold,"Цена вашей доли по месяцам",midX,Top+232,16,ink);Path_([],Top+282,Top+High-140-(Top+282));}
        Strip(("Деньги",Cash(a.Cash),null),("К 1-му числу",Cash(a.Forecast(w.Period)),a.Forecast(w.Period)<0?gold:null),("Слава",$"{a.Lab.Fame:F0} из 100",null));
        Live("Студия теперь");
        Stats(("Доверие",Percent(Faith(-1)),null),("Цена доли",Short(a.FounderValue()),null));
        if(a.Flows.Count>0)Rows("Ещё впереди",a.Flows.Select(x=>(x.Reason,x.From==x.Until?Brief(Month(x.Until)):DeltaCash(x.Sum),x.Sum<0?gold:(Color?)null)).Take(4).ToArray());
        Say("Решения складываются в историю студии. Её покажет финал.");
        Foot("Партия продолжается",true,("Продолжить",()=>{decided=false;past=-1;},true));
    }
}
