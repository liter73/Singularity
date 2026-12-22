using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// The model maker of campaigns with a laboratory. Quick mode asks one question and offers three answers.
// Detailed mode opens every part of the recipe. Both show the same promise on the right.
public partial class Main {
    // Purposes: niches by their index, then documents, then a world record in chosen skills.
    const int ForDocs=7,ForRecord=8;
    bool quick=true;
    int purpose=ForDocs,recordSkill=Niches.Reading,offerIndex=-1,makerTab,skillView=-1;
    string modelName="";
    NetPlan[] answers=[];
    (int,int,int,int,int,int) answersFor;
    (NetPlan,int,int,int) seenFor;
    Forecast seen;
    List<Tip> seenTips=new();
    int[] seenSuits=[];
    (int Price,double Profit) seenEarns;
    int Known()=>w.Me.Lab.Done.Count(d=>d>0);
    static readonly string[] MakerTabs={"Основа","Устройство","Данные","Обучение","Доводка","Сочетания"};
    static string Force(double power)=>World.Points(power).ToString();
    int[] Skills(int set)=>Enumerable.Range(0,Niches.Skills.Length).Where(i=>(set>>i&1)!=0).ToArray();
    int PurposeSkills()=>purpose==ForDocs?Niches.Reading:purpose==ForRecord?recordSkill:Niches.All[purpose].Skills;
    // The first open niche the player does not sell in yet, or documents while there are no niches.
    int BestPurpose()=>w.Era()==0?ForDocs:Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()&&w.Me.Listings.All(l=>l.Niche!=i)).DefaultIfEmpty(ForRecord).First();
    void StartMaker(int goal,int skill=0){
        if(goal<ForDocs&&Niches.All[goal].Era>w.Era())goal=BestPurpose();
        Go(12);making=true;quick=true;purpose=goal;if(skill>0)recordSkill=skill;offerIndex=-1;answersFor=default;modelName="";skillView=-1;
    }
    string[] answerNames=[];
    int advised;
    // A heading and its short explanation on one line.
    void Head(string title,string about,int y){T(title,57,y,18,ink);T(about,57+Wide(title,18)+14,y,15,dim);}
    void Answer(){
        var key=(w.Period,purpose,recordSkill,Known(),w.Me.Cash/1000,w.Me.Nets.Count);
        if(answersFor==key&&answers.Length>0)return;
        answersFor=key;
        var all=w.Variants(w.Me,PurposeSkills(),purpose<ForDocs?w.Liked(purpose):0,purpose<ForDocs?purpose:-1);
        answers=all.Distinct().ToArray();
        int horizon=Math.Clamp(w.Months-w.Period-3,1,18);
        advised=answers.Length==0?0:purpose<ForDocs?Array.IndexOf(answers,answers.MaxBy(p=>w.Earns(w.Me,p,purpose).Profit*horizon*.7-w.TrainingCost(p,w.Me))):Array.IndexOf(answers,all[purpose==ForRecord?2:1]);
        answerNames=answers.Select((p,i)=>p==all[1]&&(p!=all[2]||purpose!=ForRecord)?i==advised||purpose>=ForDocs?"Разумно":"С запасом":p==all[2]?"На рекорд":"Экономно").ToArray();
        if(offerIndex<0||offerIndex>=answers.Length)offerIndex=advised;
    }
    void Study(NetPlan p){
        var key=(p,w.Period,Known(),w.Me.Cash/1000);
        if(seenFor==key&&seen!=null)return;
        seenFor=key;seen=w.Predict(w.Me,p);seenTips=w.Tips(w.Me,p);seenSuits=w.Suits(p);
        seenEarns=purpose<ForDocs?w.Earns(w.Me,p,purpose):(0,0);
    }
    // 1 for the strongest model in the world.
    int PlaceOf(int skill,double power)=>1+w.Firms.Count(f=>f!=w.Me&&!f.Closed&&w.Best(f,skill)>power);
    void Workshop(){
        if(w.Period>=w.Months-1||w.Over){Panel(32,151,1216,546);T("До конца партии новую модель уже не обучить.",57,205,24,ink);return;}
        if(quick)Answer();
        Panel(32,151,quick&&answers.Length==0?1216:800,546);if(!quick||answers.Length>0)Panel(848,151,400,546,true);
        if(quick)QuickMaker();else DetailMaker();
        if(quick&&answers.Length==0)return;
        var plan=quick?answers[Math.Clamp(offerIndex,0,answers.Length-1)]:draft;
        Study(plan);Promise(plan);
    }
    void QuickMaker(){
        T("Для чего нужна модель?",57,190,22,ink);
        Button("Настроить подробно  ›",622,165,190,38,()=>{if(answers.Length>0)draft=answers[Math.Clamp(offerIndex,0,answers.Length-1)];quick=false;makerTab=0;});
        var goals=Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()).Append(ForDocs).Append(ForRecord).ToArray();
        for(int k=0;k<goals.Length;k++){
            int id=goals[k],x=57+k%3*255,y=214+k/3*48;
            Button(id==ForDocs?"Заказы и документы":id==ForRecord?"Мировой рекорд":Niches.All[id].Name,x,y,245,40,()=>{purpose=id;offerIndex=-1;skillView=-1;},purpose==id);
        }
        int top=214+(goals.Length+2)/3*48+22;
        if(purpose==ForRecord){
            var open=Enumerable.Range(0,Niches.Skills.Length).Where(i=>Niches.SkillEra[i]<=w.Era()).ToArray();
            T("В чём?",57,top,16,ink);
            for(int k=0;k<open.Length;k++){int bit=1<<open[k];int width=640/open.Length;Button(Niches.Skills[open[k]],172+k*width,top-22,width-7,34,()=>{if(recordSkill!=bit)recordSkill^=bit;},(recordSkill&bit)!=0);}
            top+=32;
        }
        string about=purpose==ForDocs?"Модель читает документы и отзывы. Подойдёт для заказов и продуктов.":purpose==ForRecord?"Самая сильная модель в мире приносит славу, доверие клиентов и победу в гонке.":
            $"Нужно: {SkillList(Niches.All[purpose].Skills)}. Важнее всего {Priority(w.Terms(purpose))}. Готовы платить до {w.Terms(purpose).Budget:F0}\u00a0$ в месяц.";
        if(purpose==ForRecord)top+=4;
        bool dry=answers.Length>0&&purpose<ForDocs&&answers.All(p=>w.Earns(w.Me,p,purpose).Profit<=0);
        if(dry)about="Сейчас эта ниша не окупится: спрос слабый или соперники сильнее. Выберите другую или готовьтесь к убыткам.";
        top=Para(about,57,top,750,16,dry?gold:dim)+2;
        if(answers.Length==0){Para(w.TrainingBlock(w.Me,w.Advise(w.Me,new(0,PurposeSkills()))) is {Length:>0} why?why+".":"Сейчас такую модель не обучить.",57,top+30,740,18,gold);return;}
        T("Какой вариант выбрать?",57,top+14,19,ink);top+=28;
        int height=Math.Min(236,683-top),wide=Math.Min(370,(765-answers.Length*10)/answers.Length);
        for(int i=0;i<answers.Length;i++){
            int k=i,x=57+i*(wide+10);var p=answers[i];var q=w.Predict(w.Me,p);bool on=offerIndex==i;var box=new Rect2(x,top,wide,height);
            Box(x,top,wide,height,on?new("193a39"):box.HasPoint(pointer)?new("222e42"):coal,on?cyan:edge);
            T(answerNames[i],x+16,top+30,20,on?cyan:ink);
            if(i==advised){Box(x+wide-80,top+13,66,23,new("ffbc6b"),new("ffbc6b"),6);DrawString(f,new(x+wide-69,top+30),"Совет",HorizontalAlignment.Left,-1,14,navy);}
            Fit(Niches.Sizes[p.Size].Name+(p.Kind==1?" копия вашей большой":p.Kind==2?" на открытой основе":" модель"),x+16,top+56,wide-30,15,dim);
            var ids=Skills(p.Skills);int best=ids.MinBy(s=>PlaceOf(s,q.Power[s]));
            int y=top+84;
            void Row(string name,string value,Color c){T(name,x+16,y,15,dim);T(value,x+wide-14-Wide(value,16),y,16,c);y+=25;}
            Row("Сила",Force(ids.Average(s=>q.Power[s])),ink);
            int place=PlaceOf(best,q.Power[best]);
            Row(ids.Length>1?Short(Niches.Skills[best],110,15):"Место в мире",place+"-е"+(ids.Length>1?" в мире":""),place==1?gold:ink);
            Row("Цена",Cash(q.Cost),q.Cost>w.Me.Cash?gold:ink);
            Row("Готова",MonthOf(w.Period+q.Months),ink);
            if(purpose<ForDocs&&height>=200){var e=w.Earns(w.Me,p,purpose);Row("Прибыль",e.Profit<=0?"убыток":"≈ "+Cash((int)e.Profit/100*100)+" в мес.",e.Profit<=0?gold:cyan);}
            Link(box,answerNames[i],()=>{offerIndex=k;skillView=-1;});
            Tip(x,top,wide,height,answerNames[i] switch{
                "Экономно"=>"Самая дешёвая модель, которая ещё подходит. Хороша для первого шага и для ниш, где решает цена.",
                "Разумно"=>"Лучшее соотношение силы и цены по расчётам инженера. Если не хочется разбираться, берите её.",
                "С запасом"=>"Сильнее и дороже, чем нужно сегодня. Зато дольше не устареет, когда клиенты захотят большего.",
                _=>"Всё самое сильное, что вы умеете. Нужна для рекордов, а прибыль может быть ниже."});
        }
    }
    static string Priority(Niche n){
        var all=new[]{("качество",n.Quality),("широта умений",n.Breadth),("низкая цена",n.Price),("скорость",n.Speed),("доверие",n.Trust)};
        int most=all.Max(x=>x.Item2);return string.Join(" и ",all.Where(x=>x.Item2==most).Take(2).Select(x=>x.Item1));
    }
    static string MonthOf(int period){var d=Origin.AddMonths(period);return new[]{"янв.","фев.","март","апр.","май","июнь","июль","авг.","сент.","окт.","нояб.","дек."}[d.Month-1]+" "+d.Year;}

    // The right side: name, strength against the best in the world, price, an adviser's remark and the button.
    void Promise(NetPlan p){
        var a=w.Me;var q=seen;string name=modelName==""?w.NextName(a,p):modelName;
        var field=new Rect2(868,165,360,42);
        Box(868,165,360,42,field.HasPoint(pointer)?new("222e42"):navy,field.HasPoint(pointer)?gold:edge);
        Fit(name,882,192,270,19,ink);T("имя  ✎",1168,191,14,dim);
        Link(field,"Имя модели",()=>Ask("Как назвать модель?",name,22,"Это имя увидят в мировой таблице.",s=>string.IsNullOrWhiteSpace(s)?"Введите название":"",s=>modelName=s.Trim()));
        Tip(868,165,360,42,"Нажмите, чтобы придумать своё имя. Иначе игра продолжит вашу серию.");
        var ids=Skills(p.Skills);int y=236;
        foreach(int s in ids){
            int skill=s;double top=w.Firms.Where(f=>f!=a&&!f.Closed).Select(f=>w.Best(f,s)).DefaultIfEmpty(0).Max(),most=Math.Max(q.Power[s],top);
            float Bar(double v)=>(float)(130*Math.Clamp((v-55)/Math.Max(20,most-55),.02,1));
            var row=new Rect2(862,y-20,372,27);bool on=skillView==s;
            if(on||row.HasPoint(pointer))Box(862,y-20,372,27,on?new("193a39"):panel,on?cyan:edge,5);
            Fit(Niches.Skills[s],870,y,112,15,on?cyan:ink);
            R(988,y-10,130,8,edge);R(988,y-10,Bar(q.Power[s]),8,q.Power[s]>top?gold:cyan);
            if(top>0)R(988+Bar(top)-1,y-14,3,16,ink);
            T(Force(q.Power[s]),1126,y,16,q.Power[s]>top?gold:ink);
            string place=q.Power[s]>top?"1-е":PlaceOf(s,q.Power[s])+"-е";T(place,1226-Wide(place,14),y,14,dim);
            Link(row,"Сила: "+Niches.Skills[s],()=>skillView=on?-1:skill);
            Tip(862,y-20,372,27,top>0?$"Белая черта — лучшая чужая модель, {Force(top)}. Нажмите, чтобы увидеть, из чего складывается сила.":"Такой модели пока нет ни у кого. Нажмите, чтобы увидеть, из чего складывается сила.");
            y+=30;
        }
        y+=6;
        if(skillView>=0&&ids.Contains(skillView)){Breakdown(p,skillView,y);}
        else{
            void Row(string title,string value,Color c,string tip){T(title,870,y,15,dim);T(value,1228-Wide(value,16),y,16,c);Tip(862,y-18,372,25,tip);y+=25;}
            Row("Точность прогноза","± "+World.Points(q.Spread),ink,"Настоящая сила может немного отличаться. Исследование «Законы масштаба» делает прогноз точнее.");
            Row("Обслуживание",Dollars(q.Serve)+" за единицу",ink,"Сколько стоят серверы на одного клиента. Дешевле с групповым вниманием, экспертами и сжатием.");
            Row("Скорость ответа",q.Slow<=.1?"быстро":q.Slow<=.5?"средне":q.Slow<=1?"медленно":"очень медленно",q.Slow>.5?gold:ink,"Поддержке и автоматизации нужна быстрая модель. Учёбе и текстам скорость почти не важна.");
            if(q.Risk>0)Row("Риск срыва",$"{Math.Round(q.Risk*100)}\u00a0%",q.Risk>.15?gold:ink,"Большая модель может выйти слабее. Через месяц увидите прогноз и решите, платить ли дальше.");
            if(!quick||purpose==ForRecord){
                string fits=seenSuits.Length>0?"Подойдёт для: "+NicheNames(seenSuits)+".":w.Era()==0?"Подойдёт для заказов и продуктов.":"Ни одной нише сейчас не подойдёт.";
                y=Para(fits,870,y+3,356,15,seenSuits.Length>0||w.Era()==0?cyan:dim);
            }else if(purpose<ForDocs&&seenEarns.Price>0)y=Para($"Со временем около {Cash((int)Math.Max(0,seenEarns.Profit)/100*100)} в месяц при цене {seenEarns.Price}\u00a0$.",870,y+3,356,15,seenEarns.Profit>0?cyan:gold);
            string block=w.TrainingBlock(a,p);
            var tip=seenTips.FirstOrDefault(t=>!quick||t.Fix==null);
            if(block!=""&&block!="Не хватает средств")Para(block+".",870,Math.Max(y+14,520),356,16,gold);
            else if(tip!=null&&y<520){
                int box=Math.Max(y+4,quick?520:484),h=tip.Fix!=null?112:70;box=Math.Min(box,606-h);
                Box(862,box,372,h,new("2b2a20"),gold);
                Para(tip.Text,876,box+24,346,15,ink);
                if(tip.Fix!=null)Button("Применить совет",876,box+h-41,170,32,()=>{draft=tip.Fix;note="Совет применён.";});
                if(tip.Fix!=null&&seenTips.Count>1)T($"ещё {Count(seenTips.Count-1,"совет","совета","советов")}",1062,box+h-20,14,dim);
            }
        }
        bool poor=a.Cash<q.Cost;string stop=w.TrainingBlock(a,p);
        int months=(a.Cash-q.Cost)/Math.Max(1,a.Commitments());
        string bottom=poor?$"Нужно {Cash(q.Cost)}, у вас {Cash(a.Cash)}.":p.Size>=2?$"Сейчас {Cash(q.First)}, ещё {Cash(q.Cost-q.First)} через месяц.":months<3?"После обучения денег останется меньше чем на 3 месяца.":$"Всего {Cash(q.Cost)}. Готова {LongDate(Month(w.Period+q.Months))}.";
        Fit(bottom,870,622,358,15,poor||months<3?gold:dim);
        Button(p.Size>=2?"Начать за "+Cash(q.First):"Обучить за "+Cash(q.Cost),862,634,372,50,()=>{
            if(!w.Train(a,p,modelName))return;
            making=false;modelName="";note="Обучение началось.";
        },true,stop=="");
    }
    void Breakdown(NetPlan p,int skill,int y){
        T("Из чего складывается сила",870,y+4,15,ink);y+=30;
        foreach(var part in w.Anatomy(w.Me,p,skill).Take(11)){
            T(part.Name,870,y,15,dim);string v=(part.Value>0&&part.Name!="Размер"?"+":part.Value<0?"−":"")+World.Points(Math.Abs(part.Value));
            T(v,1226-Wide(v,15),y,15,part.Name=="Размер"?ink:part.Value<0?gold:cyan);y+=23;
        }
    }

    void DetailMaker(){
        for(int i=0;i<MakerTabs.Length;i++){int k=i;Tab(MakerTabs[i],52+i*110,165,104,makerTab==i,()=>makerTab=k);}
        Button("‹ Быстро",722,165,92,42,()=>{quick=true;purpose=Array.FindIndex(Niches.All,n=>n.Skills==draft.Skills&&n.Era<=w.Era()) is >=0 and var at?at:draft.Skills==Niches.Reading?ForDocs:ForRecord;if(purpose==ForRecord)recordSkill=draft.Skills;});
        draft=draft with{Recipe=draft.Recipe??w.Advise(w.Me,draft).Recipe};
        var r=draft.Recipe;
        if(makerTab==0)Basis();else if(makerTab==1)Blueprint_(r);else if(makerTab==2)DataMix(r);else if(makerTab==3)Schooling(r);else if(makerTab==4)Finishing(r);else Pairs();
        Button("Настроить всё за меня",57,644,220,40,()=>{draft=w.Advise(w.Me,draft,1);note="Инженер подобрал разумные настройки.";});
        Button("Сделать как можно сильнее",287,644,240,40,()=>{draft=w.Advise(w.Me,draft,2);note="Включено всё самое сильное.";});
        Button("Удешевить",537,644,130,40,()=>{draft=w.Advise(w.Me,draft,0);note="Включено всё самое дешёвое.";});
    }
    // Changing size or skills keeps the rest of the recipe where the rules allow it.
    void Reshape(NetPlan p){
        var r=p.Recipe??new Recipe();
        if(p.Skills!=draft.Skills)r=r with{Mix=Recipes.Even(p.Skills,Math.Min(3,Recipes.Share(r.Mix,Recipes.Made)))};
        if(p.Size==0&&r.Layers==2)r=r with{Layers=w.Me.Lab.Knows(Topics.Gated)?1:0};
        draft=p with{Recipe=r};
    }
    string Change(NetPlan other){
        var ids=Skills(draft.Skills&other.Skills);
        double gain=ids.Average(s=>w.Strength(w.Me,other,s)-w.Strength(w.Me,draft,s));int cost=w.TrainingCost(other,w.Me)-w.TrainingCost(draft,w.Me);
        var parts=new List<string>();
        if(World.Points(Math.Abs(gain))>0)parts.Add($"сила {(gain>0?"+":"−")}{World.Points(Math.Abs(gain))}");
        if(Math.Abs(cost)>=100)parts.Add((cost>0?"+":"−")+Cash(Math.Abs(cost)/100*100));
        double serve=w.Predict(w.Me,other).Serve/w.Predict(w.Me,draft).Serve-1;
        if(Math.Abs(serve)>.01)parts.Add($"серверы {(serve>0?"+":"−")}{Math.Round(Math.Abs(serve)*100)}\u00a0%");
        return parts.Count==0?"без изменений":string.Join(", ",parts);
    }
    // A row of choices. Locked ones name the study that opens them and lead to it.
    void Choices((string Name,int Topic,string Gives)[] list,int chosen,int y,Func<int,NetPlan> with,int height=92){
        int width=(750-(list.Length-1)*10)/list.Length;
        for(int i=0;i<list.Length;i++){
            int k=i,x=57+i*(width+10);var v=list[i];bool open=v.Topic<0||w.Me.Lab.Knows(v.Topic),on=chosen==i;var box=new Rect2(x,y,width,height);
            Box(x,y,width,height,on?new("193a39"):box.HasPoint(pointer)?new("222e42"):coal,on?cyan:edge);
            Fit((on?"✓  ":"")+v.Name,x+14,y+27,width-26,17,on?cyan:open?ink:dim);
            if(open){
                string text=on?"выбрано":Change(with(i));Para(text,x+14,y+52,width-26,14,on?dim:ink);
                Link(box,v.Name,()=>draft=with(k));
            }else{
                Para("Нужно: "+Topics.All[v.Topic].Name,x+14,y+50,width-20,13,gold);
                Link(box,"Изучить: "+Topics.All[v.Topic].Name,()=>OpenTopic(v.Topic));
            }
            Tip(x,y,width,height,v.Gives);
        }
    }
    void Basis(){
        Head("Размер","Чем больше модель, тем она сильнее, дороже и медленнее.",240);
        for(int i=0;i<4;i++){
            int size=i,x=57+i*190;bool on=draft.Size==i;int need=i==2?Topics.Cards:i==3?Topics.Cluster:-1;bool open=need<0||w.Me.Lab.Knows(need);var box=new Rect2(x,254,180,76);
            Box(x,254,180,76,on?new("193a39"):box.HasPoint(pointer)?new("222e42"):coal,on?cyan:edge);
            T(Niches.Sizes[i].Name,x+14,281,18,on?cyan:open?ink:dim);
            var other=draft with{Size=size,Kind=0};if(size==0&&other.Recipe?.Layers==2)other=other with{Recipe=other.Recipe with{Layers=0}};
            if(open)Fit("около "+Cash(w.TrainingCost(other,w.Me)/1000*1000),x+14,307,156,14,dim);else Para("Нужно: "+Topics.All[need].Name,x+14,303,162,13,gold);
            Link(box,open?Niches.Sizes[i].Name:"Изучить: "+Topics.All[need].Name,()=>{if(open)Reshape(draft with{Size=size,Kind=0});else OpenTopic(need);});
            Tip(x,254,180,76,new[]{"Быстрая и дешёвая. Хороша для одного простого умения.","Золотая середина: хватает силы для большинства ниш.","Сильная, но медленная. Платите в две части и видите прогноз до второй.","Ставит мировые рекорды. Стоит почти миллион и учится четыре месяца."}[i]);
        }
        Head("Умения","Каждое добавляет четверть цены и немного ослабляет остальные.",362);
        for(int i=0;i<Niches.Skills.Length;i++){
            int bit=1<<i,x=57+i%3*254,y=376+i/3*50;bool on=(draft.Skills&bit)!=0,open=Niches.SkillEra[i]<=w.Era();
            Button(open?(on?"✓  ":"")+Niches.Skills[i]:Niches.Skills[i]+": "+Origin.AddMinutes(Niches.EraStart[Niches.SkillEra[i]]).Year,x,y,242,42,()=>{if(draft.Skills!=bit)Reshape(draft with{Skills=draft.Skills^bit});},on,open);
            Tip(x,y,242,42,new[]{"Читает документы, письма и отзывы.","Пишет статьи, письма и рекламу.","Ведёт беседу и отвечает на вопросы.","Объясняет сложное простыми словами.","Пишет и чинит программы.","Сама выполняет шаги: ищет, заполняет, нажимает."}[i]);
        }
        bool tone=(draft.Skills&Niches.Talk)!=0;
        T("Характер",57,518,18,ink);
        if(tone){for(int i=0;i<3;i++){int t=i;Button(Niches.Tones[i],150+i*222,494,214,38,()=>draft=draft with{Tone=t},draft.Tone==i);
            Tip(150+i*222,494,214,38,"Клиентам каждой ниши нравится свой характер. Подсказка есть в карточке ниши.");}}
        else T("Нужен только моделям, которые умеют общаться.",150,518,15,dim);
        T("Способ",57,570,18,ink);
        bool Way(NetPlan p)=>w.TrainingBlock(w.Me,p) is ""or"Не хватает средств";
        var ways=new[]{("С нуля",0,"Обычный путь: полная цена и полная свобода."),("Копия своей большой",1,"Лёгкая модель учится у вашей большой: вдвое дешевле и чуть сильнее. Нужна своя большая модель с этими умениями и «Учитель и ученик»."),("На открытой основе",2,"Чужие открытые веса: дешевле, но слабее. Появляются через девять месяцев после начала эпохи, только средний размер.")};
        for(int i=0;i<3;i++){
            var (name,kind,tip)=ways[i];var p=draft with{Kind=kind};if(kind==2)p=p with{Size=1};
            Button(name,150+i*222,546,214,38,()=>draft=p,draft.Kind==kind,kind==0||draft.Kind==kind||Way(p));
            Tip(150+i*222,546,214,38,tip);
        }
    }
    void Blueprint_(Recipe r){
        Head("Слои","Из чего собрана сама сеть.",240);
        Choices(Recipes.Layers,r.Layers,252,i=>draft with{Recipe=r with{Layers=i}},84);
        Head("Внимание","Как модель связывает слова между собой.",364);
        Choices(Recipes.Focus,r.Focus,376,i=>draft with{Recipe=r with{Focus=i}},84);
        Head("Память","Сколько текста модель видит сразу. Важно для документов, кода и действий.",488);
        Choices(Recipes.Memory,r.Memory,500,i=>draft with{Recipe=r with{Memory=i}},84);
        if(draft.Size==0&&r.Layers!=2&&w.Me.Lab.Knows(Topics.Experts))T("Смесь экспертов подходит средним моделям и крупнее.",57,612,14,dim);
        else T("Наведите указатель на вариант, чтобы прочитать, что он даёт.",57,612,14,dim);
    }
    static readonly Color[] Streams={new("5b8def"),new("c98bdb"),new("59e2bc"),new("ffbc6b"),new("7fb4d6"),new("e0787f")};
    void DataMix(Recipe r){
        int mix=r.Mix==0?Recipes.Even(draft.Skills):r.Mix;var parts=Recipes.Unpack(mix);int spare=Recipes.Parts-parts.Sum();
        Head("На чём учить модель?","Всего 10 частей. «+» забирает часть там, где её больше всего.",240);
        float at=57;for(int k=0;k<6;k++){float len=75f*parts[k];if(len>0){R(at,254,len-2,26,Streams[k]);if(parts[k]>1)DrawString(f,new(at+8,272),Short(Recipes.Sources[k],(int)len-14,13),HorizontalAlignment.Left,-1,13,navy);}at+=len;}
        var ids=Skills(draft.Skills);
        string[] helps={"основа для любых умений","тексты и объяснение","общение и объяснение","код и действия","разбор текста и действия","код и объяснение, до 3 частей"};
        for(int k=0;k<6;k++){
            int id=k,y=296+k*41;bool open=k!=Recipes.Made||w.Me.Lab.Knows(Topics.Synthetic);
            DrawCircle(new(66,y+16),6,open?Streams[k]:edge);T(Recipes.Sources[k],82,y+22,16,open?ink:dim);
            if(!open){Button("Изучить «"+Topics.All[Topics.Synthetic].Name+"»",300,y,300,33,()=>OpenTopic(Topics.Synthetic));continue;}
            T(helps[k],222,y+22,14,dim);
            // Taking a part moves it to the source the chosen skills miss most.
            void Shift(int from,int to){if(from<0||to<0||from==to||parts[from]==0)return;var next=(int[])parts.Clone();next[from]--;next[to]++;draft=draft with{Recipe=r with{Mix=Recipes.Pack(next)}};}
            int Rich(int except)=>Enumerable.Range(0,6).Where(j=>j!=except&&parts[j]>0).OrderByDescending(j=>parts[j]-Recipes.Share(Recipes.Even(draft.Skills),j)).ThenByDescending(j=>parts[j]).FirstOrDefault(-1);
            int Poor(int except)=>Enumerable.Range(0,5).Where(j=>j!=except).OrderByDescending(j=>Recipes.Share(Recipes.Even(draft.Skills),j)-parts[j]).First();
            Button("−",470,y,40,33,()=>Shift(id,Poor(id)),false,parts[k]>0);
            for(int d=0;d<10;d++)R(520+d*16,y+9,12,14,d<parts[k]?Streams[k]:edge);
            T(parts[k].ToString(),690,y+22,17,ink);
            Button("+",720,y,40,33,()=>Shift(Rich(id),id),false,parts[k]<10&&(k!=Recipes.Made||parts[k]<5));
        }
        int line=562;
        foreach(int s in ids.Take(3)){
            double fit=Recipes.Fit(draft.Skills,mix,s);int hungry=Recipes.Hunger(draft.Skills,mix,s);
            Fit($"{Niches.Skills[s]}: {(fit>.95?"данные подобраны отлично":fit>.85?"данных достаточно":fit>.7?"данных маловато":"почти нечему учиться")}"+(hungry>=0&&fit<=.85?$", добавьте «{Recipes.Sources[hungry]}»":""),57,line,520,15,fit>.85?cyan:gold);line+=23;
        }
        if(r.Mix!=0)Button("Поровну для всех умений",590,560,224,36,()=>draft=draft with{Recipe=r with{Mix=Recipes.Even(draft.Skills,parts[5])}});
    }
    void Schooling(Recipe r){
        Head("Сколько учить?","Дольше значит сильнее, но дороже.",240);
        Choices(Recipes.Length,r.Length,252,i=>draft with{Recipe=r with{Length=i}},92);
        Head("Сжатие готовой модели","Меньше памяти, дешевле обслуживание.",380);
        Choices(Recipes.Press,r.Press,392,i=>draft with{Recipe=r with{Press=i}},92);
        double own=w.OwnShare(w.Me);
        T("Свои серверы",57,522,18,ink);
        Para(own>0?$"Ваши серверы берут на себя {Math.Round(own*100)}\u00a0% цены обучения. Чем мощнее оборудование, тем больше доля, максимум 25 %.":"Своих серверов нет, всё обучение идёт на арендованных. Свой сервер снизил бы цену.",57,548,740,15,dim);
        Button("Купить оборудование",590,592,224,36,()=>{Go(6);rack=true;});
    }
    void Finishing(Recipe r){
        int slots=w.PolishSlots(w.Me),used=Recipes.Count(r.Polish);
        T("Чему доучить готовую модель?",57,240,18,ink);
        string places=$"Занято мест: {used} из {slots}";T(places,807-Wide(places,16),240,16,used<slots?gold:dim);
        for(int i=0;i<Recipes.Polish.Length;i++){
            int bit=1<<i,x=57+i%2*380,y=254+i/2*92;var v=Recipes.Polish[i];bool open=w.Me.Lab.Knows(v.Topic),on=(r.Polish&bit)!=0;var box=new Rect2(x,y,370,84);
            Box(x,y,370,84,on?new("193a39"):box.HasPoint(pointer)?new("222e42"):coal,on?cyan:edge);
            T((on?"✓  ":"")+v.Name,x+14,y+26,17,on?cyan:open?ink:dim);
            var flip=draft with{Recipe=r with{Polish=r.Polish^bit}};
            if(!open){Para("Нужно: "+Topics.All[v.Topic].Name,x+14,y+52,345,14,gold);Link(box,"Изучить: "+Topics.All[v.Topic].Name,()=>OpenTopic(v.Topic));}
            else{
                Para(on?"Нажмите, чтобы убрать: "+Change(flip):Change(flip),x+14,y+52,345,14,on?dim:ink);
                Link(box,v.Name,()=>{if(on||used<slots)draft=flip;else note="Все места заняты. Сначала уберите другую доводку.";});
            }
            Tip(x,y,370,84,v.Gives);
        }
        Para("Второе место даёт «Обучение на инструкциях», третье «Правила поведения».",437,546,370,15,dim);
    }
    void Pairs(){
        int known=w.Me.Lab.Combos;
        Head("Удачные сочетания",$"Найдено {Recipes.Count(known)} из {Recipes.Combos.Length}. Угадаете рецепт, и модель выйдет сильнее прогноза.",240);
        for(int i=0;i<Recipes.Combos.Length;i++){
            var c=Recipes.Combos[i];bool open=(known>>i&1)!=0;int x=57+i%2*380,y=254+i/2*92;
            bool now=c.Fits(draft,draft.Recipe);
            Box(x,y,370,84,open?new("193a39"):coal,now&&open?gold:edge);
            T(open?c.Name:"?   "+c.Name,x+14,y+26,17,open?cyan:ink);
            Para(open?c.Exact+".":c.Riddle,x+14,y+48,345,14,open?ink:dim);
        }
    }
}
