using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int scienceTab,personIndex,plus,reportIndex,studyField,studyNode,pairs=3,template;
    bool useDraft;
    Spec candidate;
    void ResetScience(){
        scienceTab=personIndex=plus=reportIndex=studyField=studyNode=template=0;
        archiveIndex=0;candidate=null;useDraft=false;pairs=3;
    }
    Spec Subject()=>useDraft?Blueprint:candidate??new Spec(12,768,10,false,
        CellGraph.Normal(new[]{CellGraph.Local,CellGraph.Hybrid,CellGraph.Parallel}[template]));
    void Community(){
        Panel(32,151,774,546);Panel(822,151,426,546,true);
        string[] labels={"Найм","Команда · "+w.Me.Team.Count,"Исследование","Отчёты","Публикации"};
        int from=scienceTab<2?0:2,count=scienceTab<2?2:3;
        for(int i=from;i<from+count;i++){
            int k=i;
            Button(labels[i],50+(i-from)*(735/count),168,735/count-7,39,()=>{scienceTab=k;personIndex=reportIndex=plus=0;confirm="";},i==scienceTab);
        }
        if(scienceTab<2)People();else if(scienceTab==2)ResearchDesk();else ReportsDesk();
    }
    void People(){
        bool hire=scienceTab==0;
        var me=w.Me;
        var list=hire?w.Applicants.ToArray():me.Team.Select(c=>c.Person).ToArray();
        personIndex=Math.Clamp(personIndex,0,Math.Max(0,list.Length-1));
        T(hire?"Выберите специалиста":"Состав лаборатории",55,252,25,ink);
        Fit(hire?"Ответ кандидатов "+Date(Month(w.Period+1)):"Нанятые специалисты",469,250,316,15,dim);
        int start=personIndex/6*6;
        for(int i=start;i<Math.Min(start+6,list.Length);i++){
            int k=i,y=270+56*(i-start);var a=list[i];
            var bid=me.Bids.Find(x=>x.Id==a.Id);var contract=me.Team.Find(x=>x.Person.Id==a.Id);
            var box=new Rect2(52,y,731,50);
            Box(52,y,731,50,k==personIndex?new("34303a"):box.HasPoint(pointer)?navy:panel,k==personIndex?gold:edge);
            Fit(a.Name,66,y+31,157,17,ink);Fit(a.Title,232,y+31,178,16,dim);
            Fit(a.Years+" г.",422,y+27,46,15,dim);Meter(422,y+35,47,a.Years,10,Accent);
            T(Cash(bid?.Salary??contract?.Salary??a.Ask),488,y+31,16,ink);
            Fit(hire?bid==null?"Желаемый оклад":"Предложено":contract.Leaving?"Уходит":me.Active()?.Crew.Contains(a.Id)==true||me.Build?.Crew.Contains(a.Id)==true?"В проекте":"В штате",625,y+31,145,15,bid!=null?cyan:dim);
            hit.Add((box,()=>{personIndex=k;plus=(bid?.Salary??a.Ask)-a.Ask;}));
        }
        if(hire&&list.Length==4){
            R(55,520,720,1,edge);
            T(w.Labs?"Каждый специалист ускоряет лабораторию. Исследователь помогает устройству и доводке,":"Один специалист на роль в каждой серии. Если их несколько,",55,555,16,dim);
            T(w.Labs?"инженер ML обучению и запуску, аналитик данным. В чужой ветке он работает вдвое слабее.":"команда выберет самого опытного. Все остаются на окладе.",55,585,16,dim);
        }
        if(list.Length>6){
            Button("‹",52,622,54,39,()=>personIndex=start-1,false,start>0);
            Button("›",114,622,54,39,()=>personIndex=start+6,false,start+6<list.Length);
        }
        if(list.Length==0){
            T(hire?"Сейчас нет кандидатов":"Исследования ведут основатели",56,324,20,ink);
            T(w.Labs?"Каждый новый специалист ускоряет исследования.":"Дополнительные сотрудники меняют сроки и размер выборки.",56,369,17,dim);
            T("Базовый бюджет команды и офиса уже включён в расходы.",56,408,17,dim);
        }
        Fit($"Офис и команда   {Cash(12000+me.Payroll())} / мес.    ·    с предложениями   {Cash(12000+me.Committed())}",list.Length>6?185:54,650,list.Length>6?590:726,17,cyan);
        T(hire?"ПРЕДЛОЖЕНИЕ О РАБОТЕ":"ТРУДОВОЙ ДОГОВОР",846,193,14,gold);
        if(list.Length==0){
            if(w.Labs){
                T("Основатели справляются сами",846,263,21,ink);
                Para("Лаборатория работает и без найма, но медленно. Один опытный специалист примерно удваивает её скорость.",846,300,376,17,dim);
                Button("К исследованиям",846,606,378,55,()=>Go(10),true);return;
            }
            T("Серия без найма",846,263,23,ink);
            T("Основатели подготовят данные",846,313,17,dim);
            T("за девять дней. Для повторения",846,342,17,dim);
            T("открытой работы хватит дня.",846,371,17,dim);
            Button("Спланировать серию",846,606,378,55,()=>scienceTab=2,true);return;
        }
        var p=list[personIndex];var offer=me.Bids.Find(x=>x.Id==p.Id);
        T(p.Name,846,242,26,ink);
        Fit(p.Title+"   ·   стаж "+p.Years+" г.",846,276,376,17,dim);
        T("Интересы   /   "+Areas[p.Interest],846,311,16,dim);
        string effect=p.Role switch{0=>$"Подготовка за {Math.Max(2,6-p.Years/2)} д. · анализ за 2 д.",1=>$"Настройка запуска за {Math.Max(30,110-p.Years*9)} мин.",_=>$"Выборка до {3000+p.Years*500} примеров"};
        if(w.Labs){int branch=Array.IndexOf(Topics.Expert,p.Role);effect=$"Лаборатория: +{w.Hands(p,branch):0.0} к скорости (основатели дают 4)";}
        Fit(effect,846,353,372,18,cyan);
        if(hire){
            plus=Math.Clamp(plus,0,p.Ask);
            int amount=p.Ask+plus;
            T("Оклад за месяц",846,402,16,dim);
            Button("−",846,418,54,43,()=>plus=Math.Max(0,plus-500),false,plus>0);
            T(Cash(amount),974,447,21,ink);
            Button("+",1170,418,54,43,()=>plus=Math.Min(p.Ask,plus+500),false,plus<p.Ask);
            int monthly=12000+me.Committed()-(offer?.Salary??0)+amount;
            Fit($"Запас без доходов   {me.Cash/(double)monthly:F1} мес.",846,495,372,17,monthly>me.Cash?gold:ink);
            T("Кандидат сравнит оклады, темы",846,531,16,dim);
            T("исследований и открытые работы.",846,555,16,dim);
            Button(monthly>me.Cash?"Не хватает денег":offer==null?"Предложить работу":"Изменить предложение",846,577,378,47,()=>{
                if(w.OfferJob(me,p.Id,amount))note="Ответ поступит в начале месяца. Оклад списывается за отработанный месяц.";
            },true,!w.Over&&monthly<=me.Cash&&offer?.Salary!=amount);
            Button("Отозвать предложение",846,634,378,39,()=>{w.CancelOffer(me,p.Id);plus=0;},false,offer!=null&&!w.Over);
        }else{
            var c=me.Team[personIndex];bool locked=me.Active()?.Crew.Contains(p.Id)==true||me.Build?.Crew.Contains(p.Id)==true;
            T("С "+Date(c.Since)+"   ·   "+Cash(c.Salary)+" / мес.",846,413,17,ink);
            T(w.Labs?"Специалист помогает лаборатории":"В серию назначается самый опытный",846,464,16,dim);
            T(w.Labs?"каждый месяц, пока он в штате.":"сотрудник каждой специальности.",846,491,16,dim);
            T("При уходе оплачивается весь месяц.",846,540,16,gold);
            Button(locked?"Занят до завершения работы":c.Leaving?"Оставить в команде":"Уволить в конце месяца",846,601,378,56,()=>w.Notice(me,p.Id),false,!locked&&!w.Over);
        }
    }
    void ResearchDesk(){
        var active=w.Me.Active();
        if(active!=null){
            var plan=active.Plan;
            T("Серия №"+active.Id+"   /   "+active.Label(),55,261,23,ink);
            string[] steps={"Подготовка данных и ожидание сервера","Сравнение двух моделей","Анализ результатов"};
            int[] time={active.Began,plan.Start,plan.ComputeEnd,plan.End};
            for(int i=0;i<3;i++){
                int y=321+i*92;
                T(steps[i],55,y,18,ink);T(Stamp(time[i])+"  →  "+Stamp(time[i+1]),455,y,16,dim);
                R(55,y+20,724,9,edge);R(55,y+20,724*Math.Clamp((w.Now-time[i])/(float)(time[i+1]-time[i]),0,1),9,cyan);
            }
            Fit(active.Machine+"   ·   оплачено "+Cash(plan.Cost)+"   ·   выборка "+plan.Sample,55,606,710,17,dim);
            T("ХОД ИССЛЕДОВАНИЯ",846,198,14,gold);
            T(active.Runs+" пар запусков",846,251,26,ink);
            T("Готовность   "+Stamp(plan.End),846,299,18,cyan);
            T("В составе группы",846,356,16,dim);
            T("Основатели",846,395,17,ink);int y2=428;
            foreach(var x in w.Me.Team.Where(c=>active.Crew.Contains(c.Person.Id))){
                Fit(x.Person.Name+"  ·  "+x.Person.Title,846,y2,375,16,ink);y2+=31;
            }
            Button("К следующему событию",846,606,378,55,()=>Move(-2),true,!w.Over);return;
        }
        if(w.Me.Studies.LastOrDefault() is Project done&&done.Data!=null)
            Button("Последний отчёт  ›",575,223,209,40,()=>{scienceTab=3;reportIndex=0;});
        T("Проверка гипотезы",55,253,25,ink);
        T("Какая схема точнее при одинаковом числе токенов?",55,297,18,dim);
        string[] options={"Окно 64","Гибрид","Параллельная","Моя схема"};
        for(int i=0;i<4;i++){int k=i;Button(options[k],55+i*183,322,175,44,()=>{useDraft=k==3;template=Math.Min(k,2);candidate=null;},useDraft?i==3:candidate==null&&template==i);}
        var s=Subject();
        Fit($"База {(s with{Graph=null}).Size}M    /    вариант {s.Size}M    ·    {s.Layers} слоёв    ·    ширина {s.Width}"+(candidate!=null&&!useDraft?"    ·    повтор "+s.Graph:""),55,407,723,17,ink);
        for(int i=0;i<3;i++){int k=i;Button(Areas[k],55+i*244,436,236,44,()=>studyField=k,studyField==i);}
        T("Сколько раз сравнить модели",55,531,17,ink);
        Button("3 раза · быстрее",303,501,228,45,()=>pairs=3,pairs==3);
        Button("5 раз · точнее",541,501,238,45,()=>pairs=5,pairs==5);
        T($"В каждой пробе обе сети увидят по {s.Tokens*.2:F1} млрд токенов (20%).",55,596,17,cyan);
        T("Одинаковые данные, разные инициализации. Итогом станет отчёт.",55,637,16,dim);
        var q=w.Design(w.Me,s,studyField,pairs,studyNode);
        T("ПЛАН И БЮДЖЕТ",846,194,14,gold);
        int crew=w.Me.Team.Where(c=>!c.Leaving).Select(c=>c.Person.Role).Distinct().Count();
        T(crew==0?"Работают основатели":"Основатели + "+crew+" чел.",846,245,20,ink);
        var routes=H.Routes(w.Now).ToArray();
        int at=Array.IndexOf(routes,studyNode);
        Button("‹",846,274,48,44,()=>studyNode=routes[(Math.Max(0,at)+routes.Length-1)%routes.Length]);
        Fit(H.Get(studyNode,w.Now).Name,916,303,240,17,ink);
        Button("›",1176,274,48,44,()=>studyNode=routes[(at+1)%routes.Length]);
        if(q.Cost>0){
            T("Начало расчёта   "+Stamp(q.Start),846,364,17,dim);
            T("Отчёт   "+Stamp(q.End),846,402,20,ink);
            T("Проверка   "+q.Sample+" примеров",846,441,17,dim);
            T("Расходы сверх окладов",846,492,16,dim);
            T(Cash(q.Cost),846,532,26,ink);
        }
        Fit(q.Block!=""?q.Block:"Сервер занят с "+Stamp(q.Start)+" — "+Stamp(q.ComputeEnd),846,574,376,16,q.Block==""?cyan:gold);
        Button("Запустить исследование",846,606,378,55,()=>{if(w.Investigate(w.Me,s,studyField,pairs,studyNode))note="Серия началась. Результаты появятся в отчётах.";},true,q.Block=="");
    }
    void ReportsDesk(){
        bool open=scienceTab==4;
        var list=(open?w.Papers():w.Me.Studies.Where(x=>x.Data!=null).Reverse()).ToArray();
        if(list.Length==0){
            T(open?"Пока нет открытых работ":"У вас пока нет отчётов",55,278,24,ink);
            T("Проверьте идею в нескольких парах коротких запусков.",55,344,18,dim);
            Button("Создать исследование",55,386,355,51,()=>scienceTab=2,true);
            T("ОБМЕН ЗНАНИЯМИ",846,198,14,gold);
            T("Опубликованная методика ускоряет",846,264,17,ink);
            T("повторную проверку.",846,293,17,ink);
            T("Модель остаётся у автора.",846,347,17,cyan);return;
        }
        reportIndex=Math.Clamp(reportIndex,0,list.Length-1);
        var p=list[reportIndex];
        Fit(p.Author+"   /   "+p.Label(),55,252,534,21,ink);
        Button("‹",600,220,43,40,()=>{reportIndex--;confirm="";},false,reportIndex>0);
        T($"{reportIndex+1} / {list.Length}",657,247,15,dim);
        Button("›",741,220,43,40,()=>{reportIndex++;confirm="";},false,reportIndex+1<list.Length);
        Fit($"{p.Model.Layers} × {p.Model.Width}  ·  {p.Model.Tokens*.2:F1} млрд токенов  ·  {p.Plan.Sample} примеров  ·  {p.Machine}",55,295,728,16,dim);
        T("Пара",55,344,15,dim);T("База",158,344,15,dim);T("Вариант",294,344,15,dim);T("Разница, п.п.",455,344,15,dim);
        double max=p.Data.Max(x=>Math.Abs(x.Delta))+.1;
        int y=381;
        foreach(var x in p.Data){
            T(((y-381)/43+1).ToString(),55,y,17,ink);
            T($"{x.Baseline:F2}%",158,y,17,ink);T($"{x.Candidate:F2}%",294,y,17,ink);
            T($"{x.Delta:+0.00;-0.00;0}",455,y,17,x.Delta>=0?cyan:gold);
            float bar=(float)(100*x.Delta/max);
            R(670+Math.Min(bar,0),y-13,Math.Abs(bar),12,bar>=0?cyan:gold);
            R(670,y-19,1,24,dim);y+=43;
        }
        T($"Среднее   {p.Mean():+0.00;-0.00;0} п.п.     /     95% интервал   [{p.Mean()-p.Radius():F2} … {p.Mean()+p.Radius():F2}]",55,622,18,ink);
        Fit("Интервал относится к пробам. При полном обучении порядок может измениться.",55,663,726,16,dim);
        T(p.Released>0?"ПУБЛИКАЦИЯ    /    "+Date(p.Released):"ОТЧЁТ ТОЛЬКО ДЛЯ ВАШЕЙ КОМАНДЫ",846,193,14,gold);
        Fit(p.Verdict(),846,250,375,23,cyan);
        Fit("Прямые расходы   "+Cash(p.Plan.Cost),846,295,373,17,dim);
        Fit("Прогноз полного цикла   "+w.Prior(w.Me,p.Model,p.Field).Score.ToString("F1")+"%  ·  "+p.Model.Graph,846,335,376,16,ink);
        T("В лаборатории можно проверить",846,386,16,dim);
        T("прогноз на полном обучении.",846,412,16,dim);
        Button("Открыть в лаборатории",846,441,378,50,()=>{
            Go(5);LoadTrial(new Trial{Model=p.Model,Field=p.Field,Node=H.Routes(w.Now).First(),Limit=6000});
        },true);
        Button("Настроить повторное исследование",846,504,378,46,()=>{
            candidate=p.Model;useDraft=false;studyField=p.Field;pairs=p.Runs==3?5:3;scienceTab=2;
        });
        if(p.Submitted==0){
            Fit("Через 5 дней все увидят схему и результаты.",846,594,373,16,gold);
            Button(confirm=="release"?"Подтвердить публикацию":"Опубликовать за "+Cash(World.PaperCost),846,614,378,48,()=>{
                if(confirm!="release"){confirm="release";return;}
                w.Release(w.Me,p.Id);confirm="";
            },false,!w.Over&&w.Now+World.Writing<Month(w.Months)&&w.Me.Cash>=World.PaperCost);
        }else T(p.Released>0?"Методика опубликована":"Публикация "+Stamp(p.Submitted),846,623,17,cyan);
    }
    int archiveIndex;
    void Archive(){
        Panel(32,151,1216,546);
        T("Журнал решений",55,199,26,ink);
        Button("Вернуться к рейтингу",1057,167,168,45,()=>Go(3));
        var companies=w.Firms.ToArray();
        archiveIndex=Math.Min(archiveIndex,companies.Length-1);
        for(int i=0;i<companies.Length;i++){
            int k=i;
            Button(companies[i].Name,55+i*166,224,159,40,()=>{archiveIndex=k;scroll=0;},archiveIndex==k);
        }
        var firm=companies[archiveIndex];
        if(firm==w.Me||w.Over||firm.Closed)Fit("На счёте "+Cash(firm.Cash)+"  /  Оклады "+Cash(firm.Payroll())+"  /  Серий "+firm.Studies.Count,655,197,380,15,dim);
        else Fit("Показаны решения за закрытые месяцы",620,197,410,16,dim);
        var lines=w.ArchiveEntries(firm).OrderBy(l=>l.At).Reverse().ToArray();
        if(lines.Length==0)T("Записи появятся после закрытия месяца.",56,310,17,dim);
        scroll=Math.Min(scroll,Math.Max(0,(lines.Length-1)/8));
        int y=307;
        foreach(var l in lines.Skip(scroll*8).Take(8)){
            R(51,y-15,4,17,l.Sum>0?cyan:l.Sum<0?gold:Accent);T(Stamp(l.At),65,y,16,dim);
            Fit(l.Text,210,y,870,16,l.Sum==0?cyan:ink);
            if(l.Sum!=0)Fit(Cash(l.Sum),1095,y,122,16,l.Sum>0?cyan:gold);
            R(55,y+12,1167,1,edge);y+=39;
        }
        Button("‹ Новее",55,634,138,41,()=>scroll--,false,scroll>0);
        Button("Старее ›",204,634,138,41,()=>scroll++,false,(scroll+1)*8<lines.Length);
        Fit(w.Over?"Кампания завершена. Доступны внутренние журналы всех компаний.":"Журналы соперников откроются после их банкротства или в конце кампании.",375,661,830,16,dim);
    }
}
