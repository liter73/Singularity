using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// Before a match: the page where rooms are opened and found, and the room itself with its people, rules, map and talk.
public partial class Main {
    void DrawNet(){
        scout??=preview?null:new Scout();
        PageHead("Сетевая игра","От двух до четырёх игроков. Компьютеры соединяются напрямую, без серверов и регистрации.");
        const int w=372,y=150,h=650,gap=26,a=PageX,b=a+w+gap,c=b+w+gap;for(int i=0;i<3;i++)Panel(a+i*(w+gap),y,w,h);
        const int pad=24,wide=w-pad*2;
        // Who sits here and a room of one's own.
        int x=a+pad;Put(bold,"Кто вы",x,y+38,20,ink);
        Put(sans,"Имя игрока",x,y+72,15,dim);Field("Имя игрока",x,y+82,wide,42,()=>nick,v=>nick=v,Party.NickLimit,"Игрок");
        Put(sans,"Название студии",x,y+152,15,dim);Field("Ваша студия",x,y+162,wide,42,()=>studioDraft,v=>studioDraft=v,World.NameLimit,"Можно выбрать в комнате");
        R(x,y+232,wide,1,edge);Put(bold,"Создать партию",x,y+272,20,ink);
        Put(sans,"Название партии",x,y+306,15,dim);Field("Название партии",x,y+316,wide,42,()=>titleDraft,v=>titleDraft=v,Party.TitleLimit,"Партия "+(nick.Trim()==""?"друзей":"игрока "+nick.Trim()));
        Put(sans,"Пароль",x,y+386,15,dim);Field("Пароль партии",x,y+396,wide,42,()=>passDraft,v=>passDraft=v,24,"Не нужен",OpenRoom,true);
        Para("Правила и состав вы выберете в комнате. При первом запуске Windows спросит, пускать ли игру в сеть: разрешите, иначе друзья не войдут.",x,y+470,wide,14,dim);
        Button("Открыть комнату",x,y+h-70,wide,46,OpenRoom,true);
        // Somebody else's room.
        x=b+pad;Put(bold,"Войти к другу",x,y+38,20,ink);Put(sans,"Код приглашения или адрес",x,y+72,15,dim);
        Field("Код приглашения",x,y+82,wide,42,()=>joinDraft,v=>joinDraft=v,80,"Например, K7M2-9QXW-4T",JoinTyped);
        Button("Вставить",x,y+134,110,40,()=>{joinDraft=DisplayServer.ClipboardGet().Trim();if(joinDraft.Length>80)joinDraft=joinDraft[..80];});Button("Войти",x+118,y+134,wide-118,40,JoinTyped,true,joinDraft.Trim()!="");
        int ty=y+204;if(netTrouble!="")ty=Para(netTrouble,x,ty,wide,15,gold)+4;
        R(x,ty,wide,1,edge);Put(bold,"В вашей сети",x,ty+38,18,ink);ty+=54;var rooms=scout?.Rooms??previewRooms;
        if(rooms.Length==0){Para("Пока никого. Партии с компьютеров в этой же сети появятся здесь сами, код для них не нужен.",x,ty+16,wide,15,dim);}
        foreach(var r in rooms.Take((y+h-ty-10)/86)){
            var box=new Rect2(x,ty,wide,78);bool same=r.Rules==Wire.Rules,full=r.Month<0&&r.Players>=r.Seats,can=same&&!full,hover=can&&box.HasPoint(pointer);Box(x,ty,wide,78,hover?over:panel,hover?copper:edge,8);
            string count=$"{r.Players} из {r.Seats}";Put(bold,Cut(bold,r.Title,wide-36-Len(bold,count,15),16),x+14,ty+28,16,can?ink:dim);Put(bold,count,x+wide-14-Len(bold,count,15),ty+28,15,copper);
            Put(sans,Cut(sans,"Хозяин "+r.Host+(r.Locked?", нужен пароль":""),wide-28,15),x+14,ty+48,15,dim);
            Put(sans,!same?"Другая версия игры":full?"Мест нет":r.Month<0?"Собираются":"Уже идёт, "+Dates.Name(r.Month),x+14,ty+68,14,!same?gold:dim);
            var to=r;if(can)Link(box,"Комната: "+r.Title,()=>Join(new Invite([to.Address??System.Net.IPAddress.Loopback],to.Port,to.Room)));ty+=86;
        }
        // Matches that were not finished.
        x=c+pad;Put(bold,"Продолжить партию",x,y+38,20,ink);var all=Copies().Where(k=>!k.Over).ToArray();
        ty=Para(all.Length==0?"Незаконченных партий нет. Копия партии остаётся у каждого игрока после каждого месяца, и собрать всех снова может любой.":"Копия есть у каждого игрока. Вернитесь к хозяину, а если его нет, откройте партию сами и пришлите остальным новый код.",x,y+68,wide,14,dim)+6;
        // With nothing to go on with there is room for the three steps that bring friends together.
        if(all.Length<3){int sy=y+h-250;R(x,sy,wide,1,edge);Put(bold,"Как собраться",x,sy+38,18,ink);sy+=66;foreach(var (step,text) in new[]{("1","Один игрок открывает комнату и копирует из неё код."),("2","Остальные получают код в любом мессенджере и вводят его здесь."),("3","Когда все нажмут «Готов», хозяин начинает партию.")}){Put(bold,step,x,sy,17,copper);sy=Para(text,x+26,sy,wide-26,15,dim)+10;}}
        int per=all.Length<3?2:Math.Max(1,(y+h-60-ty)/130),first=Turn(all.Length,per,x,y+h-52);
        foreach(var k in all.Skip(first).Take(per)){
            Box(x,ty,wide,122,panel,edge,8);string title=k.Title==""?"Партия":k.Title;var one=k;
            Put(bold,Cut(bold,title,wide-28,16),x+14,ty+26,16,ink);Put(sans,Cut(sans,string.Join(", ",k.Nicks),wide-28,15),x+14,ty+47,15,dim);
            Put(sans,Capital(Dates.Name(k.Month)),x+14,ty+69,15,copper);string day=k.When.ToString("dd.MM.yyyy");Put(sans,day,x+wide-14-Len(sans,day,14),ty+69,14,dim);
            // The own match is opened again, to somebody else's a guest may also return while its host is there.
            if(k.Way=="")Button("Открыть",x+14,ty+80,wide-28,32,()=>Resume(one),true,true,"Открыть: "+title);
            else{Button("Вернуться",x+14,ty+80,128,32,()=>Join(Invite.Read(one.Way)),true,true,"Вернуться: "+title);Button("Открыть самому",x+150,ty+80,wide-164,32,()=>Resume(one),false,true,"Открыть: "+title);}
            ty+=130;
        }
    }
    Nearby[] previewRooms=[];

    // The room. People are on the left, the map where studios start in the middle, the rules on the right.
    const int RoomY=80;
    void RoomKey(InputEventKey key){
        if(TypeKey(key))return;
        if(key.Keycode==Key.Escape&&settled!="")settled="";
        else if(key.Keycode is Key.Enter or Key.KpEnter){if(party.Stand==Stand.Table)Fill("Сообщение");}
    }
    void DrawRoom(){
        if(party.Stand is Stand.Calling or Stand.Locked||party.Room==null){DrawCalling();return;}
        var room=party.Room;var host=party as Host;bool can=host!=null&&!room.Fixed;var me=room.Chairs[party.Mine];ownSeat=party.Mine;Hearken(room);
        DrawRect(new Rect2(0,0,1600,64),bar);DrawRect(new Rect2(0,64,1600,1),edge);
        if(can)Field("Название комнаты",28,11,380,42,()=>room.Title,v=>host.SetTitle(v),Party.TitleLimit);else Put(bold,room.Title,28,42,24,ink);
        Put(sans,room.Fixed?"Партия остановилась. Каждый, кто войдёт по новому коду, получит свою студию обратно.":host!=null?"Вы хозяин комнаты: правила и начало партии за вами.":$"Хозяин комнаты {room.Chairs[room.Host].Nick}.",can?428:48+Len(bold,room.Title,24),40,16,dim);
        bool sure=settled=="выйти";Button(sure?"Точно выйти?":"Выйти",1600-28-150,12,150,40,()=>{if(!sure&&room.Chairs.Length>1){settled="выйти";return;}QuitParty();},sure);Button("Настройки",1600-28-150-138,12,126,40,()=>settings=true);
        DrawChairs(28,RoomY,444,room,host,me);DrawInvite(28,574,444,174,host);DrawStartMap(488,RoomY,560,402,room,me);DrawTalk(488,496,560,252);
        Panel(1064,RoomY,508,668);DrawRules(1064+22,RoomY,508-44,668,room.Rules,can?c=>{if(host.SetRules(c)){charter=c;}}:null,room.Chairs.Length);
        // What everybody waits for.
        DrawRect(new Rect2(0,764,1600,72),bar);DrawRect(new Rect2(0,764,1600,1),edge);
        string wait=host!=null?host.BeginBlock():me.Ready?"Ждём хозяина комнаты. Он начнёт, когда все будут готовы.":"Проверьте правила и место старта, затем нажмите «Готов».";if(host!=null&&room.Fixed&&room.Chairs.Any(c=>!c.Here))wait="Студиями тех, кто не пришёл, займётся автоматика. Они смогут войти и позже.";
        bool go=host!=null&&host.BeginBlock()=="";DrawCircle(new(38,800),5,go||me.Ready&&host==null?cyan:gold,true,-1,true);Put(sans,wait==""?"Все готовы, можно начинать.":wait.TrimEnd('.')+".",54,806,17,ink);
        if(host!=null)Button(room.Fixed?"Продолжить партию":"Начать партию",1600-28-250,776,250,48,()=>host.Begin(),true,go);
        else Button(me.Ready?"Я ещё не готов":"Готов",1600-28-250,776,250,48,()=>Sit(me with{Ready=!me.Ready}),!me.Ready);
    }
    void Sit(Chair c){party.Wish(c.Studio,c.Home,c.Team,c.Ready);studioDraft=c.Studio;homeDraft=c.Home;}
    // Before the table: the way to the host and the password.
    void DrawCalling(){
        const int x=520,y=270,w=560;Panel(x,y,w,250);var guest=party as Guest;string title=guest?.Title??"";
        if(party.Stand==Stand.Locked){
            Put(bold,title==""?"Партия закрыта паролем":Cut(bold,$"«{title}» закрыта паролем",w-64,22),x+32,y+52,22,ink);Field("Пароль",x+32,y+84,w-64,46,()=>unlockDraft,v=>unlockDraft=v,24,"Спросите у хозяина",()=>guest.Unlock(unlockDraft),true);if(typing=="")Fill("Пароль");
            if(party.Trouble!="")Put(sans,party.Trouble+".",x+32,y+158,15,gold);Button("Войти",x+w-32-180,y+176,180,46,()=>guest.Unlock(unlockDraft),true,unlockDraft!="");
        }else{
            Put(bold,"Соединяемся с хозяином"+new string('.',1+(int)(t*2)%3),x+32,y+52,22,ink);Para("Обычно это занимает секунду. Если не выходит, проверьте, что комната открыта и что Windows пускает игру в сеть у хозяина.",x+32,y+88,w-64,16,dim);
        }
        Button("Отмена",x+32,y+176,130,46,()=>QuitParty());
    }
    void DrawChairs(int x,int y,int w,Room room,Host host,Chair me){
        Panel(x,y,w,478);int seats=room.Fixed?room.Chairs.Length:room.Rules.Seats;Put(bold,"Игроки",x+20,y+34,20,ink);string count=$"{room.Chairs.Count(c=>c.Here)} из {seats}";Put(sans,count,x+w-20-Len(sans,count,16),y+33,16,dim);
        for(int i=0;i<Math.Max(seats,room.Chairs.Length);i++){
            int k=i,top=y+48+i*106,left=x+30;if(i>0)R(x+20,top,w-40,1,rule);
            if(i>=room.Chairs.Length){Put(sans,"Свободное место",left,top+58,16,faint);continue;}
            var c=room.Chairs[i];bool own=i==party.Mine,may=own&&!room.Fixed&&party.Stand==Stand.Table;Box(x+16,top+14,5,80,FirmTint(i),FirmTint(i),2);
            Put(bold,c.Nick,left,top+31,18,ink);float after=left+Len(bold,c.Nick,18)+10;if(i==room.Host)Put(sans,own?"вы, хозяин":"хозяин",after,top+31,14,dim);else if(own)Put(sans,"вы",after,top+31,14,dim);
            string state=!c.Here?"ждём":i==room.Host?"":c.Ready?"готов":"выбирает";Put(bold,state,x+w-20-Len(bold,state,15)-(host!=null&&i!=room.Host&&c.Here?86:0),top+31,15,c.Ready?cyan:!c.Here?gold:dim);
            if(host!=null&&i!=room.Host&&c.Here){bool sure=settled=="убрать"+c.Id;Word(sure?"Точно?":"Убрать",x+w-20-(int)Len(bold,sure?"Точно?":"Убрать",14),top+31,14,()=>{if(!sure){settled="убрать"+c.Id;return;}settled="";host.Kick(k);},sure?gold:dim);}
            string land=States.Get(c.Home).Name;
            if(may){Field("Моя студия",left,top+40,212,32,()=>typing=="Моя студия"?studioDraft:Speak(c.Studio),v=>{studioDraft=v;Sit(c with{Studio=v});studioDraft=v;},World.NameLimit);Put(sans,Cut(sans,land,w-292,15),left+224,top+62,15,ink);}
            else Put(sans,Cut(sans,c.Studio+", "+land,w-60,16),left,top+62,16,ink);
            // The team and a start with more or less money than the others.
            int bx=left;if(room.Rules.Goal==Goal.Teams){for(int s=0;s<2;s++){int side=s;bool on=c.Team==s,able=(may||host!=null&&!room.Fixed)&&!on;var tint=s==0?second:copper;var box=new Rect2(bx,top+77,72,24);Box(bx,top+77,72,24,on?tint:navy,on?tint:edge,6);string name=World.TeamName(s);Put(bold,name,bx+(72-Len(bold,name,13))/2,top+94,13,on?OnFill(tint):dim);if(able)Link(box,$"{c.Nick}: {name}",()=>{if(own)Sit(c with{Team=side});else host.SetTeam(k,side);});bx+=76;}bx+=8;}
            string odds=c.Odds==1?"Без форы":"Денег ×"+c.Odds.ToString("0.#",Ru);if(host!=null&&!room.Fixed){int at=Array.IndexOf(Charter.Odds,c.Odds);var box=new Rect2(bx,top+77,104,24);bool hover=box.HasPoint(pointer);Box(bx,top+77,104,24,hover?over:navy,hover?copper:edge,6);Put(sans,odds,bx+(104-Len(sans,odds,13))/2,top+94,13,c.Odds==1?dim:ink);Tip(bx,top+77,104,24,"Фора: во сколько раз больше или меньше денег у этого игрока на старте. Нажмите, чтобы сменить.");Link(box,$"{c.Nick}: {odds}",()=>host.SetOdds(k,Charter.Odds[(at+1)%Charter.Odds.Length]));}
            else if(c.Odds!=1)Put(sans,odds,bx,top+94,14,copper);
            if(c.Here&&i!=room.Host&&c.Ping>0){string ping=c.Ping+" мс";Put(sans,ping,x+w-20-Len(sans,ping,14),top+94,14,c.Ping>250?gold:dim);}
        }
    }
    // The way for friends. Only the host knows it.
    string codeKept="";float codeAt=-9;
    void DrawInvite(int x,int y,int w,int h,Host host){
        Panel(x,y,w,h);
        if(host==null){Put(bold,"Позвать ещё кого-то",x+20,y+34,18,ink);Para("Код приглашения есть у хозяина комнаты. В одной домашней сети комнату видно и без кода.",x+20,y+62,w-40,15,dim);return;}
        if(t-codeAt>1||codeKept==""){codeKept=preview?"K7M2-9QXW-4TB1-C6":Code();codeAt=t;}
        Put(bold,"Код приглашения",x+20,y+34,18,ink);int size=Snug(mono,codeKept,w-160,24);Put(mono,codeKept,x+20,y+72,size,copper);
        Button(note=="Код скопирован."?"Скопирован":"Скопировать",x+w-20-116,y+46,116,38,()=>{DisplayServer.ClipboardSet(codeKept);note="Код скопирован.";});
        var all=preview?[(true,"Роутер открыл вход. Друзья смогут войти через интернет, ваш адрес 203.0.113.7.")]:Findings().ToArray();var (good,text)=all.Length>1?all[1]:gate?all[0]:(true,"Код работает в вашей сети. Чтобы позвать друзей через интернет, разрешите в настройках просить роутер открыть вход.");
        DrawCircle(new(x+26,y+103),4,good?cyan:gold,true,-1,true);Para(text,x+40,y+108,w-60,14,dim);
    }
    // Where studios begin. A click moves the own one.
    string aimedLand;
    void DrawStartMap(int x,int y,int w,int h,Room room,Chair me){
        Panel(x,y,w,h,true);const float k=.55f;var at=new Vector2(x+12,y+14);var sheet=new Rect2(at,UsaMap.Sheet*k);string near=sheet.HasPoint(pointer)?UsaMap.At((pointer-at)/k):null;bool may=!room.Fixed&&party.Stand==Stand.Table;
        Country(at,k,landNight,lineNight,code=>code==near&&may?lineNight:null);
        foreach(var group in room.Chairs.Select((c,i)=>(c,i)).GroupBy(p=>p.c.Home)){
            var spot=UsaMap.Shapes.First(s=>s.Code==group.Key).Label*k+at;int n=0;
            foreach(var (c,i) in group.OrderBy(p=>p.i!=party.Mine)){var p=spot+new Vector2((n-(group.Count()-1)/2f)*15,0);var tint=Evening(FirmTint(i));DrawCircle(p,14,new Color(tint,.16f),true,-1,true);DrawCircle(p,6.5f,tint,true,-1,true);n++;}
            string names=string.Join(", ",group.Select(p=>p.c.Nick));int size=13;float wide=Len(bold,names,size),nx=Math.Clamp(spot.X-wide/2,x+10,x+w-10-wide);Put(bold,names,nx,spot.Y-15,size,ink);
        }
        var s=States.Get(near??me.Home);int line=y+h-34;R(x+1,y+h-62,w-2,1,edge);Put(bold,s.Name,x+20,line-6,16,ink);
        Put(sans,$"ток {Cents(s.Tariff)}, {s.Mean.ToString("0.#",Ru)} °C, свободно {Mega(States.Grid(s,0))}, подключение {Count(States.Wait(s,0),"месяц","месяца","месяцев")}",x+20,line+16,14,dim);
        if(may){string say=near==null?"Щёлкните по штату, чтобы начать там":near==me.Home?"вы начинаете здесь":"начать здесь";Put(sans,say,x+w-20-Len(sans,say,14),line-6,14,near!=null&&near!=me.Home?glow:dim);}
        if(!may)return;foreach(var q in UsaMap.Shapes){var c=q.Label*k+at;named.Add((Seen(new Rect2(c.X-2,c.Y-2,4,4)),"Старт: "+States.Get(q.Code).Name));}
        var from=shift;float zoom0=zoom;hit.Add((sheet,()=>{if(UsaMap.At(((mouse-from)/zoom0-at)/k) is {} code)Sit(party.Room.Chairs[party.Mine] with{Home=code});}));
    }

    // What people say. The same talk goes on in the match.
    string talkDraft="";int talkTo=Party.Everybody;
    void SayDraft(){if(talkDraft.Trim()!="")party.Say(talkDraft,talkTo);talkDraft="";caret=0;}
    void DrawTalk(int x,int y,int w,int h,int field=40){
        Panel(x,y,w,h);var lines=new List<(string Nick,string Text,int Seat,bool Quiet)>();int room=(h-field-36)/22,wide=w-40;
        // The last lines that fit, long ones are wrapped.
        for(int i=party.Talk.Count-1;i>=0&&lines.Count<room;i--){
            var s=party.Talk[i];int seat=s.From<0?-1:party.Place(s.From);string who=s.From<0?"":s.Nick+Speak(s.To==Party.Team?" (команде)":s.To>=0?s.From==party.Room.Chairs[party.Mine].Id?" → "+NickOf(s.To):" (вам)":"")+": ";
            var parts=Wrap(Raw(who+Phrase(s.From<0,s.Text)),wide,15);parts.Reverse();foreach(string p in parts)lines.Add(p==parts[^1]?(who,p[Math.Min(who.Length,p.Length)..],seat,s.From<0):("",p,seat,s.From<0));
        }
        if(lines.Count==0)Put(sans,"Здесь можно договориться о правилах. Enter переносит к строке ввода.",x+20,y+34,15,faint);
        int ly=y+h-field-24;foreach(var l in lines.Take(room)){float lx=x+20;if(l.Nick!=""){Put(bold,Raw(l.Nick),lx,ly,15,l.Seat>=0?FirmTint(l.Seat):dim);lx+=Len(bold,Raw(l.Nick),15);}Put(sans,Raw(l.Text),lx,ly,15,l.Quiet?dim:ink);ly-=22;}
        Field("Сообщение",x+14,y+h-field-10,w-28-104,field,()=>talkDraft,v=>talkDraft=v,Party.TextLimit,"Написать всем",SayDraft);Button("Сказать",x+w-14-96,y+h-field-10,96,field,SayDraft,false,talkDraft.Trim()!="");
    }
    // The words of players are shown as they were written. The ready phrases are known, so everybody reads them in the own language.
    static string Phrase(bool own,string text)=>own||Quick.Contains(text)?Speak(text):text;
    static List<string> Wrap(string text,int width,int size){
        var all=new List<string>();string line="";
        foreach(var word in Speak(text).Split(' ')){string longer=line==""?word:line+" "+word;if(line!=""&&Len(bold,longer,size)>width){all.Add(line);line=word;}else line=longer;}
        all.Add(line);return all;
    }
    // Rules that the host has changed are told in words.
    void Hearken(Room room){
        if(heardRules!=null&&!ReferenceEquals(heardRules,room.Rules)&&party.Stand==Stand.Table){var news=Changes(heardRules,room.Rules);if(news.Count>0)Aside("Правила изменились: "+string.Join("; ",news)+".");}
        heardRules=room.Rules;
    }
}
