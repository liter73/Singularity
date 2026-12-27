using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Collections.Generic;

// The frame of the campaign: the home screen, the rail on the left, a window for every hall, time and saves.
public partial class Main {
    int hall,shelf,nicheAt,modelAt,rivalAt,batchCount=1,leaseAt=20,shareAt=10;
    double day;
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

    // Every hall but the home screen opens in a window of its own. The steps of a release are its tabs.
    const int ReleaseHall=7,StatsHall=5,RaceTab=2,FirmTab=3,CatalogTab=4,NewsTab=7; // tabs of the statistics that other screens lead to
    static readonly (string Name,string About,int Icon,string[] Tabs)[] Halls={
        ("Главная","Студия с одного взгляда",0,["Обзор"]),
        ("Рынок","Кто и что продаёт в каждой нише",1,["Тексты и код","Картинки и речь","На устройствах"]),
        ("Модели","Поколения, готовые модели и работа обеих команд",3,["Мои модели","Поколения","Что учится","Инструменты","Открытые модели"]),
        ("Мощность","Датацентры, биржа и общий пул",5,["Карта","Автоматизация","Пул","Биржа"]),
        ("Финансы","Деньги и люди студии",6,["Доходы и расходы","Сотрудники","Инвесторы"]),
        ("Статистика","Все студии, модели и числа",8,["Рейтинг","Сила моделей","Гонка поколений","Студии","Все модели","Кто где продаёт","Кто что изучил","Хроника"]),
        ("Наука","Исследования и открытия",4,["Исследования","Лаборатория","Открытия мира"]),
        ("Релиз","Новая модель: от архитектуры до запуска",2,["Архитектура","Данные","Обучение","Доводка","Линейка","Продажа","Запуск"]),
        ("Игроки","Сделки, действия и разговор с остальными",7,["Игроки","Сделки","Действия","Разговор","Правила"])};
    // The rail shows the halls in this order. The last one is only for a match.
    static readonly int[] campaignRail={0,ReleaseHall,2,1,6,3,4,StatsHall},matchRail=[..campaignRail,PartyHall];
    int[] Rail=>Online?matchRail:campaignRail;

    void BeginStudio(World world){g=world;ownSeat=g.Seat;typing=settled="";hall=shelf=nicheAt=modelAt=rivalAt=scroll=0;day=0;pace=0;skip=false;batchCount=1;launching=null;windows.Clear();pins.Clear();branch=0;study=null;studyOf=-1;kin=0;confirm="";slide=null;menu=guide=opening=false;askDone=null;note="";statCode="share";litFirm=-1;newsOf=-1;shareGroup=0;modelView=examAt=mindAt=genView=0;genAt=raceAt="";buyers=-1;byMonths=false;releaseFamily="";shownSide=false;layer=siteAt=job=0;plot=1;pipe=0;megaAt=30;land=Us.Sites[0].State;chosenKey=pinnedKey=null;ResetPlan();}
    bool LoadStudio(){
        foreach(string path in new[]{StudioPath,StudioPath+".bak"})if(FileAccess.FileExists(path))try{BeginStudio(World.Decode(FileAccess.GetFileAsString(path)));return true;}catch(Exception){note="Ошибка сохранения. Проверена резервная копия.";}
        return false;
    }
    void SaveStudio(){
        if(preview||g==null||opening||Online)return; // a match keeps its copies by itself
        using(var file=FileAccess.Open(StudioPath+".tmp",FileAccess.ModeFlags.Write)){
            if(file==null){note="Не удалось записать сохранение";return;}
            file.StoreString(g.Encode());file.Flush();if(file.GetError()!=Error.Ok){note="Ошибка записи";return;}
        }
        using var dir=DirAccess.Open("user://");
        if(FileAccess.FileExists(StudioPath))dir.Copy(StudioPath,StudioPath+".bak");
        if(dir.Rename(StudioPath+".tmp",StudioPath)!=Error.Ok)note="Ошибка замены сохранения";
    }
    void OpenHall(int id,int tab=0){
        if(id==ReleaseHall&&!aimed&&stepMax==0){aim=BestAim();gauge=-1;if(mentor==null)FreshPlan();}hall=id;shelf=id==ReleaseHall?Math.Min(tab,Reached()):tab;scroll=0;kin=0;confirm="";
        typing="";settled="";
        if(id==1&&GroupOf(nicheAt)!=tab)nicheAt=Enumerable.Range(0,Market.Niches.Length).First(i=>GroupOf(i)==tab);
    }
    // The market opens on the shelf where this studio sells.
    void GoHall(int id)=>OpenHall(id,id==1&&Gadgets?2:0);
    void ShowNiche(int id){nicheAt=id;OpenHall(1,GroupOf(id));}
    void ShowModel(int id,int page=0){modelAt=id;OpenHall(2);kin=page;}
    // Shelves of the market: words, senses and devices.
    static int GroupOf(int niche)=>Measures.Shelf(niche);

    // Time runs by days on the screen, the rules count whole months. Gear is the chosen speed, pace is nothing while the time stands.
    int gear=1;
    bool halts=true; // news stop the time
    // Which news do it. Servers arrive every month in a large studio, so they do not by default.
    static readonly (string Name,Topic About,string Say)[] Stops=[("Модель",Topic.Model,"Модель доучилась и ждёт выпуска."),("Ниша",Topic.Niche,"На рынке открылась новая ниша."),("Наука",Topic.Science,"Исследователи всё закончили и ждут новой работы."),
        ("Деньги",Topic.Money,"Денег осталось на полгода или студия в долгу."),("Серверы",Topic.Servers,"Закончилась стройка или вышло новое поколение серверов.")];
    readonly bool[] stops=[true,true,true,true,false];
    bool Halts(Note n)=>Array.FindIndex(Stops,s=>s.About==n.About) is >=0 and var i&&stops[i]&&(n.About!=Topic.Science||!Us.Helper&&Us.Queue.Count==0&&Us.Trial.Count==0);
    void Run(bool on)=>pace=on&&!g.Over?gear:0;
    void Shift(int speed){gear=Math.Clamp(speed,1,5);Run(true);}
    void RunStudio(float delta){
        if(g.Over||launching!=null){skip=false;return;}
        if(skip){day+=delta*30;if(day>=30){skip=false;StepStudio();}return;}
        if(pace==0)return;
        day+=delta*pace*30/MonthSeconds;if(day>=30)StepStudio();
    }
    // Forty seconds for a month: 144 months and the pauses between them make a campaign of an hour and a half to two hours.
    const double MonthSeconds=40;
    bool skip; // the rest of the month runs at once
    void NextMonth(){if(g.Over)return;if(preview)StepStudio();else skip=true;}
    void StepStudio(){
        int from=g.Notes.Count,had=Us.Models.Count;day=0;confirm="";g.Step();
        var fresh=g.Notes.Skip(from).Where(n=>!n.Quiet&&(n.Studio==""||n.Studio==Us.Name)).ToArray();
        if(g.Over||halts&&fresh.Any(Halts))pace=0;
        Signal(Heard(fresh));
        if(fresh.Length>0)note=fresh[^1].Text;else if(g.Notes.Skip(from).LastOrDefault(n=>n.Studio==Us.Name) is {} quiet)note=quiet.Text;
        if(g.Over){OpenHall(0);KeepPast();}else if(halts&&stops[0]&&Us.Models.Skip(had).LastOrDefault(m=>m.Fresh&&!World.Waits(Us,m)) is {} ready)Present(ready);
        SaveStudio();
    }
    // One signal for a month: the most important of its news.
    string Heard(Note[] news){
        if(g.Over)return Us.Closed?"bad":"win";
        bool Mine(string start)=>news.Any(n=>n.Studio==Us.Name&&n.Text.StartsWith(start));
        return Mine("Обучение")?"bad":Mine("Первое в мире")?"record":Mine("Модель")?"ready":news.Any(n=>n.Studio==""&&n.Text.StartsWith("Открылась"))?"era":"month";
    }
    bool StudioKey(InputEventKey key){
        if(!key.Pressed||key.Echo)return false;
        if(Is(Act.Help,key)&&!settings&&!menu){guide=!guide;pace=0;return true;}
        if(key.Keycode==Key.Escape){if(settings){settings=false;KeepSettings();}else if(guide)guide=false;else if(menu)menu=false;else if(launching!=null)launching=null;else if(confirm!="")confirm="";else OpenHall(0);return true;}
        if(settings||menu||guide||launching!=null||shut!="")return true;
        if(Online&&Is(Act.Pause,key))party.Halt(party.Halted<0);
        else if(Online&&Is(Act.Month,key))SetReadyMatch(!MyReady);
        else if(Online&&Is(Act.Talk,key)){if(hall!=PartyHall||shelf!=3)OpenHall(PartyHall,3);Fill("Сообщение");}
        else if(Online&&(Is(Act.Faster,key)||Is(Act.Slower,key)))return true;
        else if(Is(Act.Pause,key))Run(pace==0);
        else if(Is(Act.Faster,key)&&!g.Over)Shift(gear+1);
        else if(Is(Act.Slower,key)&&!g.Over)Shift(gear-1);
        else if(Is(Act.Month,key))NextMonth();
        else if(key.Keycode>=Key.Key1&&key.Keycode<Key.Key1+Rail.Length)GoHall(Rail[(int)(key.Keycode-Key.Key1)]);
        else if(key.Keycode is Key.Left or Key.Right&&Halls[hall].Tabs.Length>1){int count=hall==ReleaseHall?Reached()+1:Halls[hall].Tabs.Length;OpenHall(hall,(shelf+(key.Keycode==Key.Right?1:count-1))%count);}
        return true;
    }

    // The whole picture. The start of the axes lies inside it, so that older screens keep their numbers.
    static readonly Rect2 Canvas=new(-256,-34,1600,836);
    static readonly Rect2 Frame=new(-84,30,1364,748); // a window before it is moved
    readonly Dictionary<int,Vector2> windows=new();
    void Veil()=>DrawRect(Canvas,veil);
    void DrawStudio(){
        DrawRect(Canvas,paper);
        Stage(new(11,4));footed=false;DrawHeader();if(g.Over)StudioFinale();else StudioHome();if(!footed)Foot(Status(),!Poor());Place(Vector2.Zero);
        if(hall!=0){hit.Clear();named.Clear();nights.Clear();hint="";DrawRect(Canvas,new Color(veil,.34f));}
        DrawTop();DrawRail();
        if(hall!=0)DrawWindow();
        DrawPins();
    }
    // Money, the date and the speed of time stay at hand whatever window is open.
    void DrawTop(){
        const int y=-34,h=54;DrawRect(new Rect2(-256,y,1600,h),bar);R(-256,y+h,1600,1,edge);
        Put(bold,"Singularity",-240,1,22,copper);
        int x=1332;
        void Top(string text,int width,Action act,bool on=false,bool enabled=true,int gap=10){x-=width;Button(text,x,y+8,width,38,act,on,enabled);x-=gap;}
        void Chip(string text,Font face,Color color,string tip){int width=(int)Len(face,text,16)+30;x-=width;Box(x,y+8,width,38,panel,edge,12);Put(face,text,x+15,y+33,16,color);if(tip!="")Tip(x,y+8,width,38,tip);x-=10;}
        Top("Меню",78,()=>{menu=true;pace=0;settled="";});
        if(Online)x=DrawMonth(x,y);
        else{
            Top("Месяц  ›",100,NextMonth,false,!g.Over,18);
            for(int i=5;i>0;i--){int k=i;Top(i+"х",42,()=>Shift(k),gear==i,!g.Over,i==1?10:4);}
            bool running=pace>0;Top(running?"Пауза":"Пуск",88,()=>Run(!running),running,!g.Over);
            Chip(Dates.Name(g.Month)+", "+(1+(int)day),bold,ink,"Партия идёт до конца 2030 года.");
        }
        Chip(Usd(Us.Cash),mono,Poor()?gold:cyan,Purse()+" Через месяц останется примерно "+Usd(g.Forecast(Us))+".");
        var ready=Ready().ToArray();
        if(ready.Length>0&&!g.Over){string text="Выпустить «"+Cut(bold,ready[^1].Name,190,15)+"»";Top(text,(int)Len(bold,text,15)+34,()=>Present(ready[^1]),true);}
        else if(Us.Project is {} p){double part=p.Part();string text=$"{(p.Now is {} s?Project.Names[(int)s.Kind]:"Готовится")} «{Cut(sans,p.Name,130,15)}»: {Pct(part)}";int width=(int)Len(sans,text,15)+30;x-=width;var box=new Rect2(x,y+8,width,38);Box(x,y+8,width,38,panel,box.HasPoint(pointer)?copper:edge,12);
            Put(sans,text,x+15,y+29,15,ink);Box(x+15,y+36,width-30,4,track,track,2);Box(x+15,y+36,(float)Math.Max(4,(width-30)*part),4,copper,copper,2);Link(box,"Ход обучения",()=>OpenHall(2,2));x-=10;}
        if(Online)DrawWords(x);
    }
    void DrawRail(){
        const int x=-246,w=126;int step=Rail.Length>8?82:92;Box(x,30,w,step*Rail.Length+12,panel,edge,16);
        for(int i=0;i<Rail.Length;i++){
            int k=Rail[i],y=36+i*step;var box=new Rect2(x+6,y,w-12,step-6);bool on=k==hall,hover=box.HasPoint(pointer);
            if(on||hover)Box(x+6,y,w-12,step-6,on?copper:over,on?copper:over,13);
            int low=step>82?0:5;Icon(Halls[k].Icon,x+w/2f,y+34-low,1.25f,on?onAccent:k==ReleaseHall?copper:dim,1.8f);var face=k==ReleaseHall?bold:sans;Put(face,Halls[k].Name,x+(w-Len(face,Halls[k].Name,15))/2,y+73-low*2,15,on?onAccent:ink);
            if(!on&&Alarm(k)){DrawCircle(new(x+w-22,y+16),6,panel,true,-1,true);DrawCircle(new(x+w-22,y+16),4.6f,gold,true,-1,true);}
            Link(box,Halls[k].Name,()=>GoHall(k));if(hover)hint=$"{Halls[k].About}. Клавиша {i+1}.";
        }
    }
    StyleBoxFlat shade;
    void DrawWindow(){
        var h=Halls[hall];footed=false;Stage(windows.GetValueOrDefault(hall));
        shade??=new(){CornerDetail=10,ShadowSize=26,ShadowOffset=new(0,8)};shade.SetCornerRadiusAll(8);shade.BgColor=paper;shade.ShadowColor=new(0,0,0,.34f);DrawStyleBox(shade,Frame);
        int x=(int)Frame.Position.X,y=(int)Frame.Position.Y,w=(int)Frame.Size.X;
        Box(x,y,w,Frame.Size.Y,paper,mark,18,1);Box(x+1,y+1,w-2,44,bar,bar,17);DrawRect(new Rect2(x+1,y+24,w-2,50),bar);R(x+1,y+74,w-2,1,edge);
        Icon(h.Icon,x+30,y+23,.95f,copper,1.9f);Put(bold,h.Name,x+52,y+29,18,ink);float after=x+64+Len(bold,h.Name,18);Put(sans,h.About,after,y+29,14,dim);
        var grip=new Rect2(x+8,y+2,w-66,34);named.Add((Seen(grip),"Передвинуть окно"));
        hit.Add((grip,()=>{int id=hall;var from=mouse;var at=windows.GetValueOrDefault(id);haul=to=>windows[id]=new(Math.Clamp(at.X+to.X-from.X,-900,1180),Math.Clamp(at.Y+to.Y-from.Y,-6,690));}));
        CloseCross(x+w-46,y+4);
        if(hall==ReleaseHall)DrawSteps(y+38);
        else{
            int left=x+24;
            for(int i=0;i<h.Tabs.Length;i++){
                int k=i,width=(int)Len(bold,h.Tabs[i],15)+34;var box=new Rect2(left,y+38,width,36);var face=i==shelf?bold:sans;
                Put(face,h.Tabs[i],left+(width-Len(face,h.Tabs[i],15))/2,y+61,15,i==shelf||box.HasPoint(pointer)?ink:dim);
                if(i==shelf)DrawRect(new Rect2(left+6,y+71,width-12,4),copper);
                Link(box,h.Tabs[i],()=>OpenHall(hall,k));left+=width;
            }
        }
        ((Action)((hall,shelf) switch{(1,_)=>StudioMarket,(2,0)=>StudioModels,(2,1)=>StudioGens,(2,2)=>StudioTeaching,(2,3)=>StudioTools,(2,_)=>StudioOpen,(3,0)=>StudioMap,(3,1)=>StudioAuto,(3,2)=>StudioPool,(3,_)=>StudioBourse,(4,0)=>StudioBooks,(4,1)=>StudioCrew,(4,_)=>StudioInvestors,
            (5,0)=>StudioRating,(5,1)=>StudioTalents,(5,2)=>StudioRace,(5,3)=>StudioCard,(5,4)=>StudioCatalog,(5,5)=>StudioShares,(5,6)=>StudioStudies,(5,_)=>StudioNews,(6,0)=>StudioScience,(6,1)=>StudioLab,(6,_)=>StudioPapers,
            (PartyHall,0)=>StudioPlayers,(PartyHall,1)=>StudioDeals,(PartyHall,2)=>StudioStrikes,(PartyHall,3)=>StudioTalk,(PartyHall,_)=>StudioRules,_=>StudioMaker}))();
        if(!footed)Foot(Status(),!Poor());
        Place(Vector2.Zero);
    }
    void CloseCross(int x,int y){
        var box=new Rect2(x,y,36,32);bool hover=box.HasPoint(pointer);if(hover)Box(x,y,36,32,blush,blush,9);var c=hover?ink:dim;
        DrawLine(new(x+12,y+10),new(x+24,y+22),c,2.2f,true);DrawLine(new(x+24,y+10),new(x+12,y+22),c,2.2f,true);Link(box,"Закрыть окно",()=>OpenHall(0));
    }
    // The line above the home screen: whose studio it is and the way to the next release.
    void DrawHeader(){
        int x=ListX,w=LiveX+LiveW-ListX;Panel(x,28,w,72);Put(bold,Cut(bold,Us.Name,360,26),x+22,72,26,ink);float at=x+44+Math.Min(360,Len(bold,Us.Name,26));
        string text=$"{g.Place(Us)}-е место за последний год, {Count(Us.Models.Count(m=>m.Live),"модель","модели","моделей")} в продаже";
        if(!Us.Closed){Put(sans,text,at,70,16,dim);Tip((int)at,44,(int)Len(sans,text,16),36,$"Место считают {WorthBy()}, в среднем за последний год. Так же определят победителя в конце "+Dates.Year(g.Last-1)+" года.");}
        if(!g.Over)Button("Новая модель",LiveX+LiveW-206,42,190,44,()=>OpenHall(ReleaseHall),Us.Project==null&&!g.Closing(Us));
    }
    // An explanation next to the pointer.
    void Bubble(string text){
        overlay=true;int width=Math.Min(330,(int)Len(sans,text,14)+32),lines=1;string line="";text=Speak(text);
        foreach(var word in text.Split(' ')){string longer=line==""?word:line+" "+word;if(line!=""&&Wide(longer,14)>width-30){lines++;line=word;}else line=longer;}
        float x=Math.Clamp(mouse.X+16,-246,1334-width),y=mouse.Y+22+lines*21+18>796?mouse.Y-lines*21-30:mouse.Y+22;
        Box(x,y,width,lines*21+17,night,night,10);Para(text,(int)x+15,(int)y+22,width-30,14,onNight);overlay=false;
    }
    void StudioMenu(){
        overlay=true;hit.Clear();named.Clear();hint="";
        Veil();Panel(364,138,344,Online?410:466);
        T("Меню",392,184,26,ink);int y=204;
        void Row(string text,Action act,bool on=false){Button(text,392,y,288,46,()=>{menu=false;act();},on);y+=56;}
        Row("Продолжить",()=>{},true);Row("Помощь  "+KeyOf(Act.Help),()=>guide=true);Row("Настройки",()=>settings=true);
        Row(Us.Name==World.NoName?"Назвать студию":"Название: "+Us.Name,()=>Ask("Как назвать студию?",Us.Name==World.NoName?"":Us.Name,World.NameLimit,"Название видно в статистике и новостях. Сменить его можно в любой момент.",World.NameBlock,s=>{if(Go(()=>g.Rename(Us,s)))note=$"Теперь ваша студия называется «{Us.Name}».";}));
        if(Codes.Of(g) is {Length:>0} code)Row("Код мира: "+code,()=>{DisplayServer.ClipboardSet(code);note="Код мира скопирован. Друг введёт его в новой партии и получит такой же мир.";});
        Row("В главное меню",()=>Welcome());
        Row("Сохранить и выйти",Quit);
    }
    string Status()=>g.Over?Us.Closed?"Студия закрыта. Итоги на Главной.":$"{Dates.Year(g.Last-1)} год закончился. Итоги на Главной."
        :Us.Project is {} p?$"«{p.Name}»: {(p.Now is {} s?Project.Names[(int)s.Kind].ToLower():"последний шаг")}, осталось {Months(g.Road(Us,p).Sum())}.":Us.Side is {} q?$"Вторая команда делает «{q.Name}». Главная свободна.":"Обе команды свободны.";
    // One step that costs money asks to be pressed twice.
    (string,Action,bool) Firm(string code,string text,Expression<Func<bool>> act,string block,Action then=null)=>(confirm==code?"Подтвердить: "+text:text,()=>{
        if(twice&&confirm!=code){confirm=code;note="Нажмите ещё раз, чтобы подтвердить.";return;}
        confirm="";if(Go(act)){note="Готово.";then?.Invoke();}else note="Сейчас это невозможно.";},block==""&&!g.Over);
    double Queue()=>Us.Busy/Math.Max(1e-9,Us.PF()*Us.Serve);
    bool Alarm(int id)=>!g.Over&&id switch{ReleaseHall=>Us.Project==null&&!g.Closing(Us),2=>Ready().Any(),3=>Queue()>1,4=>Poor(),6=>!Us.Helper&&Us.Queue.Count==0&&NextStudy()!=null,PartyHall=>Online&&Incoming().Length>0,_=>false};
}
