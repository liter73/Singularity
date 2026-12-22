using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int yearView=2019,tech,techNode;
    bool timeline;
    void Era(){
        if(w.Labs){if(timeline)Chronology();else Tree();return;}
        Button("Древо исследований",415,89,255,42,()=>timeline=false,!timeline);
        Button("Хронология",681,89,186,42,()=>timeline=true,timeline);
        if(timeline){Chronology();return;}
        Panel(32,151,774,546);Panel(822,151,426,546,true);
        T("Программа разработки",54,191,22,ink);
        T($"Внедрено   {w.Me.Installed.Count(x=>x>0)} / 12",596,191,16,cyan);
        string[] paths={"Данные и адаптация","Обработка запросов","Масштабирование сервиса"};
        int[] order={3,4,0,5,6,7,1,8,9,10,2,11};
        for(int r=0;r<3;r++){
            int top=202+145*r;
            T(paths[r],54,top+24,16,dim);
            int X(int col)=>53+185*col;
            int Y(int col)=>top+(col==1?34:col==2?88:61);
            for(int i=1;i<=3;i++){
                int k=order[r*4+i];
                foreach(int parent in Methods.Parents[k]){
                    int j=Array.IndexOf(order,parent)%4;
                    var color=w.Me.Knows(parent)?cyan:dim;
                    int from=X(j)+162,to=X(i),mid=i==3&&j==1?from+12:(from+to)/2;
                    if(i==3&&j==1)mid=to-12;
                    DrawLine(new(from,Y(j)+22),new(mid,Y(j)+22),color,2);
                    DrawLine(new(mid,Y(j)+22),new(mid,Y(i)+22),color,2);
                    DrawLine(new(mid,Y(i)+22),new(to,Y(i)+22),color,2);
                }
            }
            for(int i=0;i<4;i++){
                int k=order[r*4+i],x=X(i),y=Y(i);
                bool done=w.Me.Knows(k),running=w.Me.Build?.Id==k;
                var m=Methods.All[k];
                bool ready=w.Now>=m.Earliest&&Methods.Parents[k].All(w.Me.Knows);
                var color=done?cyan:running?gold:ready?ink:dim;
                var rect=new Rect2(x,y,162,45);
                Box(x,y,162,45,done?new("163738"):ready?new("24354c"):coal,tech==k?gold:rect.HasPoint(pointer)?ink:edge);
                R(x+6,y+9,3,27,color);
                Fit(m.Name,x+16,y+18,142,15,color);
                T(done?"Внедрено":running?"В работе":w.Now<m.Earliest?"С "+Date(m.Earliest):ready?"Открыто":"Нужны методы",x+16,y+36,12,dim);
                hit.Add((rect,()=>{tech=k;if(k==1&&H.Routes(w.Now).Any(n=>H.Get(n,w.Now).Ampere))techNode=H.Routes(w.Now).First(n=>H.Get(n,w.Now).Ampere);}));
            }
        }
        Fit("Линии показывают зависимости. Для последнего узла нужны оба входа.",54,671,730,16,dim);
        Detail();
    }
    void Chronology(){
        Panel(32,151,774,546);Panel(822,151,426,546,true);
        T("История технологий",54,199,26,ink);
        T("Даты публикаций и поставок",544,197,15,dim);
        for(int i=0;i<6;i++){
            int y=2019+i;
            Button(y.ToString(),54+i*122,221,115,41,()=>yearView=y,y==yearView,y<=w.LastYear);
        }
        var entries=News.Where(x=>Origin.AddMinutes(x.Time).Year==yearView).ToArray();
        int top=303;
        foreach(var n in entries){
            bool past=n.Time<=w.Now;
            DrawCircle(new(62,top-5),5,past?cyan:edge);
            T(Date(n.Time)[..5],80,top,16,past?cyan:dim);
            Fit(n.Text,151,top,628,16,past?ink:dim);
            R(55,top+15,722,1,edge);top+=45;
        }
        T("Цветные отметки показывают прошедшие события.",55,635,16,dim);
        T("Исторический релиз не даёт компании в игре готовую модель.",55,668,16,gold);
        if(w.Labs)Discoveries();else Detail();
    }
    void Detail(){
        T(tech<3?"НАУЧНЫЙ МЕТОД":"ПРОЕКТ СТУДИИ",846,189,14,gold);
        Fit(Methods.All[tech].Name,846,232,375,24,ink);
        var method=Methods.All[tech];
        var build=w.Me.Build;
        string state=w.Now<method.Earliest?"Пока не хватает знаний":w.Now<method.Paper?"Разработать своими силами":w.Now<method.Library?"Повторить по статье":"Доступно внедрение";
        if(w.Me.Installed[tech]>0)state="Внедрено "+Date(w.Me.Installed[tech]);
        Fit(state,846,292,375,21,cyan);
        Fit(tech<3?"Дата статьи   "+Date(method.Paper):Methods.Parents[tech].Length==0?"Базовый проект":"Нужно   "+string.Join(" + ",Methods.Parents[tech].Select(i=>Methods.All[i].Name)),846,324,375,16,dim);
        void Wrap(string line,int y,Color color){
            string buf="";
            foreach(var part in line.Split(' ')){
                if(f.GetStringSize(buf+part,HorizontalAlignment.Left,-1,16).X>372){
                    T(buf,846,y,16,color);buf="";y+=22;
                }
                buf+=part+" ";
            }
            T(buf,846,y,16,color);
        }
        Wrap(method.Benefit,362,ink);Wrap(method.Constraint,418,dim);
        if(build!=null){
            Fit(Methods.All[build.Id].Name+"  ·  "+H.Get(build.Node,w.Now).Name,846,493,375,19,ink);
            T("Проверка   "+Stamp(build.Start),846,538,17,dim);
            T("Готовность   "+Stamp(build.End),846,571,17,cyan);
            Button("К следующему событию",846,608,377,53,()=>Move(-2),true,!w.Over);return;
        }
        if(w.Me.Installed[tech]>0){
            if(tech>=3){
                Wrap("Эффект применяется автоматически к новым расчётам.",501,cyan);
                Button("Перейти к применению",846,608,377,53,()=>{
                    if(tech is 8 or 10)OpenBusiness(3);else if(tech==9)OpenBusiness(2);else Go(tech==3?0:tech==4?5:4);
                },true);return;
            }
            string tip=tech switch{
                0=>"Адаптер включён при выборе открытых весов. В заказе нажмите «Другая модель».",
                1=>"На A100 и H100 память пересчитывается автоматически. Попробуйте окно 8K.",
                _=>"Откройте шаблон GQA. Параметры и связи текущего чертежа заменятся."};
            Wrap(tip,503,cyan);
            Button(tech==0?"Перейти к заказам":tech==1?"Открыть конструктор":"Загрузить схему GQA",846,608,377,53,()=>{
                Go(tech==0?0:5);
                if(tech==2){step=1;guided=false;graph=CellGraph.Grouped;var fresh=new Draft();D.X=fresh.X;D.Y=fresh.Y;}
            },true);return;
        }
        var routes=H.Routes(w.Now).ToArray();
        if(!routes.Contains(techNode))techNode=routes[0];
        int at=Array.IndexOf(routes,techNode);
        Button("‹",846,472,45,42,()=>techNode=routes[(at+routes.Length-1)%routes.Length]);
        Fit(H.Get(techNode,w.Now).Name,917,500,237,17,ink);
        Button("›",1179,472,45,42,()=>techNode=routes[(at+1)%routes.Length]);
        var (p,reason)=w.PlanTool(w.Me,tech,techNode);
        Fit(p!=null?$"{Cash(p.Cost)}  ·  до {Stamp(p.End)}":"Можно начать с "+Date(method.Earliest),846,550,375,17,ink);
        Fit(reason==""?"В цену входят разработка и тест на сервере":reason,846,583,375,16,reason==""?cyan:gold);
        bool staffing=reason.Contains("инженер")||reason.Contains("исследователь");
        int missing=Methods.Parents[tech].FirstOrDefault(i=>!w.Me.Knows(i),-1);
        if(missing>=0){Button("К методу «"+Methods.All[missing].Name+"»",846,608,377,53,()=>tech=missing,true);return;}
        Button(reason==""?"Внедрить технологию":staffing?"Нанять специалистов":"Внедрение недоступно",846,608,377,53,()=>{
            if(reason!=""){Go(8);return;}
            if(w.Implement(w.Me,tech,techNode))note="Работа началась. Тест зарезервирован в очереди.";
        },true,!w.Over&&(reason==""||staffing));
    }
}
