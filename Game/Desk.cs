using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class Main {
    // Fonts travel inside the assembly, so the game needs no import step for them.
    static Font Face(string name){
        using var from=typeof(Main).Assembly.GetManifestResourceStream("Singularity.Fonts."+name+".ttf");
        var bytes=new byte[from.Length];from.ReadExactly(bytes);
        return new FontFile{Data=bytes,Fallbacks=new(){ThemeDB.FallbackFont}};
    }
    static readonly Font sans=Face("Sans"),bold=Face("SansBold"),mono=Face("Mono");
    Font f=>sans;
    // Large words are headings.
    static Font Pick(string text,int size)=>size<20?sans:bold;

    // Where the drawing starts and where the pointer is.
    Vector2 shift,mouse,pointer;
    float zoom=1;
    Rect2 Seen(Rect2 box)=>new(box.Position*zoom+shift,box.Size*zoom);
    sealed class Hits(Main m):List<(Rect2 box,Action action)>{
        public new void Add((Rect2 box,Action action) x)=>base.Add((m.Seen(x.box),x.action));
    }
    void Place(Vector2 at,float scale=1){shift=at;zoom=scale;pointer=(mouse-at)/scale;DrawSetTransform(at,0,new(scale,scale));}

    // Dark panels. Everything drawn inside one uses the evening colours.
    readonly List<Rect2> nights=new();
    bool overlay;
    bool Night(float x,float y){
        if(overlay||dusk)return false;
        foreach(var n in nights)if(n.HasPoint(new Vector2(x,y)*zoom+shift))return true;
        return false;
    }
    readonly Dictionary<(Color,Color,int,int),StyleBoxFlat> styles=new();
    void Box(float x,float y,float width,float height,Color fill,Color border,int radius=10,int line=1){
        if(Night(x+width/2,y+height/2)){fill=Evening(fill);border=Evening(border);}
        // Corners are small everywhere: these are instruments, not toys.
        radius=radius>=14?7:radius>=8?4:Math.Min(radius,3);
        var key=(fill,border,radius,line);
        if(!styles.TryGetValue(key,out var style)){
            style=new(){BgColor=fill,BorderColor=border,AntiAliasing=true,CornerDetail=10};
            style.SetCornerRadiusAll(radius);style.SetBorderWidthAll(border==fill?0:line);styles[key]=style;
        }
        DrawStyleBox(style,new Rect2(x,y,width,height));
    }
    void Panel(int x,int y,int width,int height,bool dark=false){
        if(!dark||overlay){Box(x,y,width,height,panel,edge,16);return;}
        nights.Add(Seen(new Rect2(x,y,width,height)));
        if(dusk){Box(x,y,width,height,night,edge,16);return;}
        Box(x,y,width,height,night,night,16);Shade(x,y,width,height,new("232b32"),new("171d22"),7);
    }
    // A rounded rectangle whose colour runs from top to bottom.
    void Shade(float x,float y,float w,float h,Color top,Color bottom,float r){
        var points=new Vector2[32];var colors=new Color[32];
        for(int i=0;i<32;i++){
            int corner=i/8;float a=(corner+i%8/7f)*Mathf.Pi/2;
            var c=new Vector2(corner is 0 or 3?x+w-r:x+r,corner<2?y+h-r:y+r);
            points[i]=c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(r-.6f);colors[i]=top.Lerp(bottom,(points[i].Y-y)/h);
        }
        DrawPolygon(points,colors);
    }
    void R(float x,float y,float width,float height,Color c){
        if(c==panel&&height>70){Panel((int)x,(int)y,(int)width,(int)height);return;}
        DrawRect(new Rect2(x,y,width==1?Hair:width,height==1?Hair:height),Night(x+width/2,y+height/2)?Evening(c):c);
    }
    void Dot(float x,float y,float r,Color c)=>DrawCircle(new(x,y),r,Night(x,y)?Evening(c):c,true,-1,true);
    void T(string text,int x,int y,int size,Color color)=>Put(Pick(text,size),text,x,y,size,color);
    // Small letters grow for those who ask for it in the settings. Drawing and measuring go through the same place, so nothing runs over its frame.
    static bool large;
    static int Sized(int size)=>large&&size<18?size+2:size;
    void Put(Font face,string text,float x,float y,int size,Color color){
        text=Speak(text);if(Night(x+2,y-3))color=Evening(color);
        if(zoom==1){DrawString(face,new(x,y),text,HorizontalAlignment.Left,-1,Sized(size),color);return;}
        // Scaled letters would be blurred, so a smaller size is drawn in place.
        DrawSetTransform(Vector2.Zero);DrawString(face,new Vector2(x,y)*zoom+shift,text,HorizontalAlignment.Left,-1,Math.Max(9,(int)Math.Round(Sized(size)*zoom)),color);DrawSetTransform(shift,0,new(zoom,zoom));
    }
    static float Len(Font face,string text,int size)=>face.GetStringSize(Speak(text),HorizontalAlignment.Left,-1,Sized(size)).X;
    void Tip(int x,int y,int width,int h,string text){if(new Rect2(x,y,width,h).HasPoint(pointer))hint=text;}
    void Button(string s,int x,int y,int w,int h,Action a,bool on=false,bool enabled=true,string name=null){
        Rect2 box=new(x,y,w,h);
        bool hover=enabled&&box.HasPoint(pointer),dark=Night(x+w/2,y+h/2);
        Box(x,y,w,h,!enabled?navy:on?hover?deep:copper:hover?over:panel,on&&enabled?hover?deep:copper:hover?copper:edge,Math.Min(12,h/3));
        Hint(box,s);
        int size=h>=45?16:15;var face=on||h>=45?bold:sans;
        while(size>11&&Len(face,s,size)>w-12)size--;
        Color fill=hover?deep:copper;
        Color text=!enabled?faint:on?OnFill(dark?Evening(fill):fill):ink;
        Put(face,s,x+(w-Len(face,s,size))/2,y+h/2+size*.36f,size,text);
        if(enabled)Link(box,name??s,a);
    }
}
