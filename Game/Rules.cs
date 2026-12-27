using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// The rules of a match on the screen: every one with its choice and one line about what it changes. The host sets them, the others read the same page.
public partial class Main {
    // Set makes new rules out of old ones, so that the page, the news about changes and the list in a match read the same table.
    sealed record Clause(string Shelf,string Name,Func<Charter,string> Say,string[] Answers,Func<Charter,int> Now,Func<Charter,int,Charter> Set);
    static readonly string[] RuleShelves=["Партия","Студии","Соперники","Отношения"];
    static readonly string[] YesNo=["Нет","Да"];
    static string Clock_(int s)=>s==0?"нет":s%60==0?s/60+" мин":s+" с";
    static Clause Pick_<T>(string shelf,string name,Func<Charter,string> say,T[] all,Func<T,string> show,Func<Charter,T> read,Func<Charter,T,Charter> write)=>new(shelf,name,say,all.Select(show).ToArray(),c=>Array.IndexOf(all,read(c)),(c,i)=>write(c,all[i]));
    static Clause Flag(string shelf,string name,string say,Func<Charter,bool> read,Func<Charter,bool,Charter> write)=>new(shelf,name,_=>say,YesNo,c=>read(c)?1:0,(c,i)=>write(c,i==1));
    static readonly Clause[] Clauses=[
        new("Партия","Победа",c=>c.Goal switch{Goal.Teams=>"Доли в команде складываются. Команду выбирают слева.",Goal.Together=>"Средняя доля игроков должна обогнать лучшего соперника.",_=>"Решает доля основателей за последний год."},["Каждый сам","Команды","Все вместе"],c=>(int)c.Goal,(c,i)=>c with{Goal=(Goal)i}),
        Pick_("Партия","Мест",c=>"Сколько человек может войти, вместе с хозяином.",[2,3,4],v=>v.ToString(),c=>c.Seats,(c,v)=>c with{Seats=v}),
        Pick_("Партия","Последний год",c=>c.Seconds==0?"Без часов длина партии зависит от вас.":$"Не больше {Long(c.Last*c.Seconds+Math.Max(0,c.Prepare-c.Seconds))} без пауз, обычно меньше.",Charter.Ends,v=>Dates.Year(v-1).ToString(),c=>c.Last,(c,v)=>c with{Last=v}),
        Pick_("Партия","Месяц длится",c=>c.Seconds==0?"Следующий месяц начнётся, только когда готовы все.":"Если готовы все, следующий месяц начнётся раньше.",Charter.Clocks,v=>v==0?"готовы все":v+" с",c=>c.Seconds,(c,v)=>c with{Seconds=v}),
        Pick_("Партия","Первый месяц",c=>"Время, чтобы спокойно собрать первую модель.",Charter.Prepares,v=>v==0?"как все":v/60+" мин",c=>c.Prepare,(c,v)=>c with{Prepare=v}),
        Pick_("Партия","Пауза на каждого",c=>"Запас на всю партию. Пауза останавливает время у всех.",Charter.Pauses,Clock_,c=>c.Pause,(c,v)=>c with{Pause=v}),
        new("Партия","Если пропала связь",c=>c.Absent==Absent.Wait?"Время стоит до трёх минут, потом студию берёт автоматика.":"Студию берёт автоматика, вернуться можно в любой момент.",["Играть дальше","Ждать игрока"],c=>(int)c.Absent,(c,i)=>c with{Absent=(Absent)i}),
        Pick_("Студии","Деньги на старте",c=>"У каждого одинаково. Фору одному игроку задают слева.",Charter.Purses,v=>Dates.Short(v),c=>c.Cash,(c,v)=>c with{Cash=v}),
        Flag("Студии","Спасение от закрытия","Инвесторы один раз закроют долги студии и заберут половину доли.",c=>c.Second,(c,v)=>c with{Second=v}),
        Flag("Студии","Чужие книги открыты","Видны деньги, расходы и люди друг друга. Модели, цены и выручка видны всегда.",c=>c.Open,(c,v)=>c with{Open=v}),
        Pick_("Студии","Покупателей",c=>"Рынок и так подстраивается под число студий.",Charter.Crowds,v=>v<1?"Меньше":v>1?"Больше":"Обычно",c=>c.Crowd,(c,v)=>c with{Crowd=v}),
        Pick_("Соперники","Сила соперников",c=>"Насколько быстро они растут и сколько тратят на модели.",Charter.Forces,v=>v<1?"Слабее":v>1?"Сильнее":"Обычная",c=>c.Force,(c,v)=>c with{Force=v}),
        Flag("Отношения","Сделки","Деньги, мощность, открытия, лицензии и доли между игроками.",c=>c.Deals,(c,v)=>c with{Deals=v}),
        Pick_("Отношения","Помощь в год",c=>"Часть годовой выручки, которую можно подарить чужой команде.",Charter.Aids,v=>v<0?"Любая":v==0?"Нет":Pct(v),c=>c.Aid,(c,v)=>c with{Aid=v}),
        Pick_("Отношения","Мир в начале",c=>"Месяцев, пока нападать нельзя никому.",Charter.Truces,v=>v==0?"Нет":v.ToString(),c=>c.Peace,(c,v)=>c with{Peace=v}),
        Flag("Отношения","Переманивание","Пятая часть исследователей или инженеров уходит к другому.",c=>c.Poach,(c,v)=>c with{Poach=v}),
        Flag("Отношения","Чужие ответы","Модель тайно учится на ответах чужой. Если заметят, будет штраф.",c=>c.Distil,(c,v)=>c with{Distil=v}),
        Flag("Отношения","Наступление в нише","Полгода рекламы и скидок, чтобы отобрать покупателей.",c=>c.Push,(c,v)=>c with{Push=v}),
        Flag("Отношения","Жалоба на монополию","Большинство может придержать того, кто ушёл далеко вперёд.",c=>c.Accuse,(c,v)=>c with{Accuse=v})];
    static string Long(int seconds){int m=(int)Math.Round(seconds/60.0);return m<60?m+" мин":m/60+" ч"+(m%60==0?"":" "+m%60+" мин");}
    // The difference between two sets of rules in words.
    static List<string> Changes(Charter a,Charter b){
        var all=Clauses.Where(r=>r.Now(a)!=r.Now(b)).Select(r=>$"{r.Name.ToLower()}: {(r.Now(b)<0?"особое":r.Answers[r.Now(b)].ToLower())}").ToList();
        var gone=a.Rivals.Except(b.Rivals).ToArray();var come=b.Rivals.Except(a.Rivals).ToArray();if(gone.Length>0)all.Add("без "+string.Join(", ",gone));if(come.Length>0)all.Add("снова с "+string.Join(", ",come));return all;
    }
    static bool SameRules(Charter a,Charter b)=>Changes(a,b).Count==0;
    int ruleShelf;
    void DrawRules(int x,int y,int w,int h,Charter c,Action<Charter> set,int people){
        bool may=set!=null;Put(bold,"Правила партии",x,y+34,20,ink);int preset=Array.FindIndex(Charter.Presets,p=>SameRules(p.Rules with{Seats=c.Seats},c));
        if(!may&&preset<0||may&&preset<0)Put(sans,"свои",x+w-Len(sans,"свои",15),y+33,15,dim);
        Answers("Набор",x,y+50,w,36,Charter.Presets.Select(p=>p.Name).ToArray(),preset,i=>set(Charter.Presets[i].Rules with{Seats=c.Seats}),may,i=>Charter.Presets[i].About);
        int part=w/RuleShelves.Length;for(int i=0;i<RuleShelves.Length;i++){int k=i;var box=new Rect2(x+i*part,y+98,part,36);bool on=i==ruleShelf;var face=on?bold:sans;Put(face,RuleShelves[i],x+i*part+(part-Len(face,RuleShelves[i],15))/2,y+121,15,on||box.HasPoint(pointer)?ink:dim);if(on)DrawRect(new Rect2(x+i*part+8,y+131,part-16,3),copper);Link(box,"Правила: "+RuleShelves[i],()=>ruleShelf=k);}
        R(x,y+134,w,1,edge);RowsAt(x,y+146,w);var rows=Clauses.Where(r=>r.Shelf==RuleShelves[ruleShelf]).ToArray();int step=Math.Min(74,(h-150)/rows.Length);
        foreach(var r in rows){
            // The name and the answers share a line, the explanation goes below.
            int side=Math.Min(w-150,Math.Max(128,r.Answers.Max(a=>(int)Len(bold,a,15)+20)*r.Answers.Length));int size=Snug(bold,r.Name,w-side-10,16);
            Put(bold,Cut(bold,r.Name,w-side-10,size),x,rowY+22,size,ink);Answers(r.Name,x+w-side,rowY,side,34,r.Answers,r.Now(c),i=>{var next=r.Set(c,i);if(next.Seats>=people)set(next);},may);
            Para(r.Say(c),x,rowY+(step<70?48:52),w,14,dim);rowY+=step;
        }
        if(ruleShelf==2)DrawRivals(x,w,c,set);
    }
    // Who else is on the market. Those who are switched off never appear.
    void DrawRivals(int x,int w,Charter c,Action<Charter> set){
        bool may=set!=null;Put(bold,"Кто выйдет на рынок",x,rowY+20,16,ink);
        if(may){bool all=c.Rivals.Length==Bot.All.Length;string text=all?"Убрать всех":"Вернуть всех";Word(text,x+w-(int)Len(bold,text,14),rowY+20,14,()=>set(c with{Rivals=all?[]:Bot.All.Select(p=>p.Name).ToArray()}));}
        rowY+=34;int part=(w-10)/2;
        for(int i=0;i<Bot.All.Length;i++){
            var p=Bot.All[i];bool on=c.Rivals.Contains(p.Name);int bx=x+i%2*(part+10),by=rowY+i/2*58;var box=new Rect2(bx,by,part,50);bool hover=may&&box.HasPoint(pointer);
            Box(bx,by,part,50,on?panel:navy,hover?copper:edge,8);Box(bx+12,by+16,18,18,on?may?copper:mark:panel,on?may?copper:mark:edge,4);if(on){DrawLine(new(bx+16,by+25),new(bx+20,by+30),OnFill(may?copper:mark),2,true);DrawLine(new(bx+20,by+30),new(bx+27,by+20),OnFill(may?copper:mark),2,true);}
            Put(bold,p.Name,bx+40,by+22,15,on?ink:dim);Put(sans,p.From==0?"с самого начала":"с "+From(p.From),bx+40,by+40,13,dim);
            if(may)Link(box,"Соперник: "+p.Name,()=>set(c with{Rivals=Bot.All.Select(b=>b.Name).Where(n=>n==p.Name?!on:c.Rivals.Contains(n)).ToArray()}));
        }
    }
}
