using Godot;
using System;
public partial class Main {
    Vector2 windowShift,dragAnchor;
    bool dragging,wide;
    float Zoom=>wide?.94f:.87f;
    Vector2 WindowOrigin=>new Vector2(640*(1-Zoom),420-396*Zoom)+windowShift;
    Transform2D Pane=>new(new Vector2(Zoom,0),new Vector2(0,Zoom),WindowOrigin);
    Vector2 ScreenClick(int x,int y)=>Position+(page==7||x<0||y<74?new Vector2(x,y):Pane*new Vector2(x,y));
    public override void _Input(InputEvent e){
        e=e.XformedBy(new Transform2D(0,-Position));
        if(page!=7&&e is InputEventMouse m){
            if(dragging){
                if(m is InputEventMouseButton release&&!release.Pressed)dragging=false;
                else windowShift=(m.Position-dragAnchor).Clamp(new Vector2(-68,-29),new Vector2(68,29));
                return;
            }
            if(m.Position.X>=0&&m.Position.Y>=73||moving>=0||wire>=0){
                var local=e.XformedBy(Pane.AffineInverse());
                var pos=((InputEventMouse)local).Position;
                if(!guide&&!reset&&picker==null&&pos.Y<78&&moving<0&&wire<0){
                    pointer=pos;
                    if(m is InputEventMouseButton b&&b.Pressed&&b.ButtonIndex==MouseButton.Left){
                        if(pos.Y<36||pos.X<12||pos.X>1268)return;
                        if(pos.X>=1205){Go(7);Save();hit.Clear();}
                        else if(pos.X>=1148||b.DoubleClick){wide=!wide;windowShift=Vector2.Zero;}
                        else if(!wide){dragAnchor=m.Position-windowShift;dragging=true;}
                    }
                    return;
                }
                if((pos.X<10||pos.X>1270||pos.Y>764)&&moving<0&&wire<0)return;
                e=local;
            }
        }
        LocalInput(e);
    }
    void Window(){
        var n=hit.Count;
        var current=page;
        var tip=hint;
        page=7;Home();page=current;
        hit.RemoveRange(n,hit.Count-n);hint=tip;
        R(0,73,1280,695,new Color(0,0,0,.62f));
        DrawSetTransformMatrix(Pane);
        Box(13,42,1260,723,new("060910"),new("060910"),14);
        Box(10,36,1260,725,navy,new("45617c"),12);
        Box(11,37,1258,42,new("243449"),new("243449"),10);
        R(30,48,5,21,Accent);
        T("SINGULARITY    /    "+Rooms[page].ToUpperInvariant(),48,64,16,ink);
        T(wide?"Обычный размер":"Перетащите за заголовок",916,63,14,dim);
        T(wide?"−":"□",1163,66,23,ink);T("×",1225,66,26,ink);
    }
    async void WindowTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        async System.Threading.Tasks.Task Click(int x,int y){
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            _Input(new InputEventMouseButton{Position=ScreenClick(x,y),ButtonIndex=MouseButton.Left,Pressed=true});
        }
        await Click(-110,180);
        var title=Position+Pane*new Vector2(192,56);
        _Input(new InputEventMouseButton{Position=title,ButtonIndex=MouseButton.Left,Pressed=true});
        _Input(new InputEventMouseMotion{Position=title+new Vector2(38,-12)});
        _Input(new InputEventMouseButton{Position=title,ButtonIndex=MouseButton.Left,Pressed=false});
        bool ok=windowShift.X>35;
        await Click(850,109);await Click(216,617);ok&=step==3&&D.Corpus.Dialogue==39;
        void TitleButton(int x)=>_Input(new InputEventMouseButton{Position=Position+Pane*new Vector2(x,55),ButtonIndex=MouseButton.Left,Pressed=true});
        TitleButton(1166);ok&=wide;
        await Click(362,479);ok&=D.Tokens==23;
        TitleButton(1231);ok&=page==7;
        await Click(-105,268);await Click(137,668);ok&=compareCompute;
        await Click(1160,324);ok&=page==5&&step==4;
        await Click(-102,588);await Click(350,172);await Click(697,669);ok&=locations;
        await Click(1160,362);ok&=!locations&&section==1;
        GD.Print("Window movement, zoom, mix, arrows, close, cloud, locations: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
