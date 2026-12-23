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
    string Path=>OS.GetEnvironment("SINGULARITY_SANDBOX")=="isolated"?"user://test-14.json":"user://campaign-v11.json";
    readonly Hits hit;
    public Main()=>hit=new(this);
    Vector2 pointer;
    Session State()=>new(11,w,slot,spec,node,price,legacy);
    void Restore(Session s){opened=0;slide=null;guided=true;timeline=standings=false;tech=3;demandField=buyerGroup=0;feed=step=0;servicePeriod=-1;dealView=clientSlot=awardBack=compareFirm=0;guide=managing=making=documents=racing=comparing=bargains=menu=settings=false;homeTab=moneyTab=rivalTab=labTab=0;alertsOf=null;report=topic=skillView=-1;quick=true;purpose=ForDocs;answers=[];seen=null;askDone=null;modelName="";niche=-1;draft=new(1,Niches.Talk);region=section=sku=layer=company=unitIndex=facilityTab=0;w=s.Race;spec=s.Model;slot=s.Slot;node=s.Node;price=s.Bid;legacy=s.Legacy;pace=scroll=0;page=7;picker=null;confirm="";bay=1;selectedServer=0;ResetScience();reset=library=expert=false;suggestedFor=w.Period*3+slot;Choose(0,0);RestoreBench();}
    public override void _Ready(){
        Position=new(192,0);Engine.MaxFps=30;
        var args=OS.GetCmdlineUserArgs();preview=args.Contains("preview");UseTheme(args.Contains("dark"));OpenAudio();
        string old="user://campaign-v1.json";
        Restore(Session.New(73,!preview&&FileAccess.FileExists(old)?FileAccess.GetFileAsString(old):null));
        if(!preview){
            foreach(string path in new[]{Path,Path+".bak","user://campaign-v10.json","user://campaign-v10.json.bak","user://campaign-v9.json","user://campaign-v9.json.bak","user://campaign-v8.json","user://campaign-v8.json.bak","user://campaign-v7.json","user://campaign-v7.json.bak","user://campaign-v6.json","user://campaign-v6.json.bak","user://campaign-v5.json","user://campaign-v5.json.bak","user://campaign-v4.json","user://campaign-v4.json.bak","user://campaign-v3.json","user://campaign-v3.json.bak","user://campaign-v2.json","user://campaign-v2.json.bak"})if(FileAccess.FileExists(path)){
                try{Restore(Session.Decode(FileAccess.GetFileAsString(path)));break;}catch(Exception){note="Ошибка сохранения · проверена резервная копия";}
            }
        }else{
            if(args.Contains("overview")){
                w=World.FreePlay(73);w.Me.Models.Add(new(spec,0,92));w.Subscribe(w.Me,new(0,14,1000));w.Construct(w.Me,1);w.Advance(Month(5));w.Equip(w.Me,w.Me.Sites.Single(),1);w.Advance(Month(13));
            }
            if(args.Contains("demand")||args.Contains("report14")){
                w=World.FreePlay(73);w.Me.Models.Add(new(spec,0,90));w.Publish(w.Me,new(0,0,spec,6,0,2));w.Advance(Month(6));OpenDemand(0);
                if(args.Contains("report14"))Go(1);
            }
            if(args.Contains("studio")){StudioPreview(args);Preview();return;}
            if(args.Contains("studio-test")){StudioTest();return;}
            if(args.Contains("lab-screen"))LabPreview(args);
            if(args.Contains("recipes")){Go(5);step=1;}
            if(args.Contains("tree")){Go(10);tech=3;}
            if(args.Contains("first-order")){FirstOrderTest();return;}
            if(args.Contains("tabs-test")){TabsTest();return;}
            if(args.Contains("stats-test")){StatsTest();return;}
            if(args.Contains("sound-test")){SoundTest();return;}
            if(args.Contains("sections-test")){SectionsTest();return;}
            if(args.Contains("niche-test")){NicheTest();return;}
            if(args.Contains("lab-test")){LabTest();return;}
            if(args.Contains("affair-test")){AffairTest();return;}
            if(args.Contains("market-test")){MarketTest();return;}
            if(args.Contains("hub-test")){HubTest();return;}
            if(args.Contains("hub")){w.Submit(w.Me,new(0,spec,0,9000));w.Advance(10*Day);}
            if(args.Contains("scores")){Go(5);step=4;w.Experiment(w.Me,Blueprint,0,0,6000,true);w.Advance(20*Day);}
            if(args.Contains("data")){Go(5);step=3;}
            if(args.Contains("wizard"))Go(5);
            if(args.Contains("size")){Go(5);step=2;}
            if(args.Contains("bench")||args.Contains("chart")||args.Contains("duel")||args.Contains("invalid")){
                page=5;guided=false;step=args.Contains("chart")?4:1;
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
                page=4;productMore=true;Choose(0,0);
            }
            if(args.Contains("round")){w.Submit(w.Me,new(0,spec,0,9000));w.Submit(w.Me,new(1,spec,1,9000));w.Advance(10*Day);page=2;}
            if(args.Contains("shelf")){w.Submit(w.Me,new(0,spec,0,9000));w.Advance(Month(2));slot=1;library=true;}
            if(args.Contains("paid")){w.Submit(w.Me,new(0,spec,0,12000));w.Advance(Month(1));}
            if(args.Contains("half")){w.Submit(w.Me,new(0,spec,0,12000));w.Advance(Month(1));w.Publish(w.Me,new Plan(0,0,spec,6,0,1));w.Advance(Month(6));}
            foreach(var (word,at) in new[]{("open-orders",0),("open-product",4),("open-models",12),("open-servers",6),("open-company",1),("open-design",5),("open-tech",10),("open-ratings",3),("open-lab",8),("open-results",2)})if(args.Contains(word))Go(at);
            if(args.Contains("details")){orderMore=true;productMore=page==4;rack=page==6;ledger=page==1;}
            if(args.Contains("choose"))expert=true;
            if(args.Contains("sent")){w.Submit(w.Me,new(0,spec,0,10000));if(args.Contains("won"))w.Advance(10*Day);if(args.Contains("back"))Go(0);}
            foreach(int tab in Enumerable.Range(0,5))if(args.Contains("office"+tab))OpenBusiness(tab);
            if(args.Contains("spend"))OpenDemand(0);
            if(args.Contains("finish")){w.Advance(Month(30));Go(7);}
            if(args.Contains("shelfs"))library=true;
            if(args.Contains("gestures")){GestureTest();return;}
            if(args.Contains("io")){SmokeSave();return;}
            if(args.Contains("later")){for(int m=0;m<35;m++){foreach(var o in w.Market.ToArray()){
                var p=new Proposal(o.Id,o.MaxSize==150?Presets[0]:Presets[1],0,12000);
                if(!w.Submit(w.Me,p))w.Submit(w.Me,p with{Node=1});
            }w.Advance(Month(m+1));}page=3;}
            if(args.Contains("finance")){w.Develop(w.Me,spec,0,0);w.Advance(10*Day);w.Publish(w.Me,new Plan(0,0,spec,6,5,1));w.Advance(Month(3));page=1;ledger=true;}
            if(args.Contains("active")){page=5;step=4;w.Experiment(w.Me,Blueprint,0,0,6000,true);w.Advance(3*Day);}
            if(args.Contains("custom"))expert=true;
            if(args.Contains("queue"))w.Submit(w.Me,new(0,spec,0,price));
            if(args.Contains("guide"))guide=true;
            if(args.Contains("market")||args.Contains("shelf")||args.Contains("custom")||args.Contains("queue"))page=0;
            if(args.Contains("flow")){ServerTest();return;}
            if(args.Contains("ampere")){page=6;rack=true;w.Advance(At(2020,11,2));selectedServer=2;}
            if(args.Contains("cloud")){Go(6);compareCompute=true;}
            if(args.Contains("locations")){Go(11);section=1;locations=true;}
            if(args.Contains("server")||args.Contains("rack")){
                page=6;rack=true;
                if(args.Contains("rack")){selectedServer=1;w.Buy(w.Me,1,1);w.Advance(19*Day);w.Develop(w.Me,spec,0,3);}
            }
            if(args.Contains("routes")){page=0;Pick(spec,spec.Tokens,node,i=>node=i);}
            if(args.Contains("staff")||args.Contains("paper")||args.Contains("protocol")||args.Contains("crew")||args.Contains("public")){
                Go(8);
                if(args.Contains("protocol"))scienceTab=2;
                if(args.Contains("crew")){
                    var person=w.Applicants[0];w.OfferJob(w.Me,person.Id,person.Ask+3000);
                    w.Advance(Month(1));scienceTab=1;
                }
                if(args.Contains("paper")||args.Contains("public")){
                    w.Investigate(w.Me,Subject(),0,5,0);w.Advance(w.Me.Active().Plan.End);scienceTab=3;
                    if(args.Contains("public")){w.Release(w.Me,1);w.Advance(w.Now+World.Writing);scienceTab=4;}
                }
            }
            if(args.Contains("archive")){w.Advance(Month(6));Go(9);}
            if(args.Contains("career")){CareerTest();return;}
            if(args.Contains("era")||args.Contains("modern")||args.Contains("long")||args.Contains("hopper")||args.Contains("deploy")){
                // Isolated UI fixtures only. No campaign save is loaded or written.
                w=new World{Now=At(2023,8,1),Period=55,Firms=new(){new Firm{Name="Ваша студия"},new Firm{Name="OpenAI",Closed=true}}};
                w.RefreshMarket();Go(10);tech=1;techNode=4;
                if(args.Contains("modern")){
                    w.Now=At(2024,10,1);w.Period=69;
                    foreach(var e in News.Where(n=>n.Entry!=""))w.Firms.Add(new Firm{Name=e.Entry});
                    page=3;
                }
                if(args.Contains("long")){slot=1;page=0;spec=Presets[1] with{Context=4096};node=4;}
                if(args.Contains("hopper")){page=6;rack=true;selectedServer=4;}
                if(args.Contains("deploy")){TechTest();return;}
            }
            if(args.Contains("sales")||args.Contains("cohort")||args.Contains("assistant")||args.Contains("sales-test")){
                w=World.FreePlay(73);w.Me.Models.Add(new(spec,0,90));
                w.Publish(w.Me,new(0,0,spec,6,0,2));w.Publish(w.Me,new(0,1,spec,90,0,2));
                w.Advance(Month(8));Go(4);Choose(0,0);
                if(args.Contains("sales-test")){SalesTest();return;}
                w.ScheduleIntro(w.Me,new(1,false,75,1500));w.Advance(Month(11));
                if(args.Contains("assistant")){w.DelegateSales(w.Me,true);w.Advance(Month(12));}
                if(args.Contains("sales")){
                    w.DelegateSales(w.Me,true);w.Advance(Month(40));w.DelegateSales(w.Me,false);
                }
                OpenSales(args.Contains("cohort")?1:0,args.Contains("cohort")?1:args.Contains("assistant")?2:0);
            }
            if(args.Contains("service-test")){ServiceTest();return;}
            if(args.Contains("contracts")||args.Contains("mix")||args.Contains("awards")){
                w=World.FreePlay(73);for(int i=0;i<3;i++)w.Me.Models.Add(new(spec,i,89));
                w.Subscribe(w.Me,new(0,14,1000));w.Construct(w.Me,1);w.Advance(Month(5));
                w.Equip(w.Me,w.Me.Sites.Single(),1);
                int target=args.Contains("mix")?54:15;
                w.Advance(Month(target-1));w.BidService(w.Me,new(w.Period,w.Contract().Field,4250,false));w.Advance(Month(target));
                OpenBusiness(args.Contains("mix")?4:3);dealView=args.Contains("awards")?1:0;
            }
            if(args.Contains("business-test")){BusinessTest();return;}
            if(args.Contains("dc")||args.Contains("capital")||args.Contains("mass")){
                w=World.FreePlay(73);w.Me.Models.Add(new(spec,0,92));w.Construct(w.Me,0);w.Subscribe(w.Me,new(0,14,1000));
                w.Advance(Month(5));w.Equip(w.Me,w.Me.Sites[0],1);w.Finance(w.Me,true,0);w.Advance(Month(9));
                Go(11);section=args.Contains("dc")?1:args.Contains("mass")?2:0;SyncApp();
            }
            if(args.Contains("atlas")||args.Contains("rival")||args.Contains("rack10")||args.Contains("rates")){
                Go(11);section=1;w=World.FreePlay(73);w.Construct(w.Me,1);region=1;w.Advance(Month(5));
                w.Equip(w.Me,w.Me.Sites[0],1);w.Advance(Month(13));w.Construct(w.Me,27);
                if(args.Contains("rival")){layer=1;region=w.Firms[1].Sites.FirstOrDefault()?.Region??0;}
                if(args.Contains("rack10")||args.Contains("rates")){var site=w.Me.Sites[0];w.Expand(w.Me,site);w.Equip(w.Me,site,0);w.Advance(Month(15));w.Equip(w.Me,site,1);w.Advance(Month(16));managing=true;facilityTab=args.Contains("rates")?0:1;}
            }
            if(args.Any(x=>x.StartsWith("niche-"))){NichePreview(args);}
            Preview();
        }
    }
    async void BusinessTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        w=World.FreePlay(73);w.Me.Models.Add(new(spec,0,92));
        opened=2;bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        await Press("Рынок");await Press("Приложение");await Press("Запустить за");await Press("Подтвердить");
        await Press("Серверы");await Press("Дата-центры");await Sees("");
        Expect(shapes.Count==51&&shapes.Select((s,i)=>MapIndex(s.Label)==i).All(v=>v),"map");ClickAt(shapes[1].Label);Expect(region==1,"state on the map");
        await Press("Строить за");await Press("Подтвердить");Expect(w.Me.Sites.Count==1,"construction");
        for(int i=0;i<5;i++)NextMonth();
        await Press("Управлять залом");await Press("›");await Press("Купить за");await Press("Подтвердить");Expect(w.Me.Sites.Single().Servers.SingleOrDefault()?.Model==1,"server");
        NextMonth();await Press("Финансы");await Press("Инвесторы");await Press("Продать ");await Press("Подтвердить");
        Expect(w.Me.Rounds==1,"round");Expect(w.Me.Sites.Single().Bill?.Rented>0,"rent");Expect(w.Me.Usage?.Customers>0,"app");
        await Press("Меню");await Press("Помощь");Expect(guide,"help");await Press("Понятно");Expect(!guide,"help closed");
        await Press("Серверы");await Press("Дата-центры");await Press("У соперников");Expect(layer==1,"rival layer");await Press("Цена тока");Expect(layer==0,"price layer");
        await Press("Управлять залом");await Press("Расширение");await Press("Добавить зал за");await Press("Подтвердить");Expect(w.Me.Sites.Single().Stages==2,"expansion");
        await Press("Цена");int bid=w.Me.Sites.Single().Bid;await Press("Поставить лучшую цену");Expect(w.Me.Sites.Single().Bid!=bid,"best price");await Slide(0);Expect(w.Me.Sites.Single().Bid==5,"slider");
        GD.Print("Map, expansion, rate chart, app, construction, delivery, round and help: "+ok);
        GetTree().Quit(ok?0:1);
    }
    async void TechTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        LocalInput(new InputEventMouseButton{Position=new(990,630),ButtonIndex=MouseButton.Left,Pressed=true});
        bool ok=w.Me.Build?.Id==Methods.Flash;
        if(ok){
            Move(w.Me.Build.End);ok=H.Get(4,w.Now).Flash&&!H.Get(0,w.Now).Flash;
        }
        GD.Print("UI integration and GPU gate: "+ok);
        GetTree().Quit(ok?0:1);
    }
    // Campaigns saved before the laboratory keep their experiments and the five-step maker.
    async void CareerTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        w.Labs=false;opened=2;await Press("Команда");await Slide(.3f);await Press("Предложить работу");
        bool ok=w.Me.Bids.Count==1;
        await Press("Наука");await Press("Опыты");await Press("Запустить исследование");
        if(w.Me.Active()==null){GD.Print("No project");GetTree().Quit(1);return;}
        Move(w.Me.Active().Plan.End);await Press("Отчёты");
        await Click(1024,638);await Click(1024,638);
        w.Advance(w.Now+World.Writing);ok&=w.Me.Studies.Single().Released>0;
        await Click(1035,460);ok&=page==5&&Blueprint.Graph==CellGraph.Normal(CellGraph.Local);
        GD.Print("Job bid, study, publish, load cell: "+ok);
        GetTree().Quit(ok?0:1);
    }
    async void ServerTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        w.Labs=false;opened=2;await Press("Серверы");await Press("Купить сервер");await Press("DGX-1");await Press("Купить за");await Press("Подтвердить");
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        Expect(H.Orders.Count==1&&w.Me.Cash==151000,"order "+w.Me.Cash);
        w.Advance(19*Day);Expect(H.Bays[1]?.Model==1,"delivery");
        await Press("Модели");await Press("Создать модель");await Press("Собрать по блокам");await Press("К размеру сети");await Press("К данным");await Press("Проверить и запустить");await Click(913,351);await Click(1080,388);
        Expect(D.Node==3,"both servers "+D.Node);
        await Click(849,580);
        Expect(w.Me.Research.Any(x=>x.Node==3),"trial");
        GD.Print("Order, confirm, delivery, cluster, trial: "+ok);
        GetTree().Quit(ok?0:1);
    }
    void GestureTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        page=5;guided=false;step=1;
        void Mouse(Vector2 where,bool pressed)=>LocalInput(new InputEventMouseButton{Position=where+Old,ButtonIndex=MouseButton.Left,Pressed=pressed});
        var old=Center(1);Mouse(old,true);
        LocalInput(new InputEventMouseMotion{Position=old+Old+new Vector2(17,15)});
        Mouse(Center(1),false);
        bool ok=Center(1)!=old&&graph==CellGraph.Standard;
        Mouse(Port(1,1),true);Mouse(Port(2,-1),false);
        ok&=graph==CellGraph.Parallel;
        Mouse(Port(1,1),true);Mouse(Port(2,-1),false);
        ok&=graph==CellGraph.Standard;
        Mouse(Center(1),true);Mouse(Center(1),false);
        ok&=blockIndex==1;graph=CellGraph.Change(graph,blockIndex,'L');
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
        if(Studying){SaveStudio();return;}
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
        if(target<0)w.NextOwnEvent();else w.Advance(target);
        confirm="";
        if(w.Period!=before){feed=0;personIndex=plus=0;if(w.Period>=w.Months)Go(7);slot=0;scroll=0;node=0;library=expert=false;}
        if(log!=w.Log.Count||before!=w.Period||w.Over){
            // Running time stops only for a new month and for news worth reading.
            if(before!=w.Period||w.Over||w.Log.Skip(log).Any(l=>Story(l).Weight==2))pace=0;
            SignalNews(log,before!=w.Period);Save();
        }
        if(w.Over){confirm="";Go(7);}
        else if(w.Case!=null&&w.Case!=known)Go(7);
        known=w.Case;
    }
    public override void _Process(double delta){
        t+=(float)delta;PlayMusic((float)delta);
        if(Studying)RunStudio((float)delta);
        else if(pace>0&&!w.Over){
            fraction+=delta*pace;
            int n=(int)fraction;fraction-=n;
            if(n>0)Move(Math.Min(w.Next,w.Now+n));
        }
        QueueRedraw();
    }
    void LocalInput(InputEvent e){
        if(e is InputEventMouseMotion m){
            mouse=m.Position;pointer=mouse-Old;
            if(slide!=null&&(m.ButtonMask&MouseButtonMask.Left)!=0){slide(pointer.X);return;}
        }
        if(e is InputEventMouseButton up&&!up.Pressed&&up.ButtonIndex==MouseButton.Left&&slide!=null){slide=null;if(settings){KeepSettings();Signal("click");}else Save();return;}
        if(e is InputEventKey full&&full.Pressed&&!full.Echo&&full.Keycode==Key.F11){Widen(!wide);KeepSettings();return;}
        if(Asking&&e is InputEventKey typed){AskKey(typed);return;}
        if(Studying&&e is InputEventKey press){StudioKey(press);return;}
        if(settings&&e is InputEventKey{Keycode:not Key.Escape})return;
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.F1&&!reset&&picker==null){guide=!guide;pace=0;hit.Clear();return;}
        if(e is InputEventKey esc&&esc.Keycode==Key.Escape&&esc.Pressed){
            if(settings){settings=false;KeepSettings();}else if(menu)menu=false;else if(guide)guide=false;else if(picker!=null)picker=null;else if(reset)reset=false;else if(confirm!="")confirm="";else if(page==11&&section==1&&managing)managing=false;else Go(7);
            return;
        }
        if(!guide&&page==5&&!reset&&picker==null&&step==1&&!menu&&GraphInput(e.XformedBy(new Transform2D(0,-Old))))return;
        if(!guide&&!menu&&picker==null&&confirm==""&&!reset&&e is InputEventKey quick&&ShortcutKey(quick)){pace=0;Save();return;}
        if(e is InputEventKey k&&k.Pressed&&!k.Echo&&k.Keycode==Key.Space&&!guide&&picker==null&&confirm==""&&!reset&&!w.Over){
            pace=pace==0?360:0;Save();
        }
        if(e is InputEventKey n&&n.Pressed&&!n.Echo&&n.PhysicalKeycode==Key.M&&!guide&&picker==null&&confirm==""&&!reset&&!w.Over)NextMonth();
        if(e is InputEventMouseButton b&&b.Pressed&&b.ButtonIndex==MouseButton.Left){
            mouse=b.Position;pointer=mouse-Old;
            foreach(var h in hit.ToArray())if(h.box.HasPoint(b.Position)){
                note="";pace=0;sounded=false;h.action();if(!sounded&&slide==null)Signal("click");Save();hit.Clear();named.Clear();break;
            }
        }
    }
    static string Cash(int n)=>Num(n)+"\u00a0$";
    static string Stamp(int n)=>Origin.AddMinutes(n).ToString("dd.MM HH:mm");
    void Fit(string s,int x,int y,int width,int size,Color color){
        while(size>12&&Wide(s,size)>width)size--;
        if(Wide(s,size)>width+4)s=Short(s,width,size);
        T(s,x,y,size,color);
    }
    public override void _Draw(){
        hint="";hit.Clear();named.Clear();
        if(Studying){DrawStudio();return;}
        Frame();Place(Old);
        if(Fresh() is {} screen)screen();else if(page==10)Era();else if(page==8)Community();else if(page==12)ModelMaker();
        else Engineering();
        if(!footed)Foot(Freshest(),true);
        Place(Vector2.Zero);
        if(picker!=null)Routes();
        if(reset){
            overlay=true;hit.Clear();named.Clear();R(-192,0,1472,768,veil);R(332,268,616,223,panel);
            T("Начать заново с января 2019 года?",361,326,24,ink);
            T("Текущая партия будет заменена.",361,369,17,dim);
            Button("Отмена",360,402,110,53,()=>reset=false);
            string kept=w.Me.Name;
            void Begin(Session s){Restore(s with{Legacy=legacy});if(kept!="Ваша студия")w.Rename(kept);AskCompany();}
            Button("Песочница · 1,5 млн $",480,402,224,53,()=>Begin(Session.Sandbox(w.Seed+1)));
            Button("Кампания · 300 тыс. $",714,402,204,53,()=>Begin(Session.New(w.Seed+1)),true);
        }
        if(Asking)AskBox();else if(settings)SettingsBox();else if(menu)GameMenu();else if(guide)DeskGuide();else if(!reset&&picker==null)Tooltips();
        Input.SetDefaultCursorShape(hit.Any(h=>h.box.HasPoint(mouse))?Input.CursorShape.PointingHand:Input.CursorShape.Arrow);
    }
}
