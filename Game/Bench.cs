using Godot;
using Singularity.Race;
using static Singularity.Race.CellGraph;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
public partial class Main {
    void Engineering(){
        Button(history?"К схеме модели":"Мои опыты · "+w.Me.Trials.Count,795,712,220,40,()=>{history=!history;help=false;historyIndex=0;});
        Button("Как собрать сеть",1025,712,223,40,()=>help=!help,help);
        if(help){Guide();return;}
        if(history){Journal();return;}
        Canvas();var s=Blueprint;var trial=Selected;Curve(trial);
        Panel(754,151,494,546,true);
        for(int i=0;i<3;i++){int k=i;Button(Areas[k],768+i*156,162,150,35,()=>D.Field=k,D.Field==k);}
        void Picker(int x,string title,int value,Action minus,Action plus){
            T(title,x,222,14,dim);
            Button("−",x,231,35,34,minus);T(value.ToString(),x+47,254,17,ink);Button("+",x+111,231,35,34,plus);
        }
        Picker(768,"Слои",D.Layers,()=>D.Layers=Math.Max(8,D.Layers-4),()=>D.Layers=Math.Min(36,D.Layers+4));
        Picker(924,"Ширина",D.Width,()=>D.Width=Math.Max(768,D.Width-256),()=>D.Width=Math.Min(1280,D.Width+256));
        Picker(1080,"Млрд токенов",D.Tokens,()=>D.Tokens=Math.Max(5,D.Tokens-5),()=>D.Tokens=Math.Min(40,D.Tokens+5));
        string error=Check(s.Graph);
        bool locked=trial!=null&&(w.Me.Research.Any(x=>x.TrialId==trial.Id)||w.Me.Matches.Any(x=>x.Active&&(x.A==trial.Id||x.B==trial.Id)));
        if(locked)D.Node=trial.Node;
        var q=w.PlanStage(w.Me,s,D.Field,D.Node);

        if(error!=""){
            Fit(error,772,311,452,20,gold);
            T("Проверьте связи и параметры сети.",772,361,18,dim);
            Button("Восстановить базовую схему",770,420,460,49,()=>{graph=Standard;D.Width=1024;D.Layers=24;});return;
        }
        Fit($"{s.Size}M  ·  {H.Get(D.Node,w.Now).Memory(s):F1} ГБ/карту  ·  охват {Span(s)}",769,292,310,16,cyan);
        Button("Окно "+D.Context+" ›",1089,273,143,30,()=>D.Context=D.Context==1024?4096:D.Context==4096?8192:1024);
        var point=trial?.Points.LastOrDefault();
        var prior=w.Prior(w.Me,s,D.Field);
        double forecast=point?.Forecast??prior.Score;
        double margin=point?.Width??prior.Width;
        string predict=trial?.Percent==100?$"Точность на задаче   {forecast:F1}%":
            (Novel(s)?prior.Width<7.5?"Прогноз по опытам":"Прогноз без опытов":"Прогноз точности")+$"   {forecast-margin:F1}–{forecast+margin:F1}%";
        Fit(predict,769,320,463,17,Novel(s)?gold:ink);
        RouteButton(769,338,461,D.Node,s,s.Tokens,i=>D.Node=i,!locked);
        int paid=trial?.Paid??0;
        var active=trial==null?null:w.Me.Research.Find(x=>x.TrialId==trial.Id);
        var match=trial==null?null:w.Me.Matches.Find(m=>m.Active&&(m.A==trial.Id||m.B==trial.Id));
        double days=(w.Me.Hardware.Get(D.Node,w.Now).Minutes(s,s.Tokens)+180)/1440d;
        Fit($"Всё обучение {days:F1} д.  ·  {Cash(q.Total)}   /   оплачено {Cash(paid)}",769,401,464,17,ink);
        Fit($"На счёте {Cash(w.Me.Cash)}    ·    {(trial==null?"Новый опыт":"Опыт №"+trial.Id+"  ·  "+trial.Percent+"%")}",769,428,464,16,dim);
        if(active!=null||match!=null){
            string status=active==null?"Ожидание второго опыта":active.Start>w.Now?"Сервер пока занят":"Обучение";
            if(active!=null)status+=" до "+Stamp(active.End);
            Fit(status,769,469,462,19,cyan);
            R(769,492,460,9,edge);
            float progress=trial.Percent;
            if(active!=null)progress+=(q.Percent-trial.Percent)*Math.Clamp((w.Now-active.Start)/(float)(active.End-active.Start),0,1);
            R(769,492,4.6f*progress,9,cyan);
            string mode=match!=null?$"Сравнение · общий лимит {Cash(match.Cap)}":trial.Auto?$"Автопилот · лимит {Cash(trial.Limit)}":"До конца текущего этапа";
            Fit(mode,769,541,461,18,ink);
            Button("К следующему событию",769,561,460,47,()=>Move(-2));
            Button(match!=null?"Остановить обе модели после этапа":"Завершить текущий этап и остановиться",769,619,460,47,()=>{
                if(match!=null){match.Active=false;match.Message="Остановлено игроком";}
                trial.Auto=false;note="Уже начатый этап будет завершён.";
            },false,match!=null||trial.Auto);return;
        }
        if(w.Me.Models.Any(m=>m.Field==D.Field&&m.Spec==s)){
            T("Сеть доступна для выпуска.",770,476,21,cyan);
            Button("Использовать в продукте",769,505,460,58,()=>{
                page=4;Choose(D.Field,0);modelIndex=Array.FindIndex(LibraryHere,x=>x.Spec==s);
            },true);
            Button("Перейти к тендерам",769,578,460,55,()=>{
                page=0;spec=s;slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),o=>o.Field==D.Field));
            });return;
        }
        void Step(int y,string label,string v,Action minus,Action plus){
            T(label,770,y+23,16,dim);Button("−",997,y,40,34,minus);T(v,1052,y+24,16,ink);Button("+",1190,y,40,34,plus);
        }
        Step(443,"Бюджет опыта",Cash(D.Budget),()=>D.Budget=Math.Max(500,D.Budget-500),()=>D.Budget=Math.Min(60000,D.Budget+500));
        Step(484,"Цель по точности",D.Target==0?"До конца":D.Target+"%",()=>D.Target=D.Target<=65?0:D.Target-5,()=>D.Target=D.Target==0?80:Math.Min(95,D.Target+5));
        bool can=q.Block==""&&paid+q.Cost<=D.Budget;
        var message=q.Block!=""?q.Block:!can?"Увеличьте лимит расходов":$"До {q.Percent}%   ·   {Cash(q.Cost)}   ·   {Stamp(q.End)}";
        Fit(message,770,547,460,17,can?cyan:gold);
        void Do(bool automatic){
            if(w.Experiment(w.Me,s,D.Field,D.Node,D.Budget,automatic,D.Target))note="Этап поставлен в очередь. Перейдите к событию.";
        }
        Button(trial==null?"Обучить на 5% данных":"Следующий этап",769,560,216,49,()=>Do(false),false,can);
        Button("Обучать до цели",996,560,234,49,()=>Do(true),true,can);
        var control=w.PlanStage(w.Me,s with{Graph=null},D.Field,D.Node);
        bool duel=can&&s.Graph!=null&&trial==null&&control.Block==""&&control.Cost+q.Cost<=Math.Min(D.Budget,w.Me.Cash);
        string hint=trial?.Status??(s.Graph==null?"Измените схему для сравнения с базовой":control.Block!=""?"Нужна новая базовая схема. Сравните через журнал.":$"Старт пары {Cash(control.Cost+q.Cost)} · общий лимит · выбор на 20%");
        Button("Запустить сравнение с базовой моделью",769,618,461,39,()=>{
            if(w.Compare(w.Me,s,D.Field,D.Node,D.Budget)){compareId=w.Me.Trials[^2].Id;note="Сравнение началось. После 20% данных продолжит только лучшая модель.";}
            else note="Для пары нужны две новые сети, свободный бюджет и время на обе пробы.";
        },false,duel);
        Fit(hint,769,682,465,15,dim);
    }
    bool help;
    void Guide(){
        R(32,151,1216,546,panel);
        T("Как проверить идею и не потратить весь бюджет",58,202,26,ink);
        string[] lines={
            "1. Выберите шаблон или соберите повторяемую ячейку. Клик по блоку меняет операцию.",
            "2. Тяните линию от зелёного порта к медному. Номера должны расти. Повторный жест убирает связь.",
            "3. Входы складываются. Для обхода слоя оставьте прямой путь от входа к выходу.",
            "4. Выберите задачу и узел. Проба оплачивает подготовку данных один раз. Между этапами можно сменить узел.",
            "5. Автопилот останавливается, если верхняя оценка ниже цели или следующий шаг дороже остатка.",
            "6. Сравнение проверяет две новые сети до 20%. При близком прогнозе выигрывает более дешёвая.",
            "7. В журнале закрепите один опыт и откройте другой. Зелёный — текущий, медный — закреплённый.",
            "8. После 100% сеть можно использовать в тендере или собственном продукте.",
            "Кривые — симуляция по измерениям Pythia. Прогноз заказчика условный. Интервалы не гарантируют успех."
        };
        for(int i=0;i<lines.Length;i++)Fit(lines[i],58,252+i*43,1155,18,i==8?gold:dim);
        Button("Вернуться к опытам",60,622,277,49,()=>help=false,true);
    }
}
