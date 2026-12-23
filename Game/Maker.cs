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
    // The list on the left asks for the purpose, or walks through the parts of the recipe.
    void Workshop(){
        if(w.Period>=w.Months-1||w.Over){Mid("Конструктор","До конца партии новую модель уже не обучить.",true);NetArt(Top+130,310,3,["Мировой рекорд"]);Live("Ваши модели");Stats(("Моделей",w.Me.Nets.Count.ToString(),null),("Рекордов",w.Records(w.Me).ToString(),null));Foot("Конструктор закрыт",false,("Мои модели",()=>Go(12),true));return;}
        if(quick)Answer();
        if(quick)QuickMaker();else DetailMaker();
        if(quick&&answers.Length==0){Live("Живой расчёт");Say("Здесь появится расчёт, когда найдётся подходящая модель.");Foot("Сейчас такую модель не обучить",false,("Мои модели",()=>Go(12),true));return;}
        var plan=quick?answers[Math.Clamp(offerIndex,0,answers.Length-1)]:draft;
        Study(plan);Promise(plan);
    }
    void QuickMaker(){
        List("Для чего модель?");
        foreach(int goal in Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era<=w.Era()).Append(ForDocs).Append(ForRecord)){
            int id=goal;Item(id==ForDocs?"Заказы и документы":id==ForRecord?"Мировой рекорд":Niches.All[id].Name,id<ForDocs&&w.Me.Listings.Any(l=>l.Niche==id)?"продаёте":"","",purpose==id,()=>{purpose=id;offerIndex=-1;skillView=-1;});
        }
        string about=purpose==ForDocs?"Модель читает документы и отзывы. Подойдёт для заказов и продуктов.":purpose==ForRecord?"Самая сильная модель в мире приносит славу, доверие клиентов и победу в гонке.":
            $"Нужно: {SkillList(Niches.All[purpose].Skills)}. Важнее всего {Priority(w.Terms(purpose))}.";
        bool dry=answers.Length>0&&purpose<ForDocs&&answers.All(p=>w.Earns(w.Me,p,purpose).Profit<=0);
        if(dry)about="Сейчас эта ниша не окупится: спрос слабый или соперники сильнее. Выберите другую или готовьтесь к убыткам.";
        int top=Mid(purpose==ForDocs?"Модель для заказов":purpose==ForRecord?"Модель для рекорда":$"Модель для ниши «{Niches.All[purpose].Name}»",about,false,dry?gold:null)+6;
        if(purpose==ForRecord){
            var open=Enumerable.Range(0,Niches.Skills.Length).Where(i=>Niches.SkillEra[i]<=w.Era()).ToArray();
            Put(bold,"В чём стать первым?",midX,top+12,16,ink);top+=26;int each=(midW-20)/3;
            for(int k=0;k<open.Length;k++){int bit=1<<open[k];Button(Niches.Skills[open[k]],midX+k%3*(each+10),top+k/3*46,each,38,()=>{if(recordSkill!=bit)recordSkill^=bit;},(recordSkill&bit)!=0);}
            top+=(open.Length+2)/3*46+8;
        }
        if(answers.Length==0){Para(w.TrainingBlock(w.Me,w.Advise(w.Me,new(0,PurposeSkills()))) is {Length:>0} why?why+".":"Сейчас такую модель не обучить.",midX,top+30,midW,18,gold);return;}
        top=purpose==ForRecord?top+6:Math.Max(top+10,Top+150);Put(bold,"Какой вариант выбрать?",midX,top+12,16,ink);top+=28;
        int height=232,wide=Math.Min(300,(midW-(answers.Length-1)*12)/answers.Length);
        for(int i=0;i<answers.Length;i++){
            int k=i,x=midX+i*(wide+12);var p=answers[i];var q=w.Predict(w.Me,p);bool on=offerIndex==i;var box=new Rect2(x,top,wide,height);bool hover=box.HasPoint(pointer);
            Box(x,top,wide,height,on?pick:hover?over:panel,on||hover?copper:edge,14,on?2:1);
            Put(serif,answerNames[i],x+16,top+34,21,ink);
            if(i==advised){Box(x+wide-72,top+16,58,24,copper,copper,8);Put(bold,"Совет",x+wide-64,top+33,14,white);}
            Put(sans,Cut(sans,Niches.Sizes[p.Size].Name+(p.Kind==1?", копия большой":p.Kind==2?", открытая основа":" модель"),wide-30,14),x+16,top+57,14,dim);
            var ids=Skills(p.Skills);int best=ids.MinBy(s=>PlaceOf(s,q.Power[s]));int y=top+88;
            void Row(string name,string value,Color c){R(x+16,y-19,wide-32,1,edge);float side=Len(bold,value,15);Put(sans,Cut(sans,name,wide-38-side,14),x+16,y,14,dim);Put(bold,value,x+wide-16-side,y,15,c);y+=28;}
            Row("Сила",Force(ids.Average(s=>q.Power[s])),ink);
            int place=PlaceOf(best,q.Power[best]);
            Row(ids.Length>1?Niches.Skills[best]:"Место в мире",place+"-е",place==1?cyan:ink);
            Row("Цена",Cash(q.Cost),q.Cost>w.Me.Cash?gold:ink);Row("Готова",MonthOf(w.Period+q.Months),ink);
            if(purpose<ForDocs){var e=w.Earns(w.Me,p,purpose);Row("Прибыль",e.Profit<=0?"убыток":"≈ "+Cash((int)e.Profit/100*100),e.Profit<=0?gold:cyan);}
            Link(box,answerNames[i],()=>{offerIndex=k;skillView=-1;});
            Tip(x,top,wide,height,answerNames[i] switch{
                "Экономно"=>"Самая дешёвая модель, которая ещё подходит. Хороша для первого шага и для ниш, где решает цена.",
                "Разумно"=>"Лучшее соотношение силы и цены по расчётам инженера. Если не хочется разбираться, берите её.",
                "С запасом"=>"Сильнее и дороже, чем нужно сегодня. Зато дольше не устареет, когда клиенты захотят большего.",
                _=>"Всё самое сильное, что вы умеете. Нужна для рекордов, а прибыль может быть ниже."});
        }
        if(purpose<ForDocs){var n=w.Terms(purpose);int size=w.NicheSize(purpose,w.Period);Strip(("Покупателей",size==0?"с 1-го числа":Num(size),null),("Готовы платить",$"до {n.Budget:F0} $ в месяц",null),("Сейчас первая",w.Leader(purpose)?.Name??"никто",null));}
        else if(purpose==ForDocs)Strip(("Открытых заказов",w.Market.Count(Open).ToString(),null),("Ваших продуктов",w.Me.Products.Count(p=>!p.Retire).ToString(),null),("Подходит",w.Era()>0?"ещё и для ниш с документами":"для заказов и продуктов",null));
        else Strip(("Ваших рекордов",w.Records(w.Me)+" из 3",null),("Сильнее всех сейчас",w.Crowns[Skills(recordSkill)[0]]?.Firm??"никто",null),("Слава",$"{w.Me.Lab.Fame:F0} из 100",null));
    }
    static string Priority(Niche n){
        var all=new[]{("качество",n.Quality),("широта умений",n.Breadth),("низкая цена",n.Price),("скорость",n.Speed),("доверие",n.Trust)};
        int most=all.Max(x=>x.Item2);return string.Join(" и ",all.Where(x=>x.Item2==most).Take(2).Select(x=>x.Item1));
    }
    static string MonthOf(int period){var d=Origin.AddMonths(period);return new[]{"янв.","фев.","март","апр.","май","июнь","июль","авг.","сент.","окт.","нояб.","дек."}[d.Month-1]+" "+d.Year;}

    // The right side: name, strength against the best in the world, running costs and an adviser's remark.
    void Promise(NetPlan p){
        var a=w.Me;var q=seen;string name=modelName==""?w.NextName(a,p):modelName;
        Panel(LiveX,Top,LiveW,High,true);int left=LiveX+18,right=LiveX+LiveW-18,wide=LiveW-36;
        var field=new Rect2(left-4,Top+14,wide+8,42);bool hover=field.HasPoint(pointer);Box(left-4,Top+14,wide+8,42,hover?over:coal,hover?copper:edge,12);
        Put(serif,Cut(serif,name,wide-60,19),left+8,Top+42,19,ink);Put(sans,"имя ✎",right-Len(sans,"имя ✎",13)-6,Top+41,13,dim);
        Link(field,"Имя модели",()=>Ask("Как назвать модель?",name,22,"Это имя увидят в мировой таблице.",s=>string.IsNullOrWhiteSpace(s)?"Введите название":"",s=>modelName=s.Trim()));
        Tip(left-4,Top+14,wide+8,42,"Нажмите, чтобы придумать своё имя. Иначе игра продолжит вашу серию.");
        var ids=Skills(p.Skills);int y=Top+84;
        foreach(int s in ids){
            int skill=s;double top=w.Firms.Where(f=>f!=a&&!f.Closed).Select(f=>w.Best(f,s)).DefaultIfEmpty(0).Max(),most=Math.Max(q.Power[s],top);
            float Bar(double v)=>(float)(76*Math.Clamp((v-55)/Math.Max(20,most-55),.02,1));
            var row=new Rect2(left-8,y-19,wide+16,27);bool on=skillView==s;
            if(on||row.HasPoint(pointer))Box(left-8,y-19,wide+16,27,on?pick:panel,on?copper:edge,7);
            Put(sans,Niches.Skills[s],left,y,14,ink);R(left+108,y-9,76,7,edge);R(left+108,y-9,Bar(q.Power[s]),7,q.Power[s]>top?cyan:copper);
            if(top>0)R(left+107+Bar(top),y-13,3,15,ink);
            Put(mono,Force(q.Power[s]),left+192,y,14,q.Power[s]>top?cyan:ink);
            string place=q.Power[s]>top?"1-е":PlaceOf(s,q.Power[s])+"-е";Put(sans,place,right-Len(sans,place,13),y,13,dim);
            Link(row,"Сила: "+Niches.Skills[s],()=>skillView=on?-1:skill);
            Tip(left-8,y-19,wide+16,27,top>0?$"Светлая черта показывает лучшую чужую модель, {Force(top)}. Нажмите, чтобы увидеть, из чего складывается сила.":"Такой модели пока нет ни у кого. Нажмите, чтобы увидеть, из чего складывается сила.");
            y+=28;
        }
        y+=2;string stop=w.TrainingBlock(a,p);
        if(skillView>=0&&ids.Contains(skillView))Breakdown(p,skillView,y);
        else{
            void Row(string title,string value,Color c,string tip){R(left,y-17,wide,1,edge);Put(sans,title,left,y+2,14,dim);Put(mono,value,right-Len(mono,value,14),y+2,14,c);Tip(left,y-16,wide,25,tip);y+=26;}
            Row("Точность прогноза","± "+World.Points(q.Spread),ink,"Настоящая сила может немного отличаться. Исследование «Законы масштаба» делает прогноз точнее.");
            Row("Один клиент",Dollars(q.Serve),ink,"Сколько стоят серверы на одного клиента. Дешевле с групповым вниманием, экспертами и сжатием.");
            Row("Скорость ответа",q.Slow<=.1?"быстро":q.Slow<=.5?"средне":q.Slow<=1?"медленно":"очень медленно",q.Slow>.5?gold:ink,"Поддержке и автоматизации нужна быстрая модель. Учёбе и текстам скорость почти не важна.");
            Row("Денег останется",Cash(a.Cash-q.Cost),a.Cash<q.Cost?gold:ink,"Сколько будет на счёте, когда вы заплатите за всё обучение.");
            if(q.Risk>0)Row("Риск срыва",$"{Math.Round(q.Risk*100)}\u00a0%",q.Risk>.15?gold:ink,"Большая модель может выйти слабее. Через месяц увидите прогноз и решите, платить ли дальше.");
            if(!quick||purpose==ForRecord){
                string fits=seenSuits.Length>0?"Подойдёт для: "+NicheNames(seenSuits)+".":w.Era()==0?"Подойдёт для заказов и продуктов.":"Ни одной нише сейчас не подойдёт.";
                y=Para(fits,left,y+4,wide,14,seenSuits.Length>0||w.Era()==0?cyan:dim);
            }else if(purpose<ForDocs&&seenEarns.Price>0)y=Para($"Со временем около {Cash((int)Math.Max(0,seenEarns.Profit)/100*100)} в месяц при цене {seenEarns.Price}\u00a0$.",left,y+4,wide,14,seenEarns.Profit>0?cyan:gold);
            var tip=seenTips.FirstOrDefault(t=>!quick||t.Fix==null);
            if(stop!=""&&stop!="Не хватает средств")y=Para(stop+".",left,y+8,wide,15,gold);
            else if(tip!=null){
                int lines=1;string line="";foreach(var word in tip.Text.Split(' ')){string longer=line==""?word:line+" "+word;if(line!=""&&Wide(longer,14)>wide-28){lines++;line=word;}else line=longer;}
                int h=lines*21+20+(tip.Fix!=null?44:0);
                if(y+4+h<Top+High-12){
                    Box(left,y+4,wide,h,pick,copper,12);Para(tip.Text,left+14,y+28,wide-28,14,ink);
                    if(tip.Fix!=null)Button("Применить совет",left+14,y+h-40,170,34,()=>{draft=tip.Fix;note="Совет применён.";});
                    if(tip.Fix!=null&&seenTips.Count>1)Put(sans,"ещё "+(seenTips.Count-1),left+194,y+h-18,14,dim);
                }
            }
        }
        bool poor=a.Cash<q.Cost;int months=(a.Cash-q.Cost)/Math.Max(1,a.Commitments());
        string bottom=poor?$"Нужно {Cash(q.Cost)}, у вас {Cash(a.Cash)}":p.Size>=2?$"Сейчас {Cash(q.First)}, ещё {Cash(q.Cost-q.First)} через месяц":months<3?"После обучения денег останется меньше чем на 3 месяца":$"Модель будет готова {LongDate(Month(w.Period+q.Months))}";
        var train=(p.Size>=2?"Начать за "+Cash(q.First):"Обучить за "+Cash(q.Cost),(Action)(()=>{
            if(!w.Train(a,p,modelName))return;
            making=false;modelName="";ownModel=-1;note="Обучение началось.";
        }),stop=="");
        if(quick)Foot(bottom,!poor&&months>=3,train,("Настроить подробно",()=>{if(answers.Length>0)draft=answers[Math.Clamp(offerIndex,0,answers.Length-1)];quick=false;makerTab=0;},true));
        else Foot(bottom,!poor&&months>=3,train,("Быстрый выбор",()=>{quick=true;purpose=Array.FindIndex(Niches.All,n=>n.Skills==draft.Skills&&n.Era<=w.Era()) is >=0 and var at?at:draft.Skills==Niches.Reading?ForDocs:ForRecord;if(purpose==ForRecord)recordSkill=draft.Skills;},true));
    }
    void Breakdown(NetPlan p,int skill,int y){
        int left=LiveX+18,wide=LiveW-36;Put(bold,"Из чего складывается сила",left,y+6,15,ink);y+=32;
        foreach(var part in w.Anatomy(w.Me,p,skill).Take(11)){
            string v=(part.Value>0&&part.Name!="Размер"?"+":part.Value<0?"−":"")+World.Points(Math.Abs(part.Value));
            Put(sans,Cut(sans,part.Name,wide-50,14),left,y,14,dim);Put(mono,v,left+wide-Len(mono,v,14),y,14,part.Name=="Размер"?ink:part.Value<0?gold:cyan);y+=24;
        }
    }

    // A heading and its short explanation on one line.
    void Head(string title,string about,int y){Put(bold,title,midX,y,17,ink);float x=midX+Len(bold,title,17)+14;Put(sans,Cut(sans,about,midX+midW-x,14),x,y,14,dim);}
    static readonly string[] MakerAbout={"От размера и умений зависит почти всё.","Из чего собрана сама сеть.","На каких текстах модель учится.","Сколько учить и как сжать готовую модель.","Последняя шлифовка перед выпуском.","Некоторые решения вместе работают лучше."};
    void DetailMaker(){
        draft=draft with{Recipe=draft.Recipe??w.Advise(w.Me,draft).Recipe};var r=draft.Recipe;
        string[] now=[$"{Niches.Sizes[draft.Size].Name}, {Count(Niches.Count(draft.Skills),"умение","умения","умений")}",$"{Recipes.Layers[r.Layers].Name}, {Recipes.Memory[r.Memory].Name}",$"Источников: {Recipes.Unpack(r.Mix==0?Recipes.Even(draft.Skills):r.Mix).Count(v=>v>0)}",$"{Recipes.Length[r.Length].Name}, {Recipes.Press[r.Press].Name.ToLower()}",$"Занято мест: {Recipes.Count(r.Polish)} из {w.PolishSlots(w.Me)}",$"Найдено {Recipes.Count(w.Me.Lab.Combos)} из {Recipes.Combos.Length}"];
        List("Новая модель");
        for(int i=0;i<MakerTabs.Length;i++){int k=i;Item(MakerTabs[i],"",now[i],makerTab==i,()=>makerTab=k);}
        int y=Top+High-14-38,half=(ListW-36)/2;
        Button("Сильнее",ListX+14,y,half,38,()=>{draft=w.Advise(w.Me,draft,2);note="Включено всё самое сильное.";});Tip(ListX+14,y,half,38,"Включить всё самое сильное, что вы изучили.");
        Button("Дешевле",ListX+22+half,y,half,38,()=>{draft=w.Advise(w.Me,draft,0);note="Включено всё самое дешёвое.";});Tip(ListX+22+half,y,half,38,"Включить всё самое дешёвое.");
        Button("Настроить всё за меня",ListX+14,y-46,ListW-28,38,()=>{draft=w.Advise(w.Me,draft,1);note="Инженер подобрал разумные настройки.";});
        Mid(MakerTabs[makerTab],MakerAbout[makerTab]);r=draft.Recipe;
        if(makerTab==0)Basis();else if(makerTab==1)Blueprint_(r);else if(makerTab==2)DataMix(r);else if(makerTab==3)Schooling(r);else if(makerTab==4)Finishing(r);else Pairs();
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
    bool Card(int x,int y,int width,int height,string name,bool on,bool open){
        var box=new Rect2(x,y,width,height);bool hover=box.HasPoint(pointer);Box(x,y,width,height,on?pick:hover?over:open?panel:coal,on||hover?copper:edge,12,on?2:1);
        int size=Snug(bold,name,width-26,16);Put(bold,Cut(bold,name,width-26,size),x+14,y+27,size,open?ink:dim);return hover;
    }
    void Choices((string Name,int Topic,string Gives)[] list,int chosen,int y,Func<int,NetPlan> with,int height=100){
        int width=(midW-(list.Length-1)*10)/list.Length;
        for(int i=0;i<list.Length;i++){
            int k=i,x=midX+i*(width+10);var v=list[i];bool open=v.Topic<0||w.Me.Lab.Knows(v.Topic),on=chosen==i;var box=new Rect2(x,y,width,height);
            Card(x,y,width,height,v.Name,on,open);
            if(open){Para(on?"выбрано":Change(with(i)),x+14,y+50,width-22,14,on?copper:dim);Link(box,v.Name,()=>draft=with(k));}
            else{Para("Нужно: "+Topics.All[v.Topic].Name,x+14,y+50,width-20,14,gold);Link(box,"Изучить: "+Topics.All[v.Topic].Name,()=>OpenTopic(v.Topic));}
            Tip(x,y,width,height,v.Gives);
        }
    }
    void Basis(){
        int y=Top+104;Head("Размер","Чем больше модель, тем она сильнее, дороже и медленнее.",y);y+=12;int four=(midW-30)/4;
        for(int i=0;i<4;i++){
            int size=i,x=midX+i*(four+10);bool on=draft.Size==i;int need=i==2?Topics.Cards:i==3?Topics.Cluster:-1;bool open=need<0||w.Me.Lab.Knows(need);var box=new Rect2(x,y,four,96);
            Card(x,y,four,96,Niches.Sizes[i].Name,on,open);
            var other=draft with{Size=size,Kind=0};if(size==0&&other.Recipe?.Layers==2)other=other with{Recipe=other.Recipe with{Layers=0}};
            if(open)Fit("около "+Cash(w.TrainingCost(other,w.Me)/1000*1000),x+14,y+54,four-20,14,dim);else Para("Нужно: "+Topics.All[need].Name,x+14,y+48,four-20,13,gold);
            Link(box,open?Niches.Sizes[i].Name:"Изучить: "+Topics.All[need].Name,()=>{if(open)Reshape(draft with{Size=size,Kind=0});else OpenTopic(need);});
            Tip(x,y,four,96,new[]{"Быстрая и дешёвая. Хороша для одного простого умения.","Золотая середина: хватает силы для большинства ниш.","Сильная, но медленная. Платите в две части и видите прогноз до второй.","Ставит мировые рекорды. Стоит почти миллион и учится четыре месяца."}[i]);
        }
        y+=130;Head("Умения","Каждое добавляет четверть цены и немного ослабляет остальные.",y);y+=12;int three=(midW-20)/3;
        for(int i=0;i<Niches.Skills.Length;i++){
            int bit=1<<i,x=midX+i%3*(three+10),at=y+i/3*48;bool on=(draft.Skills&bit)!=0,open=Niches.SkillEra[i]<=w.Era();
            Button(open?Niches.Skills[i]:Niches.Skills[i]+": "+Origin.AddMinutes(Niches.EraStart[Niches.SkillEra[i]]).Year,x,at,three,40,()=>{if(draft.Skills!=bit)Reshape(draft with{Skills=draft.Skills^bit});},on,open);
            Tip(x,at,three,40,new[]{"Читает документы, письма и отзывы.","Пишет статьи, письма и рекламу.","Ведёт беседу и отвечает на вопросы.","Объясняет сложное простыми словами.","Пишет и чинит программы.","Сама выполняет шаги: ищет, заполняет, нажимает."}[i]);
        }
        y+=126;bool tone=(draft.Skills&Niches.Talk)!=0;
        Head("Характер",tone?"У каждой ниши свои вкусы.":"Нужен только моделям, которые умеют общаться.",y);y+=12;
        for(int i=0;i<3;i++){int t=i;Button(Niches.Tones[i],midX+i*(three+10),y,three,40,()=>draft=draft with{Tone=t},tone&&draft.Tone==i,tone);
            Tip(midX+i*(three+10),y,three,40,"Клиентам каждой ниши нравится свой характер. Подсказка есть на вкладке ниши.");}
        y+=74;Head("Способ","Готовую основу взять дешевле, чем учить с нуля.",y);y+=12;
        bool Way(NetPlan p)=>w.TrainingBlock(w.Me,p) is ""or"Не хватает средств";
        var ways=new[]{("С нуля",0,"Обычный путь: полная цена и полная свобода."),("Копия своей большой",1,"Лёгкая модель учится у вашей большой: вдвое дешевле и чуть сильнее. Нужна своя большая модель с этими умениями и «Учитель и ученик»."),("На открытой основе",2,"Чужие открытые веса: дешевле, но слабее. Появляются через девять месяцев после начала эпохи, только средний размер.")};
        for(int i=0;i<3;i++){
            var (name,kind,tip)=ways[i];var p=draft with{Kind=kind};if(kind==2)p=p with{Size=1};int x=midX+i*(three+10);
            Button(name,x,y,three,40,()=>draft=p,draft.Kind==kind,kind==0||draft.Kind==kind||Way(p));Tip(x,y,three,40,tip);
        }
    }
    void Blueprint_(Recipe r){
        Head("Слои","Главный источник силы.",Top+112);Choices(Recipes.Layers,r.Layers,Top+124,i=>draft with{Recipe=r with{Layers=i}});
        Head("Внимание","Как модель связывает слова между собой.",Top+262);Choices(Recipes.Focus,r.Focus,Top+274,i=>draft with{Recipe=r with{Focus=i}});
        Head("Память","Сколько текста модель видит сразу. Важно для документов и кода.",Top+412);Choices(Recipes.Memory,r.Memory,Top+424,i=>draft with{Recipe=r with{Memory=i}},116);
        if(draft.Size==0&&r.Layers!=2&&w.Me.Lab.Knows(Topics.Experts))Put(sans,"Смесь экспертов подходит средним моделям и крупнее.",midX,Top+244,14,dim);
    }
    // Six quiet hues, one for each source of text.
    static readonly Color[] Streams={new("a9643a"),new("6b7f9e"),new("5f8f6b"),new("c79a3c"),new("7c6a94"),new("b0606c")};
    void DataMix(Recipe r){
        int mix=r.Mix==0?Recipes.Even(draft.Skills):r.Mix;var parts=Recipes.Unpack(mix);
        Head("Всего 10 частей","«+» забирает часть там, где её больше всего.",Top+112);
        float at=midX,part=midW/10f;for(int k=0;k<6;k++){float len=part*parts[k];if(len>0){Box(at,Top+126,len-3,30,Streams[k],Streams[k],6);if(parts[k]>1)Put(bold,Cut(bold,Recipes.Sources[k],len-20,14),at+10,Top+146,14,white);}at+=len;}
        var ids=Skills(draft.Skills);
        string[] helps={"основа для любых умений","тексты и объяснение","общение и объяснение","код и действия","разбор текста и действия","код и объяснение, до 3 частей"};
        for(int k=0;k<6;k++){
            int id=k,y=Top+172+k*46;bool open=k!=Recipes.Made||w.Me.Lab.Knows(Topics.Synthetic);
            Box(midX,y+11,14,14,open?Streams[k]:edge,open?Streams[k]:edge,4);Put(bold,Recipes.Sources[k],midX+24,y+23,15,open?ink:dim);R(midX,y+42,midW,1,edge);
            if(!open){Button("Изучить «"+Topics.All[Topics.Synthetic].Name+"»",midX+240,y+2,300,34,()=>OpenTopic(Topics.Synthetic));continue;}
            Put(sans,Cut(sans,helps[k],210,14),midX+150,y+23,14,dim);
            // Taking a part moves it to the source the chosen skills miss most.
            void Move_(int from,int to){if(from<0||to<0||from==to||parts[from]==0)return;var next=(int[])parts.Clone();next[from]--;next[to]++;draft=draft with{Recipe=r with{Mix=Recipes.Pack(next)}};}
            int Rich(int except)=>Enumerable.Range(0,6).Where(j=>j!=except&&parts[j]>0).OrderByDescending(j=>parts[j]-Recipes.Share(Recipes.Even(draft.Skills),j)).ThenByDescending(j=>parts[j]).FirstOrDefault(-1);
            int Poor(int except)=>Enumerable.Range(0,5).Where(j=>j!=except).OrderByDescending(j=>Recipes.Share(Recipes.Even(draft.Skills),j)-parts[j]).First();
            Button("−",midX+374,y+2,40,34,()=>Move_(id,Poor(id)),false,parts[k]>0);
            for(int d=0;d<10;d++)Box(midX+424+d*15,y+12,11,14,d<parts[k]?Streams[k]:edge,d<parts[k]?Streams[k]:edge,3);
            Put(bold,parts[k].ToString(),midX+584,y+24,16,ink);
            Button("+",midX+midW-46,y+2,40,34,()=>Move_(Rich(id),id),false,parts[k]<10&&(k!=Recipes.Made||parts[k]<5));
        }
        int line=Top+474;
        foreach(int s in ids.Take(4)){
            double fit=Recipes.Fit(draft.Skills,mix,s);int hungry=Recipes.Hunger(draft.Skills,mix,s);
            Fit($"{Niches.Skills[s]}: {(fit>.95?"данные подобраны отлично":fit>.85?"данных достаточно":fit>.7?"данных маловато":"почти нечему учиться")}"+(hungry>=0&&fit<=.85?$", добавьте «{Recipes.Sources[hungry]}»":""),midX,line,midW-240,15,fit>.85?cyan:gold);line+=25;
        }
        if(r.Mix!=0)Button("Поровну для умений",midX+midW-216,Top+462,210,38,()=>draft=draft with{Recipe=r with{Mix=Recipes.Even(draft.Skills,parts[5])}});
    }
    void Schooling(Recipe r){
        Head("Сколько учить?","Дольше значит сильнее, но дороже.",Top+112);Choices(Recipes.Length,r.Length,Top+124,i=>draft with{Recipe=r with{Length=i}});
        Head("Сжатие готовой модели","Меньше памяти, дешевле ответы.",Top+266);Choices(Recipes.Press,r.Press,Top+278,i=>draft with{Recipe=r with{Press=i}});
        double own=w.OwnShare(w.Me);Put(bold,"Свои серверы",midX,Top+422,17,ink);
        Para(own>0?$"Ваши серверы берут на себя {Math.Round(own*100)}\u00a0% цены обучения. Чем мощнее оборудование, тем больше доля, максимум 25 %.":"Своих серверов нет, всё обучение идёт на арендованных. Свой сервер снизил бы цену.",midX,Top+448,midW,15,dim);
        Button("Купить оборудование",midX,Top+490,220,40,()=>{Go(6);rack=true;});
    }
    void Finishing(Recipe r){
        int slots=w.PolishSlots(w.Me),used=Recipes.Count(r.Polish),half=(midW-10)/2;
        Head("Чему доучить готовую модель?",$"Занято мест: {used} из {slots}.",Top+112);
        for(int i=0;i<Recipes.Polish.Length;i++){
            int bit=1<<i,x=midX+i%2*(half+10),y=Top+126+i/2*98;var v=Recipes.Polish[i];bool open=w.Me.Lab.Knows(v.Topic),on=(r.Polish&bit)!=0;var box=new Rect2(x,y,half,88);
            Card(x,y,half,88,v.Name,on,open);var flip=draft with{Recipe=r with{Polish=r.Polish^bit}};
            if(!open){Para("Нужно: "+Topics.All[v.Topic].Name,x+14,y+52,half-26,14,gold);Link(box,"Изучить: "+Topics.All[v.Topic].Name,()=>OpenTopic(v.Topic));}
            else{
                Para(on?"Если убрать: "+Change(flip):Change(flip),x+14,y+52,half-26,14,dim);
                Link(box,v.Name,()=>{if(on||used<slots)draft=flip;else note="Все места заняты. Сначала уберите другую доводку.";});
            }
            Tip(x,y,half,88,v.Gives);
        }
        Para("Второе место даёт «Обучение на инструкциях», третье «Правила поведения».",midX,Top+High-28,midW,14,dim);
    }
    void Pairs(){
        int known=w.Me.Lab.Combos,half=(midW-10)/2;Head($"Найдено {Recipes.Count(known)} из {Recipes.Combos.Length}","Угадаете рецепт, и модель выйдет сильнее прогноза.",Top+112);
        for(int i=0;i<Recipes.Combos.Length;i++){
            var c=Recipes.Combos[i];bool open=(known>>i&1)!=0;int x=midX+i%2*(half+10),y=Top+126+i/2*108;bool now=c.Fits(draft,draft.Recipe);
            Box(x,y,half,98,open?new Color("dfeadd"):panel,now&&open?copper:edge,12,now&&open?2:1);
            Put(bold,Cut(bold,(open?"":"? ")+c.Name,half-26,16),x+14,y+27,16,ink);Para(open?c.Exact+".":c.Riddle,x+14,y+50,half-24,14,dim);
        }
    }
}
