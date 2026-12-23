using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// The events of the studio and of the market, told in plain words.
public partial class Main {
    int feed,feedMode;
    readonly Dictionary<Line,Tale> told=new();World toldOf;
    // The wording of a line does not change later, so it is worked out once.
    Tale Story(Line l){
        if(toldOf!=w){told.Clear();toldOf=w;}
        return told.TryGetValue(l,out var tale)?tale:told[l]=w.Tell(l);
    }
    static readonly string[] FeedModes={"Важное","Ваша студия","Соперники","Всё"};
    // Newest first. 0 important, 1 own, 2 rivals and the world, 3 everything except the notes studios leave for themselves.
    IEnumerable<Line> Stories(int mode)=>w.Log.AsEnumerable().Reverse().Where(l=>Story(l) is var s&&s.Weight>0&&(mode switch{0=>s.Weight==2,1=>s.Mine,2=>!s.Mine,_=>true}));
    string Freshest()=>Stories(0).FirstOrDefault() is {} l?Story(l).Text.TrimEnd('.'):"Студия работает";
    void Events(){
        var lines=Stories(feedMode).ToArray();const int per=11;
        Mid("События","",true);
        for(int i=0;i<FeedModes.Length;i++){int k=i;Button(FeedModes[i],midX+midW-4*138+i*138,Top+18,130,38,()=>{feedMode=k;feed=0;},feedMode==i);}
        feed=Math.Clamp(feed,0,Math.Max(0,(lines.Length-1)/per));int y=Top+72,day=-1;
        foreach(var l in lines.Skip(feed*per).Take(per)){
            var s=Story(l);RowBox(y,41,s.Text,()=>Open(l.At,l.Text,Target(l.Text)));
            // The date is written once for all events of a day.
            if(l.At/Day!=day){day=l.At/Day;Cell(Brief(l.At)+" "+Origin.AddMinutes(l.At).Year,0,y+27,false,dim);}
            Icon(s.Topic,midX+128,y+21,.78f,s.Mine?copper:mark,1.5f);
            Cell(s.Text,152,y+27,false,s.Mine||feedMode!=3?ink:dim,s.Mine&&s.Weight==2&&feedMode!=0,midW-156);
            if(Len(sans,s.Text,16)>midW-156)Tip(midX,y,midW,41,s.Text);
            y+=42;
        }
        if(lines.Length==0)Cell(feedMode==2?"О соперниках пока ничего не слышно.":"Здесь пока пусто. События появятся, когда пойдёт время.",0,y+27,false,dim);
        if(lines.Length>per){Button("‹",midX,Top+High-46,46,34,()=>feed--,false,feed>0);Button("›",midX+54,Top+High-46,46,34,()=>feed++,false,feed*per+per<lines.Length);Put(sans,$"{feed+1} из {(lines.Length+per-1)/per}",midX+112,Top+High-24,14,dim);}
        Live("Что впереди");
        int next=w.Eras?Array.FindIndex(Niches.EraStart,v=>v>w.Now):-1;
        Stats(("Новая эпоха",next<0?"—":MonthOf(PeriodOf(Niches.EraStart[next])),null),("Конец партии","дек. "+w.LastYear,null));
        Rows("Календарь",Ahead().Take(8).Select(e=>(e.Title,Brief(e.At),(Color?)null)).ToArray());
        if(Opened==2)LiveLink("Журнал решений",()=>Go(9));
        Foot("Нажмите на событие, чтобы открыть подробности",true);
    }
}
