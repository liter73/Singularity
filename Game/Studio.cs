using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// The frame of the campaign: halls on the left, their tabs on top, the pool of days and months, saves.
public partial class Main {
    const string StudioPath="user://studio-v2.json";
    int hall,shelf,nicheAt,modelAt,machineAt,placeAt,rivalAt,batchCount=1,rentAt,leaseAt=20,shareAt=10;
    double day,askPrice;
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

    void BeginStudio(World world){g=world;hall=shelf=nicheAt=modelAt=machineAt=placeAt=rivalAt=rentAt=scroll=0;day=0;pace=0;askPrice=0;batchCount=1;branch=0;study=null;studyOf=-1;kin=0;confirm="";slide=null;menu=guide=opening=false;askDone=null;note="";statCode="share";litFirm=-1;newsOf=-1;shareGroup=0;chosenKey=pinnedKey=null;ResetPlan();}
    bool LoadStudio(){
        foreach(string path in new[]{StudioPath,StudioPath+".bak"})if(FileAccess.FileExists(path))try{BeginStudio(World.Decode(FileAccess.GetFileAsString(path)));return true;}catch(Exception){note="Ошибка сохранения. Проверена резервная копия.";}
        return false;
    }
    void SaveStudio(){
        if(preview||g==null||opening)return;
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
        Signal(Heard(fresh));
        if(fresh.Length>0)note=fresh[^1].Text;else if(g.Notes.Skip(from).LastOrDefault(n=>n.Studio==Us.Name) is {} quiet)note=quiet.Text;
        if(g.Over)OpenHall(0);SaveStudio();
    }
    // One signal for a month: the most important of its news.
    string Heard(Note[] news){
        if(g.Over)return Us.Closed?"bad":"win";
        bool Mine(string start)=>news.Any(n=>n.Studio==Us.Name&&n.Text.StartsWith(start));
        return Mine("Обучение")?"bad":Mine("Первое в мире")?"record":Mine("Модель")?"ready":news.Any(n=>n.Studio==""&&n.Text.StartsWith("Открылась"))?"era":"month";
    }
    bool StudioKey(InputEventKey key){
        if(!key.Pressed||key.Echo)return false;
        if(key.Keycode==Key.F1&&!settings&&!menu){guide=!guide;pace=0;return true;}
        if(key.Keycode==Key.Escape){if(settings){settings=false;KeepSettings();}else if(guide)guide=false;else if(menu)menu=false;else if(confirm!="")confirm="";else OpenHall(0);return true;}
        if(settings||menu||guide)return true;
        if(key.Keycode==Key.Space&&!g.Over)pace=pace==0?360:0;
        else if(key.PhysicalKeycode==Key.M&&!g.Over)StepStudio();
        else if(key.Keycode>=Key.Key1&&key.Keycode<Key.Key1+Halls.Length)OpenHall(Rail[(int)(key.Keycode-Key.Key1)]);
        else if(key.Keycode is Key.Left or Key.Right&&Halls[hall].Tabs.Length>1)OpenHall(hall,(shelf+(key.Keycode==Key.Right?1:Halls[hall].Tabs.Length-1))%Halls[hall].Tabs.Length);
        return true;
    }

    void DrawStudio(){
        footed=false;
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
        ((Action)((hall,shelf) switch{(0,_)=>g.Over?StudioFinale:StudioHome,(1,_)=>StudioMarket,(2,0)=>StudioModels,(2,1)=>StudioQuick,(2,2)=>StudioMaker,(2,3)=>StudioTools,(2,_)=>StudioOpen,(3,0)=>StudioPool,(3,1)=>StudioShop,(3,2)=>StudioCloud,(3,_)=>StudioPlaces,(4,0)=>StudioBooks,(4,_)=>StudioInvestors,(5,0)=>StudioRating,(5,1)=>StudioCard,(5,2)=>StudioCatalog,(5,3)=>StudioShares,(5,4)=>StudioStudies,(6,0)=>StudioScience,(6,1)=>StudioLab,(6,_)=>StudioPapers,_=>StudioNews}))();
        if(!footed)Foot(Status(),Us.Cash>=0&&soon>=0);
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
        DrawRect(new Rect2(-192,0,1472,768),veil);Panel(364,166,344,410);
        T("Меню",392,212,26,ink);int y=232;
        void Row(string text,Action act,bool on=false){Button(text,392,y,288,46,()=>{menu=false;act();},on);y+=56;}
        Row("Продолжить",()=>{},true);Row("Помощь  F1",()=>guide=true);Row("Настройки",()=>settings=true);
        Row(Us.Name==World.NoName?"Назвать студию":"Название: "+Us.Name,()=>Ask("Как назвать студию?",Us.Name==World.NoName?"":Us.Name,World.NameLimit,"Название видно в статистике и новостях. Сменить его можно в любой момент.",World.NameBlock,s=>{if(g.Rename(s))note=$"Теперь ваша студия называется «{Us.Name}».";}));
        Row("Новая партия",Welcome);
        Row("Сохранить и выйти",()=>{SaveStudio();KeepSettings();GetTree().Quit();});
    }
    string Status()=>g.Over?Us.Closed?"Студия закрыта. Итоги на Главной.":"2030 год закончился. Итоги на Главной."
        :Us.Project is {} p?$"Учится «{p.Name}»: {p.Done/p.Need:P0}, осталось {Months((p.Need-p.Done)/Math.Max(1e-9,Us.PF()*Us.Train))}.":"Сейчас ни одна модель не учится.";
    // One step that costs money asks to be pressed twice.
    (string,Action,bool) Firm(string code,string text,Func<bool> act,string block)=>(confirm==code?"Подтвердить: "+text:text,()=>{
        if(confirm!=code){confirm=code;note="Нажмите ещё раз, чтобы подтвердить.";return;}
        confirm="";note=act()?"Готово.":"Сейчас это невозможно.";},block==""&&!g.Over);
    double Queue()=>Us.Busy/Math.Max(1e-9,Us.PF()*Us.Serve);
    int FreeNiche()=>Enumerable.Range(0,Market.Niches.Length).Where(i=>g.Dawn(i)<=g.Month&&Us.Offers.All(o=>o.Niche!=i)&&
        Us.Models.Any(m=>g.Worth(i,m,Us.Trust)>.12*Market.Niches[i].Budget)).DefaultIfEmpty(-1).First();
    bool Alarm(int id)=>!g.Over&&id switch{1=>FreeNiche()>=0,2=>Us.Project==null,3=>Queue()>1,4=>g.Forecast(Us)<0,6=>!Us.Helper&&Us.Queue.Count==0&&Us.Trials()>0&&NextStudy()!=null,_=>false};
}
