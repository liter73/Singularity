using Godot;
using System;
using System.Linq;
using System.Text.Json;
using Singularity;
using System.Collections.Generic;

public partial class Main : Node2D {
    Campaign game=new();
    string code=Campaign.Kits[1];
    int price=200;
    bool editor,report;
    float t;
    string note="";
    const string SavePath="user://campaign-v1.json";
    static readonly Color ink=new("edf4ff"),dim=new("acbdd3"),cyan=new("68ebc6"),gold=new("ffc07c"),navy=new("101726"),panel=new("19253a"),edge=new("30425c");
    readonly List<(Rect2 box,Action action)> hit=new();
    Vector2 pointer;
    Font f=>ThemeDB.FallbackFont;
    string[] titles={"Искра","Спектр","Каскад","Титан","Стриж"};
    string[] ops={"Нет","Пропуск","Свёртка 1×1","Свёртка 3×3","Среднее 3×3"};
    string[] edges={"0 → 1","0 → 2","1 → 2","0 → 3","1 → 3","2 → 3","0 → 3  доп."};
    record State(Campaign Game,string Code,int Price,bool Report);
    public override void _Ready(){
        Engine.MaxFps=30;
        if(!OS.GetCmdlineUserArgs().Contains("preview") && FileAccess.FileExists(SavePath)){
            try{var s=JsonSerializer.Deserialize<State>(FileAccess.GetFileAsString(SavePath));game=s.Game;code=s.Code;price=s.Price;report=s.Report;}
            catch(Exception){note="Сохранение недоступно";}
        }
        if(OS.GetCmdlineUserArgs().Contains("preview")){
            if(OS.GetCmdlineUserArgs().Contains("round")){
                game=new Campaign();game.Train(game.You,code,200);Bid(code);
                var state=JsonSerializer.Deserialize<State>(JsonSerializer.Serialize(new State(game,code,price,report)));
                game=state.Game;
            }
            Preview();
        }
    }
    async void Preview(){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(OS.GetEnvironment("LAB_SHOT"));
        GetTree().Quit();
    }
    void Save(){
        using var file=FileAccess.Open(SavePath,FileAccess.ModeFlags.Write);
        if(file!=null)file.StoreString(JsonSerializer.Serialize(new State(game,code,price,report)));
    }
    public override void _Process(double delta){t+=(float)delta;QueueRedraw();}
    public override void _Input(InputEvent e){
        if(e is InputEventMouseMotion m)pointer=m.Position;
        if(e is InputEventMouseButton b&&b.Pressed&&b.ButtonIndex==MouseButton.Left){
            foreach(var h in hit.ToArray())if(h.box.HasPoint(b.Position)){note="";h.action();if(!editor)Save();hit.Clear();break;}
        }
    }
    void R(float x,float y,float w,float h,Color c)=>DrawRect(new Rect2(x,y,w,h),c);
    void T(string text,int x,int y,int size,Color color)=>DrawString(f,new Vector2(x,y),text,HorizontalAlignment.Left,-1,size,color);
    void Button(string s,int x,int y,int w,int h,Action a,bool on=false,bool enabled=true){
        Rect2 box=new(x,y,w,h);
        var fill=on?cyan:edge;
        DrawRect(box,!enabled?new Color("233047"):box.HasPoint(pointer)?fill.Lightened(.14f):fill);
        int size=16;
        float width=f.GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
        T(s,x+(int)(w-width)/2,y+h/2+6,size,!enabled?new Color("8293aa"):on?navy:ink);
        if(enabled)hit.Add((box,a));
    }
    void Studio(){
        // A pixel-art workroom at dusk.
        R(32,95,482,264,new Color("26334f"));
        for(int i=0;i<100;i++)R(52,108+i,442,1,new Color("495499").Lerp(new Color("ffab86"),i/99f));
        DrawCircle(new Vector2(355,159),23,new Color("ffda98"));
        var rng=new Random(7);
        for(int j=0;j<2;j++)for(int i=0;i<22;i++){
            int h=rng.Next(16,62)-j*10,y=211-h;
            R(52+i*20,y,21,h,j==0?new Color("564e7f"):new Color("333856"));
            for(int k=y+5;k<208;k+=9)if(rng.Next(3)==1)R(56+i*20,k,5,3,gold);
        }
        for(int i=0;i<5;i++)R(52+109*i,108,5,107,navy);
        R(44,210,458,8,navy);
        R(32,309,482,50,new Color("192139"));
        for(int i=0;i<3;i++){
            int x=57+i*53;
            R(x,191,51,135,navy);R(x+4,196,43,122,edge);
            for(int j=0;j<9;j++){
                R(x+7,200+j*13,37,10,navy);
                R(x+10,204+j*13,17,2,edge);
                R(x+34,203+j*13,5,4,Math.Sin(t*3+i*7+j*3)>0?cyan:gold);
            }
        }
        R(234,283,246,10,new Color("bd7865"));
        R(241,293,11,43,edge);R(459,293,11,43,edge);
        for(int i=0;i<2;i++){
            int x=249+99*i;
            R(x,222,94,55,navy);R(x+39,277,14,6,dim);
            for(int j=0;j<12;j++){
                int h=(int)(11+9*Math.Sin(0.6*j+t+i)+j*1.6);
                R(x+6+j*7,269-h,4,h,i==0?cyan:gold);
            }
        }
        R(313,271,42,44,new Color("2a4264"));R(309,307,50,12,new Color("42628a"));R(330,319,8,21,edge);R(311,337,45,5,edge);
        R(453,266,13,17,gold);R(458,250,3,16,cyan);R(450,251,8,7,cyan);R(461,244,8,9,cyan);
    }
    public override void _Draw(){
        hit.Clear();R(0,0,1280,768,navy);
        T("S I N G U L A R I T Y",32,48,23,cyan);
        T("ПЕРВЫЕ КОНТРАКТЫ",321,47,15,dim);
        T($"Тендер  {Math.Min(5,game.Index+(report?0:1))} / 5",595,47,18,ink);
        T($"Победы  {game.You.Wins} / 3",795,47,18,ink);
        T($"Баланс   {game.You.Cash} $",1024,48,23,gold);
        R(32,71,1216,2,edge);
        Studio();
        R(32,375,482,322,panel);
        var o=Campaign.Orders[Math.Max(0,game.Index-(report?1:0))];
        T("ЗАКАЗЧИК    /    "+o.Client.ToUpper(),54,409,18,cyan);
        T(o.Goal,54,447,17,ink);
        T($"Точность от {o.Minimum}%     •     Бюджет {o.Limit} $",54,488,19,ink);
        T($"Каждый 1% ошибок стоит клиенту {o.ErrorCost} $.",54,525,17,dim);
        T(o.MaxMac<500?$"Лимит устройства   •   {o.MaxMac} млн MAC на фото":"Выигрывает меньшая сумма цены и потерь.",54,553,17,o.MaxMac<500?gold:dim);
        R(54,573,438,1,edge);
        T("ЦЕЛЬ    /    3 победы и минимум 550 $ в кассе",54,612,17,gold);
        T("Расходы студии — 100 $ за каждый раунд.",54,648,17,dim);
        T("Готовые модели остаются у вас.",54,675,17,dim);
        R(535,95,713,602,panel);
        if(report)Report();else if(editor)Edit();else Play();
        T(note==""?"ЛАБОРАТОРИЯ ЗРЕНИЯ    /    CIFAR-10    •    2 × Tesla M2050    •    Автосохранение":note,32,740,16,note==""?dim:gold);
        Input.SetDefaultCursorShape(hit.Any(h=>h.box.HasPoint(pointer))?Input.CursorShape.PointingHand:Input.CursorShape.Arrow);
    }
    void Play(){
        var s=game.You;
        T("01    Выберите сеть",562,140,23,ink);
        T($"До заявки   {game.Job.Hours*60-s.Minutes} мин",993,139,18,gold);
        for(int i=0;i<5;i++){
            string c=Campaign.Kits[i];
            Button(titles[i],562+i*133,161,123,42,()=>code=c,code==c);
        }
        Button("Изменить связи",562,220,181,38,()=>editor=true);
        T("Схема   "+code,765,245,16,dim);
        int ix=0;
        foreach(var e in s.Models.Where(x=>!Campaign.Kits.Contains(x.Code)).TakeLast(3)){
            string c=e.Code;Button(c,927+ix++*99,220,94,38,()=>code=c,code==c);
        }
        R(562,276,658,1,edge);
        T("02    Обучите модель",562,317,23,ink);
        var q=game.Plan(s,code);var m=q.Model;
        var p=game.Plan(s,code,20);
        string pred=m.Experimental?"Новая схема · прогноз ненадёжен":$"Прогноз   {m.Prediction.Mean-m.Radius:F1}–{m.Prediction.Mean+m.Radius:F1}%";
        T(m.Epoch==200?$"Готова    •    Точность {m.Score:F2}%":pred,562,356,19,cyan);
        T(m.Epoch==20?$"Проба   {m.Score:F1}%":$"{m.Graph.Macs/1e6:F0} млн MAC",1023,356,16,dim);
        bool ok(Quote v)=>v.Minutes+s.Minutes<=game.Job.Hours*60&&s.Cash>=v.Cost+100;
        Button($"Проба   {p.Minutes} мин  /  {p.Cost} $",562,379,273,48,()=>game.Train(s,code,20),false,m.Epoch==0&&ok(p));
        Button(m.Epoch==200?"Обучена":$"До 200 эпох    {q.Minutes} мин  /  {q.Cost} $",848,379,372,48,()=>game.Train(s,code,200),m.Epoch!=200,m.Epoch<200&&ok(q));
        bool heavy=m.Graph.Macs>game.Job.MaxMac*1e6;
        T(heavy?"Сеть не подходит по лимиту MAC. Выберите более лёгкую.":!ok(q)?"Не хватает времени или денег. Выберите другую сеть.":m.Epoch==200?"Можно подать заявку или проверить другую сеть.":"Проба входит в полную цену. Стоимость включает труд инженера.",562,459,16,dim);
        R(562,479,658,1,edge);
        T("03    Назначьте цену",562,519,23,ink);
        Button("−",562,539,52,42,()=>price=Math.Max(100,price-20));
        T($"{price} $",641,568,21,ink);
        Button("+",745,539,52,42,()=>price=Math.Min(1000,price+20));
        int loss=(int)Math.Round((100-m.Score)*game.Job.ErrorCost);
        T(m.Epoch==200?$"Клиент потратит {price+loss} $ с ошибками":"Нужно завершить обучение",821,567,17,dim);
        Button("Пропустить",562,612,180,55,()=>Bid(null));
        Button("Подать заявку",757,612,463,55,()=>Bid(code),true,m.Epoch==200&&!heavy);
    }
    void Bid(string c){game.Submit(c,price);report=true;}
    void Edit(){
        T("Схема ячейки    /    "+code,562,140,23,ink);
        T("Вход 0, выход 3. Нажмите на блок для смены операции.",562,177,16,dim);
        for(int i=0;i<7;i++){
            int j=i;T(edges[i],570,227+i*52,18,ink);
            Button(ops[code[i]-48],764,199+i*52,450,40,()=>{
                var a=code.ToCharArray();a[j]=(char)(48+(a[j]-47)%5);code=new string(a);
            });
        }
        bool valid=new Cell(code).F[0]>0;
        T(valid?"Связь установлена":"Нет пути от входа к выходу",562,592,17,valid?cyan:gold);
        Button("Сбросить",562,613,186,52,()=>code=Campaign.Kits[1]);
        Button("К тендеру",765,613,450,52,()=>editor=false,true,valid);
    }
    void Report(){
        var r=game.History.Last();
        T(r.Reason,562,151,26,r.Won?cyan:gold);
        T("Цена услуги    +    потери от ошибок    =    затраты клиента",562,204,17,dim);
        void Line(Result x,int y){
            T(x.Name,562,y,20,ink);
            T(x.Accuracy==0?"Нет заявки":$"{x.Accuracy:F2}%     {x.Bid} $   +   {x.Loss} $    =    {x.Total} $"+(x.Valid?"":"   •   отказ"),690,y,19,ink);
        }
        Line(r.Player,260);Line(r.Rival,309);
        R(562,342,658,1,edge);
        T($"Изменение кассы   {r.Delta:+0;-0;0} $",562,389,21,gold);
        T($"Ваши контракты   {game.You.Wins}      /      Nova   {game.Nova.Wins}",562,430,18,ink);
        T(game.Finished?game.Victory?"Студия окупилась. Победа!":"Сезон завершён. Цель не достигнута.":"Дальше    /    "+game.Job.Client,562,512,23,cyan);
        T(game.Finished?"Новый сезон изменит результаты экспериментов.":$"До {game.Job.Limit} $   •   от {game.Job.Minimum}%   •   {game.Job.Hours} ч",562,555,17,dim);
        Button(game.Finished?"Новый сезон":"Следующий заказ",562,608,658,57,()=>{
            if(game.Finished){game=new Campaign{Seed=game.Seed+1};code=Campaign.Kits[1];price=200;}
            report=false;
        },true);
    }
}


