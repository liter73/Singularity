using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// The frame around every screen: categories on the left, their tabs on top, the main action below.
public partial class Main {
    int opened,homeTab,moneyTab,rivalTab,labTab;
    bool rack,ledger,productMore,orderMore,comparing,bargains,menu;
    // Sections stay open once they have appeared, even if the reason is gone.
    int Opened=>opened=Math.Max(opened,w.Stage());
    static readonly (string Name,string About,int Stage)[] Menu={
        ("Главная","Студия с одного взгляда",0),("Рынок","Кому продавать модели",2),("Заказы","Работа для компаний",0),("Модели","Всё, что вы обучили",1),
        ("Наука","Открытия, которые меняют модели",1),("Серверы","На чём работают модели",2),("Финансы","Деньги студии",0),("Команда","Люди студии",2),("Статистика","Все студии, модели и числа",0)};
    int Section()=>page switch{7=>0,3=>standings?8:1,0 or 2 or 4=>2,5 or 12=>3,10=>4,6=>5,1=>6,8=>scienceTab<2?7:4,9=>8,_=>section switch{0=>6,1=>5,2=>1,3=>2,_=>8}};
    bool OpenAt(int id)=>Opened>=Menu[id].Stage||Section()==id;
    record struct Leaf(string Name,bool On,Action Open,bool Shown=true);
    Leaf[] Leaves(int id)=>(id switch{
        0=>new Leaf[]{new("Обзор",homeTab==0,()=>Go(7)),new("События",homeTab==1,()=>{Go(7);homeTab=1;},Opened>0),new("Цели",homeTab==2,()=>{Go(7);homeTab=2;})},
        1=>[new("Ниши",page==3&&!documents&&!comparing,()=>ShowNiches(),w.Era()>0),new("Сравнение",page==3&&comparing,()=>{ShowNiches();comparing=true;},w.Era()>0),
            new("Компании",page==3&&documents,()=>OpenDemand(demandField,buyerGroup)),new("Приложение",page==11,()=>OpenBusiness(2))],
        2=>[new("Заявки",page==0,()=>Go(0)),new("Договоры",page==11,()=>OpenBusiness(3),Opened==2||page==11),new("Продукты",page==4,()=>Go(4),Opened>0||page==4),
            new("Прошлые заказы",page==2,()=>Go(2),Opened>0||page==2)],
        3=>w.Labs?[new("Мои модели",page==12&&!making&&!racing&&!bargains,()=>Go(12)),new("Конструктор",making,()=>StartMaker(BestPurpose())),new("Гонка моделей",racing,ShowRace),
                new("Распродажа",bargains,()=>{Go(12);bargains=true;},w.Lots.Count>0||bargains)]:
            [new("Мои модели",page==12&&!making&&!bargains,()=>Go(12)),new("Новая модель",making,()=>{Go(12);making=true;},w.Era()>0),new("Мастерская",page==5,()=>Go(5)),
                new("Распродажа",bargains,()=>{Go(12);bargains=true;},w.Lots.Count>0||bargains)],
        4=>w.Labs?[new("Исследования",!timeline&&labTab==0,()=>{Go(10);topic=-1;}),new("Лаборатория",!timeline&&labTab==1,()=>{Go(10);labTab=1;}),new("История и открытия",timeline,()=>{Go(10);timeline=true;})]:
            [new("Технологии",page==10&&!timeline,()=>Go(10)),new("Опыты",page==8&&scienceTab==2,()=>OpenScience(2)),new("Отчёты",page==8&&scienceTab==3,()=>OpenScience(3)),
                new("Публикации",page==8&&scienceTab==4,()=>OpenScience(4)),new("История",timeline,()=>{Go(10);timeline=true;})],
        5=>[new("Мои серверы",page==6&&!rack&&!compareCompute,()=>Go(6)),new("Магазин",page==6&&rack,OpenShop),new("Аренда",page==6&&compareCompute,()=>{Go(6);compareCompute=true;}),
            new("Дата-центры",page==11,()=>OpenBusiness(1))],
        6=>[new("Доходы и расходы",page==1&&!ledger&&moneyTab==0,()=>Go(1)),new("Кредит",page==1&&!ledger&&moneyTab==1,()=>{Go(1);moneyTab=1;},Opened==2||moneyTab==1),
            new("Инвесторы",page==1&&!ledger&&moneyTab==2,()=>{Go(1);moneyTab=2;},Opened==2||moneyTab==2),new("Операции",ledger,()=>{Go(1);ledger=true;})],
        7=>[new("Сотрудники",scienceTab==1,()=>OpenScience(1)),new("Нанять",scienceTab==0,()=>OpenScience(0))],
        _=>[new("Рейтинг",page==3&&rivalTab==1,()=>Go(3)),new("Студии",page==3&&rivalTab==0,()=>OpenStudio(compareFirm)),new("Все модели",page==3&&rivalTab==3,()=>{Go(3);rivalTab=3;},w.AllModels().Length>0||rivalTab==3),
            new("Кто где продаёт",page==3&&rivalTab==2,()=>{Go(3);rivalTab=2;},w.Era()>0),new("Кто что изучил",page==3&&rivalTab==4,()=>{Go(3);rivalTab=4;},w.Labs&&Opened>0),
            new("Доходы",page==11,()=>OpenBusiness(4),Opened==2||page==11),new("Журнал",page==9,()=>Go(9),Opened==2||page==9)]}).Where(l=>l.Shown).ToArray();
    void OpenCategory(int id){
        if(!OpenAt(id)){note=Locked(id);return;}
        if(id==1&&w.Era()>0){ShowNiches();return;}
        if(id==4&&!w.Labs){Go(10);return;}
        if(id==7){OpenScience(w.Me.Team.Count>0?1:0);return;}
        if(id==8){Go(3);return;}
        Leaves(id)[0].Open();
    }
    static string Locked(int id)=>$"«{Menu[id].Name}»: "+(Menu[id].Stage==1?"откроется после первой оплаты.":"откроется после запуска первого продукта.");
    // Number keys open categories, arrows turn tabs.
    bool ShortcutKey(InputEventKey key){
        if(!key.Pressed||key.Echo)return false;
        if(key.Keycode is >=Key.Key1 and <=Key.Key9){OpenCategory((int)(key.Keycode-Key.Key1));return true;}
        if(key.Keycode is Key.Left or Key.Right){
            var all=Leaves(Section());int at=Array.FindIndex(all,l=>l.On);
            if(at<0||all.Length<2)return false;
            all[(at+(key.Keycode==Key.Right?1:all.Length-1))%all.Length].Open();return true;
        }
        return false;
    }

    public override void _Input(InputEvent e)=>LocalInput(e.XformedBy(new Transform2D(0,-Position)));

    // Red marks in the menu. Counted twice a second, because some checks look through all models.
    bool[] alerts=new bool[9];
    float alertsAt=-9;World alertsOf;
    void Watch(){
        if(alertsOf==w&&t-alertsAt<.5f&&!preview)return;
        alertsOf=w;alertsAt=t;var a=w.Me;bool live=!w.Over&&w.Period<w.Months;
        alerts=[live&&w.Case!=null,live&&(a.Listings.Any(l=>l.Bill?.Profit<0)||w.Era()>0&&Idle()>=0),live&&(a.Jobs.Count==0&&Pending()!=null||a.Clients.Any(c=>c.Bill?.Credit>0&&c.End()>w.Period)),
            live&&(Awaits(w)||a.Fresh>=0&&a.Fresh<a.Nets.Count||Enumerable.Range(0,w.Lots.Count).Any(i=>w.LotBlock(a,i)==""&&w.Serves(w.Lots[i].Net).Length>0)),
            live&&w.Labs&&a.Lab.Plan.Count==0&&w.SuggestTopic(a)>=0,a.Sites.Any(s=>!s.Closing&&(s.Paused||s.Ready()&&s.Servers.Count==0)),live&&a.Forecast(w.Period)<0,false,false];
    }
    // A finished model that could be sold in a niche but is not on sale anywhere.
    int Idle()=>Enumerable.Range(0,w.Me.Nets.Count).Where(i=>w.Me.Listings.All(l=>l.Net!=i)&&w.Serves(w.Me.Nets[i]).Any(k=>w.Me.Listings.All(l=>l.Niche!=k))).DefaultIfEmpty(-1).Last();

    bool footed;
    void Frame(){
        overlay=false;nights.Clear();footed=false;Place(Vector2.Zero);Watch();
        DrawRect(new Rect2(-192,0,1472,768),paper);
        DrawRect(new Rect2(-192,0,1472,101),bar);DrawRect(new Rect2(-192,57,1472,1),edge);DrawRect(new Rect2(-192,100,1472,1),edge);
        int here=Section();
        Icon(here,-163,29,1.15f,copper,2);
        Put(bold,Menu[here].Name,-134,25,18,ink);Put(sans,w.Sandbox?"Песочница, без условий победы":Menu[here].About,-134,45,14,dim);
        int x=1262;
        void Chip(string text,int width,Font face,Color color){x-=width;Box(x,8,width,42,panel,edge,12);Put(face,text,x+(width-Len(face,text,16))/2,35,16,color);x-=10;}
        void Top(string text,int width,Action act,bool enabled=true,bool on=false){x-=width;Button(text,x,8,width,42,act,on,enabled);x-=10;}
        Top("Меню",78,()=>{menu=true;pace=0;});
        Top("Дальше  ›",108,Forward,!w.Over);
        // A click stops the clock before the action runs, so the label drawn on the button decides.
        bool running=pace>0;
        Top(running?"Пауза":"Пуск",86,()=>pace=running?0:360,!w.Over,running);
        if(running)Top(pace>360?"Быстро":"Обычно",92,()=>pace=pace>360?360:2880);
        string date=LongDate(w.Now),cash=Cash(w.Me.Cash);
        Chip(date,(int)Len(bold,date,16)+32,bold,ink);
        int money=(int)Len(mono,cash,16)+32;Tip(x-money,8,money,42,"К 1-му числу останется примерно "+Cash(w.Me.Forecast(w.Period))+" с учётом известных оплат и расходов.");
        Chip(cash,money,mono,w.Me.Cash<0||w.Me.Forecast(w.Period)<0?gold:cyan);

        var tabs=Leaves(here);
        int total=tabs.Sum(l=>(int)Len(bold,l.Name,16)+48);x=536-total/2;
        foreach(var l in tabs){
            int width=(int)Len(bold,l.Name,16)+48;var box=new Rect2(x,58,width,42);bool hover=box.HasPoint(mouse);
            Put(l.On?bold:sans,l.Name,x+(width-Len(l.On?bold:sans,l.Name,16))/2,85,16,l.On||hover?ink:dim);
            if(l.On)DrawRect(new Rect2(x,97,width,4),copper);
            Link(box,l.Name,l.Open);x+=width;
        }
        Box(-174,112,92,585,panel,edge,16);
        for(int i=0;i<Menu.Length;i++)RailItem(i,116+i*64,here==i);
        DrawRect(new Rect2(-192,706,1472,62),bar);DrawRect(new Rect2(-192,706,1472,1),edge);
    }
    void RailItem(int id,int y,bool on){
        bool free=OpenAt(id);var box=new Rect2(-168,y,80,61);bool hover=box.HasPoint(mouse);
        if(on)Box(-168,y,80,61,copper,copper,13);else if(hover&&free)Box(-168,y,80,61,over,over,13);
        var tint=on?white:free?dim:faint;
        Icon(id,-128,y+23,1,tint,1.7f);
        Put(sans,Menu[id].Name,-128-Len(sans,Menu[id].Name,13)/2,y+52,13,on?white:free?ink:tint);
        if(free&&!on&&alerts[id]){DrawCircle(new(-111,y+13),6,panel,true,-1,true);DrawCircle(new(-111,y+13),4.6f,gold,true,-1,true);}
        if(free){Link(box,Menu[id].Name,()=>OpenCategory(id));if(hover)hint=$"{Menu[id].About}. Клавиша {id+1}.";}
        else{hit.Add((box,()=>note=Locked(id)));if(hover)hint=Locked(id);}
    }
    // Line icons in a 24-pixel square around (x, y).
    void Icon(int id,float x,float y,float k,Color c,float line){
        Vector2 P(float a,float b)=>new(x+a*k,y+b*k);
        void L(params float[] v){for(int i=0;i+3<v.Length;i+=2)DrawLine(P(v[i],v[i+1]),P(v[i+2],v[i+3]),c,line,true);}
        void O(float a,float b,float r)=>DrawArc(P(a,b),r*k,0,Mathf.Tau,24,c,line,true);
        switch(id){
            case 0:L(-9,-1,0,-9,9,-1);L(-7,-3,-7,8,7,8,7,-3);L(-2.5f,8,-2.5f,2,2.5f,2,2.5f,8);break;
            case 1:O(0,0,8.5f);O(0,0,3.6f);break;
            case 2:L(-7,-9,3,-9,7,-5,7,9,-7,9,-7,-9);L(-3.5f,-2,3.5f,-2);L(-3.5f,3,3.5f,3);break;
            case 3:O(0,0,2.4f);foreach(var (a,b) in new[]{(-8f,-6f),(8f,-6f),(-8f,6f),(8f,6f)}){O(a,b,2.1f);L(a*.76f,b*.72f,a*.26f,b*.28f);}break;
            case 4:L(-3,-9,-3,-2,-8,8,8,8,3,-2,3,-9);L(-5,-9,5,-9);L(-5,3,5,3);break;
            case 5:foreach(float b in new[]{-8f,1.5f}){L(-8,b,8,b,8,b+6.5f,-8,b+6.5f,-8,b);L(-4.5f,b+3.2f,-2.5f,b+3.2f);L(1,b+3.2f,5,b+3.2f);}break;
            case 6:L(-9,-7,9,-7,9,7,-9,7,-9,-7);L(-9,-3,9,-3);L(3,3,6,3);break;
            case 7:O(-3,-4,3.6f);DrawArc(P(-3,9),7*k,Mathf.Pi,Mathf.Tau,20,c,line,true);DrawArc(P(3.5f,-4),3.6f*k,-1.4f,1.5f,14,c,line,true);DrawArc(P(3,9),7*k,-1.1f,0,12,c,line,true);break;
            default:L(-9,8,9,8);L(-7,8,-7,0,-3,0,-3,8);L(-2,8,-2,-8,2,-8,2,8);L(3,8,3,-3,7,-3,7,8);break;
        }
    }
    // The strip below: what is going on and the one action that matters here.
    void Foot(string status,bool good,params (string Text,Action Act,bool On)[] buttons){
        footed=true;var kept=shift;Place(Vector2.Zero);
        int x=1262;
        for(int i=0;i<buttons.Length;i++){
            var (text,act,on)=buttons[i];if(text==null)continue;
            int width=Math.Max(120,(int)Len(bold,text,16)+44);x-=width;
            Button(text,x,714,width,46,act,i==0,on);x-=12;
        }
        bool fresh=note!="";
        DrawCircle(new(-168,737),5,fresh?copper:good?cyan:gold,true,-1,true);
        Fit(fresh?note:status,-154,743,x+140,16,fresh?ink:dim);
        Place(kept);
    }
    void Tab(string text,int x,int y,int width,bool on,Action open)=>Button(text,x,y,width,42,open,on);
    void GameMenu(){
        overlay=true;hit.Clear();named.Clear();hint="";
        DrawRect(new Rect2(-192,0,1472,768),veil);int rows=w.Labs?7:6;Panel(364,186,344,74+rows*56);
        T("Меню",392,232,26,ink);
        int y=252;
        void Row(string text,Action act,bool on=false){Button(text,392,y,288,46,()=>{menu=false;act();},on);y+=56;}
        Row("Продолжить",()=>{},true);
        Row("Помощь  F1",()=>guide=true);
        Row("Настройки",()=>settings=true);
        if(w.Labs)Row(w.Me.Name=="Ваша студия"?"Назвать компанию":"Название: "+w.Me.Name,AskCompany);
        Row("Новая игра",()=>reset=true);
        Row("Проба версии 3.0",()=>{Save();if(!LoadStudio())BeginStudio(Singularity.Next.World.Create(w.Seed,w.Me.Name));SaveStudio();});
        Row("Сохранить и выйти",()=>{Save();KeepSettings();GetTree().Quit();});
    }
    // At the very start "next" leads to the only thing there is to do.
    void Forward(){
        var a=w.Me;
        if(Opened==0&&page==7&&a.Models.Count==0&&a.Jobs.Count==0&&a.Research.Count==0&&w.Market.Any(Open)){Go(0);return;}
        // An open event is shown once before time goes on.
        if(w.Case!=null&&(page!=7||homeTab!=0||putOff)){Go(7);return;}
        Move(-2);
    }
    void NextMonth()=>Move(Month(w.Period+1));

    static readonly string[] MonthNames={"января","февраля","марта","апреля","мая","июня","июля","августа","сентября","октября","ноября","декабря"};
    static string DayOf(int time){var d=Origin.AddMinutes(time);return d.Day+" "+MonthNames[d.Month-1];}
    static string LongDate(int time)=>DayOf(time)+" "+Origin.AddMinutes(time).Year;
    static string Count(int n,string one,string few,string many)=>Num(n)+" "+(n%100 is >10 and <15?many:(n%10) switch{1=>one,2 or 3 or 4=>few,_=>many});
    static string Num(int n)=>n.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
    static string Days(int minutes)=>Count(Math.Max(1,(int)Math.Ceiling(minutes/(double)Day)),"день","дня","дней");
    static string Client(Request o)=>"«"+o.Name[(o.Name.LastIndexOf('·')+1)..].Trim()+"»";
    string ModelName(Spec s)=>w.NetOf(w.Me,s)?.Name??(s.Size<200?"Маленькая":s.Size<600?"Средняя":s.Size<1000?"Большая":"Очень большая")+(s.Public?" открытая":"");
    int Upkeep()=>12000+w.Me.Payroll();
    string Runway(){
        int months=w.Me.Cash/Math.Max(1,Upkeep());
        return months<1?"меньше чем на месяц":months<12?"примерно на "+Count(months,"месяц","месяца","месяцев"):"примерно на "+Count(months/12,"год","года","лет");
    }
    // Draws wrapped text and returns the baseline for the line below it.
    int Para(string text,int x,int y,int width,int size,Color color){
        string line="";
        foreach(var word in text.Split(' ')){
            string longer=line==""?word:line+" "+word;
            if(line!=""&&Wide(longer,size)>width){T(line,x,y,size,color);y+=size*3/2;line=word;}
            else line=longer;
        }
        T(line,x,y,size,color);return y+size*3/2;
    }
    string Short(string text,int width,int size){
        if(Wide(text,size)<=width)return text;
        while(text.Length>1&&Wide(text+"…",size)>width)text=text[..^1];
        return text.TrimEnd()+"…";
    }
    static int Wide(string text,int size)=>(int)Len(Pick(text,size),text,size);
    int Second(string text,int x,int y,Action act,bool on=false){
        int width=(int)Len(bold,text,16)+40;Button(text,x,y,width,52,act,on);return x+width+12;
    }

    Action<float> slide;
    void Slider(int x,int y,int width,int min,int max,int each,int value,Action<int> set){
        float at=width*Math.Clamp((value-min)/(float)Math.Max(1,max-min),0,1);
        Box(x,y-3,width,6,edge,edge,3);Box(x,y-3,Math.Max(6,at),6,copper,copper,3);
        Dot(x+at,y,slide!=null?11:9,copper);
        void To(float px)=>set(Math.Clamp(min+(int)Math.Round((px-x)/width*(max-min)/each)*each,min,max));
        hit.Add((new Rect2(x-14,y-18,width+28,36),()=>{slide=To;To(pointer.X);}));
    }

    // Names of clickable areas, so that UI scenarios press what a player reads instead of fixed coordinates.
    readonly List<(Rect2 box,string name)> named=new();
    void Link(Rect2 box,string name,Action act){named.Add((new Rect2(box.Position+shift,box.Size),name));hit.Add((box,act));}
    async System.Threading.Tasks.Task Press(string name){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        int at=named.FindIndex(b=>b.name==name);
        if(at<0)at=named.FindIndex(b=>b.name.Contains(name));
        if(at<0){GD.PrintErr($"No button «{name}» on page {page}: "+string.Join(" | ",named.Select(b=>b.name)));GetTree().Quit(1);throw new InvalidOperationException(name);}
        ClickAt(named[at].box.GetCenter());
    }
    // For a name that a category on the left has too: the category is drawn first.
    async System.Threading.Tasks.Task PressLast(string name){await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);ClickAt(named.Last(b=>b.name==name).box.GetCenter());}
    async System.Threading.Tasks.Task Click(int x,int y){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        ClickAt(new Vector2(x,y)+Old);
    }
    // Presses the slider in the panel on the right at a share of its length.
    async System.Threading.Tasks.Task Slide(float part,int which=0){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var bars=hit.Where(h=>h.box.Size.Y==36&&h.box.Size.X>200&&h.box.Position.X>LiveX).ToArray();var box=bars[which].box;
        ClickAt(new Vector2(box.Position.X+14+(box.Size.X-28)*part,box.GetCenter().Y));
    }
    void ClickAt(Vector2 at){
        _Input(new InputEventMouseButton{Position=at+Position,ButtonIndex=MouseButton.Left,Pressed=true});
        _Input(new InputEventMouseButton{Position=at+Position,ButtonIndex=MouseButton.Left,Pressed=false});
    }
    async System.Threading.Tasks.Task<bool> Sees(string name){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        return named.Any(b=>b.name==name);
    }
}
