using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// Small parts that every screen shares: icons, the strip below, text, sliders and the way scenarios press buttons.
public partial class Main {
    bool footed;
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
        footed=true;
        int x=1262;
        for(int i=0;i<buttons.Length;i++){
            var (text,act,on)=buttons[i];if(text==null)continue;
            int width=Math.Max(120,(int)Len(bold,text,16)+44);x-=width;
            Button(text,x,714,width,46,act,i==0,on);x-=12;
        }
        bool fresh=note!="";
        DrawCircle(new(-54,737),5,fresh?copper:good?cyan:gold,true,-1,true);
        Fit(fresh?note:status,-40,743,x+26,16,fresh?ink:dim);
    }

    static readonly string[] MonthNames={"января","февраля","марта","апреля","мая","июня","июля","августа","сентября","октября","ноября","декабря"};
    static string Count(int n,string one,string few,string many)=>Num(n)+" "+(n%100 is >10 and <15?many:(n%10) switch{1=>one,2 or 3 or 4=>few,_=>many});
    static string Num(int n)=>n.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
    // Draws wrapped text and returns the baseline for the line below it.
    int Para(string text,int x,int y,int width,int size,Color color){
        string line="";
        foreach(var word in Speak(text).Split(' ')){
            string longer=line==""?word:line+" "+word;
            if(line!=""&&Wide(longer,size)>width){T(line,x,y,size,color);y+=size*3/2;line=word;}
            else line=longer;
        }
        T(line,x,y,size,color);return y+size*3/2;
    }
    static int Wide(string text,int size)=>(int)Len(Pick(text,size),text,size);

    Action<float> slide;
    float slideAt,slideZoom=1; // where the window with the slider stands
    // In a match every step of a slider is an order for all computers. While it moves only some of them are sent, and always the last one.
    const ulong SlidePause=80;
    (int,int,int,int) slideKey;int slideNow;ulong slideNext;Action slideRest;
    void SendSlide(bool now){if(slideRest is not {} rest||!now&&Time.GetTicksMsec()<slideNext)return;slideRest=null;slideNext=Time.GetTicksMsec()+SlidePause;rest();}
    void Slider(int x,int y,int width,int min,int max,int each,int value,Action<int> set){
        var key=(x,y,min,max);if(slide!=null&&Online&&slideKey==key)value=slideNow;float at=width*Math.Clamp((value-min)/(float)Math.Max(1,max-min),0,1);
        Box(x,y-3,width,6,edge,edge,3);Box(x,y-3,Math.Max(6,at),6,copper,copper,3);
        Dot(x+at,y,slide!=null?11:9,copper);
        float at0=shift.X,zoom0=zoom;void To(float px){
            int v=Math.Clamp(min+(int)Math.Round((px-x)/width*(max-min)/each)*each,min,max);if(v==slideNow)return;slideNow=v;
            if(Online&&Time.GetTicksMsec()<slideNext)slideRest=()=>set(v);else{slideRest=null;slideNext=Time.GetTicksMsec()+SlidePause;set(v);}
        }
        hit.Add((new Rect2(x-14,y-18,width+28,36),()=>{slide=To;slideAt=at0;slideZoom=zoom0;slideKey=key;slideNow=int.MinValue;slideNext=0;To((mouse.X-at0)/zoom0);}));
    }

    // Names of clickable areas, so that UI scenarios press what a player reads instead of fixed coordinates.
    readonly List<(Rect2 box,string name)> named=new();
    void Link(Rect2 box,string name,Action act){named.Add((Seen(box),name));hit.Add((box,act));}
    // Waits until everything that has changed is drawn again. Robots that nobody watches switch the pictures off, then only the names of the buttons are laid out.
    async System.Threading.Tasks.Task Drawn(){
        if(RenderingServer.RenderLoopEnabled){await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);return;}
        for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }
    async System.Threading.Tasks.Task Press(string name){
        await Drawn();
        int at=named.FindIndex(b=>b.name==name);
        if(at<0)at=named.FindIndex(b=>b.name.Contains(name));
        if(at<0){GD.PrintErr($"No button «{name}» in hall {hall}, tab {shelf}: "+string.Join(" | ",named.Select(b=>b.name)));GetTree().Quit(1);throw new InvalidOperationException(name);}
        ClickAt(named[at].box.GetCenter());
    }
    // For a name that a category on the left has too: the category is drawn first.
    async System.Threading.Tasks.Task PressLast(string name){await Drawn();ClickAt(named.Last(b=>b.name==name).box.GetCenter());}
    // Presses the slider in the panel on the right at a share of its length.
    async System.Threading.Tasks.Task Slide(float part,int which=0){
        await Drawn();
        float k=pins.Count>0?Tight:1;var bars=hit.Where(h=>Math.Abs(h.box.Size.Y-36*k)<.1&&h.box.Size.X>200*k&&h.box.Position.X>LiveX*k-(pins.Count>0?32:0)).ToArray();var box=bars[which].box;
        ClickAt(new Vector2(box.Position.X+(14+(box.Size.X/k-28)*part)*k,box.GetCenter().Y));
    }
    void ClickAt(Vector2 at){
        _Input(new InputEventMouseButton{Position=at+Position,ButtonIndex=MouseButton.Left,Pressed=true});
        _Input(new InputEventMouseButton{Position=at+Position,ButtonIndex=MouseButton.Left,Pressed=false});
    }
    async System.Threading.Tasks.Task<bool> Sees(string name){
        await Drawn();
        return named.Any(b=>b.name==name);
    }
}
