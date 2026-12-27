using Godot;
using Singularity;
using System;
using System.Linq;

// The home screen after the last month: the place of the studio, its path and the figures of the whole campaign.
public partial class Main {
    void StudioFinale(){
        if(Online){MatchFinale();return;}
        var order=g.Ranking();int place=g.Place(Us);
        List("За всю партию");
        void Fact(string name,string value,string code)=>Slim(name,value,false,()=>{OpenHall(5);statCode=code;litFirm=-1;},ink);
        Fact("Моделей выпущено",Num(Us.Made.Count()),"models");Fact("Мировых рекордов",Num((int)Measures.Find("records").Read(g,Us)),"records");
        Fact("Изучено работ",$"{Us.Learned.Count} из {Science.Studies.Length}","learned");Fact("Первые в мире",Num(Us.Firsts.Count),"firsts");
        Fact("Клиентов",Dates.Short(Us.Offers.Sum(o=>o.Clients)),"clients");Fact("Первых мест в нишах",Num((int)Measures.Find("first").Read(g,Us)),"first");
        Fact("Разработчиков",Dates.Short(Us.Fans()),"fans");Fact("Мощность",Petas(Us.PF()),"pf");
        Mid(Us.Closed?"Студия закрылась":$"{place}-е место из {g.Studios.Count}",Us.Closed?"Деньги закончились в "+In(g.Month)+".":$"Партия завершена. Место считают {WorthBy()} за последний год.");
        var board=StudioBoard();var share=board.All.First(m=>m.Code=="share");
        var lines=Enumerable.Range(0,g.Studios.Count).Select(i=>(Id:i,Points:board.Past(i,share))).Where(l=>l.Points.Length>1).ToArray();
        Put(bold,Worth()+" по месяцам",midX,Top+118,16,ink);if(lines.Length>0){litFirm=-1;Lines(board,share,lines,Top+140,Top+High-124);}
        var path=board.Past(0,share);var peak=path.Length>0?path.MaxBy(p=>p.Value):(Month:g.Month,Value:0);
        Strip((g.Mode==Mode.Alone?"Стоимость за год":"Ваша доля за год",Us.Closed?"—":Usd(g.Standing(Us)),null),("Лучший месяц",Usd(peak.Value),null),("Когда",Dates.Name(peak.Month),null),("Выручка за партию",Usd(Us.Pages.Sum(p=>(double)p.Income)),null));
        Live("Студии");Rows(Worth()+" за год",order.Select((s,i)=>(s.Closed?s.Name:$"{i+1}. {s.Name}",s.Closed?"закрылась":Usd(g.Standing(s)),s==Us?glow:(Color?)null)).ToArray());
        LiveLink("Все показатели  ›",()=>OpenHall(5));
        Foot(Us.Closed?"Партия завершена раньше срока":"2030 год закончился",!Us.Closed,("Новая партия",Anew,true),("Сравнить с другом",ShowEnd,true));
    }
    // The end of a match: who has won, how it went and whether the same people play again.
    void MatchFinale(){
        var all=g.Results();var best=all.FirstOrDefault(r=>r.Won);var goal=g.Match.Charter.Goal;bool ours=best?.Studios.Contains(Us)==true;
        List("За всю партию");void Fact(string name,string value,string code)=>Slim(name,value,false,()=>{OpenHall(5);statCode=code;litFirm=-1;},ink);
        Fact("Моделей выпущено",Num(Us.Made.Count()),"models");Fact("Мировых рекордов",Num((int)Measures.Find("records").Read(g,Us)),"records");Fact("Изучено работ",$"{Us.Learned.Count} из {Science.Studies.Length}","learned");Fact("Первые в мире",Num(Us.Firsts.Count),"firsts");
        Fact("Клиентов",Dates.Short(Us.Offers.Sum(o=>o.Clients)),"clients");Fact("Первых мест в нишах",Num((int)Measures.Find("first").Read(g,Us)),"first");Fact("Мощность",Petas(Us.PF()),"pf");
        string title=best==null?goal==Goal.Together?"Соперники оказались сильнее":"Победителя нет":goal==Goal.Together?"Вы победили вместе":goal==Goal.Teams?$"Победили {best.Name.ToLower()}":ours?"Вы победили":$"Выигрывает {NickAt(g.Id(best.Studios[0]))}";
        int y=Mid(title,goal switch{Goal.Teams=>"Доли основателей в команде складываются.",Goal.Together=>"Средняя доля игроков против лучшего соперника.",_=>"Место считают по доле основателей в среднем за последний год."})+22;
        Heads(y,("Место",0,false),("Кто",70,false),("Доля основателей",midW,true));int rank=0;
        // Rivals take places only when everybody plays against them, otherwise they are in the panel on the right.
        foreach(var r in all.Where(r=>r.People||goal==Goal.Together).Take(6)){
            y+=36;rank++;bool own=r.Studios.Contains(Us);if(own)Box(midX-8,y-24,midW+16,32,pick,pick,6);Put(bold,rank.ToString(),midX+4,y,18,r.Won?copper:ink);
            string who=!r.People?r.Name:r.Studios.Length==1?$"{NickAt(g.Id(r.Studios[0]))}, {r.Name}":r.Name+": "+string.Join(", ",r.Studios.Select(s=>NickAt(g.Id(s))));if(r.People)for(int i=0;i<r.Studios.Length;i++)Dot(midX+52-i*(r.Studios.Length>3?8:9),y-5,5,FirmTint(g.Id(r.Studios[i])));Cell(who,70,y,false,r.People?ink:dim,own,midW-250);Cell(r.Studios.Length==1&&r.Studios[0].Closed?"закрылась":Usd(r.Sum),midW,y,true,null,own);
        }
        var board=StudioBoard();var share=board.All.First(m=>m.Code=="share");var lines=Enumerable.Range(0,g.Match.Players).Select(i=>(Id:i,Points:board.Past(i,share))).Where(l=>l.Points.Length>1).ToArray();
        y+=40;Put(bold,"Доля основателей игроков по месяцам",midX,y,16,ink);if(lines.Length>0&&y<Top+High-150){litFirm=-1;Lines(board,share,lines,y+20,Top+High-30);}
        Live("Все студии");var order=g.Ranking();Rows("Доля основателей за год",order.Take(12).Select((s,i)=>(s.Closed?Called(s):$"{i+1}. {Called(s)}",s.Closed?"закрылась":Usd(g.Standing(s)),s==Us?glow:(Color?)null)).ToArray());LiveLink("Все показатели  ›",()=>OpenHall(5));
        Foot(party is Host?"Можно начать новую партию с теми же игроками и правилами.":"Хозяин может начать новую партию с теми же игроками.",true,(party is Host?"Сыграть ещё раз":null,()=>{(party as Host)?.Again();BackToRoom();},true),("Выйти",()=>QuitParty(),true));
    }
}
