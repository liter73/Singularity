using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class Main {
    static readonly Color ink=new("2a2421"),dim=new("6f655c"),cyan=new("2f7a4f"),gold=new("b0472f"),navy=new("f3ecdf"),panel=new("fffdf9"),edge=new("ded5c5"),coal=new("faf5ec"),
        copper=new("a9643a"),deep=new("8c4f2b"),pick=new("f3e8da"),over=new("f8efe2"),white=new("fffdf9"),paper=new("efe8db"),bar=new("fbf8f1"),mark=new("8d8176"),sand=new("cbb49d"),
        night=new("2a201c"),glow=new("d08a5c"),mint=new("8fd3a6"),peach=new("ffb08f");
    // Fonts travel inside the assembly, so the game needs no import step for them.
    static Font Face(string name){
        using var from=typeof(Main).Assembly.GetManifestResourceStream("Singularity.Fonts."+name+".ttf");
        var bytes=new byte[from.Length];from.ReadExactly(bytes);
        return new FontFile{Data=bytes,Fallbacks=new(){ThemeDB.FallbackFont}};
    }
    static readonly Font serif=Face("Serif"),sans=Face("Sans"),bold=Face("SansBold"),mono=Face("Mono");
    Font f=>sans;
    // Large words are headings, large numbers stay in the text face.
    static Font Pick(string text,int size)=>size<20?sans:text.Count(char.IsLetter)>2&&!(text.Length>0&&char.IsDigit(text[0]))?serif:bold;

    // Screens drawn for the older layout keep their coordinates and are moved as a whole.
    Vector2 shift,mouse;
    sealed class Hits(Main m):List<(Rect2 box,Action action)>{
        public new void Add((Rect2 box,Action action) x)=>base.Add((new Rect2(x.box.Position+m.shift,x.box.Size),x.action));
    }
    void Place(Vector2 at){shift=at;pointer=mouse-at;DrawSetTransform(at);}

    // Dark panels. Everything drawn inside one uses the evening colours.
    readonly List<Rect2> nights=new();
    bool overlay;
    bool Night(float x,float y){
        if(overlay)return false;
        foreach(var n in nights)if(n.HasPoint(new Vector2(x,y)+shift))return true;
        return false;
    }
    static readonly Dictionary<Color,Color> evening=new(){[ink]=new("f3eadf"),[dim]=new("cdbdac"),[cyan]=mint,[gold]=peach,[navy]=new("241a16"),[panel]=new("352a24"),[coal]=new("30261f"),
        [edge]=new("55463c"),[copper]=glow,[pick]=new("553a28"),[over]=new("40322a"),[mark]=new("a39689")};
    static Color Evening(Color c)=>evening.TryGetValue(c,out var v)?v:c;

    readonly Dictionary<(Color,Color,int,int),StyleBoxFlat> styles=new();
    void Box(float x,float y,float width,float height,Color fill,Color border,int radius=10,int line=1){
        if(Night(x+width/2,y+height/2)){fill=Evening(fill);border=Evening(border);}
        var key=(fill,border,radius,line);
        if(!styles.TryGetValue(key,out var style)){
            style=new(){BgColor=fill,BorderColor=border,AntiAliasing=true,CornerDetail=10};
            style.SetCornerRadiusAll(radius);style.SetBorderWidthAll(border==fill?0:line);styles[key]=style;
        }
        DrawStyleBox(style,new Rect2(x,y,width,height));
    }
    void Panel(int x,int y,int width,int height,bool dark=false){
        if(!dark||overlay){Box(x,y,width,height,panel,edge,16);return;}
        nights.Add(new Rect2(x+shift.X,y+shift.Y,width,height));
        Box(x,y,width,height,night,night,16);Shade(x,y,width,height,new("352a24"),new("201916"),15);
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
        DrawRect(new Rect2(x,y,width,height),Night(x+width/2,y+height/2)?Evening(c):c);
    }
    void Dot(float x,float y,float r,Color c)=>DrawCircle(new(x,y),r,Night(x,y)?Evening(c):c,true,-1,true);
    void T(string text,int x,int y,int size,Color color)=>Put(Pick(text,size),text,x,y,size,color);
    void Put(Font face,string text,float x,float y,int size,Color color)=>
        DrawString(face,new(x,y),text,HorizontalAlignment.Left,-1,size,Night(x+2,y-3)?Evening(color):color);
    static float Len(Font face,string text,int size)=>face.GetStringSize(text,HorizontalAlignment.Left,-1,size).X;
    void Button(string s,int x,int y,int w,int h,Action a,bool on=false,bool enabled=true){
        Rect2 box=new(x,y,w,h);
        bool hover=enabled&&box.HasPoint(pointer),dark=Night(x+w/2,y+h/2);
        Box(x,y,w,h,!enabled?navy:on?hover?deep:copper:hover?over:panel,on&&enabled?hover?deep:copper:hover?copper:edge,Math.Min(12,h/3));
        Hint(box,s);
        int size=h>=45?16:15;var face=on||h>=45?bold:sans;
        while(size>11&&Len(face,s,size)>w-12)size--;
        Color text=!enabled?new(dark?"8b7c6f":"a5998b"):on?dark&&!hover?new("201612"):white:ink;
        Put(face,s,x+(w-Len(face,s,size))/2,y+h/2+size*.36f,size,text);
        if(enabled)Link(box,s,a);
    }
    // Screens in the new layout draw in window coordinates.
    Action Fresh()=>page switch{7=>Home,0=>Orders,2=>PastOrders,1=>ledger?LedgerTab:moneyTab==1?LoanTab:moneyTab==2?InvestTab:MoneyTab,6=>rack?Shop:compareCompute?RentTab:MyServers,
        8 when scienceTab<2=>TeamTab,9=>JournalTab,3 when standings=>rivalTab==0?StudiosTab:rivalTab==2?MapTab:RatingTab,3 when !standings=>documents||w.Era()==0?CompaniesTab:comparing?CompareTab:NicheTab,4=>selling?SalesTabs:productMore&&LibraryHere.Length>0?ProductDetail:ProductsTab,
        10 when timeline=>HistoryTab,10 when w.Labs=>labTab==1?LabTab:Tree,12 when making&&w.Labs=>Workshop,12 when racing=>RaceDesk,12 when bargains=>LotTab,12 when report>=0=>ReportDesk,12 when !making=>MyModels,
        11 when section==2=>AppTab,11 when section==3=>Contracts,11 when section==4=>IncomeTab,11 when section==1=>Atlas,11=>LoanTab,_=>null};
    Vector2 Old=>Fresh()!=null?Vector2.Zero:new(-42,0);
    void Go(int tab){
        // The old five-step maker belongs to old campaigns.
        if(tab==5&&w.Labs){StartMaker(ForDocs);return;}
        racing=false;report=-1;
        locations=compareCompute=rack=ledger=productMore=orderMore=comparing=bargains=false;homeTab=moneyTab=labTab=0;decided=putOff=false;pastOrder=-1;goalView=-1;ownModel=-1;rivalTab=1;slide=null;if(tab==7)feed=0;if(tab==1)ledgerMode=0;
        if(tab==3)standings=true;
        if(tab==10)timeline=false;
        if(tab==5&&page!=5)step=Selected!=null?4:0;
        page=tab;scroll=0;expert=library=help=history=selling=making=documents=false;niche=-1;confirm="";picker=null;moving=wire=-1;
        if(page==11)SyncApp();
        if(page==9)archiveIndex=0;
        if(page==10&&w.Labs)yearView=Math.Min(w.LastYear,Origin.AddMinutes(w.Now).Year);
        else if(page==10){yearView=Math.Min(w.LastYear,Origin.AddMinutes(w.Now).Year);techNode=H.Routes(w.Now).First();if(w.Me.Build!=null)tech=w.Me.Build.Id;}
        if(page==8){scienceTab=w.Me.Active()!=null?2:0;personIndex=reportIndex=0;plus=0;}
        if(page==4){
            if(LibraryHere.Length==0&&w.Me.Models.Count>0)segment=w.Me.Models[^1].Field;
            OpenProduct(segment);
        }
        if(page==6&&H.Bays[bay]==null)bay=Math.Max(0,Array.FindIndex(H.Bays,b=>b!=null));
        if(page==6)selectedServer=H.Bays[bay]?.Model??H.Orders.Find(d=>d.Slot==bay)?.Model??selectedServer;
        if(page==0){
            slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),o=>o==Pending()));
            if(H.Get(node,w.Now).Block!="")node=H.Routes(w.Now).First();
        }
    }
    // The shop starts from a free place, the list of servers from a taken one.
    void OpenShop(){Go(6);rack=true;int free=Enumerable.Range(0,2).FirstOrDefault(i=>H.Bays[i]==null&&H.Orders.All(o=>o.Slot!=i),-1);if(free>=0){bay=free;return;}
        // Both places are taken: offer the fastest server on sale instead of the slowest one here.
        if(H.Bays.All(b=>b!=null)){bay=Hardware.Catalog[H.Bays[1].Model].Speed<Hardware.Catalog[H.Bays[0].Model].Speed?1:0;selectedServer=Enumerable.Range(0,Hardware.Catalog.Length).Where(i=>Hardware.Catalog[i].Release<=w.Now).MaxBy(i=>Hardware.Catalog[i].Speed);}
    }
    Fleet H=>w.Me.Hardware;
    bool Open(Request o)=>o.Due>w.Now&&!w.Me.Jobs.Any(j=>j.Plan.RequestId==o.Id);
}
