using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// Finished campaigns and matches: the table with the records of every start, and one campaign next to those of friends who have played the same world.
public partial class Main {
    int pastKind,pastAt=-1,friendAt; // the shelf of the table, the open campaign, the friend beside it
    string lineDraft="",lineSay="";
    static readonly string[] PastKinds=["Все",..Starts.All.Select(s=>s.Name),"Сетевые"];
    bool Shelved(Past p)=>pastKind==0||(pastKind==PastKinds.Length-1?!Solo(p):Solo(p)&&(int)p.Mode==pastKind-1);
    void DrawPasts(){
        if(pastAt>=pasts.Count)pastAt=-1;if(pastAt>=0){DrawPast(pasts[pastAt]);return;}
        PageHead("Итоги партий","Лучшие сверху. Нажмите на партию, чтобы сравнить её с итогом друга.");Panel(PageX,150,PageW,650);midX=PageX+28;midW=PageW-56;
        Answers("Показать",midX,170,midW,38,PastKinds,pastKind,i=>{pastKind=i;scroll=0;});
        var all=pasts.Where(Shelved).OrderBy(p=>p.Closed).ThenByDescending(p=>p.Stake).ToArray();
        if(all.Length==0){Put(bold,pasts.Count==0?"Законченных партий пока нет":"Таких партий пока нет",midX,252,20,ink);Para("Партия попадёт сюда, когда закончится 2030 год или когда студия закроется.",midX,282,620,16,dim);return;}
        var ended=all.Where(p=>!p.Closed).ToArray();int part=midW/4,at=midX;
        foreach(var (name,value) in new[]{("Партий",Num(all.Length)),("Побед",Num(all.Count(Win))),("Лучшая доля основателей",ended.Length>0?Usd(ended.Max(p=>p.Stake)):"—"),("Самая большая модель",all.Max(p=>p.Largest) is >0 and var most?Params(most):"—")}){Put(sans,name,at,240,14,dim);Put(bold,value,at,268,22,ink);at+=part;}
        const int per=9;int first=Turn(all.Length,per,midX,752),y=312;
        Heads(y,("Место",0,false),("Студия",70,false),("Партия",330,false),("Моделей",676,true),("Крупнейшая",812,true),("Доля основателей",978,true),("Когда",midW,true));
        foreach(var p in all.Skip(first).Take(per)){
            y+=46;bool open=p.Line!="";string with=Solo(p)?Starts.Of(p.Mode).Name+(p.Friends is {Length:>0} f?", итогов друзей: "+f.Length:""):p.With;
            if(open){var box=new Rect2(midX-10,y-29,midW+20,44);if(box.HasPoint(pointer))Box(midX-10,y-29,midW+20,44,over,over,8);int k=pasts.IndexOf(p);Link(box,"Итог: "+p.Name,()=>OpenPast(k));}
            Put(bold,p.Closed?"—":p.Won&&!Solo(p)?"1":p.Place.ToString(),midX+4,y,19,Win(p)?copper:ink);Cell(p.Name,70,y,false,null,true,244);Cell(with,330,y,false,dim,false,Len(sans,with,16)>250?250:270);
            Cell(Num(p.Models),676,y,true);Cell(p.Largest>0?Params(p.Largest):"—",812,y,true);Cell(p.Closed?"закрылась":Usd(p.Stake),978,y,true,p.Closed?dim:null);Cell(p.Day,midW,y,true,dim);R(midX,y+16,midW,1,rule);
        }
    }
    static bool Win(Past p)=>Solo(p)?p.Place==1&&!p.Closed:p.Won;
    void OpenPast(int at){pastAt=at;friendAt=0;lineDraft=lineSay=settled=typing="";}
    // From the last screen of a campaign to its page.
    void ShowEnd(){
        string line=Epilogue.Of(g).Encode();ReadPasts();if(pasts.All(p=>p.Line!=line))KeepPast();Welcome(Page.Past);OpenPast(pasts.FindLastIndex(p=>p.Line==line));
    }
    // A letter to a friend: words for people and the line for the game.
    static string Letter(Epilogue e)=>Speak($"Мой итог в Singularity: {(e.Closed?"студия закрылась в "+In(e.Month):$"{e.Place}-е место из {e.Among}, доля основателей {Usd(e.Stake)}")}. Код мира {CodeOf(e)}.")+" "+e.Encode();
    static string CodeOf(Epilogue e)=>Codes.Write(new(e.Mode,e.Purse,e.Seed));
    static Epilogue[] Friends_(Past p)=>(p.Friends??[]).Select(Epilogue.Read).Where(e=>e!=null).ToArray();
    // Why a line of a friend does not fit, or nothing.
    static string FriendBlock(Epilogue mine,Past p,string text)=>Epilogue.Read(text) is not {} e?"Это не строка с итогом партии. Она начинается и кончается квадратной скобкой":!mine.Same(e)?$"Это итог другой партии, её код {CodeOf(e)}":
        e.Encode()==mine.Encode()?"Это ваш собственный итог":(p.Friends??[]).Any(f=>Epilogue.Read(f)?.Encode()==e.Encode())?"Этот итог уже добавлен":p.Friends is {Length:>=4}?"Больше четырёх итогов на графике не поместится":"";
    void AddFriend(){
        var p=pasts[pastAt];var mine=Epilogue.Read(p.Line);lineSay=FriendBlock(mine,p,lineDraft);if(lineSay!=""){lineSay+=".";return;}
        var e=Epilogue.Read(lineDraft);pasts[pastAt]=p with{Friends=[..p.Friends??[],e.Encode()]};friendAt=pasts[pastAt].Friends.Length-1;lineDraft=typing="";lineSay=$"Итог студии «{e.Name}» добавлен.";KeepPasts();
    }
    void DrawPast(Past p){
        var mine=Epilogue.Read(p.Line);if(mine==null){pastAt=-1;return;}
        var friends=Friends_(p);friendAt=Math.Clamp(friendAt,0,Math.Max(0,friends.Length-1));Word("‹  Все партии",PageX,56,15,()=>pastAt=-1);Put(bold,Cut(bold,p.Name,700,32),PageX,98,32,ink);
        Put(sans,$"{Starts.Of(mine.Mode).Name}, на старте {Usd(Starts.Of(mine.Mode).Purses[Math.Clamp(mine.Purse,0,2)])}. {(mine.Closed?"Студия закрылась в "+In(mine.Month):$"{mine.Place}-е место из {mine.Among}")}. Доиграна {p.Day}.",PageX,126,16,dim);
        const int wide=742;Panel(PageX,150,wide,430);midX=PageX+24;midW=wide-48;Put(bold,Worth_(mine.Mode)+" по кварталам",midX,184,17,ink);
        // The own campaign is copper, friends get the next colours. Everybody has the same world, so the months agree.
        var who=friends.Prepend(mine).ToArray();var share=new Metric("share","","","$","",false);int from=Starts.Of(mine.Mode).From;
        var board=new Board{Names=who.Select((e,i)=>i==0?"Вы":e.Name).ToArray(),Closed=who.Select(e=>false).ToArray(),All=[share],Say=(_,v)=>Dates.Short(v),Last=Dates.Last-1};
        var lines=who.Select((e,i)=>(Id:i,Points:e.Path.Select((v,k)=>(Month:from+k*3+2,Value:v)).ToArray())).Where(l=>l.Points.Length>1).ToArray();
        int seat=ownSeat,lit=litFirm;ownSeat=0;litFirm=friends.Length>1?friendAt+1:-1;if(lines.Length>0)Lines(board,share,lines,206,540);else Put(sans,"Партия закончилась раньше, чем появился график.",midX,240,16,dim);
        // Figures side by side.
        const int x=PageX+wide+16,w=PageW-wide-16;Panel(x,150,w,430);var other=friends.Length>0?friends[friendAt]:null;const int name=150;int col=(w-40-name)/2;
        Put(bold,other==null?"Итог партии":"Вы и друг",x+20,184,17,ink);int y=222;
        if(other!=null){Dot(x+20+name+5,y-5,4,FirmTint(0));Put(bold,"Вы",x+36+name,y,14,ink);Dot(x+20+name+col+5,y-5,4,FirmTint(friendAt+1));Put(bold,Cut(bold,other.Name,col-20,14),x+36+name+col,y,14,ink);}
        void Row(string title,Func<Epilogue,string> say,Func<Epilogue,double> good){
            y+=40;R(x+20,y-25,w-40,1,rule);Put(sans,title,x+20,y,14,dim);bool win=other!=null&&good(mine)>good(other),lose=other!=null&&good(mine)<good(other);
            Put(bold,Cut(bold,say(mine),col-6,16),x+20+name,y,16,win?cyan:ink);if(other!=null)Put(bold,Cut(bold,say(other),col-4,16),x+20+name+col,y,16,lose?cyan:ink);
        }
        Row("Место",e=>e.Closed?"закрылась":$"{e.Place}-е из {e.Among}",e=>e.Closed?-99:-e.Place);Row(mine.Mode==Mode.Alone?"Стоимость студии":"Доля основателей",e=>e.Closed?"—":Usd(e.Stake),e=>e.Stake);Row("Выручка за партию",e=>Usd(e.Sales),e=>e.Sales);
        Row("Моделей",e=>Num(e.Models),e=>e.Models);Row("Лучшая модель",e=>e.Best>0?e.Best.ToString("0")+" б.":"—",e=>e.Best);Row("Открытий первыми",e=>Num(e.Firsts),e=>e.Firsts);
        if(friends.Length>1)Answers("Друг",x+20,528,w-40,34,friends.Select(f=>Cut(sans,f.Name,90,14)).ToArray(),friendAt,i=>friendAt=i);
        else if(other==null)Para("Добавьте итог друга внизу, и обе партии встанут рядом.",x+20,526,w-40,14,dim);
        ownSeat=seat;litFirm=lit;
        // What to send and what to put in.
        Panel(PageX,596,PageW,204);int ly=632;Put(bold,"Партия с другом",midX,ly,17,ink);int button=PageX+PageW-24-190;
        void Line_(string title,string say,string text,Action act,bool enabled=true){Put(bold,title,midX,ly,15,ink);Put(sans,say,midX+150,ly,15,dim);Button(text,button,ly-24,190,36,act,false,enabled);}
        ly+=38;string code=CodeOf(mine);Put(mono,code,midX+150,ly,18,ink);Put(bold,"Код мира",midX,ly,15,ink);Put(sans,"Друг введёт его в новой партии и получит такой же мир.",midX+280,ly,15,dim);Button(settled=="код"?"Скопирован":"Скопировать код",button,ly-24,190,36,()=>{DisplayServer.ClipboardSet(code);settled="код";});
        ly+=46;Line_("Ваш итог","Отправьте его другу, и он увидит обе партии на одном графике.",settled=="итог"?"Скопирован":"Скопировать итог",()=>{DisplayServer.ClipboardSet(Letter(mine));settled="итог";});
        ly+=46;Put(bold,"Итог друга",midX,ly,15,ink);Field("Итог друга",midX+150,ly-25,button-midX-162,38,()=>lineDraft,v=>{lineDraft=v;lineSay="";},900,"Вставьте сюда то, что прислал друг",AddFriend);Button("Добавить",button,ly-24,190,36,AddFriend,true,lineDraft!="");
        if(lineSay!="")Put(sans,lineSay,midX+150,ly+27,14,lineSay.StartsWith("Итог студии")?cyan:gold);
    }
    // In the campaign without investors nobody owns a part of a studio, so the whole of it is compared.
    static string Worth_(Mode mode)=>mode==Mode.Alone?"Стоимость студии":"Доля основателей";
}
