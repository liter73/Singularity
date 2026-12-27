using Godot;
using Singularity;
using System;
using System.Linq;

// The life of the program: start, saves, input and drawing. Screens live in the files next to this one.
public partial class Main:Node2D {
    World g; // null until the first campaign begins
    readonly Hits hit;
    int scroll,pace;
    Action<Vector2> haul; // a window follows the pointer
    float t,moved; // seconds since the start, when the pointer moved last
    bool preview,menu,guide;
    string note="",confirm="",hint="";
    public Main()=>hit=new(this);

    public override void _Ready(){
        Position=-Canvas.Position;Engine.MaxFps=30;GetTree().AutoAcceptQuit=false;
        var args=OS.GetCmdlineUserArgs();preview=args.Contains("preview");UseTheme(args.Contains("dark"));tongue=Math.Max(0,args.Max(a=>Array.IndexOf(TongueCodes,a)));OpenSettings();OpenAudio();
        // The program begins with the menu. The last campaign is already behind it: its servers shine on the map.
        if(!preview){ShowWindow();opening=true;LoadStudio();opening=true;Welcome();return;}
        BeginStudio(World.Create(73));
        foreach(var (name,run) in new (string,Action)[]{("studio-test",StudioTest),("start-test",StartTest),("tabs-test",TabsTest),("sound-test",SoundTest),("theme-test",ThemeTest),("net-test",NetTest)})if(args.Contains(name)){
            if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
            run();return;
        }
        if(Array.IndexOf(args,"evening") is >0 and var evening&&OS.GetEnvironment("SINGULARITY_SANDBOX")=="isolated"){Evening(args[(evening+1)..]);return;}
        if(args.Contains("studio"))StudioPreview(args);if(args.Contains("room")||args.Contains("match"))MatchPreview(args);
        Preview();
    }
    async void Preview(){
        foreach(string a in OS.GetCmdlineUserArgs())if(a.StartsWith("press:"))await Press(a[6..]); // a picture of what comes after some clicks
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(OS.GetEnvironment("LAB_SHOT"));GetTree().Quit();
    }
    public override void _Notification(int what){
        if(what==NotificationWMCloseRequest)Quit();
        else if(what is (int)NotificationApplicationFocusIn or (int)NotificationApplicationFocusOut){away=what==NotificationApplicationFocusOut;if(hush)Levels();}
    }
    public override void _Process(double delta){
        t+=(float)delta;Brew();PlayMusic((float)delta);SendSlide(false);RunParty((float)delta);if(friends.Count>0)Friendly(delta);
        if(!opening&&!Online)RunStudio((float)delta);
        QueueRedraw();
    }
    public override void _Input(InputEvent e){
        e=e.XformedBy(new Transform2D(0,-Position));
        if(e is InputEventMouseMotion m){
            mouse=m.Position;pointer=mouse;moved=t;
            if((m.ButtonMask&MouseButtonMask.Left)!=0){if(haul!=null)haul(mouse);else slide?.Invoke((mouse.X-slideAt)/slideZoom);}
            return;
        }
        if(e is InputEventMouseButton{Pressed:false,ButtonIndex:MouseButton.Left}&&haul!=null){haul=null;return;}
        if(e is InputEventMouseButton up&&!up.Pressed&&up.ButtonIndex==MouseButton.Left&&slide!=null){SendSlide(true);slide=null;if(settings||opening){KeepSettings();Signal("click");}else SaveStudio();return;}
        if(e is InputEventKey key){
            if(binding>=0){if(key.Pressed&&!key.Echo)Bind(key);}
            else if(key.Pressed&&!key.Echo&&Is(Act.Wide,key))Widen();
            else if(Asking)AskKey(key);
            else if(settings&&TypeKey(key)){}
            else if(opening&&!settings)WelcomeKey(key);
            else if(settings||!TypeKey(key))StudioKey(key);
            return;
        }
        if(e is not InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Left} b)return;
        mouse=b.Position;pointer=mouse;
        foreach(var h in hit.ToArray())if(h.box.HasPoint(mouse)){
            note="";sounded=false;h.action();if(!sounded&&slide==null&&haul==null)Signal("click");SaveStudio();hit.Clear();named.Clear();break;
        }
    }
    public override void _Draw(){
        hint="";hit.Clear();named.Clear();blanks.Clear();blankOrder.Clear();overlay=false;nights.Clear();Place(Vector2.Zero);
        if(opening)DrawWelcome();else DrawStudio();
        if(!opening&&Online)DrawReturning();
        if(Asking)AskBox();else if(settings)SettingsBox();else if(shut!="")ShutBox();else if(!opening&&menu){if(Online)MatchMenu();else StudioMenu();}else if(guide)HelpBox();else if(!opening&&launching!=null)LaunchBox();else if(hint!=""&&(!patient||t-moved>.7f))Bubble(hint);
        if(typing!=""&&!blanks.ContainsKey(typing))typing="";
        Input.SetDefaultCursorShape(hit.Any(z=>z.box.HasPoint(mouse))?Input.CursorShape.PointingHand:Input.CursorShape.Arrow);
    }
    // Text in one line: the letters shrink first, then the end is cut off.
    void Fit(string s,int x,int y,int width,int size,Color color){
        while(size>12&&Wide(s,size)>width)size--;
        T(Cut(Pick(s,size),s,width+4,size),x,y,size,color);
    }
}
