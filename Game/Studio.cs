using Godot;
using Singularity.Next;
using Talent=Singularity.Next.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// The frame of a campaign without orders. It lives beside the older campaign until the rules of 3.0 are complete.
public partial class Main {
    const string StudioPath="user://studio-v2.json";
    World g;
    int hall,shelf,nicheAt,modelAt,machineAt,placeAt,rivalAt,batchCount=1,rentAt,leaseAt=20,shareAt=10;
    double day,askPrice;
    bool Studying=>g!=null;
    Studio Us=>g.Me;
    static string Usd(double v)=>Dates.Short(v)+"\u00a0$";
    // A price of one client: cents matter only while it is small.
    static string Tag(double v)=>(v>=100?Math.Round(v).ToString("#,0",Ru):v.ToString("0.##",Ru))+"\u00a0$";
    static string Petas(double v)=>Dates.Short(v)+" ПФ";
    static string Months(double v)=>double.IsInfinity(v)||v>99?"больше 99 месяцев":v<1?"меньше месяца":Count((int)Math.Ceiling(v-1e-9),"месяц","месяца","месяцев");
    // "через два месяца", "меньше чем через месяц".
    static string Wait(double v)=>v<1?"меньше чем через месяц":"через "+Months(v);
    static readonly string[] InMonth={"январе","феврале","марте","апреле","мае","июне","июле","августе","сентябре","октябре","ноябре","декабре"};
    static string From(int month)=>MonthNames[month%12]+" "+Dates.Year(month);
    static string In(int month)=>InMonth[month%12]+" "+Dates.Year(month);
    static string Params(double billions)=>Dates.Short(billions*1e9);

    static readonly (string Name,string About,int Icon,string[] Tabs)[] Halls={
        ("Главная","Студия с одного взгляда",0,["Обзор"]),
        ("Рынок","Кому продавать модели",1,["Тексты и код","Картинки и речь","На устройствах"]),
        ("Модели","Обучение и готовые модели",3,["Мои модели","Быстрая модель","Конструктор","Инструменты","Открытые модели"]),
        ("Мощность","Один общий пул для всего",5,["Пул","Серверы","Облако","Места"]),
        ("Финансы","Деньги студии",6,["Доходы и расходы","Инвесторы"]),
        ("Статистика","Все студии и числа",8,["Рейтинг","Студии","Все модели","Кто где продаёт","Кто что изучил","Хроника"]),
        ("Наука","Исследования и открытия",4,["Исследования","Лаборатория","Открытия мира"])};
    // The rail shows the halls in this order.
    static readonly int[] Rail={0,1,2,6,3,4,5};

    void BeginStudio(World world){g=world;hall=shelf=nicheAt=modelAt=machineAt=placeAt=rivalAt=rentAt=scroll=0;day=0;pace=0;askPrice=0;batchCount=1;branch=0;study=null;studyOf=-1;kin=0;confirm="";slide=null;menu=reset=guide=false;note="";ResetPlan();}
    bool LoadStudio(){
        foreach(string path in new[]{StudioPath,StudioPath+".bak"})if(FileAccess.FileExists(path))try{BeginStudio(World.Decode(FileAccess.GetFileAsString(path)));return true;}catch(Exception){note="Ошибка сохранения. Проверена резервная копия.";}
        return false;
    }
    void SaveStudio(){
        if(preview)return;
        using(var file=FileAccess.Open(StudioPath+".tmp",FileAccess.ModeFlags.Write)){
            if(file==null){note="Не удалось записать сохранение";return;}
            file.StoreString(g.Encode());file.Flush();if(file.GetError()!=Error.Ok){note="Ошибка записи";return;}
        }
        using var dir=DirAccess.Open("user://");
        if(FileAccess.FileExists(StudioPath))dir.Copy(StudioPath,StudioPath+".bak");
        if(dir.Rename(StudioPath+".tmp",StudioPath)!=Error.Ok)note="Ошибка замены сохранения";
    }
    void OpenHall(int id,int tab=0){
        hall=id;shelf=tab;scroll=0;kin=0;confirm="";
        if(id==1&&GroupOf(nicheAt)!=tab){nicheAt=Enumerable.Range(0,Market.Niches.Length).First(i=>GroupOf(i)==tab);askPrice=0;}
    }
    void ShowNiche(int id){nicheAt=id;askPrice=0;OpenHall(1,GroupOf(id));}
    // Shelves of the market: words, senses and devices.
    static int GroupOf(int niche)=>Measures.Shelf(niche);

    // Time runs by days on the screen, the rules count whole months.
    void RunStudio(float delta){
        if(pace==0||g.Over)return;
        day+=delta*(pace>360?32:4);if(day>=30)StepStudio();
    }
    void StepStudio(){
        int from=g.Notes.Count;day=0;confirm="";g.Step();
        var fresh=g.Notes.Skip(from).Where(n=>!n.Quiet&&(n.Studio==""||n.Studio==Us.Name)).ToArray();
        if(g.Over||fresh.Length>0||g.Forecast(Us)<0)pace=0;
        Signal(Us.Closed?"bad":fresh.Any(n=>n.Studio==Us.Name)?"good":"month");
        if(fresh.Length>0)note=fresh[^1].Text;else if(g.Notes.Skip(from).LastOrDefault(n=>n.Studio==Us.Name) is {} quiet)note=quiet.Text;
        SaveStudio();
    }
    bool StudioKey(InputEventKey key){
        if(!key.Pressed||key.Echo)return false;
        if(key.Keycode==Key.Escape){if(settings){settings=false;KeepSettings();}else if(menu)menu=false;else if(confirm!="")confirm="";else OpenHall(0);return true;}
        if(settings||menu)return true;
        if(key.Keycode==Key.Space&&!g.Over)pace=pace==0?360:0;
        else if(key.PhysicalKeycode==Key.M&&!g.Over)StepStudio();
        else if(key.Keycode>=Key.Key1&&key.Keycode<Key.Key1+Halls.Length)OpenHall(Rail[(int)(key.Keycode-Key.Key1)]);
        else if(key.Keycode is Key.Left or Key.Right&&Halls[hall].Tabs.Length>1)OpenHall(hall,(shelf+(key.Keycode==Key.Right?1:Halls[hall].Tabs.Length-1))%Halls[hall].Tabs.Length);
        return true;
    }

    void DrawStudio(){
        overlay=false;nights.Clear();footed=false;Place(Vector2.Zero);
        DrawRect(new Rect2(-192,0,1472,768),paper);DrawRect(new Rect2(-192,0,1472,101),bar);
        DrawRect(new Rect2(-192,57,1472,1),edge);DrawRect(new Rect2(-192,100,1472,1),edge);
        var h=Halls[hall];Icon(h.Icon,-163,29,1.15f,copper,2);Put(bold,h.Name,-134,25,18,ink);Put(sans,h.About,-134,45,14,dim);
        int x=1262;
        void Top(string text,int width,Action act,bool on=false,bool enabled=true){x-=width;Button(text,x,8,width,42,act,on,enabled);x-=10;}
        void Chip(string text,Font face,Color color){int width=(int)Len(face,text,16)+32;x-=width;Box(x,8,width,42,panel,edge,12);Put(face,text,x+16,35,16,color);x-=10;}
        Top("Меню",78,()=>{menu=true;pace=0;});Top("Месяц  ›",108,StepStudio,false,!g.Over);
        bool running=pace>0;Top(running?"Пауза":"Пуск",86,()=>pace=running?0:360,running,!g.Over);
        if(running)Top(pace>360?"Быстро":"Обычно",92,()=>pace=pace>360?360:2880);
        Chip(Dates.Name(g.Month)+(running?", "+(1+(int)day):""),bold,ink);
        long soon=g.Forecast(Us);int right=x;Chip(Usd(Us.Cash),mono,Us.Cash<0||soon<0?gold:cyan);
        Tip(x,8,right-x,42,"Через месяц останется примерно "+Usd(soon)+".");
        int total=h.Tabs.Sum(l=>(int)Len(bold,l,16)+48);x=536-total/2;
        for(int i=0;i<h.Tabs.Length;i++){
            int k=i,width=(int)Len(bold,h.Tabs[i],16)+48;var box=new Rect2(x,58,width,42);var face=i==shelf?bold:sans;
            Put(face,h.Tabs[i],x+(width-Len(face,h.Tabs[i],16))/2,85,16,i==shelf||box.HasPoint(mouse)?ink:dim);
            if(i==shelf)DrawRect(new Rect2(x,97,width,4),copper);
            Link(box,h.Tabs[i],()=>OpenHall(hall,k));x+=width;
        }
        Box(-174,112,92,585,panel,edge,16);
        for(int i=0;i<Rail.Length;i++){
            int k=Rail[i],y=118+i*82;var box=new Rect2(-168,y,80,76);bool on=k==hall,hover=box.HasPoint(mouse);
            if(on||hover)Box(-168,y,80,76,on?copper:over,on?copper:over,13);
            Icon(Halls[k].Icon,-128,y+29,1.1f,on?white:dim,1.7f);Put(sans,Halls[k].Name,-128-Len(sans,Halls[k].Name,13)/2,y+63,13,on?white:ink);
            if(!on&&Alarm(k)){DrawCircle(new(-109,y+15),6,panel,true,-1,true);DrawCircle(new(-109,y+15),4.6f,gold,true,-1,true);}
            Link(box,Halls[k].Name,()=>OpenHall(k));if(hover)hint=$"{Halls[k].About}. Клавиша {i+1}.";
        }
        DrawRect(new Rect2(-192,706,1472,62),bar);DrawRect(new Rect2(-192,706,1472,1),edge);
        ((Action)((hall,shelf) switch{(0,_)=>StudioHome,(1,_)=>StudioMarket,(2,0)=>StudioModels,(2,1)=>StudioQuick,(2,2)=>StudioMaker,(2,3)=>StudioTools,(2,_)=>StudioOpen,(3,0)=>StudioPool,(3,1)=>StudioShop,(3,2)=>StudioCloud,(3,_)=>StudioPlaces,(4,0)=>StudioBooks,(4,_)=>StudioInvestors,(5,0)=>StudioRating,(5,1)=>StudioCard,(5,2)=>StudioCatalog,(5,3)=>StudioShares,(5,4)=>StudioStudies,(6,0)=>StudioScience,(6,1)=>StudioLab,(6,_)=>StudioPapers,_=>StudioNews}))();
        if(!footed)Foot(Status(),Us.Cash>=0&&soon>=0);
        if(settings)SettingsBox();else if(menu)StudioMenu();else if(hint!="")Bubble(hint);
        Input.SetDefaultCursorShape(hit.Any(z=>z.box.HasPoint(mouse))?Input.CursorShape.PointingHand:Input.CursorShape.Arrow);
    }
    // An explanation next to the pointer.
    void Bubble(string text){
        overlay=true;int width=Math.Min(330,(int)Len(sans,text,14)+32),lines=1;string line="";
        foreach(var word in text.Split(' ')){string longer=line==""?word:line+" "+word;if(line!=""&&Wide(longer,14)>width-30){lines++;line=word;}else line=longer;}
        float x=Math.Clamp(mouse.X+16,-180,1268-width),y=mouse.Y+22+lines*21+18>764?mouse.Y-lines*21-30:mouse.Y+22;
        Box(x,y,width,lines*21+17,night,night,10);Para(text,(int)x+15,(int)y+22,width-30,14,white);overlay=false;
    }
    void StudioMenu(){
        overlay=true;hit.Clear();named.Clear();hint="";
        DrawRect(new Rect2(-192,0,1472,768),veil);Panel(364,186,344,354);
        T("Меню",392,232,26,ink);int y=252;
        void Row(string text,Action act,bool on=false){Button(text,392,y,288,46,()=>{menu=false;act();},on);y+=56;}
        Row("Продолжить",()=>{},true);Row("Настройки",()=>settings=true);
        Row("Новая партия 3.0",()=>{if(confirm!="studio"){confirm="studio";menu=true;note="Нажмите ещё раз: текущая партия 3.0 будет заменена.";return;}BeginStudio(World.Create(g.Seed+1,Us.Name));SaveStudio();});
        Row("Вернуться в версию 2",()=>{SaveStudio();g=null;Go(7);Save();});
        Row("Сохранить и выйти",()=>{SaveStudio();KeepSettings();GetTree().Quit();});
    }
    string Status()=>g.Over?Us.Closed?"Студия закрыта. Начните новую партию в меню.":"2030 год закончился. Партия завершена."
        :Us.Project is {} p?$"Учится «{p.Name}»: {p.Done/p.Need:P0}, осталось {Months((p.Need-p.Done)/Math.Max(1e-9,Us.PF()*Us.Train))}.":"Сейчас ни одна модель не учится.";
    // One step that costs money asks to be pressed twice.
    (string,Action,bool) Firm(string code,string text,Func<bool> act,string block)=>(confirm==code?"Подтвердить: "+text:text,()=>{
        if(confirm!=code){confirm=code;note="Нажмите ещё раз, чтобы подтвердить.";return;}
        confirm="";note=act()?"Готово.":"Сейчас это невозможно.";},block==""&&!g.Over);
    double Queue()=>Us.Busy/Math.Max(1e-9,Us.PF()*Us.Serve);
    int FreeNiche()=>Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Dawn(i)<=g.Month&&Us.Offers.All(o=>o.Niche!=i)&&
        Us.Models.Any(m=>g.Worth(i,m,Us.Trust)>.12*Market.Niches[i].Budget)).DefaultIfEmpty(-1).First();
    bool Alarm(int id)=>!g.Over&&id switch{1=>FreeNiche()>=0,2=>Us.Project==null,3=>Queue()>1,4=>g.Forecast(Us)<0,6=>!Us.Helper&&Us.Queue.Count==0&&Us.Trials()>0&&NextStudy()!=null,_=>false};

    async void StudioTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        await Press("Меню");await Press("Проба версии 3.0");Expect(Studying&&g.Studios.Count>1,"new rules open from the menu");
        await Press("Модели");await Press("Быстрая модель");await Press("Подсказки при наборе");await Sees("");Expect(aim==1&&plan.Share(Knobs.Books)>.4,"the engineer reads books for a keyboard");
        await Press("Открыть в конструкторе");Expect(shelf==2,"the maker opens");
        await Press("Устройство");await Press("Глубина");int deep=plan.Set[Knobs.Depth];await PressLast("›");Expect(plan.Set[Knobs.Depth]==deep+1,"one step deeper");
        await Press("Закрепить");Expect(held[Knobs.Depth],"a lock");await Press("Запомнить вариант");Expect(versions.Count==1,"a version");
        await Press("Глубина → 6 слоёв");Expect(plan.Set[Knobs.Depth]==0,"a click on the curve");await Press("Вариант Б");Expect(plan.Set[Knobs.Depth]==deep+1,"back to the version");
        await Press("Цена ответа");Expect(Gauge()==Price,"another figure");await Press("Обучение");await Press("Способ обучения");await Press("Adam");Expect(plan.Set[Knobs.Optimizer]==0,"a technology");
        await Press("Темп");await Press("Пробный запуск");Expect(Us.Trial.Count==1,"a trial");
        await Press("Доводка");await Press("Размышления");await Press("Чувства");await Press("Выпуск");await Press("Тексты");
        await Press("Подобрать за меня");Expect(plan.Set[Knobs.Depth]==deep+1&&plan.Set[Knobs.Optimizer]==1,"the engineer respects the lock");
        await Press("Начать обучение");Expect(Us.Project!=null,"training");
        await Press("Быстрая модель");await Press("Мягче");Expect(Us.Rescue==1,"what to do after a setback");
        for(int i=0;i<12&&Us.Project!=null;i++)await Press("Месяц  ›");Expect(Us.Models.Count==1&&Us.Known[Knobs.Pace]>.3,"a model and a trial are ready");
        await Press("Мои модели");await Press("Открыть в конструкторе");Expect(plan.Same(Us.Models[0].Design),"a model becomes a plan");
        await Press("Мои модели");await Press("Сделать потомка");await Press("Сменить форму");await Press("Дообучить");await Press("Дообучить: Общение");Expect(kin==1&&lesson==Talent.Talk,"lessons of talk");await Press("Начать");Expect(Us.Project?.Kind==Origin.Tuned&&kin==0,"extra lessons");
        await Press("Месяц  ›");Expect(Us.Models.Count==2&&Us.Models[1].Scores[Talent.Talk]>Us.Models[0].Scores[Talent.Talk],"a descendant talks better");
        await Press("Наука");await Press("Выпуск");await Press("Обучение");Expect(branch==3,"a branch");var idea=Science.Studies.First(x=>!g.Published(x.Code)&&g.StudyBlock(Us,x)==""&&g.Studios.All(q=>!q.Has(x.Code)));await Press(Knobs.Groups[idea.Branch]);await Press(idea.Name);await Press("Изучать сейчас");Expect(Us.Queue[0]==idea.Code,"the lab has work");
        await Press("Лаборатория");await Slide(.5f);Expect(Math.Abs(Us.Trials()-.3)<.03,"share of the lab "+Us.Trials());await Press("Вы сами");Expect(!Us.Helper,"own choice of studies");await Press("Скрывать");Expect(Us.Hide,"discoveries are kept");await Press("Публиковать");Us.Reached[idea.Code]=.9999;await Press("Месяц  ›");
        Expect(g.Papers[idea.Code].Studio==Us.Name&&Us.Fame==1,"a publication without a question");await Press("Открытия мира");await Press("Ваша студия");await Press(idea.Name);Expect(study==idea.Code&&shelf==0,"from a publication to the tree");
        await Press("Рынок");await Press("Подсказки при наборе");await Slide(.4f);await Press("Начать продавать");Expect(Us.Offers.Count==1,"an offer");
        await Press("Месяц  ›");await Press("Месяц  ›");Expect(Us.Pages[^1].Income>0,"clients pay");
        await Press("Мощность");await Slide(.5f);await Slide(.4f,1);Expect(Math.Abs(Us.Train-.5)<.03&&Math.Abs(Us.Serve-.4)<.03,"the pool is divided "+Us.Train+" "+Us.Serve);
        await Press("Серверы");await Press("DGX-1");await Press("Купить");await Press("Подтвердить");Expect(Us.Coming.Count==1,"a server is ordered");
        await Press("Облако");await Slide(.6f);Expect(Us.Rented>0,"rent "+Us.Rented);await Slide(0);Expect(Us.Rented==0,"no rent");
        await Press("Финансы");await Press("Инвесторы");await Press("Продать");await Press("Подтвердить");Expect(Us.Rounds==1,"investors");
        await Press("Мощность");await Press("Места");await Press("Серверный зал");await Press("Построить");await Press("Подтвердить");Expect(Us.Building.Count==1,"building");
        await Press("Статистика");foreach(string group in Measures.All.Where(g.Shown).Select(m=>m.Group).Distinct()){await PressLast(group);Expect(Measures.Find(statCode).Group==group,group);}
        await Press("Студии");await Press("Google");Expect(rivalAt==g.Studios.FindIndex(s=>s.Name=="Google"),"card of a rival");
        await Press("График: Весь пул");Expect(shelf==0&&statCode=="pf"&&litFirm==rivalAt,"from a figure to its chart");await Press("Все модели");await Press("Чувства");await Press("Сортировка: Картинки");Expect(sortBy=="test"+Talent.Sight,"sorted by a test");await Press("Обзор");
        await Press("Модель: "+Us.Models[0].Name);await Press("Сравнить с другой");await Press("Модель: "+g.Studios[1].Models[^1].Name);Expect(pinnedKey==Us.Models[0]&&chosenKey==g.Studios[1].Models[^1],"two models side by side");await Press("Убрать сравнение");
        await Press("Кто где продаёт");await Press("Подсказки при наборе");Expect(hall==1&&nicheAt==1,"from the table to the niche");await Press("Статистика");await Press("Кто где продаёт");
        int month=g.Month;g.Month=60;await Press("Картинки и речь");Expect(shareGroup==1,"another group of niches");await Press("Каталоги магазинов");Expect(hall==1&&shelf==1,"its niche");g.Month=month;await Press("Статистика");await Press("Кто что изучил");await Press("Обучение");await Press("Работа: Числа BF16");Expect(branch==3&&study=="bf16","a row of the studies");await Press("Открыть в «Науке»");Expect(hall==ScienceHall&&study=="bf16","from the table to the tree");await Press("Статистика");await Press("Хроника");await Press("Рынок и техника");Expect(newsOf==-2,"news of the market");await Press("Главная");
        preview=false;SaveStudio();preview=true;string kept=g.Encode();Expect(LoadStudio()&&g.Encode()==kept,"save and load");
        // Tools and open models, in a later year.
        StudioPreview(["month75"]);await Press("Рынок");await Press("Чат-помощник");await Press("Инструменты модели");var chat=Us.Offers.Find(o=>o.Niche==nicheAt);
        Expect(kit.Contains("recall")&&!kitHand,"the engineer has chosen tools");await Press("Инструмент: Память о собеседнике");Expect(!kit.Contains("recall")&&kitHand,"a tool is off");await Press("Сохранить предложение");Expect(!chat.Kit.Contains("recall")&&chat.Hand,"the choice is kept");
        await Press("Подобрать инструменты");await Press("Сохранить предложение");Expect(chat.Kit.Contains("recall")&&!chat.Hand,"back to the engineer");
        await Press("Модели");await Press("Инструменты");await Press("Память о собеседнике");Expect(Tools.All[toolAt].Code=="recall","card of a tool");await Press("Чат-помощник");Expect(hall==1&&bench,"from a tool to its niche");
        await Press("Модели");await Press("Открытые модели");await Press("Qwen3");int had=Us.Models.Count;await Press("Взять за основу");Expect(Us.Models.Count==had+1&&Us.Models[^1].Owner=="Alibaba","a base");
        var mine=Us.Models[had-1];await Press(mine.Name);await Press("Открыть миру");await Press("С условиями");await Press("Открыть модель");await Press("Подтвердить");Expect(mine.Open==Licence.Terms&&kin==0,"an open model");
        await Press("Месяц  ›");Expect(mine.Fans>0,"developers");
        await Press("Меню");await Press("Вернуться в версию 2");Expect(!Studying,"back to version 2");
        GD.Print("Model, niche, pool, servers, cloud, investors, building and save: "+ok);GetTree().Quit(ok?0:1);
    }
    // Screens for a look at a later year, played by the same careful player as in the tests.
    void StudioPreview(string[] args){
        BeginStudio(World.Create(73));
        int until=args.Where(a=>a.StartsWith("month")).Select(a=>int.Parse(a[5..])).DefaultIfEmpty(0).First();
        while(g.Month<until&&!g.Over){
            if(Us.Cash<10*g.Payroll(Us)||g.Month-Us.LastRound>=14)g.Raise(Us,.12);
            Bot.Learn(g,Us,Enumerable.Repeat(1.0,Talent.Count).ToArray(),3);Bot.Trade(g,Us,1);Bot.Grow(g,Us,.65);g.Step();
        }
        foreach(var a in args){if(a.StartsWith("hall"))OpenHall(a[4]-'0',a.Length>5?a[5]-'0':0);}
        if(args.Contains("free"))Us.Project=null;if(args.Contains("menu"))menu=true;if(args.Contains("pair")){pinnedKey=Us.Models[^1];chosenKey=g.Studios[1].Models[^1];}foreach(var a in args)if(a.StartsWith("view"))traitView=new[]{"Обзор","Устройство","Умения","Тексты","Чувства","Работа","Рынок"}[a[4]-'0'];
        nicheAt=hall==1?Us.Offers.Select(o=>o.Niche).Where(i=>GroupOf(i)==shelf).DefaultIfEmpty(Enumerable.Range(0,Market.Niches.Length).First(i=>GroupOf(i)==shelf)).Last():0;PreviewPlan(args);modelAt=Math.Max(0,Us.Models.Count-1);machineAt=Power.Newest(g.Month);
        foreach(var a in args){if(a.StartsWith("branch")){branch=a[6]-'0';study=OfBranch(branch)[int.Parse(a[7..])].Code;}if(a.StartsWith("kin"))PlanKin(a[3]-'0',Us.Models[modelAt]);}
        if(args.Contains("secret")){Us.Learn("shape");Us.Secrets.Add("shape");}
        if(args.Contains("train")&&Us.Project==null){g.Start(Us,Us.Models[^1].Design,"Проба");Us.Project.Done=Us.Project.Need*.6;}bench=args.Contains("bench");foreach(var a in args){if(a.StartsWith("tool"))toolAt=int.Parse(a[4..]);if(a.StartsWith("niche")){ShowNiche(int.Parse(a[5..]));}if(a.StartsWith("open"))openAt=int.Parse(a[4..]);}if(args.Contains("tutor")){group=3;tutor=true;}
    }
}
