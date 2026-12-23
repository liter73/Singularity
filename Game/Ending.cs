using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// The last screen tells what the studio became, how it got there and what became of the others.
public partial class Main {
    int moment=-1;
    string FateName()=>w.Fate() switch{World.Broke=>"Не выдержали гонки",World.Bought=>"Продали вовремя",World.Leading=>"Лидер рынка",World.Trusted=>"Студия, которой доверяют",World.Master=>"Мастер своего дела",_=>"Устояли до конца"};
    string FateLine()=>w.Fate() switch{
        World.Broke=>"Деньги закончились раньше, чем партия."+(w.Trail.Count>3?$" Лучшим месяцем был {MonthName(w.Peak())}, к такой цене студия больше не вернулась.":""),
        World.Bought=>$"Вы продали студию {LongDate(w.SoldAt)} года за {Cash(w.SoldFor)}. Дальше гонка идёт без вас.",
        World.Leading=>Ending(),
        World.Trusted=>"Первой вы не стали, но вашим моделям верят больше, чем чужим. Вы честно отвечали за ошибки.",
        World.Master=>$"Гонку выиграли другие, но в нише «{Niches.All[Enumerable.Range(0,Niches.All.Length).First(i=>w.Leader(i)==w.Me)].Name}» лучше вас никого нет.",
        _=>"Студия дожила до конца 2024 года. Побед для истории не хватило, зато есть с чего начать следующую."};
    void Finale(){
        var a=w.Me;var best=w.Moments();
        List(best.Length>0?"Что изменило партию":"История студии");
        for(int i=0;i<best.Length;i++){int k=i;var v=best[i];Item(v.Title,(i+1).ToString(),MonthName(v.Month)+", "+v.Took.ToLower(),moment==i,()=>moment=moment==k?-1:k,copper);}
        if(best.Length==0)Para("Событий с выбором в этой партии не было.",ListX+18,listY+20,ListW-36,15,dim);
        var net=a.Nets.Where(n=>n.Power!=null).MaxBy(n=>n.Power.Sum());
        Facts("За всю партию",new[]{("Заказов выиграно",a.Wins.ToString()),("Моделей обучено",(a.Nets.Count>0?a.Nets.Count:a.ModelCount()).ToString()),("Лучшая модель",net?.Name??"—"),("Продажи",Short(a.Revenue))});
        int y=Mid(FateName(),w.Sandbox?"Песочница закончилась. "+FateLine():FateLine(),false,null);
        if(moment>=0&&moment<best.Length){var v=best[moment];Box(midX,y+2,midW,54,pick,edge,12);Fit($"{Capital(MonthName(v.Month))}. {v.After}",midX+16,y+35,midW-32,16,ink);}
        else Put(sans,best.Length>0?"Цена вашей доли по месяцам. Цифрами отмечены три главных решения.":"Цена вашей доли по месяцам.",midX,y+35,15,dim);
        Path_(best,y+92,Top+High-140-(y+92));
        int place=1+w.Firms.Skip(1).Count(f=>f.FounderValue()>a.FounderValue());
        Strip((w.Sold?"Получено":"Цена доли",Cash(w.Sold?w.SoldFor:a.FounderValue()),null),("Место по цене",w.Sold||a.Closed?"—":$"{place}-е из {w.Firms.Count}",place==1&&!w.Sold&&!a.Closed?cyan:null),("Доверие",Percent(Faith(-1)),null),w.Labs?("Мировые рекорды",w.Records(a).ToString(),null):("Победы",a.Wins.ToString(),null));
        Live("Что стало с другими");
        Rows("",w.Firms.Skip(1).OrderByDescending(f=>f.FounderValue()).Select(f=>(f.Name,f.Closed?"закрылась "+(f.Books.Count>0?Origin.AddMonths(f.Books[^1].Month+1).Year.ToString():""):Short(f.FounderValue()),f.Closed?gold:(Color?)null)).ToArray());
        var top=w.Firms.Skip(1).Where(f=>!f.Closed).MaxBy(f=>f.FounderValue());int gone=w.Firms.Skip(1).Count(f=>f.Closed);
        Say((top==null?"Никто из соперников не дожил до конца.":$"Сильнейший соперник: {top.Name}.")+(gone>0&&top!=null?$" {Count(gone,"студия закрылась","студии закрылись","студий закрылось")}.":""));
        if(w.Story.Count>0&&w.Story.All(v=>v.Late))Say("Все решения за вас приняло время.");
        else if(w.Story.Count>0)Say($"Вы приняли {Count(w.Story.Count(v=>!v.Late),"решение","решения","решений")}"+(w.Story.Any(v=>v.Late)?$", ещё {w.Story.Count(v=>v.Late)} время приняло за вас.":"."));
        LiveLink("Рейтинг студий",()=>Go(3));
        Foot(w.Victory?"Вы победили":w.Sandbox?"Песочница окончена":"Победой считается только «Лидер рынка»",w.Victory,("Новая игра",()=>reset=true,true));
    }
    // The player's share against the strongest rival, with the decisions on the line.
    void Path_(Verdict[] best,int y,int h){
        var a=w.Me;var mine=w.Trail.Count>=a.Books.Count&&w.Trail.Count>1?w.Trail.ToArray():a.Books.Select(b=>b.Cash).ToArray();
        var foes=w.Trail.Count>=a.Books.Count?w.Field.ToArray():[];if(mine.Length<2)return;
        double top=Math.Max(1,Math.Max(mine.Max(),foes.DefaultIfEmpty(0).Max())),low=Math.Min(0,mine.Min());int months=Math.Max(mine.Length,2);
        float X(int m)=>midX+58+(midW-74)*m/(float)(months-1);float Y(double v)=>y+h-(float)(h*(v-low)/(top-low));
        for(int i=0;i<=3;i++){double v=top*i/3;R(midX+58,Y(v),midW-74,1,i==0?sand:new Color("ebe2d2"));string s=i==0?"0":v>=1000000?(v/1000000).ToString("0.0",Ru)+" млн":(int)(v/1000)+" тыс.";Put(sans,s,midX+50-Len(sans,s,13),Y(v)+5,13,dim);}
        for(int m=0;m<months;m++)if(Origin.AddMonths(m).Month==1&&(months>18||m%12==0)){string s=Origin.AddMonths(m).Year.ToString();Put(sans,s,Math.Min(X(m),midX+midW-Len(sans,s,13)),y+h+21,13,dim);}
        if(foes.Length>1)DrawPolyline(foes.Select((v,m)=>new Vector2(X(m),Y(v))).ToArray(),mark,1.6f,true);
        DrawPolyline(mine.Select((v,m)=>new Vector2(X(m),Y(v))).ToArray(),copper,3.2f,true);
        foreach(var v in w.Story){int m=Math.Min(v.Month,months-1);Dot(X(m),Y(mine[m]),4,copper);Dot(X(m),Y(mine[m]),2.2f,panel);Tip((int)X(m)-9,(int)Y(mine[m])-9,18,18,v.Title+": "+v.Took.ToLower());}
        for(int i=0;i<best.Length;i++){
            int k=i,m=Math.Min(best[i].Month,months-1);float x=X(m),at=Math.Max(y-6,Y(mine[m])-24);bool on=moment==i;
            R(x-.5f,at,1,Y(mine[m])-at,copper);Dot(x,at,on?14:12,on?deep:copper);string s=(i+1).ToString();Put(bold,s,x-Len(bold,s,14)/2,at+5,14,white);
            hit.Add((new Rect2(x-15,at-15,30,30),()=>moment=moment==k?-1:k));
        }
        float lx=midX+58,ly=y-20;Dot(lx+5,ly-5,5,copper);Put(sans,"Вы",lx+16,ly,14,ink);if(foes.Length>1){Dot(lx+58,ly-5,5,mark);Put(sans,"Сильнейший соперник",lx+69,ly,14,dim);}
    }
}
