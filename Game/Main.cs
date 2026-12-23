using Godot;
using Singularity;
using System;
using System.Linq;

// The life of the program: start, saves, input and drawing. Screens live in the files next to this one.
public partial class Main:Node2D {
    World g; // null until the first campaign begins
    readonly Hits hit;
    int scroll,pace;
    float t;
    bool preview,menu,guide;
    string note="",confirm="",hint="";
    public Main()=>hit=new(this);

    public override void _Ready(){
        Position=new(192,0);Engine.MaxFps=30;
        var args=OS.GetCmdlineUserArgs();preview=args.Contains("preview");UseTheme(args.Contains("dark"));OpenAudio();
        if(!preview){if(!LoadStudio())Welcome();return;}
        BeginStudio(World.Create(73));
        foreach(var (name,run) in new (string,Action)[]{("studio-test",StudioTest),("start-test",StartTest),("tabs-test",TabsTest),("sound-test",SoundTest),("theme-test",ThemeTest)})if(args.Contains(name)){
            if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
            run();return;
        }
        if(args.Contains("studio"))StudioPreview(args);
        Preview();
    }
    async void Preview(){
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(OS.GetEnvironment("LAB_SHOT"));GetTree().Quit();
    }
    public override void _Notification(int what){if(what==NotificationWMCloseRequest)SaveStudio();}
    public override void _Process(double delta){
        t+=(float)delta;PlayMusic((float)delta);
        if(!opening)RunStudio((float)delta);
        QueueRedraw();
    }
    public override void _Input(InputEvent e){
        e=e.XformedBy(new Transform2D(0,-Position));
        if(e is InputEventMouseMotion m){
            mouse=m.Position;pointer=mouse;
            if(slide!=null&&(m.ButtonMask&MouseButtonMask.Left)!=0)slide(pointer.X);
            return;
        }
        if(e is InputEventMouseButton up&&!up.Pressed&&up.ButtonIndex==MouseButton.Left&&slide!=null){slide=null;if(settings){KeepSettings();Signal("click");}else SaveStudio();return;}
        if(e is InputEventKey key){
            if(key.Pressed&&!key.Echo&&key.Keycode==Key.F11){Widen(!wide);KeepSettings();}
            else if(Asking)AskKey(key);
            else if(opening&&!settings)WelcomeKey(key);
            else StudioKey(key);
            return;
        }
        if(e is not InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Left} b)return;
        mouse=b.Position;pointer=mouse;
        foreach(var h in hit.ToArray())if(h.box.HasPoint(mouse)){
            note="";pace=0;sounded=false;h.action();if(!sounded&&slide==null)Signal("click");SaveStudio();hit.Clear();named.Clear();break;
        }
    }
    public override void _Draw(){
        hint="";hit.Clear();named.Clear();overlay=false;nights.Clear();Place(Vector2.Zero);
        if(opening)DrawWelcome();else DrawStudio();
        if(Asking)AskBox();else if(settings)SettingsBox();else if(!opening&&menu)StudioMenu();else if(guide)HelpBox();else if(hint!="")Bubble(hint);
        Input.SetDefaultCursorShape(hit.Any(z=>z.box.HasPoint(mouse))?Input.CursorShape.PointingHand:Input.CursorShape.Arrow);
    }
    // Text in one line: the letters shrink first, then the end is cut off.
    void Fit(string s,int x,int y,int width,int size,Color color){
        while(size>12&&Wide(s,size)>width)size--;
        T(Cut(Pick(s,size),s,width+4,size),x,y,size,color);
    }
}
