using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int yearView=2019,tech,techNode;
    void Era(){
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
        T("ТЕХНОЛОГИИ СТУДИИ",846,189,14,gold);
        for(int i=0;i<3;i++){
            int id=i;
            int x=new[]{846,954,1124}[i];
            Button(Methods.All[i].Name,x,209,i==1?163:100,41,()=>tech=id,tech==i);
        }
        var method=Methods.All[tech];
        var build=w.Me.Build;
        string state=w.Now<method.Earliest?"Пока не хватает знаний":w.Now<method.Paper?"Разработать своими силами":w.Now<method.Library?"Повторить по статье":"Доступно внедрение";
        if(w.Me.Installed[tech]>0)state="Внедрено "+Date(w.Me.Installed[tech]);
        Fit(state,846,292,375,21,cyan);
        T("Дата статьи  "+Date(method.Paper),846,324,16,dim);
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
            string tip=tech switch{
                0=>"Адаптер включён при выборе открытых весов. В тендере нажмите «Настроить».",
                1=>"На A100 и H100 память пересчитывается автоматически. Попробуйте окно 8K.",
                _=>"Откройте шаблон GQA. Параметры и связи текущего чертежа заменятся."};
            Wrap(tip,503,cyan);
            Button(tech==0?"Перейти к тендерам":tech==1?"Открыть лабораторию":"Загрузить схему GQA",846,608,377,53,()=>{
                Go(tech==0?0:5);
                if(tech==2){graph=CellGraph.Grouped;var fresh=new Draft();D.X=fresh.X;D.Y=fresh.Y;}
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
        bool staffing=w.Now>=method.Earliest&&w.Now<method.Library&&p==null&&w.Me.Active()==null;
        Button(reason==""?"Внедрить технологию":staffing?"Нанять специалистов":"Внедрение недоступно",846,608,377,53,()=>{
            if(reason!=""){Go(8);return;}
            if(w.Implement(w.Me,tech,techNode))note="Работа началась. Тест зарезервирован в очереди.";
        },true,!w.Over&&(reason==""||staffing));
    }
}
