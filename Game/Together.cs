using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// A match that is going on: the common month, news from other players, breaks of the connection and the end.
public partial class Main {
    const int PartyHall=8;
    string shut=""; // why the match has ended for this computer before its last month
    bool rolling; // ready for every month until something important happens
    double monthWhole=1; // seconds of this month from its beginning
    readonly HashSet<Note> heard=new();Note lastHeard;int heardCount;

    void BeginMatch(){
        BeginStudio(party.World);shut="";rolling=false;monthWhole=Math.Max(1,party.Left);heard.Clear();foreach(var n in g.Notes.TakeLast(80))heard.Add(n);heardCount=g.Notes.Count;lastHeard=g.Notes.LastOrDefault();Signal("money");
    }
    // News come between the months too: offers, answers, attacks. After the world has been counted again the same news are not told twice.
    Note[] Tidings(){
        if(g.Notes.Count==heardCount&&(heardCount==0||ReferenceEquals(g.Notes[^1],lastHeard)))return [];
        heardCount=g.Notes.Count;lastHeard=g.Notes.LastOrDefault();var fresh=g.Notes.TakeLast(80).Where(n=>heard.Add(n)&&g.Heard(n)&&!n.Quiet).ToArray();if(heard.Count>4000)heard.RemoveWhere(n=>n.Month<g.Month-2);return fresh;
    }
    void ListenMatch(){
        foreach(var n in Tidings()){note=Told(n.Text);if(n.Studio==Us.Name&&Between(n))Tell(n);}
        if(party.Halted<0&&g.Match.Charter.Seconds>0){monthWhole=Math.Max(monthWhole,party.Left);day=Math.Clamp(30*(1-party.Left/Math.Max(1,monthWhole)),0,29.9);}
        if(launching!=null&&!Us.Models.Contains(launching))launching=Us.Models.Find(m=>m.Name==launching.Name);
    }
    // Words of other players to this one: they come at any moment, not only with a new month.
    bool Between(Note n)=>g.Players.Any(s=>s!=Us&&n.Text.StartsWith(s.Name));
    void Tell(Note n)=>Toast("",Told(n.Text),g.Id(g.Players.First(s=>s!=Us&&n.Text.StartsWith(s.Name))),n.Text.Contains("сделк")?1:0,"ready");
    void MatchMonth(){
        day=0;monthWhole=1;confirm="";var fresh=Tidings();Signal(Heard(fresh));
        if(fresh.Length>0)note=Told(fresh[^1].Text);foreach(var n in fresh.Where(n=>n.Studio==Us.Name&&Between(n)))Tell(n);
        // Whoever has said "until something happens" stops at the same news that stop the time in the game of one player.
        if(rolling){if(fresh.Any(HaltsAnyway)||offersSeen<Incoming().Length){rolling=false;Toast("","Автоматическая готовность выключена: есть новости.",-1,0);}else party.SetReady(true);}
        offersSeen=Incoming().Length;Mended();
    }
    bool HaltsAnyway(Note n)=>Array.FindIndex(Stops,s=>s.About==n.About) is >=0 and var i&&stops[i]&&(n.About!=Topic.Science||!Us.Helper&&Us.Queue.Count==0&&Us.Trial.Count==0);
    int offersSeen;
    Pact[] Incoming()=>g.PactsOf(Us).Where(p=>!p.Signed&&p.To==g.Seat).ToArray();
    void MatchOver(){rolling=false;OpenHall(0);KeepPast();}
    void BackToRoom(){g=null;opening=true;page=Page.Net;menu=guide=settings=false;launching=null;typing="";ownSeat=party.Mine;Aside("Те же игроки, новая партия.");}
    // The world has been counted again or has come from the host: everything that points into it is checked.
    void Mended(){
        if(!Online)return;memos.Clear();modelAt=Math.Clamp(modelAt,0,Math.Max(0,Us.Models.Count-1));rivalAt=Math.Clamp(rivalAt,0,g.Studios.Count-1);
        pins.RemoveAll(p=>p.What==Pinned.Model&&(p.A>=g.Studios.Count||p.B>=g.Studios[p.A].Models.Count));if(launching!=null&&!Us.Models.Contains(launching))launching=Us.Models.Find(m=>m.Name==launching.Name);
    }
    void SetReadyMatch(bool on){rolling=false;party.SetReady(on);}
    bool MyReady=>party.Mine<party.Ready.Length&&party.Ready[party.Mine];

    // The right part of the line above: the common month instead of the own speed. Returns where the free place begins.
    int DrawMonth(int x,int y){
        void Top(string name,string text,int width,Action act,bool on,bool enabled,string tip,int gap=10){x-=width;Button(text,x,y+8,width,38,act,on,enabled);if(tip!="")Tip(x,y+8,width,38,tip);x-=gap;}
        bool alive=!g.Over&&shut==""&&party.Stand==Stand.Playing,out_=Us.Closed;int here=Enumerable.Range(0,party.Room.Chairs.Length).Count(i=>party.Room.Chairs[i].Here&&!g.Studios[i].Closed),ready=Enumerable.Range(0,party.Ready.Length).Count(i=>party.Ready[i]&&party.Room.Chairs[i].Here&&!g.Studios[i].Closed);
        Top("До события","Авто",58,()=>{rolling=!rolling;party.SetReady(rolling);},rolling,alive&&!out_,"Быть готовым каждый месяц, пока не случится что-то важное: выйдет модель, кончатся деньги, придёт предложение.",4);
        Top("Готов",$"{(MyReady?"Готов":"Готов?")}  {ready} из {here}",128,()=>SetReadyMatch(!MyReady),MyReady,alive&&!out_,$"Месяц кончится раньше срока, если готовы все. То же делает клавиша {KeyOf(Act.Month)}.");
        bool mine=party.Halted==party.Mine&&!party.Waiting,stands=party.Halted>=0;double left=party.Mine<party.Budget.Length?party.Budget[party.Mine]:0;
        bool may=alive&&(stands?mine||party.Leads:left>=1);string clock=Clocked(stands?party.Rest:left);
        Top("Пауза",stands?mine||party.Leads?party.Waiting?"Не ждать":"Продолжить":"Пауза "+clock:"Пауза "+clock,stands&&(mine||party.Leads)?116:112,()=>party.Halt(!stands),stands,may,stands?"":$"Время остановится у всех. Ваш запас на партию: {clock}.",14);
        // The month itself: how much of it is left.
        double seconds=party.Left,whole=Math.Max(1,Math.Max(monthWhole,seconds));bool free=g.Match.Charter.Seconds==0;
        string text=Capital(Dates.Name(g.Month)),side=g.Over?"конец":stands?party.Room.Chairs[party.Halted].Nick:free?"ждём всех":Math.Ceiling(seconds)+" с";int w=(int)(Len(bold,text,16)+Len(sans,side,15))+44;x-=w;
        Box(x,y+8,w,38,panel,stands?gold:edge,12);Put(bold,text,x+14,y+30,16,ink);Put(sans,side,x+w-14-Len(sans,side,15),y+30,15,stands?gold:dim);
        if(!free&&!g.Over){Box(x+14,y+37,w-28,4,track,track,2);float part=(float)Math.Clamp(1-seconds/whole,0,1);if(part>.01f)Box(x+14,y+37,Math.Max(4,(w-28)*part),4,stands?gold:copper,stands?gold:copper,2);}
        Tip(x,y+8,w,38,stands?party.Waiting?$"{party.Room.Chairs[party.Halted].Nick} без связи. Ждём ещё {Clocked(party.Rest)}, потом студию возьмёт автоматика.":$"{party.Room.Chairs[party.Halted].Nick} держит паузу, осталось {Clocked(party.Rest)}.":free?"Следующий месяц начнётся, когда будут готовы все.":$"Следующий месяц через {Math.Ceiling(seconds)} с или раньше, если готовы все.");
        return x-10;
    }
    static string Clocked(double seconds){int s=(int)Math.Ceiling(Math.Max(0,seconds));return $"{s/60}:{s%60:00}";}

    // Words of other players and news about them in the line above, one at a time, so that nothing is ever covered. A click leads to the talk or to the agreements.
    void DrawWords(int right){
        if(toasts.Count==0)return;const int x=-108,y=-29,h=44;int w=Math.Min(480,right-14-x);if(w<160)return;
        var (who,text,seat,tab,left)=toasts[0];Panel(x,y,w,h,true);if(seat>=0)Box(x,y+6,4,h-12,FirmTint(seat),FirmTint(seat),2);
        int more=toasts.Count-1,room=w-32-(more>0?34:0);var lines=Wrap(Raw((who==""?"":who+": ")+Speak(text)),room,14);if(lines.Count>2)lines[1]=Cut(sans,Raw(lines[1]+" "+string.Join(" ",lines.Skip(2))),room,14);
        for(int i=0;i<Math.Min(2,lines.Count);i++){
            float lx=x+16,ly=y+(lines.Count==1?27:19+i*18);string part=lines[i];
            if(i==0&&who!=""&&part.StartsWith(who+":")){Put(bold,Raw(who+":"),lx,ly,14,seat>=0?FirmTint(seat):ink);lx+=Len(bold,Raw(who+": "),14);part=part[(who.Length+1)..].TrimStart();}
            Put(sans,Raw(part),lx,ly,14,ink);
        }
        if(more>0)Put(bold,"+"+more,x+w-34,y+27,14,copper);
        Link(new Rect2(x,y,w,h),"Новое сообщение",()=>{OpenHall(PartyHall,tab);toasts.RemoveAll(m=>m.Tab==tab);if(tab==1&&Incoming().LastOrDefault(p=>p.From==seat) is {} p)pactAt=p.Id;else if(tab==0&&seat>=0)peopleAt=mateAt=seat;});
    }
    // The line is broken. The host looks for the guests by himself, a guest tries to come back.
    void DrawReturning(){
        if(party.Stand!=Stand.Returning)return;Place(Vector2.Zero);const int x=-84,y=26,w=1364,h=56;overlay=false;Box(x,y,w,h,panel,gold,10,2);DrawCircle(new(x+28,y+28),6,gold,true,-1,true);
        Put(bold,"Связь с хозяином пропала",x+48,y+34,17,ink);var heir=Heir();Put(sans,heir!=null?$"Партию продолжает {heir.Host}.":"Пробуем вернуться. Ваша студия пока работает сама.",x+290,y+34,16,dim);var own=new List<(Rect2,Action)>();int from=hit.Count;
        if(heir!=null)Button("Войти",x+w-222-128,y+9,212,38,()=>Follow(heir),true);else Button("Продолжить как хозяин",x+w-222-128,y+9,212,38,TakeOver);Button("Выйти",x+w-128,y+9,116,38,()=>QuitParty());own=hit.GetRange(from,hit.Count-from);hit.RemoveRange(from,own.Count);hit.InsertRange(0,own);
    }
    void ShutBox(){
        overlay=true;hit.Clear();named.Clear();hint="";Veil();const int x=300,y=230,w=560;Panel(x,y,w,250);Put(bold,"Партия прервалась",x+32,y+54,24,ink);
        bool copy=party?.World!=null;var heir=Heir();int ty=Para(heir!=null?$"{shut} Партию продолжает {heir.Host}.":shut,x+32,y+90,w-64,16,ink);if(copy)Para("У вас есть копия с начала этого месяца. Продолжите сами и позовите остальных новым кодом, каждый получит свою студию.",x+32,ty+4,w-64,15,dim);
        Button("В меню",x+32,y+180,130,46,()=>{shut="";QuitParty();});if(heir!=null)Button("Войти",x+w-32-250,y+180,250,46,()=>{shut="";Follow(heir);},true);else if(copy)Button("Продолжить как хозяин",x+w-32-250,y+180,250,46,()=>{shut="";TakeOver();},true);
    }
    // The menu of a match.
    void MatchMenu(){
        overlay=true;hit.Clear();named.Clear();hint="";Veil();int h=party.Leads?424:372;Panel(364,166,344,h);T("Меню",392,212,26,ink);int y=232;
        void Row(string text,Action act,bool on=false,bool close=true){Button(text,392,y,288,46,()=>{if(close)menu=false;act();},on);y+=52;}
        Row("Вернуться в партию",()=>{},true);Row("Помощь  "+KeyOf(Act.Help),()=>guide=true);Row("Правила партии",()=>OpenHall(PartyHall,4));Row("Настройки",()=>settings=true);
        bool sure=settled=="покинуть";Row(sure?"Нажмите ещё раз":"Выйти из партии",()=>{if(!sure){settled="покинуть";return;}settled="";menu=false;QuitParty();},false,false);
        Para(party.Leads?"Без вас партия остановится для всех. Копия останется у каждого, продолжить сможет любой.":"Вашей студией займётся автоматика. Вернуться можно по тому же коду.",392,y+22,288,14,dim);
    }
}
