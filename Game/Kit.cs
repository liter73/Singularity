using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// Building blocks of the main screens: a list on the left, one drawing in the middle, live figures on the right.
public partial class Main {
    const int Top=112,High=585,ListX=-66,ListW=284,LiveX=962,LiveW=300;
    int listY,liveY,midX,midW,liveBelow; // liveBelow: what a long list must leave free under itself
    // The left list. Items go from the top, facts sit at the bottom.
    void List(string title){Panel(ListX,Top,ListW,High);T(title,ListX+18,Top+35,20,ink);listY=Top+50;}
    void Item(string title,string right,string sub,bool on,Action act,Color? tint=null,bool enabled=true,string name=null){
        int h=sub==""?46:62,x=ListX+14,w=ListW-28;var box=new Rect2(x,listY,w,h);bool hover=enabled&&box.HasPoint(pointer);
        Box(x,listY,w,h,on?pick:hover?over:panel,on||hover?copper:edge,12);
        if(on)Box(x,listY+9,4,h-18,copper,copper,2);
        int side=right==""?0:(int)Len(bold,right,14)+10;var color=enabled?ink:faint;
        if(side>0)Put(bold,right,x+w-side-2,listY+26,14,enabled?tint??dim:color);
        int size=Snug(bold,title,w-26-side,15);Put(bold,Cut(bold,title,w-26-side,size),x+14,listY+(sub==""?29:26),size,color);
        if(sub!="")Put(sans,Cut(sans,sub,w-26,14),x+14,listY+48,14,enabled?dim:color);
        if(enabled)Link(box,name??title,act);
        if(Len(bold,title,size)>w-26-side||Len(sans,sub,14)>w-26)Tip(x,listY,w,h,sub==""?title:title+". "+sub);
        listY+=h+8;
    }
    // The thickness of a thin line: always whole pixels of the screen. In a small window a line of one point could fall between two of them and vanish.
    float Hair{get{float k=zoom*GetViewport().GetFinalTransform().Scale.X;return Math.Max(1,MathF.Round(k))/k;}}
    // The largest size, down to 12, at which the text still fits.
    static int Snug(Font face,string text,float width,int size){while(size>12&&Len(face,text,size)>width)size--;return size;}
    static string Cut(Font face,string text,float width,int size){
        text=Speak(text);if(Len(face,text,size)<=width)return text;
        while(text.Length>1&&Len(face,text+"…",size)>width)text=text[..^1];
        return text.TrimEnd(' ',',','.')+"…";
    }
    // Turns the pages of a long list. Returns the first item to show.
    int Turn(int count,int per,int x,int y){
        int last=Math.Max(0,(count-1)/per);scroll=Math.Clamp(scroll,0,last);
        if(last>0){
            Button("‹",x,y,44,34,()=>scroll--,false,scroll>0);Button("›",x+52,y,44,34,()=>scroll++,false,scroll<last);
            Put(sans,$"{scroll+1} из {last+1}",x+108,y+22,14,dim);
        }
        return scroll*per;
    }
    void Facts(string title,params (string Name,string Value)[] rows){
        int x=ListX+18,y=Top+High-20-rows.Length*31;
        Put(bold,title,x,y-10,15,ink);
        foreach(var (name,value) in rows){
            R(x,y,ListW-36,1,edge);float side=Math.Min(Len(bold,value,14),150);
            Put(sans,Cut(sans,name,ListW-46-side,14),x,y+21,14,dim);Put(bold,Cut(bold,value,150,14),x+ListW-36-side,y+21,14,ink);y+=31;
        }
    }
    // The middle. Without a list it also takes its place. Returns the first free line.
    int Mid(string title,string say,bool wide=false,Color? tone=null){
        int x=wide?ListX:ListX+ListW+16,w=LiveX-16-x;
        Panel(x,Top,w,High);
        midX=x+22;midW=w-44;
        int size=25;while(size>18&&Len(bold,title,size)>midW)size--;
        Put(bold,Cut(bold,title,midW,size),midX,Top+45,size,ink);
        return say==""?Top+64:Para(say,midX,Top+74,Math.Min(midW,720),16,tone??dim);
    }
    // Short facts under the drawing.
    void Strip(params (string Name,string Value,Color? Tint)[] cells){
        int y=Top+High-72,x=midX,w=midW/cells.Length;
        Box(midX,y,midW,56,panel,edge,12);
        for(int i=0;i<cells.Length;i++){
            if(i>0)R(x,y+1,1,54,edge);
            int small=Snug(sans,cells[i].Name,w-22,14);Put(sans,Cut(sans,cells[i].Name,w-22,small),x+13,y+22,small,dim);
            int size=16;while(size>13&&Len(bold,cells[i].Value,size)>w-22)size--;
            Put(bold,Cut(bold,cells[i].Value,w-22,size),x+13,y+44,size,cells[i].Tint??ink);
            if(Len(bold,cells[i].Value,13)>w-22)Tip(x,y,w,56,cells[i].Value);
            x+=w;
        }
    }

    // The right panel: figures that change while the player decides.
    void Live(string title){Panel(LiveX,Top,LiveW,High,true);int size=20;while(size>16&&Len(bold,title,size)>LiveW-36)size--;Put(bold,Cut(bold,title,LiveW-36,size),LiveX+18,Top+35,size,ink);liveY=Top+52;}
    void Stats(params (string Name,string Value,Color? Tint)[] cells){
        int x=LiveX+18,w=(LiveW-36)/2,rows=(cells.Length+1)/2;
        Box(x,liveY,w*2,rows*62,coal,edge,12);R(x+w,liveY+1,1,rows*62-2,edge);
        for(int i=0;i<cells.Length;i++){
            int cx=x+i%2*w,cy=liveY+i/2*62;var c=cells[i];
            if(i%2==0&&i>0)R(x+1,cy,w*2-2,1,edge);
            int label=Snug(sans,c.Name,w-20,14);Put(sans,Cut(sans,c.Name,w-20,label),cx+12,cy+24,label,dim);
            int size=18;while(size>12&&Len(mono,c.Value,size)>w-20)size--;
            Put(mono,Cut(mono,c.Value,w-20,size),cx+12,cy+48,size,c.Tint??ink);
        }
        liveY+=rows*62+12;
    }
    // The same figures at two moments, side by side: soon and later, or now and after a change.
    void Twin(string first,string second,params (string Name,string A,string B,Color? TintA,Color? TintB)[] rows)=>Pair("",66,first,second,rows);
    void Pair(string unit,int side,string first,string second,(string Name,string A,string B,Color? TintA,Color? TintB)[] rows){
        side=Math.Max(side,(int)rows.Max(r=>Len(sans,r.Name,13))+14);int x=LiveX+18,w=LiveW-36,h=38+rows.Length*31;float half=(w-side)/2f;
        Box(x,liveY,w,h,coal,edge,12);if(unit!="")Put(sans,unit,x+10,liveY+25,13,dim);
        for(int k=0;k<2;k++){string head=k==0?first:second;float right=x+side+half*(k+1)-10;int size=14;while(size>11&&Len(sans,head,size)>half-8)size--;Put(sans,head,right-Len(sans,head,size),liveY+25,size,dim);}
        int y=liveY+38;
        foreach(var r in rows){
            R(x+1,y-1,w-2,1,edge);Put(sans,r.Name,x+10,y+20,13,dim);
            for(int k=0;k<2;k++){string v=k==0?r.A:r.B;int size=15;while(size>11&&Len(mono,v,size)>half-13)size--;Put(mono,v,x+side+half*(k+1)-10-Len(mono,v,size),y+21,size,(k==0?r.TintA:r.TintB)??ink);}
            y+=31;
        }
        liveY+=h+12;
    }
    void SlideCard(string title,string value,int min,int max,int each,int now,Action<int> set,bool enabled=true){
        int x=LiveX+18,w=LiveW-36;Box(x,liveY,w,enabled?80:42,coal,edge,12);
        Put(bold,title,x+13,liveY+26,15,ink);Put(mono,value,x+w-13-Len(mono,value,16),liveY+27,16,ink);
        if(enabled)Slider(x+22,liveY+54,w-44,min,Math.Max(min+each,max),each,now,set);
        liveY+=enabled?92:54;
    }
    void Rows(string title,params (string Name,string Value,Color? Tint)[] rows){
        // A match has more studios than a campaign: its long lists get lower lines and stay inside the panel.
        int x=LiveX+18,w=LiveW-36,head=title==""?6:36,line=rows.Length>9?Math.Clamp((Top+High-16-liveBelow-liveY-head-5)/rows.Length,21,29):29;Box(x,liveY,w,head+rows.Length*line+5,coal,edge,12);
        if(title!="")Put(bold,Cut(bold,title,w-26,15),x+13,liveY+25,15,ink);
        int y=liveY+head;
        foreach(var r in rows){
            if(y>liveY+6)R(x+13,y,w-26,1,edge);
            float side=Math.Min(Len(mono,r.Value,14),w-90);
            Put(sans,Cut(sans,r.Name,w-36-side,14),x+13,y+(line+11)/2,14,r.Tint==glow?glow:dim);Put(mono,Cut(mono,r.Value,w-90,14),x+w-13-side,y+(line+11)/2,14,r.Tint??ink);
            if(Len(sans,r.Name,14)>w-36-side)Tip(x,y,w,line-1,r.Name);
            y+=line;
        }
        liveY+=head+rows.Length*line+17;
    }
    // One of several, for example an advertising budget or the pace of the laboratory.
    void Choice(string title,string[] options,int now,Action<int> set,bool enabled=true){
        int x=LiveX+18,w=LiveW-36,part=(w-26-(options.Length-1)*6)/options.Length;Box(x,liveY,w,82,coal,edge,12);
        Put(bold,title,x+13,liveY+25,15,ink);
        for(int i=0;i<options.Length;i++){int k=i;Button(options[i],x+13+i*(part+6),liveY+37,part,34,()=>set(k),now==i,enabled);}
        liveY+=94;
    }
    // Arrows around a name: which model or server the figures are about.
    void Picker(string title,string value,int count,Action<int> turn){
        int x=LiveX+18,w=LiveW-36;Box(x,liveY,w,62,coal,edge,12);
        Put(sans,title,x+58,liveY+23,14,dim);Put(bold,Cut(bold,value,w-116,15),x+58,liveY+45,15,ink);
        if(Len(bold,value,15)>w-116)Tip(x+50,liveY,w-100,62,value);
        Button("‹",x+9,liveY+13,38,36,()=>turn(-1),false,count>1);Button("›",x+w-47,liveY+13,38,36,()=>turn(1),false,count>1);
        liveY+=74;
    }
    void LiveLink(string text,Action act){
        var box=new Rect2(LiveX+14,liveY-4,Len(bold,text,15)+12,28);
        Put(bold,text,LiveX+18,liveY+15,15,box.HasPoint(pointer)?onNight:glow);Link(box,text,act);liveY+=32;
    }
    void LiveButton((string Text,Action Act,bool On) b){Button(b.Text,LiveX+18,liveY,LiveW-36,38,b.Act,false,b.On);liveY+=46;}
    void Say(string text,Color? tint=null){liveY=Para(text,LiveX+18,liveY+14,LiveW-36,14,tint??dim)-4;}

    // Drawings for the middle.
    void Columns(double[] values,string[] names,int y,int h,Func<double,string> show,int lit=-1){
        if(lit<0)lit=values.Length-1;
        double top=Math.Max(0,values.Max()),low=Math.Min(0,values.Min()),span=Math.Max(1,top-low);
        float zero=y+(float)(h*top/span),step=midW/(float)values.Length,w=Math.Min(56,step*.68f);var labels=new List<(string,float,float)>();
        for(int i=1;i<=3;i++)R(midX,y+h*i/3f-h/3f,midW,1,rule);
        for(int i=0;i<values.Length;i++){
            float len=(float)(h*Math.Abs(values[i])/span),x=midX+step*i+(step-w)/2,at=values[i]>=0?zero-len:zero;bool on=i==lit;
            if(len>=1)Box(x,at,w,Math.Max(2,len),on?copper:values[i]<0?blush:sand,on?copper:values[i]<0?blush:sand,(int)Math.Min(6,len/2));
            Put(sans,names[i],x+(w-Len(sans,names[i],14))/2,y+h+24,14,dim);
            string v=show(values[i]);var area=new Rect2(midX+step*i,y,step,h);
            if(!on&&!area.HasPoint(pointer))continue;
            // The value stands above every column that it covers.
            float wide=Len(bold,v,15),left=Math.Clamp(x+(w-wide)/2,midX,midX+midW-wide),above=zero;
            for(int k=0;k<values.Length;k++){float side=midX+step*k+(step-w)/2;if(side<left+wide&&side+w>left)above=Math.Min(above,zero-(float)(h*Math.Max(0,values[k])/span));}
            labels.Add((v,left,above-9));
        }
        foreach(var (v,left,at) in labels)Put(bold,v,left,at,15,ink);
        R(midX,zero,midW,1,sand);
    }
    // Names on the left, bars, values on the right. A bar may run left of zero.
    void Bars((string Name,double Value,string Text,bool On)[] rows,int y,int gap=44,int names=180){
        double most=Math.Max(1,rows.Max(r=>Math.Abs(r.Value)));bool both=rows.Any(r=>r.Value<0);
        float left=midX+names,room=midW-names-140,zero=both?left+room/2:left;if(both){room/=2;R(zero,y-24,1,gap*rows.Length,sand);}
        foreach(var r in rows){
            float len=(float)(room*Math.Abs(r.Value)/most);var c=both?r.Value<0?brick:leaf:r.On?copper:mark;
            Put(r.On?bold:sans,Cut(sans,r.Name,names-14,16),midX,y,16,ink);
            if(len>0)Box(r.Value<0?zero-len:zero,y-16,Math.Max(3,len),22,c,c,(int)Math.Min(6,len/2));
            Put(bold,r.Text,both?Math.Max(zero,r.Value<0?zero:zero+len)+10:midX+midW-Len(bold,r.Text,15),y,15,both?ink:r.On?ink:dim);
            y+=gap;
        }
    }
    void Ring(float x,float y,float r,double share,string text,string below){
        DrawArc(new(x,y),r,0,Mathf.Tau,96,track,20,true);
        share=Math.Clamp(share,0,1);
        if(share>0)DrawArc(new(x,y),r,-Mathf.Pi/2,-Mathf.Pi/2+(float)(share*Mathf.Tau),96,copper,20,true);
        Put(bold,text,x-Len(bold,text,40)/2,y+10,40,ink);Put(sans,below,x-Len(sans,below,15)/2,y+36,15,dim);
    }
    // Table columns: a name, the left edge and whether numbers are set to the right edge at that point.
    void Heads(int y,params (string Name,int X,bool Right)[] heads){
        foreach(var h in heads)Put(sans,h.Name,midX+h.X-(h.Right?Len(sans,h.Name,14):0),y,14,dim);
        R(midX,y+12,midW,1,edge);
    }
    void Cell(string text,int x,int y,bool right=false,Color? tint=null,bool strong=false,int width=999){
        var face=strong?bold:sans;text=Cut(face,text,width,16);Put(face,text,midX+x-(right?Len(face,text,16):0),y,16,tint??ink);
    }
    bool RowBox(int y,int h,string name,Action act){
        var box=new Rect2(midX-8,y,midW+16,h);bool hover=act!=null&&box.HasPoint(pointer);
        if(hover)Box(box.Position.X,y+1,box.Size.X,h-2,over,over,8);
        R(midX,y+h-1,midW,1,rule);if(act!=null)Link(box,name,act);return hover;
    }
    static readonly System.Globalization.CultureInfo Ru=System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
    static string MonthTick(int period)=>new[]{"янв","фев","мар","апр","май","июн","июл","авг","сен","окт","ноя","дек"}[period%12];
}
