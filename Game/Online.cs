using Godot;
using Singularity;
using System;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Collections.Generic;

// A match with friends inside the program: who sits at this computer, how it opens and joins rooms, and what the screens do with everything that happens in a match.
public partial class Main {
    Party party; // nothing in the campaign of one player
    readonly Router router=new();
    Scout scout; // listens for rooms of the own network while the page of matches is open
    string nick="",studioDraft="",homeDraft="CA",outside="",doorDraft; // of the player and of this computer
    int door=Wire.Door;
    bool gate=true,shown=true; // ask the router to open the door, let the own network see the room
    bool Online=>party?.World!=null&&g==party.World;
    static string Full(string name)=>ProjectSettings.GlobalizePath("user://"+name);
    static string MatchFolder=>Full("matches");

    // The secret of this computer. A second copy of the game on the same computer takes another one, so both can sit at one table.
    FileStream keyFile;string secret;
    string Secret(){
        if(secret!=null)return secret;
        for(int i=1;i<=8;i++)try{
            Directory.CreateDirectory(Full(""));var f=new FileStream(Full(i==1?"player.key":$"player-{i}.key"),FileMode.OpenOrCreate,System.IO.FileAccess.ReadWrite,FileShare.None);
            var bytes=new byte[64];int n=f.Read(bytes);string old=System.Text.Encoding.ASCII.GetString(bytes,0,n);
            if(n<64||!old.All(char.IsAsciiHexDigit)){old=Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));f.SetLength(0);f.Write(System.Text.Encoding.ASCII.GetBytes(old));f.Flush();}
            keyFile=f;return secret=old;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        return secret=Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    }
    Person Myself()=>new(nick.Trim()==""?"Игрок":nick.Trim(),studioDraft.Trim(),homeDraft,Secret());

    // Copies of matches. The folder is read again only now and then.
    Kept[] copies=[];float copiesRead=-9;
    Kept[] Copies(){if(preview)return copies;if(copiesRead<=0||t-copiesRead>3){copies=Archive.List(MatchFolder);copiesRead=Math.Max(t,.01f);}return copies;}

    // Rooms: open a new one, sit down in somebody else's, gather the people of a saved match again.
    string joinDraft="",titleDraft="",passDraft="",unlockDraft="",netTrouble="";
    Charter charter=new(); // the rules of the last room, the next one begins with them
    void Seat(Party p){
        LeaveParty();party=p;p.Folder=preview?null:MatchFolder;netTrouble="";unlockDraft="";ruleShelf=0;opening=true;menu=settings=guide=false;page=Page.Net;typing="";StopScout();heardRules=null;toasts.Clear();
    }
    void OpenRoom(){
        try{
            var h=new Host(Myself(),Version,titleDraft.Trim()==""?"Партия "+(nick.Trim()==""?"друзей":"игрока "+nick.Trim()):titleDraft.Trim(),charter.Block()==""?charter:new(),door){Password=passDraft.Trim(),Visible=shown};
            Seat(h);if(gate&&!preview)router.Open(h.Port);KeepSettings();
        }catch(System.Net.Sockets.SocketException){netTrouble="Не удалось открыть вход: порт занят. Смените порт в настройках сети.";}
    }
    void Resume(Kept k,string word=null){
        var w=Archive.Load(MatchFolder,k);if(w==null){netTrouble="Эту копию не открыть: её сделала другая версия игры.";return;}
        try{var h=new Host(Myself() with{Nick=nick.Trim()==""?k.Nicks[k.Seat]:nick.Trim()},Version,w,door){Password=word??passDraft.Trim(),Visible=shown};Seat(h);if(gate&&!preview)router.Open(h.Port);KeepSettings();}
        catch(System.Net.Sockets.SocketException){netTrouble="Не удалось открыть вход: порт занят. Смените порт в настройках сети.";}
    }
    void Join(Invite to){
        if(to==null){netTrouble="Это не похоже ни на код приглашения, ни на адрес. Проверьте, всё ли скопировалось.";return;}
        Seat(new Guest(Myself(),Version,to));KeepSettings();
    }
    void JoinTyped()=>Join(Invite.Read(joinDraft));
    // The room stays without this computer. A match goes on, only its own studio is run by the rules of its player.
    void LeaveParty(){
        if(party==null)return;bool playing=Online;
        party.Dispose();party=null;router.Close();toasts.Clear();if(playing)g=null;
    }
    // From a room or a match to the page of matches.
    void QuitParty(string why=""){LeaveParty();if(g==null)LoadStudio();opening=true;Welcome();ShowPage(Page.Net);netTrouble=why;}
    // The host has gone, but the match lives in the copies.
    void TakeOver(){var last=party==null?null:Archive.List(MatchFolder).FirstOrDefault(k=>k.Tag==party.World?.Match.Tag&&k.Seat==party.Mine);if(last==null)return;QuitParty();Resume(last,"");}

    string Code()=>party is Host h?new Invite(Addresses.Tell(System.Net.IPAddress.TryParse(outside!=""?outside:router.Outside,out var a)?a:null),h.Port,h.Key).Code():"";
    // What is known about the way for friends.
    IEnumerable<(bool Good,string Text)> Findings(){
        var mine=Addresses.Mine();var home=mine.Where(o=>o.Mask!=null).Select(o=>o.Address.ToString()).ToArray();
        yield return home.Length==0?(false,"Этот компьютер сейчас не подключён к сети."):(true,(home.Length==1?"Адрес в домашней сети: ":"Адреса в своих сетях: ")+string.Join(", ",home.Take(3))+".");
        int port=party is Host h?h.Port:door;string own=outside!=""?$"Код ведёт на адрес {outside}, который вы вписали сами. Порт {port} (TCP) должен быть открыт на роутере.":"";
        if(own!=""){yield return (true,own);yield break;}
        if(router.Now==Router.State.Asking)yield return (true,"Спрашиваем у роутера, пустит ли он друзей из интернета.");
        else if(router.Now==Router.State.Open)yield return (true,$"Роутер открыл вход. Друзья смогут войти через интернет, ваш адрес {router.Outside}.");
        else if(router.Now==Router.State.Nested)yield return (false,"Роутер открыл вход, но провайдер держит его за ещё одним роутером. Через интернет к вам не войти: пусть партию откроет другой игрок.");
        else if(router.Now==Router.State.Silent)yield return (false,$"Роутер не отвечает на просьбу открыть вход. Включите в нём UPnP или откройте порт {port} (TCP) сами и впишите свой адрес в настройках сети.");
        else if(router.Now==Router.State.Refused)yield return (false,$"Роутер отказался открыть вход. Откройте в нём порт {port} (TCP) сами и впишите свой адрес в настройках сети.");
        if(router.Now is Router.State.Nested or Router.State.Silent or Router.State.Refused&&mine.Any(o=>o.Mask==null))yield return (true,"Есть адрес IPv6, он попадёт в код. Друзья с IPv6, возможно, войдут и без роутера.");
    }
    void StopScout(){scout?.Dispose();scout=null;}

    // Everything that happens between two frames.
    void RunParty(float delta){
        if(party==null)return;party.Poll(delta);
        while(party!=null&&party.Next(out var h))Meet(h);
        if(toasts.Count>0&&(toasts[0]=toasts[0] with{Left=toasts[0].Left-delta*(toasts.Count>1?1.6f:1)}).Left<=0)toasts.RemoveAt(0);
        if(Online)ListenMatch();
        // While the host is gone, the own network may already have somebody who goes on with the same match.
        if(party?.Stand==Stand.Returning||shut!="")scout??=preview?null:new Scout();else if(!opening)StopScout();
    }
    Nearby Heir()=>party?.World?.Match is {} m?scout?.Rooms.FirstOrDefault(r=>r.Tag==m.Tag&&r.Rules==Wire.Rules):null;
    void Follow(Nearby r)=>Join(new Invite([r.Address],r.Port,r.Room));
    // Short lines in the bar above. They never ask for anything and go away by themselves.
    // Tab is the shelf of the hall of players that a click opens.
    readonly List<(string Who,string Text,int Seat,int Tab,float Left)> toasts=new();
    void Toast(string who,string text,int seat,int tab,string sound=""){toasts.Add((who,text,seat,tab,4+(who.Length+text.Length)/18f));if(toasts.Count>9)toasts.RemoveAt(0);if(sound!=""&&bells)Signal(sound);}
    const string Halting="просит паузу";
    void Aside(string text)=>party?.Talk.Add(new Said(-1,Party.Everybody,"",text));
    string NickOf(int chair)=>party?.Room?.Chairs.FirstOrDefault(c=>c.Id==chair)?.Nick??"Игрок";
    Charter heardRules;
    void Meet(Happening h){
        string who=h.Text!=""&&h.Sign is Sign.Came or Sign.Left or Sign.Back?h.Text:NickOf(h.Chair);
        switch(h.Sign){
            case Sign.Began:BeginMatch();break;
            case Sign.Month:MatchMonth();break;
            case Sign.Over:MatchOver();break;
            case Sign.Closed:shut=h.Text==""?"Партия закрылась.":h.Text;if(!Online){string why=shut;shut="";QuitParty(why);}break;
            case Sign.Came:Aside(who+" входит в комнату.");if(bells)Signal("money");break;
            case Sign.Left:if(h.Chair==party.Room?.Chairs.ElementAtOrDefault(party.Mine)?.Id){if(party.Stand==Stand.Returning)Aside("Связь с хозяином пропала, пробуем вернуться.");}else{Aside(who+" выходит.");if(Online)Toast(who,"вышел из партии",party.Place(h.Chair),0,"bad");}break;
            case Sign.Back:if(party.Leads){Aside(who+" возвращается.");if(Online)Toast(who,"снова в партии",party.Place(h.Chair),0,"money");}else if(party.World!=null&&g!=party.World)BeginMatch();break;
            case Sign.Halted:if(Online&&party.Halted!=party.Mine)Toast(party.Room.Chairs[party.Halted].Nick,party.Waiting?"потерял связь, ждём":Halting,party.Halted,3,"click");break;
            case Sign.Resumed:toasts.RemoveAll(x=>x.Text==Halting);break;
            case Sign.Told:Spoken(h);break;
            case Sign.Changed:if(party.Stand==Stand.Table&&!opening)BackToRoom();else Mended();break;
        }
    }
    void Spoken(Happening h){
        if(party.Place(h.Chair) is var seat&&seat==party.Mine)return;
        if(Online&&!(hall==PartyHall&&shelf==3))Toast(NickOf(h.Chair),Raw(Phrase(false,h.Text)),seat,3,"click");else if(bells)Signal("click");
    }

    // A command of the player. In a match it is an order that every computer carries out.
    bool Go(Expression<Func<bool>> call)=>Online?party.Do(Orders.From(g,call)):call.Compile(true)();
    // One rule of the automation changes, the rest of them stay.
    void Rule(Action<Policy> change){var next=Us.Policy.Copy();change(next);Go(()=>g.Direct(Us,next));}
    // Work for the second team: now, and after the training that is going on.
    void Later(IEnumerable<Follow> line,IEnumerable<Follow> after=null){var now=line.ToList();var then=after?.ToList();Go(()=>g.Queue(Us,then,now));}
}
