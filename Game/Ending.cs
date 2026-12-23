using Godot;
using Singularity;
using System;
using System.Linq;

// The home screen after the last month: the place of the studio, its path and the figures of the whole campaign.
public partial class Main {
    void StudioFinale(){
        double Worth(Studio s)=>s.Closed?0:g.Valuation(s)*s.Owned;
        var order=g.Studios.OrderBy(s=>s.Closed).ThenByDescending(Worth).ToList();int place=1+order.IndexOf(Us);
        List("За всю партию");
        void Fact(string name,string value,string code)=>Slim(name,value,false,()=>{OpenHall(5);statCode=code;litFirm=-1;},ink);
        Fact("Моделей выпущено",Num(Us.Made.Count()),"models");Fact("Мировых рекордов",Num((int)Measures.Find("records").Read(g,Us)),"records");
        Fact("Изучено работ",$"{Us.Learned.Count} из {Science.Studies.Length}","learned");Fact("Первые в мире",Num(Us.Firsts.Count),"firsts");
        Fact("Клиентов",Dates.Short(Us.Offers.Sum(o=>o.Clients)),"clients");Fact("Первых мест в нишах",Num((int)Measures.Find("first").Read(g,Us)),"first");
        Fact("Разработчиков",Dates.Short(Us.Fans()),"fans");Fact("Мощность",Petas(Us.PF()),"pf");
        Mid(Us.Closed?"Студия закрылась":$"{place}-е место из {g.Studios.Count}",Us.Closed?"Деньги закончились в "+In(g.Month)+".":"Партия завершена. Место считается по стоимости доли основателей.");
        var board=StudioBoard();var share=board.All.First(m=>m.Code=="share");
        var lines=Enumerable.Range(0,g.Studios.Count).Select(i=>(Id:i,Points:board.Past(i,share))).Where(l=>l.Points.Length>1).ToArray();
        Put(bold,"Доля основателей по месяцам",midX,Top+118,16,ink);if(lines.Length>0){litFirm=-1;Lines(board,share,lines,Top+140,Top+High-124);}
        var path=board.Past(0,share);var peak=path.Length>0?path.MaxBy(p=>p.Value):(Month:g.Month,Value:0);
        Strip(("Ваша доля",Us.Closed?"—":Usd(Worth(Us)),null),("Лучший месяц",Usd(peak.Value),null),("Когда",Dates.Name(peak.Month),null),("Выручка за партию",Usd(Us.Pages.Sum(p=>(double)p.Income)),null));
        Live("Студии");Rows("Доля основателей",order.Select((s,i)=>(s.Closed?s.Name:$"{i+1}. {s.Name}",s.Closed?"закрылась":Usd(Worth(s)),s==Us?glow:(Color?)null)).ToArray());
        LiveLink("Все показатели  ›",()=>OpenHall(5));
        Foot(Us.Closed?"Партия завершена раньше срока":"2030 год закончился",!Us.Closed,("Новая партия",Welcome,true));
    }
}
