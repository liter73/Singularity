using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

// Menu, top bar, page header and the small text helpers shared by the plain screens.
public partial class Main {
    int opened;
    bool rack,ledger,productMore,orderMore;
    // Sections stay open once they have appeared, even if the reason is gone.
    int Opened=>opened=Math.Max(opened,w.Stage());
    static readonly string[] Rooms={"Заказы","Все операции","Итоги заказов","Спрос","Продукты","Новая модель","Оборудование","Главная","Опыты","Журнал решений","Технологии","Бизнес","Модели"};
    static readonly string[] Offices={"Кредиты и инвестиции","Дата-центры в США","Приложение","Договоры","Соперники"};
    static readonly (string Name,int Page,int Stage)[] Menu={("Главная",7,0),("Продажи",0,0),("Модели",12,1),("Серверы",6,2),("Компания",1,2)};
    int Section()=>page switch{
        7 or 9=>0,0 or 2 or 4=>1,3=>standings?4:1,5 or 10 or 12=>2,8=>scienceTab<2?4:2,6=>3,1=>4,
        _=>section switch{0 or 4=>4,1=>3,_=>1}};
    string Title()=>page switch{11=>Offices[section],3=>standings?"Рейтинг и цели":"Спрос",8=>scienceTab<2?"Команда":"Опыты",
        6=>compareCompute?"Свой сервер или аренда":rack?"Оборудование":"Серверы",1=>ledger?"Все операции":"Компания",_=>Rooms[page]};

    public override void _Input(InputEvent e)=>LocalInput(e.XformedBy(new Transform2D(0,-Position)));

    void Frame(){
        overlay=false;
        R(-192,0,1472,768,navy);
        R(-192,0,192,768,coal);R(-1,0,1,768,edge);
        for(int i=0;i<3;i++)R(-172+i*7,41-i*6,5,10+i*6,cyan);
        T("Singularity",-140,47,21,ink);
        int here=Section(),y=92;
        for(int i=0;i<Menu.Length;i++)if(Opened>=Menu[i].Stage||here==i){MenuItem(i,y,here==i);y+=54;}
        if(Opened<2)Para(Opened==0?"Остальное откроется после первой оплаты":"Серверы и компания откроются после запуска продукта",-169,y+20,150,14,dim);
        R(0,0,1280,73,coal);R(0,72,1280,1,edge);
        T("Деньги",33,25,14,dim);Fit(Cash(w.Me.Cash),33,54,190,22,ink);
        T("Дата",250,25,14,dim);Fit(LongDate(w.Now),250,54,300,22,ink);
        if(w.Sandbox)T("Песочница",560,54,15,dim);
        if(pace>0)Button(pace>360?"Быстро":"Обычно",850,16,110,42,()=>pace=pace>360?360:2880);
        // A click stops the clock before the action runs, so the label drawn on the button decides.
        bool running=pace>0;
        Button(running?"Пауза":"Пуск",970,16,120,42,()=>pace=running?0:360,false,!w.Over);
        Button("Дальше  ›",1100,16,148,42,Forward,false,!w.Over);
        if(page!=7)Header();
        DrawCircle(new(41,733),5,note==""?cyan:gold);
        Fit(note==""?w.View().Latest:note,57,739,page==5||page==4&&productMore?721:945,16,note==""?dim:gold);
        if(w.Labs&&page==7&&w.Me.Name=="Ваша студия"&&w.Period<3&&!w.Over)Button("Назвать компанию",820,712,180,40,AskCompany);
        if(page!=5){
            Button("Помощь  F1",1010,712,116,40,()=>guide=true);
            Button("Новая игра",1132,712,116,40,()=>reset=true);
        }
    }
    void MenuItem(int id,int y,bool active){
        var rect=new Rect2(-181,y,170,46);
        if(active||rect.HasPoint(pointer))Box(-181,y,170,46,active?new("193a39"):panel,active?new("193a39"):edge);
        var tint=active?cyan:dim;
        void Line(int ax,int ay,int bx,int by)=>DrawLine(new(-162+ax,y+23+ay),new(-162+bx,y+23+by),tint,1.7f,true);
        if(id==0){Line(-8,0,0,-7);Line(0,-7,8,0);Line(-6,0,-6,6);Line(6,0,6,6);Line(-6,6,6,6);}
        else if(id==1)for(int k=0;k<3;k++){Line(-2,-5+k*5,7,-5+k*5);DrawCircle(new(-168,y+18+k*5),1.6f,tint);}
        else if(id==2){
            Line(-6,5,0,-6);Line(6,5,0,-6);Line(-6,5,6,5);
            foreach(var v in new[]{new Vector2(0,-6),new(-6,5),new(6,5)})DrawCircle(new Vector2(-162,y+23)+v,3,tint);
        }
        else if(id==3)for(int k=0;k<2;k++)DrawRect(new Rect2(-169,y+16+8*k,14,5),tint,false,1.5f);
        else for(int k=0;k<3;k++)R(-169+k*5,y+24-k*4,3,6+k*4,tint);
        T(Menu[id].Name,-142,y+29,17,active?cyan:ink);
        Hint(rect,Menu[id].Name);
        Link(rect,Menu[id].Name,()=>Go(Menu[id].Page));
    }
    void Header(){
        if(page==5){
            Back("‹  Модели",130,()=>Go(12));
            if(history||help){T(history?"Мои опыты":"Как собрать модель",180,119,26,ink);return;}
            string[] names={"Тексты","Устройство","Размер","Данные","Обучение"};
            for(int i=0;i<5;i++){int k=i;Button($"{i+1}   {names[i]}",174+i*216,89,206,42,()=>step=k,step==i);}
            return;
        }
        if(Section()==1){
            var tabs=new (string Name,bool On,int Stage,Action Open)[]{
                ("Заказы",page==0,0,()=>Go(0)),("Продукты",page==4,1,()=>Go(4)),
                ("Приложение",page==11&&section==2,2,()=>OpenBusiness(2)),("Договоры",page==11&&section==3,2,()=>OpenBusiness(3)),
                ("Спрос",page==3,2,()=>{if(w.Era()>0)ShowNiches();else OpenDemand(demandField,buyerGroup);}),("Итоги",page==2,2,()=>Go(2))};
            var shown=tabs.Where(t=>t.Stage<=Opened||t.On).ToArray();
            if(shown.Length==1){T(shown[0].Name,32,122,28,ink);return;}
            for(int i=0;i<shown.Length;i++)Tab(shown[i].Name,32+i*(shown.Length>3?204:180),89,shown.Length>3?196:170,shown[i].On,shown[i].Open);
            return;
        }
        if(w.Labs&&page is 10 or 12){
            Tab("Мои модели",32,89,170,page==12&&!making&&!racing&&!classic,()=>Go(12));
            Tab("Конструктор",212,89,170,making,()=>StartMaker(purpose>=0&&(purpose>=ForDocs||Niches.All[purpose].Era<=w.Era())?purpose:ForDocs));
            Tab("Исследования",392,89,170,page==10&&!timeline,()=>{Go(10);topic=-1;});
            Tab("Гонка моделей",572,89,170,racing,ShowRace);
            if(classic)Tab("Модели для заказов",752,89,210,true,()=>{});
            if(page==10)Tab("История и открытия",1048,89,200,timeline,()=>timeline=!timeline);
            return;
        }
        if(page==12&&w.Era()>0){
            if(making){Back("‹  Модели",130,()=>making=false);T("Новая модель",180,120,26,ink);return;}
            Tab("Для ниш",32,89,170,!classic,()=>{classic=false;scroll=0;});Tab("Для документов",212,89,190,classic,()=>{classic=true;scroll=0;});return;
        }
        int home=Menu[Section()].Page;
        bool landing=page==home&&!rack&&!compareCompute&&!ledger;
        if(landing){T(Title(),32,122,28,ink);return;}
        string back="‹  "+Menu[Section()].Name;
        Back(back,130,()=>Go(home));
        Fit(Title(),180,120,page==10?225:560,26,ink);
    }
    void Back(string text,int width,Action act)=>Button(text,32,89,width,42,act);
    void Tab(string text,int x,int y,int width,bool on,Action open){
        if(!on){Button(text,x,y,width,42,open);return;}
        Box(x,y,width,42,ink,ink,7);
        float len=f.GetStringSize(text,HorizontalAlignment.Left,-1,16).X;
        DrawString(f,new(x+(width-len)/2,y+27),text,HorizontalAlignment.Left,-1,16,navy);
        Link(new Rect2(x,y,width,42),text,open);
    }
    // At the very start "next" leads to the only thing there is to do.
    void Forward(){
        var a=w.Me;
        if(Opened==0&&page==7&&a.Models.Count==0&&a.Jobs.Count==0&&a.Research.Count==0&&w.Market.Any(Open)){Go(0);return;}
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
            if(line!=""&&f.GetStringSize(longer,HorizontalAlignment.Left,-1,size).X>width){T(line,x,y,size,color);y+=size*3/2;line=word;}
            else line=longer;
        }
        T(line,x,y,size,color);return y+size*3/2;
    }
    string Short(string text,int width,int size){
        if(Wide(text,size)<=width)return text;
        while(text.Length>1&&Wide(text+"…",size)>width)text=text[..^1];
        return text.TrimEnd()+"…";
    }
    int Wide(string text,int size)=>(int)f.GetStringSize(text,HorizontalAlignment.Left,-1,size).X;
    int Primary(string text,int x,int y,Action act,bool enabled=true){
        int width=Math.Max(230,Wide(text,17)+56);Button(text,x,y,width,52,act,true,enabled);return x+width+12;
    }
    int Second(string text,int x,int y,Action act,bool on=false){
        int width=Wide(text,17)+40;Button(text,x,y,width,52,act,on);return x+width+12;
    }

    Action<float> slide;
    void Slider(int x,int y,int width,int min,int max,int each,int value,Action<int> set){
        float at=width*Math.Clamp((value-min)/(float)Math.Max(1,max-min),0,1);
        Box(x,y-3,width,6,edge,edge,3);Box(x,y-3,Math.Max(6,at),6,cyan,cyan,3);
        DrawCircle(new(x+at,y),slide!=null?12:10,cyan);
        void To(float px)=>set(Math.Clamp(min+(int)Math.Round((px-x)/width*(max-min)/each)*each,min,max));
        hit.Add((new Rect2(x-14,y-18,width+28,36),()=>{slide=To;To(pointer.X);}));
    }

    // Names of clickable areas, so that UI scenarios press what a player reads instead of fixed coordinates.
    readonly List<(Rect2 box,string name)> named=new();
    void Link(Rect2 box,string name,Action act){named.Add((box,name));hit.Add((box,act));}
    async System.Threading.Tasks.Task Press(string name){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        int at=named.FindIndex(b=>b.name==name);
        if(at<0)at=named.FindIndex(b=>b.name.Contains(name));
        if(at<0){GD.PrintErr($"No button «{name}» on page {page}: "+string.Join(" | ",named.Select(b=>b.name)));GetTree().Quit(1);throw new InvalidOperationException(name);}
        ClickAt(named[at].box.GetCenter());
    }
    async System.Threading.Tasks.Task Click(int x,int y){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        ClickAt(new(x,y));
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
