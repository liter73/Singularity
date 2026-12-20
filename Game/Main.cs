using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Singularity.Race;
using static Singularity.Race.Calendar;
using Calendar=Singularity.Race.Calendar;

public partial class Main:Node2D {
    World w;
    Spec spec;
    int slot,node,price,page,scroll,pace;
    double fraction;
    bool expert,reset,preview,library;
    float t;
    string note="",legacy="";
    string Path=>OS.GetEnvironment("SINGULARITY_SANDBOX")=="isolated"?"user://test-05.json":"user://campaign-v4.json";
    static readonly Color ink=new("edf4ff"),dim=new("acbdd3"),cyan=new("68ebc6"),gold=new("ffc07c"),navy=new("101726"),panel=new("19253a"),edge=new("30425c");
    readonly List<(Rect2 box,Action action)> hit=new();
    Vector2 pointer;
    Font f=>ThemeDB.FallbackFont;
    Session State()=>new(4,w,slot,spec,node,price,legacy);
    void Restore(Session s){w=s.Race;spec=s.Model;slot=s.Slot;node=s.Node;price=s.Bid;legacy=s.Legacy;pace=scroll=page=0;reset=library=expert=false;Choose(0,0);RestoreBench();}
    public override void _Ready(){
        Engine.MaxFps=30;
        var args=OS.GetCmdlineUserArgs();preview=args.Contains("preview");
        string old="user://campaign-v1.json";
        Restore(Session.New(73,!preview&&FileAccess.FileExists(old)?FileAccess.GetFileAsString(old):null));
        if(!preview){
            foreach(string path in new[]{Path,Path+".bak","user://campaign-v3.json","user://campaign-v3.json.bak","user://campaign-v2.json","user://campaign-v2.json.bak"})if(FileAccess.FileExists(path)){
                try{Restore(Session.Decode(FileAccess.GetFileAsString(path)));break;}catch(Exception){note="Ошибка сохранения · проверена резервная копия";}
            }
        }else{
            if(args.Contains("bench")||args.Contains("chart")||args.Contains("duel")||args.Contains("invalid")){
                page=5;
                if(args.Contains("invalid")) graph=CellGraph.Change(graph,1,'-');
                if(args.Contains("chart")||args.Contains("duel")){
                    graph=CellGraph.Local;compareId=1;
                    w.Compare(w.Me,Blueprint,0,0,6000);
                    w.Advance(16*Day);if(args.Contains("duel"))history=true;
                }
            }
            if(args.Contains("product")||args.Contains("lab")||args.Contains("analysis")){
                if(!args.Contains("lab")){
                    w.Develop(w.Me,spec,0,0);w.Advance(10*Day);
                    w.Publish(w.Me,new Plan(0,0,spec,6,0,1));w.Advance(Month(6));
                }
                page=4;Choose(0,0);analysis=args.Contains("analysis");
            }
            if(args.Contains("round")){w.Submit(w.Me,new(0,spec,0,9000));w.Submit(w.Me,new(1,spec,1,9000));w.Advance(10*Day);page=2;}
            if(args.Contains("shelf")){w.Submit(w.Me,new(0,spec,0,9000));w.Advance(Month(2));slot=1;library=true;}
            if(args.Contains("gestures")){GestureTest();return;}
            if(args.Contains("io")){SmokeSave();return;}
            if(args.Contains("later")){for(int m=0;m<35;m++){foreach(var o in w.Market.ToArray()){
                var p=new Proposal(o.Id,o.MaxSize==150?Presets[0]:Presets[1],0,12000);
                if(!w.Submit(w.Me,p))w.Submit(w.Me,p with{Node=1});
            }w.Advance(Month(m+1));}page=3;}
            if(args.Contains("finance")){w.Develop(w.Me,spec,0,0);w.Advance(10*Day);w.Publish(w.Me,new Plan(0,0,spec,6,5,1));w.Advance(Month(3));page=1;}
            if(args.Contains("active")){page=5;w.Experiment(w.Me,Blueprint,0,0,6000,true);w.Advance(3*Day);}
            if(args.Contains("custom"))expert=true;
            if(args.Contains("queue"))w.Submit(w.Me,new(0,spec,0,price));
            Preview();
        }
    }
    void GestureTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        page=5;
        void Mouse(Vector2 where,bool pressed)=>_Input(new InputEventMouseButton{Position=where,ButtonIndex=MouseButton.Left,Pressed=pressed});
        var old=Center(1);Mouse(old,true);
        _Input(new InputEventMouseMotion{Position=old+new Vector2(17,15)});
        Mouse(Center(1),false);
        bool ok=Center(1)!=old&&graph==CellGraph.Standard;
        Mouse(Port(1,1),true);Mouse(Port(2,-1),false);
        ok&=graph==CellGraph.Parallel;
        Mouse(Port(1,1),true);Mouse(Port(2,-1),false);
        ok&=graph==CellGraph.Standard;
        Mouse(Center(1),true);Mouse(Center(1),false);
        ok&=graph==CellGraph.Local&&w.Compare(w.Me,Blueprint,0,0,6000);
        w.Advance(Day);preview=false;Save();preview=true;
        var restored=Session.Decode(FileAccess.GetFileAsString(Path));
        ok&=restored.Race.Me.Matches.Single().Active&&restored.Race.Me.Blueprint.X[1]==D.X[1];
        restored.Race.Advance(16*Day);w.Advance(16*Day);
        ok&=State().Encode()==restored.Encode();
        GD.Print("Gesture and duel reload: "+ok);
        GetTree().Quit(ok?0:1);
    }
    void SmokeSave(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated") { GetTree().Quit(1);return; }
        preview=false;w.Submit(w.Me,new(0,spec,0,9000));Save();w.Advance(10*Day);w.Publish(w.Me,new Plan(0,0,spec,6,5,1));w.Advance(Month(1));Save();
        var last=Session.Decode(FileAccess.GetFileAsString(Path));
        var prev=Session.Decode(FileAccess.GetFileAsString(Path+".bak"));
        preview=true;GetTree().Quit(last.Race.Now==Month(1)&&prev.Race.Now==0&&last.Race.Me.Products.Single().Bill!=null?0:1);
    }
    async void Preview(){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(OS.GetEnvironment("LAB_SHOT"));GetTree().Quit();
    }
    void Save(){
        if(preview)return;
        string tmp=Path+".tmp";
        using(var file=FileAccess.Open(tmp,FileAccess.ModeFlags.Write)){
            if(file==null){note="Не удалось записать сохранение";return;}
            file.StoreString(State().Encode());file.Flush();
            if(file.GetError()!=Error.Ok){note="Ошибка записи";return;}
        }
        using var dir=DirAccess.Open("user://");
        if(FileAccess.FileExists(Path))dir.Copy(Path,Path+".bak");
        if(dir.Rename(tmp,Path)!=Error.Ok)note="Ошибка замены сохранения";
    }
    public override void _Notification(int what){if(what==NotificationWMCloseRequest&&w!=null)Save();}
    void Move(int target){
        int before=w.Period,log=w.Log.Count;
        if(target==-2)w.NextPublicEvent();else if(target<0)w.NextDecision();else w.Advance(target);
        if(w.Period!=before){if(w.Period>=36)page=3;slot=0;scroll=0;node=0;library=expert=false;}
        if(log!=w.Log.Count||before!=w.Period||w.Over){pace=0;Save();}
        if(w.Over)page=3;
    }
    public override void _Process(double delta){
        t+=(float)delta;
        if(pace>0&&!w.Over){
            fraction+=delta*pace;
            int n=(int)fraction;fraction-=n;
            if(n>0)Move(Math.Min(w.Next,w.Now+n));
        }
        QueueRedraw();
    }
    public override void _Input(InputEvent e){
        if(e is InputEventMouseMotion m)pointer=m.Position;
        if(page==5&&!reset&&GraphInput(e))return;
        if(e is InputEventKey k&&k.Pressed&&!k.Echo&&k.Keycode==Key.Space&&!reset&&!w.Over){
            pace=pace==0?360:0;Save();
        }
        if(e is InputEventMouseButton b&&b.Pressed&&b.ButtonIndex==MouseButton.Left){
            foreach(var h in hit.ToArray())if(h.box.HasPoint(b.Position)){
                note="";pace=0;h.action();Save();hit.Clear();break;
            }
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

    static string Cash(int n)=>n.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" $";
    static string Stamp(int n)=>Origin.AddMinutes(n).ToString("dd.MM HH:mm");
    void Fit(string s,int x,int y,int width,int size,Color color){
        while(size>12&&f.GetStringSize(s,HorizontalAlignment.Left,-1,size).X>width)size--;
        T(s,x,y,size,color);
    }
    public override void _Draw(){
        hit.Clear();R(0,0,1280,768,navy);
        var v=w.View();
        T("S I N G U L A R I T Y",32,43,21,cyan);
        T("ИНЖЕНЕРНАЯ ЛАБОРАТОРИЯ    /    0.5",33,66,12,dim);
        T(Origin.AddMinutes(v.Clock).ToString("dd.MM.yyyy   HH:mm"),340,50,22,ink);
        Button("Пауза",609,20,93,44,()=>pace=0,pace==0);
        Button("1×",710,20,58,44,()=>pace=360,pace==360,!w.Over);
        Button("8×",776,20,58,44,()=>pace=2880,pace==2880,!w.Over);
        Button("К событию",843,20,147,44,()=>Move(-2),false,!w.Over);
        Button("До новостей / месяца",1000,20,248,44,()=>Move(-1),false,!w.Over);
        if(page!=4&&page!=5){Studio();
        R(32,375,482,322,panel);
        T("КАССА СТУДИИ",54,408,15,dim);T(Cash(v.Cash),54,450,30,ink);
        T("К ПОЛУЧЕНИЮ",308,408,15,dim);T(Cash(v.Receivable),308,447,22,cyan);
        T("Зарплаты и офис   −12 000 $ / мес.",54,485,16,dim);
        R(54,504,438,1,edge);
        for(int n=0;n<2;n++){
            int y=539+n*56,free=n==0?v.OwnFree:v.CloudFree;
            var jobs=w.Me.Jobs.Where(x=>x.Plan.Node==n&&x.Quote.Finish>w.Now).Select(x=>(x.Quote.Start,x.Quote.Finish)).Concat(w.Me.Research.Where(s=>s.Node==n).Select(s=>(s.Start,Finish:s.End))).OrderBy(x=>x.Start).ToArray();
            T(n==0?"Свой · 8 × V100":"P3 · 24,48 $/ч",54,y,16,ink);
            T(free==w.Now?"Свободен":$"{jobs.Length} в очереди · до "+Stamp(free),247,y,15,free==w.Now?cyan:gold);
            R(54,y+12,438,5,edge);
            if(jobs.Length>0){var q=jobs[0];R(54,y+12,438f*(w.Now-q.Start)/(q.Finish-q.Start),5,cyan);}
        }
        T($"Контракты   {v.Wins} / 18    •    Продажи   {Cash(v.Revenue)}",54,651,17,cyan);
        T("Второй путь — лидерство по доходу продуктов.",54,678,15,dim);
        }
        for(int i=0;i<6;i++){int tab=new[]{0,5,4,1,2,3}[i];Button(new[]{"Заявки","Опыты","Продукты","Финансы","Итоги","Гонка"}[i],535+i*120,95,113,44,()=>{page=tab;if(page==4)Choose(segment,channel);if(page!=5)help=false;scroll=0;expert=library=false;},page==tab);}
        R(535,151,713,546,panel);
        if(page==5)Engineering();else if(page==4)Catalog();else if(page==0)Market();else if(page==1)Finance();else if(page==2)Results();else Race();
        Fit(note==""?v.Latest:note,33,741,969,18,note==""?ink:gold);
        Button("Новая кампания",1042,712,206,40,()=>reset=true);
        if(reset){
            hit.Clear();R(0,0,1280,768,new Color(0,0,0,.72f));R(332,268,616,223,panel);
            T("Начать заново с января 2019 года?",361,326,24,ink);
            T("Текущая партия будет заменена.",361,369,17,dim);
            Button("Отмена",360,402,235,53,()=>reset=false);
            Button("Новая кампания",613,402,305,53,()=>Restore(Session.New(w.Seed+1) with{Legacy=legacy}),true);
        }
        Input.SetDefaultCursorShape(hit.Any(h=>h.box.HasPoint(pointer))?Input.CursorShape.PointingHand:Input.CursorShape.Arrow);
    }
    void Market(){
        if(w.Period>=36||w.Over){T("Приём закончен. Итоги — во вкладке «Гонка».",558,221,21,ink);return;}
        var orders=w.Market.ToArray();slot=Math.Min(slot,orders.Length-1);
        for(int i=0;i<orders.Length;i++){
            int a=i;var v=orders[i];int width=666/orders.Length;
            string prefix=v.Due<=w.Now?"✓ ":w.Me.Jobs.Any(x=>x.Plan.RequestId==v.Id)?"• ":"";
            Button(prefix+v.Name+"  "+Date(v.Due).Substring(0,5),559+i*width,168,width-6,40,()=>{slot=a;scroll=0;expert=library=false;},i==slot);
        }
        var o=orders[slot];
        if(library){Shelf(o);return;}
        T(Tasks[o.Field],559,244,22,ink);
        T("До "+Cash(o.Limit),1018,244,19,gold);
        T($"От {o.Pass}%    ·    до {o.MaxSize}M    ·    1% ошибок = {Cash(o.ErrorCost)}",559,276,17,dim);
        T("Приёмка "+Stamp(o.Due)+"    /    перевод "+Date(o.Pay),559,304,16,dim);
        var j=w.Me.Jobs.FirstOrDefault(x=>x.Plan.RequestId==o.Id);
        if(o.Due<=w.Now){
            ShowResult(w.Results.First(x=>x.Id==o.Id),355);return;
        }
        if(j!=null){
            var q=j.Quote;
            T(w.Now>=q.Finish?"На проверке":w.Now<q.Start?"Ожидает узел":"Идёт обучение",559,376,25,cyan);
            T(j.Plan.Spec.Label+"   /   "+Nodes[j.Plan.Node].Name,559,418,20,ink);
            T($"Старт {Stamp(q.Start)}    →    готовность {Stamp(q.Finish)}",559,462,18,ink);
            T($"Оплачено {Cash(q.Cost)}   •   заявка {Cash(j.Plan.Price)}",559,504,17,dim);
            T(w.Now>=q.Finish?$"На проверочной выборке {w.Actual(j):F2}%":"Узел освободится автоматически.",559,548,18,gold);
            T("Можно взять другой заказ или перейти к событию.",559,627,17,dim);return;
        }
        if(expert){Expert();return;}
        for(int i=0;i<3;i++){int a=i;Button(Presets[i].Label,559+160*i,324,152,39,()=>spec=Presets[a],spec==Presets[i]);}
        Button("Схема",1041,324,78,39,()=>expert=true,!Presets.Contains(spec));
        Button("Мои",1127,324,90,39,()=>{library=true;scroll=0;});
        var p=new Proposal(o.Id,spec,node,price);var plan=w.Price(w.Me,p);
        Fit(spec.Label+"   /   "+(plan.Reuse?"Повторное применение":spec.Public?"Адаптация GPT-2":"Обучение с нуля")+$"   /   прогноз ≈ {plan.Forecast:F1}%",559,391,659,17,cyan);
        Button("Свой сервер",559,407,320,39,()=>node=0,node==0);
        Button("Арендовать P3",889,407,328,39,()=>node=1,node==1);
        T($"{Stamp(plan.Start)}   →   {Stamp(plan.Finish)}     /     Затраты {Cash(plan.Cost)}",559,478,17,ink);
        T($"Остаток после запуска   {Cash(plan.FreeCash)}",559,505,16,dim);
        Button("−",559,522,47,40,()=>price=Math.Max(1000,price-1000));
        T(Cash(price),625,550,20,ink);
        Button("+",744,522,47,40,()=>price=Math.Min(60000,price+1000));
        int total=price+(int)Math.Round((100-plan.Forecast)*o.ErrorCost);
        T($"С ошибками ≈ {Cash(total)}",819,549,17,total>o.Limit?gold:ink);
        string risk=plan.Block!=""?plan.Block:plan.FreeCash<12000?"Риск нехватки денег на зарплаты":total>o.Limit?"Риск отказа по бюджету":plan.Forecast<o.Pass+2?"Риск отказа по качеству":"Клиент сравнит цену и потери от ошибок.";
        Fit(risk,559,596,654,17,gold);
        Button("Запустить и подать за "+Cash(price),559,616,658,54,()=>{if(w.Submit(w.Me,p))note="Заявка зафиксирована. Выберите следующий заказ или событие.";},true,plan.Block=="");
    }
    void Expert(){
        T($"Декодер   /   {spec.Size} млн параметров   /   контекст 1024",559,350,19,cyan);
        void Step(string name,int v,int y,Action minus,Action plus){
            T(name,559,y+26,17,ink);Button("−",902,y,52,37,minus);T(v.ToString(),977,y+26,18,ink);Button("+",1088,y,52,37,plus);
        }
        Step("Число слоёв",spec.Layers,371,()=>spec=new(Math.Max(8,spec.Layers-4),spec.Width,spec.Tokens),()=>spec=new(Math.Min(36,spec.Layers+4),spec.Width,spec.Tokens));
        Step("Ширина слоя",spec.Width,419,()=>spec=new(spec.Layers,Math.Max(768,spec.Width-256),spec.Tokens),()=>spec=new(spec.Layers,Math.Min(1280,spec.Width+256),spec.Tokens));
        Step("Токены, млрд",spec.Tokens,467,()=>spec=new(spec.Layers,spec.Width,Math.Max(5,spec.Tokens-5)),()=>spec=new(spec.Layers,spec.Width,Math.Min(40,spec.Tokens+5)));
        for(int i=0;i<2;i++){
            var s=Presets[i] with{Public=true};
            Button("GPT-2 · "+s.Size+"M",559+330*i,522,320,40,()=>spec=s,s==spec,Available(s,w.Now));
        }
        T("Публичные веса с февраля и мая 2019. M — млн параметров, B — млрд токенов.",559,597,15,dim);
        Button("Мои модели",559,617,239,50,()=>{library=true;scroll=0;});
        Button("Применить схему",811,617,405,50,()=>expert=false,true);
    }
    void Shelf(Request o){
        T("Библиотека    /    "+Areas[o.Field],559,250,20,cyan);
        var all=w.Me.Models.Where(m=>m.Field==o.Field).OrderByDescending(m=>m.Quality).ToArray();
        Paging(all.Length,5);
        T("Выберите сеть, чтобы сразу пересчитать срок и смету.",559,300,16,dim);
        int y=330;
        foreach(var m in all.Skip(scroll*5).Take(5)){
            var model=m.Spec;
            Button(model.Label+"    /    "+model.Layers+" × "+model.Width+"    /    ≈ "+(m.Quality-w.Period/18.0).ToString("F1")+"%",559,y,657,42,()=>{spec=model;library=expert=false;scroll=0;},false,model.Size<=o.MaxSize);
            y+=50;
        }
        if(all.Length==0)T("У вас пока нет моделей для этой задачи.",559,390,17,gold);
        Button("Назад",559,586,165,36,()=>{library=false;scroll=0;});
    }
    void Paging(int count,int per){
        int max=Math.Max(0,(count-1)/per);
        scroll=Math.Min(scroll,max);
        Button("Новые",560,632,152,42,()=>scroll--,false,scroll>0);
        T($"{scroll+1} / {max+1}",857,660,17,dim);
        Button("Ранее",1065,632,151,42,()=>scroll++,false,scroll<max);
    }
    void Finance(){
        T("Движение денег",559,195,23,ink);
        Fit("Касса "+Cash(w.Me.Cash)+"  /  из продаж продуктов "+Cash(w.Me.ProductSales),559,228,650,17,dim);
        var entries=w.Me.Pending.Select(i=>new Line(i.Due,i.Amount,"Ожидается · "+Order(i.Id,w.Seed).Name)).OrderBy(x=>x.At).Concat(w.Me.Ledger.AsEnumerable().Reverse()).ToArray();
        Paging(entries.Length,9);int y=277;
        foreach(var l in entries.Skip(scroll*9).Take(9)){
            T(Date(l.At),559,y,16,dim);Fit(l.Text,677,y,384,16,ink);Fit(Cash(l.Sum),1080,y,140,16,l.Sum>0?cyan:gold);y+=39;
        }
        if(entries.Length==0)T("Здесь появятся затраты на запуск и выплаты клиентов.",559,290,17,dim);
    }
    void ShowResult(Result r,int y){
        Fit("Победитель · "+r.Winner,559,y,650,22,cyan);
        T("Сеть                 Качество        Цена + ошибки               Решение",559,y+44,16,dim);y+=88;
        foreach(var a in r.Bids){
            T(a.Name,559,y,16,ink);T(a.Quality.ToString("F1")+"%",711,y,16,ink);
            T($"{a.Bid} + {a.Loss} = {a.Total}",818,y,15,ink);
            T(a.Status,1098,y,16,a.Status=="допуск"?cyan:gold);y+=40;
        }
        if(!r.Bids.Any(x=>x.Name==w.Me.Name))T("Вы не участвовали.",559,y,16,dim);
    }
    void Results(){
        if(w.Results.Count==0){T("Пока нет завершённых тендеров.",559,205,22,ink);return;}
        Paging(w.Results.Count,1);
        var r=w.Results[w.Results.Count-1-scroll];var o=Order(r.Id,w.Seed);
        T($"{Date(o.Due)}     {o.Name}  /  {Areas[o.Field]}",559,200,22,ink);
        T($"Минимум {o.Pass}%   ·   лимит {Cash(o.Limit)}   ·   оплата {Date(o.Pay)}",559,238,17,dim);
        ShowResult(r,299);
    }
    void Race(){
        string title=w.Me.Closed?"Кассовый разрыв · студия закрыта":w.Over?w.Victory?(w.ProductLead?"Победа · лидер продуктов":"Победа · лидер продаж"):"Сезон окончен · цель не достигнута":"Рынок   /   январь 2019 — декабрь 2021";
        T(title,559,195,22,ink);
        int y=253;
        T("Компания",559,221,16,dim);T("Продажи",741,221,16,dim);T("Клиенты",902,221,16,dim);T("Продукты · 3 мес.",1050,221,16,dim);
        foreach(var company in w.Firms.OrderByDescending(x=>x.Revenue)){
            T(company.Name,559,y,17,company==w.Me?cyan:ink);
            T(Cash(company.Revenue),741,y,16,dim);T(company.Closed?"Вышла":company.Products.Sum(p=>p.Accounts.Count).ToString(),902,y,16,dim);
            T(Cash(w.Quarter(company)),1050,y,16,gold);y+=27;
        }
        T("1. Стать лидером продаж и выиграть 18 тендеров.",559,374,16,w.SalesLead?cyan:dim);
        T("2. Удержать 100 клиентов и лидировать по итогу продуктов",559,397,16,w.ProductLead?cyan:dim);
        T("за октябрь–декабрь 2021 с результатом выше 36 000 $.",580,419,16,w.ProductLead?cyan:dim);
        R(559,436,658,1,edge);
        Paging(w.Log.Count,5);y=466;
        foreach(var l in w.Log.AsEnumerable().Reverse().Skip(scroll*5).Take(5)){
            T(Date(l.At),559,y,15,dim);Fit(l.Text,653,y,563,16,ink);y+=35;
        }
    }
}
