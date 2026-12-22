using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class Main {
    static readonly Color ink=new("edf5ff"),dim=new("a3b8cf"),cyan=new("59e2bc"),gold=new("ffbc6b"),navy=new("0c1018"),panel=new("171e2b"),edge=new("303c51"),
        coal=new("121824"),cream=new("edf5ff"),peach=new("ffbc6b"),mint=new("59e2bc");
    readonly Dictionary<(Color,Color,int),StyleBoxFlat> styles=new();
    void Box(float x,float y,float width,float height,Color fill,Color border,int radius=9){
        var key=(fill,border,radius);
        if(!styles.TryGetValue(key,out var style)){
            style=new(){BgColor=fill,BorderColor=border,AntiAliasing=true};
            style.SetCornerRadiusAll(radius);style.SetBorderWidthAll(border==fill?0:1);styles[key]=style;
        }
        DrawStyleBox(style,new Rect2(x,y,width,height));
    }
    void Panel(int x,int y,int width,int height,bool dark=false){
        Box(x,y+3,width,height,new("070c14"),new("070c14"),10);
        Box(x,y,width,height,dark?coal:panel,edge,10);
        if(width>=280&&height>=160)DrawRect(new Rect2(x+16,y,Math.Min(74,width/4),3),Accent);
    }
    void R(float x,float y,float width,float height,Color c){
        if(c==panel&&height>70){Panel((int)x,(int)y,(int)width,(int)height);return;}
        DrawRect(new Rect2(x,y,width,height),c);
    }
    bool overlay;
    bool Dark(int x,int y)=>!overlay&&y>=151&&y<=697&&
        (page==4&&productMore&&x>=535||page==5&&!history&&!help&&x>=754||page==6&&x>=887||(page==8||page==10)&&x>=822);
    void T(string text,int x,int y,int size,Color color){
        if(Dark(x,y))color=color==ink?cream:color==dim?new("a8bcd1"):color==cyan?mint:color==gold?peach:color;
        DrawString(f,new(x,y),text,HorizontalAlignment.Left,-1,size,color);
    }
    void Button(string s,int x,int y,int w,int h,Action a,bool on=false,bool enabled=true){
        Rect2 box=new(x,y,w,h);
        bool hover=enabled&&box.HasPoint(pointer);
        Color fill=!enabled?navy:on?Accent:hover?new("334766"):new("222e42");
        Box(x,y,w,h,fill,hover?gold:on?fill:edge,7);
        Hint(box,s);
        int size=h>=45?17:15;
        float width=f.GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
        while(size>11&&width>w-12)width=f.GetStringSize(s,HorizontalAlignment.Left,-1,--size).X;
        Color text=!enabled?new("778aa2"):on?navy:ink;
        DrawString(f,new(x+(w-width)/2,y+h/2+size*.36f),s,HorizontalAlignment.Left,-1,size,text);
        if(enabled)Link(box,s,a);
    }
    void Go(int tab){
        // The old five-step maker belongs to old campaigns.
        if(tab==5&&w.Labs){StartMaker(ForDocs);return;}
        racing=false;report=-1;
        locations=compareCompute=rack=ledger=productMore=orderMore=false;slide=null;if(tab==7)feed=0;if(tab==1)ledgerMode=0;
        if(tab==3)standings=true;
        if(tab==10)timeline=false;
        if(tab==5&&page!=5)step=Selected!=null?4:0;
        page=tab;scroll=0;expert=library=help=history=analysis=lab=selling=classic=making=documents=false;niche=-1;confirm="";picker=null;moving=wire=-1;
        if(page==11)SyncApp();
        if(page==9)archiveIndex=0;
        if(page==10&&w.Labs)yearView=Math.Min(w.LastYear,Origin.AddMinutes(w.Now).Year);
        else if(page==10){yearView=Math.Min(w.LastYear,Origin.AddMinutes(w.Now).Year);techNode=H.Routes(w.Now).First();if(w.Me.Build!=null)tech=w.Me.Build.Id;}
        if(page==8){scienceTab=w.Me.Active()!=null?2:0;personIndex=reportIndex=0;plus=0;}
        if(page==4){
            if(LibraryHere.Length==0&&w.Me.Models.Count>0)segment=w.Me.Models[^1].Field;
            OpenProduct(segment);
        }
        if(page==6)selectedServer=H.Bays[bay]?.Model??H.Orders.Find(d=>d.Slot==bay)?.Model??selectedServer;
        if(page==0){
            slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),o=>o==Pending()));
            if(H.Get(node,w.Now).Block!="")node=H.Routes(w.Now).First();
        }
    }
    Fleet H=>w.Me.Hardware;
    bool Open(Request o)=>o.Due>w.Now&&!w.Me.Jobs.Any(j=>j.Plan.RequestId==o.Id);
    void Brief(){
        Panel(32,151,482,546);
        string title=page switch{1=>"Прошлый месяц",2=>"Итоги вашей работы",_=>"Положение студии"};
        T(title,57,202,26,ink);
        Scorecard();
        if(page==1){
            Button("Кредиты и инвестиции",57,625,430,48,()=>OpenBusiness(0));
        }else if(page==3){
            Button("Журнал решений",57,625,233,48,()=>Go(9),true);
            Button("Сравнить доходы",298,625,189,48,()=>OpenBusiness(4));
        }
        else Button("На главную",57,625,430,48,()=>Go(7));
    }
}
