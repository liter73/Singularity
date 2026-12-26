using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// People: engineers build models, researchers make discoveries. The rest of the staff follows the sales.
public partial class Main {
    static string Folk(double n)=>Num((int)Math.Round(n));
    static int Heads_(double v)=>(int)Math.Round(20*Math.Log(Math.Max(1,v))/Math.Log(2));
    static double Crowd_(int at){double v=Math.Pow(2,at/20d);double step=v<20?1:v<100?5:v<1000?10:100;return Math.Max(1,Math.Round(v/step)*step);}
    void StudioCrew(){
        var c=Us.Crew;double wage=People.Wage(g.Month);
        List("Сотрудники");
        void Group(string name,double now,double want,string say){Item(name,Folk(now)+(Math.Abs(want-now)>=.5?" → "+Folk(want):""),say,false,()=>{},want>now?cyan:want<now-.5?gold:null);}
        Group("Инженеры",c.Engineers,c.WantEngineers,Usd(wage)+" в месяц каждый");Group("Исследователи",c.Researchers,c.WantResearchers,Usd(wage*People.Senior)+" в месяц каждый");
        listY=Para("Продавцы, поддержка и люди на площадках приходят сами вместе с выручкой и серверами.",ListX+18,listY+18,ListW-36,14,dim);
        Facts("Расходы на людей",("Инженеры",Usd(c.Engineers*wage)),("Исследователи",Usd(c.Researchers*wage*People.Senior)),("Остальные",Usd(g.Payroll(Us)-World.Wages(Us,g.Month))),("Всего в месяц",Usd(g.Payroll(Us))));

        double size=Math.Max(g.Tried(Us)*Us.Policy.Aim,Us.Project?.Design.Size??0);var d=Design.Basic(Knobs.StepOf(size));
        int y=Mid("Команда","Инженеры готовят данные, ведут обучение и доводку. Исследователи изучают новое и ставят опыты. Новичков можно брать не больше десятой части в месяц: их нужно учить.");
        y+=20;Put(bold,$"Сколько месяцев займёт модель на {Params(d.Size)} параметров",midX,y,16,ink);
        double need=Math.Ceiling(Rules.Team(d.Size)),power=Math.Max(g.Force(Us),1e-6);var stages=g.Stages(Us,Origin.New,d,g.Guess(Us));
        double[] crews=[need*.25,need*.5,need*.75,need,need*1.5];crews=crews.Select(v=>Math.Max(1,Math.Round(v))).Distinct().ToArray();double Span(double hands)=>Math.Min(99,World.Span(stages,1e9,hands).Sum());
        Columns(crews.Select(Span).ToArray(),crews.Select(v=>Folk(v)+" чел.").ToArray(),y+34,110,v=>v.ToString("0.0",Ru)+" мес.",Array.FindLastIndex(crews,v=>v<=c.Engineers+.5) is >=0 and var on?on:0);
        Para($"Здесь считаем, что серверов хватает. Такой модели нужно {Folk(need)} инженеров, а больше почти не ускорит.",midX,y+194,midW,14,dim);
        int ry=y+250;Put(bold,"Чем заняты исследователи",midX,ry,16,ink);double folk=People.Folk(g.Month);
        var now=Us.Queue.Count>0?Science.Get(Us.Queue[0]):null;
        Level(now==null?Us.Trial.Count>0?"Опыты":"Работы нет":"«"+now.Name+"»",now==null?"":double.IsInfinity(g.StudyMonths(Us,now))?"стоит":Wait(g.StudyMonths(Us,now)),now==null?0:Us.Reached.GetValueOrDefault(now.Code),ry+30);
        Strip(("Обычная лаборатория года",Folk(folk)+" чел.",null),("Ваша",Folk(c.Researchers)+" чел.",c.Researchers<folk*.6?gold:null),("Открытий",Us.Firsts.Count.ToString(),null),("Изучено",$"{Us.Learned.Count} из {Science.Studies.Length}",null));
        Live("Наём");
        Choice("Кто нанимает",["Студия","Вы сами"],c.Auto?0:1,i=>Go(()=>g.Hire(Us,c.WantResearchers,c.WantEngineers,i==0)),!g.Over);
        if(c.Auto){SlideCard("Выручки на науку",Pct(c.Part),0,50,1,(int)Math.Round(c.Part*100),v=>Go(()=>g.Fund(Us,v/100d)));Say("Инженеров студия берёт столько, сколько нужно следующей модели, а исследователей на эту долю выручки. Пока студия теряет деньги, она никого не ищет.");}
        else{
            SlideCard("Инженеры",Folk(c.WantEngineers),0,260,1,Heads_(c.WantEngineers),v=>Go(()=>g.Hire(Us,c.WantResearchers,Crowd_(v),false)));
            SlideCard("Исследователи",Folk(c.WantResearchers),0,260,1,c.WantResearchers<1?0:Heads_(c.WantResearchers),v=>Go(()=>g.Hire(Us,v==0?0:Crowd_(v),c.WantEngineers,false)));
            var (r,e)=g.Advice(Us);LiveLink($"Совет: {Folk(e)} и {Folk(r)}",()=>Go(()=>g.Hire(Us,r,e,false)));
        }
        double after=(c.WantEngineers+c.WantResearchers*People.Senior)*wage-World.Wages(Us,g.Month);liveY+=8;
        Rows("После найма",("Расходы вырастут на",Usd(after),after>0?null:mint),("Денег хватит на",Us.Cash-g.Forecast(Us)+after<=0?"сколько угодно":Months(Us.Purse/Math.Max(1d,Us.Cash-g.Forecast(Us)+after)),null));
        Foot(Status(),true,(null,()=>{},false),("К исследованиям",()=>OpenHall(ScienceHall),true),("К инвесторам",()=>OpenHall(4,2),true));
    }
}
