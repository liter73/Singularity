using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// Parts of the pages outside a campaign: lines to type in, rows of answers and settings with a short explanation.
public partial class Main {
    // A line that a player fills in. One of them at a time listens to the keys.
    sealed record Blank(Func<string> Get,Action<string> Set,int Limit,Action Enter);
    readonly Dictionary<string,Blank> blanks=new(); // the lines on the screen now
    readonly List<string> blankOrder=new();
    string typing="";
    int caret;
    void Field(string name,int x,int y,int w,int h,Func<string> get,Action<string> set,int limit,string empty="",Action enter=null,bool secret=false,bool enabled=true){
        string text=get();bool on=enabled&&typing==name;var box=new Rect2(x,y,w,h);bool hover=enabled&&box.HasPoint(pointer);
        if(enabled&&blanks.TryAdd(name,new(get,set,limit,enter)))blankOrder.Add(name);
        Box(x,y,w,h,on?panel:navy,on||hover?copper:edge,8,on?2:1);
        string shown=secret?new string('•',text.Length):text;int size=h>=44?18:16,at=Math.Clamp(caret,0,shown.Length),from=0;float room=w-28,line=y+h/2f+size*.36f;
        // A long line moves under its frame, so that the place of typing stays in sight.
        if(on)while(from<at&&Len(sans,Raw(shown[from..at]),size)>room-4)from++;
        string part=shown[from..];while(part!=""&&Len(sans,Raw(part),size)>room)part=part[..^1];
        if(text==""&&empty!="")Put(sans,Cut(sans,empty,room,size),x+14,line,size,faint);else Put(sans,Raw(part),x+14,line,size,enabled?ink:dim);
        if(on&&((int)(t*2)%2==0||preview))R(x+14+(at>from?Len(sans,Raw(shown[from..at]),size):0),y+h*.22f,2,h*.56f,copper);
        if(!enabled)return;
        float left=x+14,at0=shift.X,zoom0=zoom;Link(box,name,()=>{
            typing=name;caret=from;float near=(mouse.X-at0)/zoom0-left;
            while(caret<shown.Length&&Len(sans,Raw(shown[from..(caret+1)]),size)-Len(sans,Raw(shown[caret..(caret+1)]),size)/2<near)caret++;
        });
    }
    // The key goes to the line, if one listens.
    bool TypeKey(InputEventKey key){
        if(!key.Pressed||typing==""||!blanks.TryGetValue(typing,out var b))return false;
        string text=b.Get();caret=Math.Clamp(caret,0,text.Length);
        void Write(string s){foreach(char c in s)if(c>=32&&text.Length<b.Limit)text=text.Insert(caret++,c.ToString());b.Set(text);}
        if(key.IsCommandOrControlPressed()&&!key.AltPressed){
            if(key.Keycode==Key.V||key.PhysicalKeycode==Key.V)Write(DisplayServer.ClipboardGet());
            else if(key.Keycode==Key.C||key.PhysicalKeycode==Key.C)DisplayServer.ClipboardSet(text);
            else if(key.Keycode==Key.Backspace){b.Set(text[caret..]);caret=0;}
            return true;
        }
        switch(key.Keycode){
            case Key.Escape:typing="";break;
            case Key.Enter or Key.KpEnter:if(b.Enter!=null)b.Enter();else typing="";break;
            case Key.Tab:int at=blankOrder.IndexOf(typing),n=blankOrder.Count;typing=blankOrder[(at+(key.ShiftPressed?n-1:1))%n];caret=int.MaxValue;break;
            case Key.Backspace:if(caret>0){b.Set(text.Remove(caret-1,1));caret--;}break;
            case Key.Delete:if(caret<text.Length)b.Set(text.Remove(caret,1));break;
            case Key.Left:caret=Math.Max(0,caret-1);break;
            case Key.Right:caret=Math.Min(text.Length,caret+1);break;
            case Key.Home:caret=0;break;
            case Key.End:caret=text.Length;break;
            default:if(key.Unicode>=32&&key.Unicode<0x10000)Write(((char)key.Unicode).ToString());break;
        }
        return true;
    }
    void Fill(string name){typing=name;caret=int.MaxValue;}

    // One answer out of several, side by side in one frame. Somebody who may only look still sees which one it is.
    void Answers(string name,int x,int y,int w,int h,string[] answers,int now,Action<int> set,bool enabled=true,Func<int,string> say=null){
        // Longer answers take more room, the air around them is the same.
        Box(x,y,w,h,navy,edge,8);int size=15;while(size>11&&answers.Sum(a=>Len(bold,a,size))>w-4-answers.Length*12)size--;
        float air=(w-4-answers.Sum(a=>Len(bold,a,size)))/answers.Length,left=x+2;
        for(int i=0;i<answers.Length;i++){
            float part=Len(bold,answers[i],size)+air;int k=i;var box=new Rect2(left,y+2,part,h-4);left+=part;bool on=i==now,hover=enabled&&!on&&box.HasPoint(pointer);
            if(on)Box(box.Position.X,box.Position.Y,box.Size.X,box.Size.Y,enabled?copper:pick,enabled?copper:pick,6);
            else if(hover)Box(box.Position.X,box.Position.Y,box.Size.X,box.Size.Y,over,over,6);
            if(i>0&&i!=now&&i-1!=now)R(box.Position.X,y+9,1,h-18,edge);
            var face=on?bold:sans;var color=on?enabled?OnFill(Night(box.GetCenter().X,box.GetCenter().Y)?Evening(copper):copper):ink:enabled?hover?ink:dim:faint;
            Put(face,answers[i],box.Position.X+(part-Len(face,answers[i],size))/2,y+h/2f+size*.36f,size,color);
            if(say!=null&&say(i) is {Length:>0} about)Tip((int)box.Position.X,y,(int)part,h,about);
            if(enabled)Link(box,name+": "+answers[i],()=>set(k));
        }
    }

    // Rows of a page with settings: a name and what it changes on the left, the answer on the right.
    int rowX,rowW,rowY;
    void RowsAt(int x,int y,int w){rowX=x;rowY=y;rowW=w;}
    int Asked(string name,string say,int side,int step){
        int wide=rowW-side-28;Put(bold,Cut(bold,name,wide,16),rowX,rowY+(say==""?25:18),16,ink);
        if(say!="")Para(say,rowX,rowY+39,wide,14,dim);
        int y=rowY;rowY+=step;R(rowX,rowY-9,rowW,1,rule);return y;
    }
    void RowOf(string name,string say,string[] answers,int now,Action<int> set,int side=360,bool enabled=true,int step=68){int y=Asked(name,say,side,step);Answers(name,rowX+rowW-side,y+2,side,38,answers,now,set,enabled);}
    void RowYes(string name,string say,bool now,Action<bool> set,bool enabled=true,int step=68)=>RowOf(name,say,["Нет","Да"],now?1:0,i=>set(i==1),150,enabled,step);
    void RowLevel(string name,string say,int now,Action<int> set,int step=68){
        int y=Asked(name,say,360,step),x=rowX+rowW-360;string text=now==0?"выключено":now+" %";
        Slider(x+12,y+21,250,0,100,5,now,v=>{if(v!=now)set(v);});Put(bold,text,rowX+rowW-Len(bold,text,15),y+27,15,now==0?dim:ink);
    }
    void RowButton(string name,string say,string button,Action act,bool enabled=true,int side=220,int step=68){int y=Asked(name,say,side,step);Button(button,rowX+rowW-side,y+2,side,38,act,false,enabled);}
    void RowField(string name,string say,Func<string> get,Action<string> set,int limit,string empty="",int side=360,int step=68){int y=Asked(name,say,side,step);Field(name,rowX+rowW-side,y+2,side,38,get,set,limit,empty);}
    // A quiet heading inside a page.
    void Chapter(string name){rowY+=6;Put(bold,name,rowX,rowY+14,15,copper);rowY+=34;}

    // A word that leads somewhere, without a frame.
    void Word(string text,int x,int y,int size,Action act,Color? tint=null){
        float w=Len(bold,text,size);var box=new Rect2(x-6,y-size-6,w+12,size+16);bool hover=box.HasPoint(pointer);
        Put(bold,text,x,y,size,hover?deep:tint??copper);if(hover)R(x,y+5,w,1,deep);Link(box,text,act);
    }
}
