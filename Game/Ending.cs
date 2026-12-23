using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// The last screen: which goals are reached, the numbers of the campaign and where the others ended.
public partial class Main {
    static string MonthName(int month){var d=Origin.AddMonths(month);return new[]{"январь","февраль","март","апрель","май","июнь","июль","август","сентябрь","октябрь","ноябрь","декабрь"}[d.Month-1]+" "+d.Year;}
    static string Percent(double x)=>$"{x*100:F0} из 100";
    double Faith()=>w.Me.Listings.Count>0?w.Me.Listings.Average(l=>w.Me.Trust[l.Niche]):w.Me.Trust.Average();
    void Finale(){
        var a=w.Me;List("Цели");
        for(int i=0;i<(w.Labs?4:3);i++){int k=i;var g=Aim(i);Item(g.Name,"",w.Reached(i)&&!a.Closed?"Цель достигнута":"Итог: "+g.State,false,()=>{Go(7);homeTab=2;goalView=k;},w.Reached(i)&&!a.Closed?cyan:null);}
        var net=a.Nets.Where(n=>n.Power!=null).MaxBy(n=>n.Power.Sum());
        Facts("За всю партию",new[]{("Заказов выиграно",a.Wins.ToString()),("Моделей обучено",(a.Nets.Count>0?a.Nets.Count:a.ModelCount()).ToString()),("Лучшая модель",net?.Name??"—"),("Продажи",Short(a.Revenue))});
        int y=Mid(Fate_(),Ending(),false,null);
        Put(sans,"Цена вашей доли по месяцам."+(w.Trail.Count>3?$" Самой дорогой она была в {In(w.Peak())}.":""),midX,y+35,15,dim);
        Path_(y+92,Top+High-140-(y+92));
        int place=1+w.Firms.Skip(1).Count(f=>f.FounderValue()>a.FounderValue());
        Strip(("Цена доли",Cash(a.FounderValue()),null),("Место по цене",a.Closed?"—":$"{place}-е из {w.Firms.Count}",place==1&&!a.Closed?cyan:null),("Доверие",Percent(Faith()),null),w.Labs?("Мировые рекорды",w.Records(a).ToString(),null):("Победы",a.Wins.ToString(),null));
        Live("Соперники");
        Rows("",w.Firms.Skip(1).OrderByDescending(f=>f.FounderValue()).Select(f=>(f.Name,f.Closed?"закрылась "+(f.Books.Count>0?Origin.AddMonths(f.Books[^1].Month+1).Year.ToString():""):Short(f.FounderValue()),f.Closed?gold:(Color?)null)).ToArray());
        var top=w.Firms.Skip(1).Where(f=>!f.Closed).MaxBy(f=>f.FounderValue());int gone=w.Firms.Skip(1).Count(f=>f.Closed);
        Say((top==null?"Никто из соперников не дожил до конца.":$"Сильнейший соперник: {top.Name}.")+(gone>0&&top!=null?$" {Count(gone,"студия закрылась","студии закрылись","студий закрылось")}.":""));
        LiveLink("Рейтинг студий",()=>Go(3));
        Foot(w.Victory?"Вы победили":w.Sandbox?"Песочница окончена":"Ни одна цель не достигнута",w.Victory,("Новая игра",()=>reset=true,true));
    }
    // The player's share against the strongest rival.
    void Path_(int y,int h){
        var a=w.Me;var mine=w.Trail.Count>=a.Books.Count&&w.Trail.Count>1?w.Trail.ToArray():a.Books.Select(b=>b.Cash).ToArray();
        var foes=w.Trail.Count>=a.Books.Count?w.Field.ToArray():[];if(mine.Length<2)return;
        double top=Math.Max(1,Math.Max(mine.Max(),foes.DefaultIfEmpty(0).Max())),low=Math.Min(0,mine.Min());int months=Math.Max(mine.Length,2);
        float X(int m)=>midX+58+(midW-74)*m/(float)(months-1);float Y(double v)=>y+h-(float)(h*(v-low)/(top-low));
        for(int i=0;i<=3;i++){double v=top*i/3;R(midX+58,Y(v),midW-74,1,i==0?sand:rule);string s=i==0?"0":v>=1000000?(v/1000000).ToString("0.0",Ru)+" млн":(int)(v/1000)+" тыс.";Put(sans,s,midX+50-Len(sans,s,13),Y(v)+5,13,dim);}
        for(int m=0;m<months;m++)if(Origin.AddMonths(m).Month==1&&(months>18||m%12==0)){string s=Origin.AddMonths(m).Year.ToString();Put(sans,s,Math.Min(X(m),midX+midW-Len(sans,s,13)),y+h+21,13,dim);}
        if(foes.Length>1)DrawPolyline(foes.Select((v,m)=>new Vector2(X(m),Y(v))).ToArray(),mark,1.6f,true);
        DrawPolyline(mine.Select((v,m)=>new Vector2(X(m),Y(v))).ToArray(),copper,3.2f,true);
        float lx=midX+58,ly=y-20;Dot(lx+5,ly-5,5,copper);Put(sans,"Вы",lx+16,ly,14,ink);if(foes.Length>1){Dot(lx+58,ly-5,5,mark);Put(sans,"Сильнейший соперник",lx+69,ly,14,dim);}
    }
}
