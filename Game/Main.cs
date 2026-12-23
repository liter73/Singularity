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
    void Restore(Session s){opened=0;slide=null;guided=true;timeline=standings=false;tech=3;demandField=buyerGroup=0;feed=step=0;calendarView=false;servicePeriod=-1;dealView=clientSlot=awardBack=compareFirm=0;guide=managing=classic=making=documents=racing=comparing=bargains=menu=false;homeTab=moneyTab=rivalTab=labTab=0;alertsOf=null;report=topic=skillView=-1;quick=true;purpose=ForDocs;answers=[];seen=null;askDone=null;modelName="";niche=-1;draft=new(1,Niches.Talk);region=section=sku=layer=company=unitIndex=facilityTab=0;w=s.Race;spec=s.Model;slot=s.Slot;node=s.Node;price=s.Bid;legacy=s.Legacy;pace=scroll=0;page=7;picker=null;confirm="";bay=1;selectedServer=0;ResetScience();reset=library=expert=false;suggestedFor=w.Period*3+slot;Choose(0,0);RestoreBench();}
    public override void _Ready(){
        Position=new(192,0);Engine.MaxFps=30;
        var args=OS.GetCmdlineUserArgs();preview=args.Contains("preview");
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
            if(args.Contains("lab-screen"))LabPreview(args);
            if(args.Contains("recipes")){Go(5);step=1;}
            if(args.Contains("tree")){Go(10);tech=3;}
            if(args.Contains("first-order")){FirstOrderTest();return;}
            if(args.Contains("tabs-test")){TabsTest();return;}
            if(args.Contains("sections-test")){SectionsTest();return;}
            if(args.Contains("niche-test")){NicheTest();return;}
            if(args.Contains("lab-test")){LabTest();return;}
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
                page=4;productMore=true;Choose(0,0);analysis=args.Contains("analysis");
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
                OpenSales(args.Contains("cohort")?1:0,args.Contains("cohort")?1:args.Contains("assistant")?2:0);threeMonths=true;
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
        await Press("Продажи");await Press("Приложение");await Click(190,591);await Click(190,591);
        await Press("Серверы");await Press("Дата-центры в США");await Click(361,547);await Click(913,610);await Click(913,610);
        for(int i=0;i<5;i++)await Press("К началу месяца");
        await Click(941,635);await Click(947,241);await Click(960,382);await Click(960,382);
        await Press("К началу месяца");await Press("Компания");await Press("Найти деньги");
        await Click(960,540);await Click(960,540);
        bool ok=shapes.Count==51&&shapes.Select((s,i)=>MapIndex(s.Label)==i).All(v=>v)&&w.Me.Sites.Single().Region==1&&w.Me.Rounds==1&&w.Me.Sites.Single().Bill.Rented>0&&w.Me.Usage.Customers>0;
        GD.Print($"Sites {shapes.Count}, region {region}, app/credit/map {ok}");
        await Click(1055,733);ok&=guide;await Click(936,535);ok&=!guide;
        await Press("Серверы");await Press("Дата-центры в США");await Click(247,237);GD.Print($"Rival layer {layer}");ok&=layer==1;await Click(105,235);await Click(980,631);await Click(1110,237);await Click(910,380);await Click(910,380);GD.Print($"Expansion stages {w.Me.Sites.Single().Stages}");ok&=w.Me.Sites.Single().Stages==2;
        await Click(752,239);await Click(896,563);ok&=w.Me.Sites.Single().Bid==130;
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
        w.Labs=false;opened=2;await Press("Компания");await Press("Команда");await Click(1195,430);await Click(1040,599);
        bool ok=w.Me.Bids.Count==1;
        await Press("Модели");await Press("Опыты и исследования");await Press("Запустить исследование");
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
        w.Labs=false;opened=2;await Press("Серверы");await Press("Купить оборудование");await Click(130,364);await Click(1020,577);await Click(1020,577);
        bool ok=H.Orders.Count==1&&w.Me.Cash==151000;
        w.Advance(19*Day);ok&=H.Bays[1]?.Model==1;
        await Press("Модели");await Press("Обучить новую модель");await Press("5   Обучение");await Click(913,351);await Click(993,401);
        ok&=D.Node==3;
        await Click(849,580);
        ok&=w.Me.Research.Any(x=>x.Node==3);
        GD.Print("Order, confirm, delivery, cluster, trial: "+ok);
        GetTree().Quit(ok?0:1);
    }
    void GestureTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        page=5;guided=false;step=1;
        void Mouse(Vector2 where,bool pressed)=>LocalInput(new InputEventMouseButton{Position=where,ButtonIndex=MouseButton.Left,Pressed=pressed});
        var old=Center(1);Mouse(old,true);
        LocalInput(new InputEventMouseMotion{Position=old+new Vector2(17,15)});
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
        if(w.Period!=before){feed=0;if(pace>0)SoundCue(true);personIndex=plus=0;if(w.Period>=w.Months){standings=true;page=3;}slot=0;scroll=0;node=0;library=expert=false;}
        if(log!=w.Log.Count||before!=w.Period||w.Over){pace=0;Save();}
        if(w.Over){confirm="";standings=true;page=3;}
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
    void LocalInput(InputEvent e){
        if(e is InputEventMouseMotion m){
            mouse=m.Position;pointer=mouse-Old;
            if(slide!=null&&(m.ButtonMask&MouseButtonMask.Left)!=0){slide(pointer.X);return;}
        }
        if(e is InputEventMouseButton up&&!up.Pressed&&up.ButtonIndex==MouseButton.Left&&slide!=null){slide=null;Save();return;}
        if(Asking&&e is InputEventKey typed){AskKey(typed);return;}
        if(e is InputEventKey key&&key.Pressed&&!key.Echo&&key.Keycode==Key.F1&&!reset&&picker==null){guide=!guide;pace=0;hit.Clear();return;}
        if(e is InputEventKey esc&&esc.Keycode==Key.Escape&&esc.Pressed){
            if(menu)menu=false;else if(guide)guide=false;else if(picker!=null)picker=null;else if(reset)reset=false;else if(confirm!="")confirm="";else if(page==11&&section==1&&managing)managing=false;else Go(7);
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
                int before=w.Period;note="";pace=0;h.action();SoundCue(w.Period!=before);Save();hit.Clear();named.Clear();break;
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
        hint="";hit.Clear();named.Clear();Frame();Place(Old);
        if(page==3)Demand();else if(page==11)Business();else if(page==10)Era();else if(page==9)Archive();else if(page==8)Community();else if(page==7)Home();else if(page==12){if(making&&w.Labs)Workshop();else if(racing)RaceDesk();else if(report>=0)ReportDesk();else if(w.Era()==0&&!w.Labs||classic)ModelsHome();else if(making)ModelMaker();else NetsHome();}else if(page==0)Market();
        else if(page==1&&!ledger)CompanyHome();else if(page==4&&!productMore&&!selling&&!analysis&&!lab)ProductForm();
        else if(page==6){if(rack||compareCompute)ServerRoom();else ServersHome();}
        else if(page==5)Engineering();
        else{
            Panel(535,151,713,546,page==4);
            if(page!=4)Brief();
            if(page==4)Catalog();else if(page==1)Finance();else if(page==2)Results();else Race();
        }
        if(!footed)Foot(w.View().Latest,true);
        Place(Vector2.Zero);
        if(picker!=null)Routes();
        if(reset){
            overlay=true;hit.Clear();named.Clear();R(-192,0,1472,768,new Color(.13f,.09f,.07f,.62f));R(332,268,616,223,panel);
            T("Начать заново с января 2019 года?",361,326,24,ink);
            T("Текущая партия будет заменена.",361,369,17,dim);
            Button("Отмена",360,402,110,53,()=>reset=false);
            string kept=w.Me.Name;
            void Begin(Session s){Restore(s with{Legacy=legacy});if(kept!="Ваша студия")w.Rename(kept);AskCompany();}
            Button("Песочница · 1,5 млн $",480,402,224,53,()=>Begin(Session.Sandbox(w.Seed+1)));
            Button("Кампания · 300 тыс. $",714,402,204,53,()=>Begin(Session.New(w.Seed+1)),true);
        }
        if(Asking)AskBox();else if(menu)GameMenu();else if(guide)DeskGuide();else if(!reset&&picker==null)Tooltips();
        Input.SetDefaultCursorShape(hit.Any(h=>h.box.HasPoint(mouse))?Input.CursorShape.PointingHand:Input.CursorShape.Arrow);
    }
    void Paging(int count,int per){
        int max=Math.Max(0,(count-1)/per);
        scroll=Math.Min(scroll,max);
        Button("‹ Назад",560,632,152,42,()=>scroll--,false,scroll>0);
        T($"{scroll+1} / {max+1}",857,660,17,dim);
        Button("Дальше ›",1065,632,151,42,()=>scroll++,false,scroll<max);
    }
    void Finance()=>BalanceSheet();
    void ShowResult(Result r,int x,int y){
        Fit(r.Winner=="Нет победителя"?"Клиент отклонил все заявки":"Победитель · "+r.Winner,x,y,650,22,cyan);
        T("Компания",x,y+37,16,dim);T("Точность",x+152,y+37,16,dim);T("Цена + потери, $",x+259,y+37,16,dim);T("Решение",x+539,y+37,16,dim);y+=72;
        foreach(var a in r.Bids){
            R(x,y+4,645,1,edge);R(x,y+4,(float)(645*a.Quality/100),2,a.Name==r.Winner?cyan:mark);T(a.Name,x,y,16,ink);T(a.Quality.ToString("F1")+"%",x+152,y,16,ink);
            Fit($"{a.Bid} + {a.Loss} = {a.Total}",x+259,y,267,15,ink);
            Fit(a.Name==r.Winner?"Победа":a.Status=="допуск"?"Не выбрана":a.Status=="качество"?"Мала точность":"Выше бюджета",x+539,y,115,16,a.Name==r.Winner?cyan:gold);y+=30;
        }
        if(!r.Bids.Any(b=>b.Name==w.Me.Name))T("Вы не участвовали.",x,y,16,dim);
    }
    void Results(){
        if(w.Results.Count==0){T("Пока нет завершённых заказов.",559,205,22,ink);return;}
        Paging(w.Results.Count,1);
        var r=w.Results[w.Results.Count-1-scroll];var o=w.Tender(r.Id);
        T($"{Date(o.Due)}     {o.Name}  /  {Areas[o.Field]}",559,200,22,ink);
        T($"Минимум {o.Pass}%   ·   лимит {Cash(o.Limit)}   ·   оплата {Date(o.Pay)}",559,238,17,dim);
        ShowResult(r,559,299);
    }
    void Race(){
        string title=w.Me.Closed?"Студия закрыта. Не хватило денег на выплаты.":w.Over?w.Sandbox?"Песочница · сезон завершён":w.Victory?w.CapitalLead?"Победа по стоимости доли основателя":w.ModelLead?"Победа в гонке моделей: ваши рекорды не побиты":(w.Eras?w.NicheLead:w.ProductLead)?w.Eras?"Победа: вы первые в двух нишах":"Победа по прибыли от продуктов":"Победа по выручке":"Сезон окончен · цель не достигнута":"Рынок   /   январь 2019 — декабрь "+w.LastYear;
        T(title,559,195,22,ink);
        int y=253;
        T("Компания",559,221,16,dim);T("Продажи",741,221,16,dim);T("Клиенты",902,221,16,dim);T("Продукты за 3 мес.",1050,221,16,dim);
        foreach(var company in w.Firms.OrderByDescending(x=>x.Revenue)){
            R(559,y+3,655f*company.Revenue/(float)Math.Max(1,w.Firms.Max(v=>v.Revenue)),3,company==w.Me?cyan:edge);T(company.Name,559,y,17,company==w.Me?cyan:ink);
            T(Cash(company.Revenue),741,y,16,dim);T(company.Closed?"Вышла":company.Products.Sum(p=>p.Accounts.Count).ToString(),902,y,16,dim);
            T(Cash(w.Quarter(company)),1050,y,16,gold);y+=24;
        }
        T("1. Стать лидером продаж и выиграть 18 заказов.",559,439,16,w.SalesLead?cyan:dim);
        if(w.Eras){
            T("2. Закончить "+w.LastYear+" год первым по клиентам в двух нишах",559,463,16,w.NicheLead?cyan:dim);
            T("и зарабатывать в каждой из них.",580,485,16,w.NicheLead?cyan:dim);
        }else{
            T("2. Удержать 100 клиентов и обойти всех по прибыли от продуктов",559,463,16,w.ProductLead?cyan:dim);
            T("за октябрь–декабрь "+w.LastYear+" с результатом выше 36 000 $.",580,485,16,w.ProductLead?cyan:dim);
        }
        T(w.Labs?"3. Самая дорогая доля основателя.   4. Три мировых рекорда в гонке моделей.":"3. Лидировать по стоимости доли · условия в «Кредитах и инвестициях».",559,508,15,w.CapitalLead||w.ModelLead?cyan:dim);
        Paging(w.Log.Count,3);y=534;
        foreach(var l in w.Log.AsEnumerable().Reverse().Skip(scroll*3).Take(3)){
            T(Date(l.At),559,y,15,dim);Fit(l.Text,653,y,563,16,ink);y+=35;
        }
    }
}
