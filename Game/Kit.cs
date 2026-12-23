using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// Building blocks of the main screens: a list on the left, one drawing in the middle, live figures on the right.
public partial class Main {
    const int Top=112,High=585,ListX=-66,ListW=284,LiveX=962,LiveW=300;
    int listY,liveY,midX,midW;
    // The left list. Items go from the top, facts sit at the bottom.
    void List(string title){Panel(ListX,Top,ListW,High);T(title,ListX+18,Top+35,20,ink);listY=Top+50;}
    void Item(string title,string right,string sub,bool on,Action act,Color? tint=null,bool enabled=true,string name=null){
        int h=sub==""?46:62,x=ListX+14,w=ListW-28;var box=new Rect2(x,listY,w,h);bool hover=enabled&&box.HasPoint(pointer);
        Box(x,listY,w,h,on?pick:hover?over:panel,on||hover?copper:edge,12);
        if(on)Box(x,listY+9,4,h-18,copper,copper,2);
        int side=right==""?0:(int)Len(bold,right,14)+10;var color=enabled?ink:new Color("b3a899");
        if(side>0)Put(bold,right,x+w-side-2,listY+26,14,enabled?tint??dim:color);
        int size=Snug(bold,title,w-26-side,15);Put(bold,Cut(bold,title,w-26-side,size),x+14,listY+(sub==""?29:26),size,color);
        if(sub!="")Put(sans,Cut(sans,sub,w-26,14),x+14,listY+48,14,enabled?dim:color);
        if(enabled)Link(box,name??title,act);
        if(Len(bold,title,size)>w-26-side||Len(sans,sub,14)>w-26)Tip(x,listY,w,h,sub==""?title:title+". "+sub);
        listY+=h+8;
    }
    // The largest size, down to 13, at which the text still fits.
    static int Snug(Font face,string text,float width,int size){while(size>13&&Len(face,text,size)>width)size--;return size;}
    static string Cut(Font face,string text,float width,int size){
        if(Len(face,text,size)<=width)return text;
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
        Panel(x,Top,w,High);DrawTextureRect(Dawn,new Rect2(x+8,Top+8,w-16,High-16),false);
        midX=x+22;midW=w-44;
        int size=29;while(size>20&&Len(serif,title,size)>midW)size--;
        Put(serif,Cut(serif,title,midW,size),midX,Top+45,size,ink);
        return say==""?Top+64:Para(say,midX,Top+74,Math.Min(midW,720),16,tone??dim);
    }
    static GradientTexture2D dawn;
    static GradientTexture2D Dawn=>dawn??=new(){Width=256,Height=256,Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new(.5f,.5f),FillTo=new(.5f,0),
        Gradient=new(){Offsets=[0,1],Colors=[new Color("f6ecda"),new Color(.96f,.92f,.85f,0)]}};
    // Short facts under the drawing.
    void Strip(params (string Name,string Value,Color? Tint)[] cells){
        int y=Top+High-72,x=midX,w=midW/cells.Length;
        Box(midX,y,midW,56,panel,edge,12);
        for(int i=0;i<cells.Length;i++){
            if(i>0)R(x,y+1,1,54,edge);
            Put(sans,Cut(sans,cells[i].Name,w-22,14),x+13,y+22,14,dim);
            int size=16;while(size>13&&Len(bold,cells[i].Value,size)>w-22)size--;
            Put(bold,Cut(bold,cells[i].Value,w-22,size),x+13,y+44,size,cells[i].Tint??ink);
            if(Len(bold,cells[i].Value,13)>w-22)Tip(x,y,w,56,cells[i].Value);
            x+=w;
        }
    }

    // The right panel: figures that change while the player decides.
    void Live(string title){Panel(LiveX,Top,LiveW,High,true);int size=20;while(size>16&&Len(serif,title,size)>LiveW-36)size--;Put(serif,Cut(serif,title,LiveW-36,size),LiveX+18,Top+35,size,ink);liveY=Top+52;}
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
    void Twin(string first,string second,params (string Name,string A,string B,Color? TintA,Color? TintB)[] rows){
        int x=LiveX+18,w=LiveW-36,h=38+rows.Length*31;const int side=66;float half=(w-side)/2f;
        Box(x,liveY,w,h,coal,edge,12);
        for(int k=0;k<2;k++){string head=k==0?first:second;float right=x+side+half*(k+1)-10;int size=14;while(size>11&&Len(sans,head,size)>half-8)size--;Put(sans,head,right-Len(sans,head,size),liveY+25,size,dim);}
        int y=liveY+38;
        foreach(var r in rows){
            R(x+1,y-1,w-2,1,edge);Put(sans,r.Name,x+10,y+20,13,dim);
            for(int k=0;k<2;k++){string v=k==0?r.A:r.B;int size=15;while(size>11&&Len(mono,v,size)>half-14)size--;Put(mono,v,x+side+half*(k+1)-10-Len(mono,v,size),y+21,size,(k==0?r.TintA:r.TintB)??ink);}
            y+=31;
        }
        liveY+=h+12;
    }
    void SlideCard(string title,string value,int min,int max,int each,int now,Action<int> set,bool enabled=true){
        int x=LiveX+18,w=LiveW-36;Box(x,liveY,w,80,coal,edge,12);
        Put(bold,title,x+13,liveY+26,15,ink);Put(mono,value,x+w-13-Len(mono,value,16),liveY+27,16,ink);
        if(enabled)Slider(x+22,liveY+54,w-44,min,Math.Max(min+each,max),each,now,set);
        liveY+=92;
    }
    void Rows(string title,params (string Name,string Value,Color? Tint)[] rows){
        int x=LiveX+18,w=LiveW-36,head=title==""?6:36;Box(x,liveY,w,head+rows.Length*29+5,coal,edge,12);
        if(title!="")Put(bold,Cut(bold,title,w-26,15),x+13,liveY+25,15,ink);
        int y=liveY+head;
        foreach(var r in rows){
            if(y>liveY+6)R(x+13,y,w-26,1,edge);
            float side=Math.Min(Len(mono,r.Value,14),w-90);
            Put(sans,Cut(sans,r.Name,w-36-side,14),x+13,y+20,14,r.Tint==glow?glow:dim);Put(mono,Cut(mono,r.Value,w-90,14),x+w-13-side,y+20,14,r.Tint??ink);
            if(Len(sans,r.Name,14)>w-36-side)Tip(x,y,w,28,r.Name);
            y+=29;
        }
        liveY+=head+rows.Length*29+17;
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
        Put(bold,text,LiveX+18,liveY+15,15,box.HasPoint(pointer)?white:glow);Link(box,text,act);liveY+=32;
    }
    void LiveButton((string Text,Action Act,bool On) b){Button(b.Text,LiveX+18,liveY,LiveW-36,38,b.Act,false,b.On);liveY+=46;}
    void Say(string text,Color? tint=null){liveY=Para(text,LiveX+18,liveY+14,LiveW-36,14,tint??dim)-4;}

    // Drawings for the middle.
    void Columns(double[] values,string[] names,int y,int h,Func<double,string> show,int lit=-1){
        if(lit<0)lit=values.Length-1;
        double top=Math.Max(0,values.Max()),low=Math.Min(0,values.Min()),span=Math.Max(1,top-low);
        float zero=y+(float)(h*top/span),step=midW/(float)values.Length,w=Math.Min(56,step*.68f);
        for(int i=1;i<=3;i++)R(midX,y+h*i/3f-h/3f,midW,1,new Color("ebe2d2"));
        for(int i=0;i<values.Length;i++){
            float len=(float)(h*Math.Abs(values[i])/span),x=midX+step*i+(step-w)/2,at=values[i]>=0?zero-len:zero;bool on=i==lit;
            if(len>=1)Box(x,at,w,Math.Max(2,len),on?copper:values[i]<0?new Color("d8a493"):sand,on?copper:values[i]<0?new Color("d8a493"):sand,(int)Math.Min(6,len/2));
            Put(sans,names[i],x+(w-Len(sans,names[i],14))/2,y+h+24,14,dim);
            string v=show(values[i]);var area=new Rect2(midX+step*i,y,step,h);
            if(on||area.HasPoint(pointer))Put(bold,v,Math.Clamp(x+(w-Len(bold,v,15))/2,midX,midX+midW-Len(bold,v,15)),values[i]>=0?at-9:zero-9,15,ink);
        }
        R(midX,zero,midW,1,sand);
    }
    // Names on the left, bars, values on the right. A bar may run left of zero.
    void Bars((string Name,double Value,string Text,bool On)[] rows,int y,int gap=44,int names=180){
        double most=Math.Max(1,rows.Max(r=>Math.Abs(r.Value)));bool both=rows.Any(r=>r.Value<0);
        float left=midX+names,room=midW-names-140,zero=both?left+room/2:left;if(both){room/=2;R(zero,y-24,1,gap*rows.Length,sand);}
        foreach(var r in rows){
            float len=(float)(room*Math.Abs(r.Value)/most);var c=both?r.Value<0?new Color("bd6a57"):new Color("3f8d60"):r.On?copper:mark;
            Put(r.On?bold:sans,Cut(sans,r.Name,names-14,16),midX,y,16,ink);
            if(len>0)Box(r.Value<0?zero-len:zero,y-16,Math.Max(3,len),22,c,c,(int)Math.Min(6,len/2));
            Put(bold,r.Text,both?Math.Max(zero,r.Value<0?zero:zero+len)+10:midX+midW-Len(bold,r.Text,15),y,15,both?ink:r.On?ink:dim);
            y+=gap;
        }
    }
    void Ring(float x,float y,float r,double share,string text,string below){
        DrawArc(new(x,y),r,0,Mathf.Tau,96,new Color("e6dccb"),20,true);
        share=Math.Clamp(share,0,1);
        if(share>0)DrawArc(new(x,y),r,-Mathf.Pi/2,-Mathf.Pi/2+(float)(share*Mathf.Tau),96,copper,20,true);
        Put(serif,text,x-Len(serif,text,40)/2,y+10,40,ink);Put(sans,below,x-Len(sans,below,15)/2,y+36,15,dim);
    }
    // A network whose width follows the size of the model and whose outputs are its skills.
    void NetArt(int y,int h,int size,string[] outputs){
        for(int x=midX+10;x<midX+midW;x+=22)R(x,y,1,h,new Color("f0e6d6"));
        for(int v=y;v<=y+h;v+=22)R(midX,v,midW,1,new Color("f0e6d6"));
        int[] layers=size switch{0=>[2,4,4],1=>[3,5,5,5],2=>[4,6,6,6,6],_=>[4,7,7,7,7,7]};
        float step=(midW-230f)/layers.Length,mid=y+h/2f,gap=Math.Min(40,(h-30f)/layers.Max());
        Vector2 At(int l,int i,int n)=>new(midX+40+l*step,mid+(i-(n-1)/2f)*gap);
        var ends=outputs.Select((_,i)=>new Vector2(midX+40+layers.Length*step,mid+(i-(outputs.Length-1)/2f)*Math.Min(38,(h-20f)/outputs.Length))).ToArray();
        var wire=new Color("dcb89c",.75f);
        for(int l=0;l<layers.Length;l++)for(int i=0;i<layers[l];i++){
            var from=At(l,i,layers[l]);
            if(l+1<layers.Length)for(int k=0;k<layers[l+1];k++)DrawLine(from,At(l+1,k,layers[l+1]),wire,1,true);
            else foreach(var e in ends)DrawLine(from,e,wire,1,true);
        }
        for(int l=0;l<layers.Length;l++)for(int i=0;i<layers[l];i++){var p=At(l,i,layers[l]);Box(p.X-9,p.Y-9,18,18,panel,copper,5,2);}
        for(int i=0;i<ends.Length;i++){Box(ends[i].X-10,ends[i].Y-10,20,20,copper,copper,5);Put(sans,outputs[i],ends[i].X+20,ends[i].Y+6,17,ink);}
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
        R(midX,y+h-1,midW,1,new Color("e9dfcf"));if(act!=null)Link(box,name,act);return hover;
    }
    // Two clicks for steps that cost money or cannot be taken back.
    (string,Action,bool) Sure(string code,string text,Func<bool> act,bool enabled=true)=>(confirm==code?"Подтвердить: "+text:text,()=>{
        if(confirm!=code){confirm=code;note="Нажмите ещё раз, чтобы подтвердить.";return;}
        confirm="";note=act()?"Готово.":"Сейчас это невозможно. Проверьте деньги и сроки.";},enabled&&!w.Over);
    static string Short(int n)=>Math.Abs(n)>=1000000?(n/1000000d).ToString("0.0#",Ru)+" млн $":Math.Abs(n)>=100000?(n/1000)+" тыс. $":Cash(n);
    static readonly System.Globalization.CultureInfo Ru=System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
    static string Brief(int time){var d=Calendar_.AddMinutes(time);return d.Day+" "+new[]{"янв","фев","мар","апр","мая","июн","июл","авг","сен","окт","ноя","дек"}[d.Month-1];}
    static DateTime Calendar_=>Singularity.Race.Calendar.Origin;
    static string MonthTick(int period)=>new[]{"янв","фев","мар","апр","май","июн","июл","авг","сен","окт","ноя","дек"}[period%12];
    static Color? Tone(int value)=>value<0?gold:value>0?cyan:null;
}
