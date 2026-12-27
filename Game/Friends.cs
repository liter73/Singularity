using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// Other players for scenarios and pictures. They live in the same program, but talk to it over real connections like everybody else.
public partial class Main {
    readonly List<Party> friends=new();
    static Person Friend(int i)=>new(new[]{"Аня","Пётр","Мира"}[i],new[]{"Северный ветер","Нейроцех","Орбита"}[i],new[]{"TX","WA","VA"}[i],"secret of friend "+i);
    // Lets everybody talk until something is true.
    bool Settled(Func<bool> done,int patience=5000){
        for(int i=0;i<patience&&!done();i++){RunParty(.002f);Friendly(.002);System.Threading.Thread.Sleep(1);}
        return done();
    }
    void Friendly(double delta){foreach(var f in friends){f.Poll(delta);while(f.Next(out _)){}}}
    static Invite WayTo(Host h)=>new([System.Net.IPAddress.Loopback],h.Port,h.Key);
    // A room with friends at the table. Guest means that somebody else has opened it.
    void RoomWith(int people,Charter rules,bool guest=false){
        nick="Лев";studioDraft="Первый свет";homeDraft="CA";charter=rules;titleDraft="Вечер пятницы";
        if(guest){var h=new Host(Friend(0),Version,titleDraft,rules,48200){Visible=false};friends.Add(h);Join(WayTo(h));}else{shown=false;OpenRoom();}
        var host=party as Host??(Host)friends[0];
        for(int i=guest?1:0;i<people;i++){var f=new Guest(Friend(i),Version,WayTo(host));friends.Add(f);if(!Settled(()=>f.Stand==Stand.Table))GD.PrintErr("A friend cannot sit down: "+f.Trouble);}
        if(!Settled(()=>party.Stand==Stand.Table&&party.Room.Chairs.Length==people+1))GD.PrintErr("No room: "+party?.Trouble);
    }
    // A match that has already come to some month: everybody was a careful player until then.
    void MatchWith(int people,Charter rules,int month,bool guest=false){
        nick="Лев";studioDraft="Первый свет";homeDraft="CA";charter=rules;const string tag="0123456789ABCDEF01234567";
        var all=Enumerable.Range(0,people).Select(Friend).Prepend(Myself()).ToArray();if(guest)(all[0],all[1])=(all[1],all[0]);int own=guest?1:0;var w=World.Gather(73,rules,all.Select((p,i)=>new Singularity.Entry(p.Studio,p.Home,i%2)).ToArray());
        w.Match.Tag=tag;w.Match.Title="Вечер пятницы";w.Match.Nicks=all.Select(p=>p.Nick).ToArray();w.Match.Keys=all.Select(p=>Person.Print(p.KeyFor(tag))).ToArray();
        while(w.Month<month&&!w.Over){foreach(var s in w.Players)if(!s.Closed)Bot.Play(w,s,Enumerable.Range(0,Skills.Count).Select(k=>.7+.6*new Random(w.Id(s)*31+k).NextDouble()).ToArray());w.Step();}
        w.Seat=0;var host=new Host(all[0],Version,w,48300){Visible=false};
        if(guest){friends.Add(host);Join(WayTo(host));}else Seat(host);
        for(int i=1;i<all.Length;i++)if(i!=own)friends.Add(new Guest(all[i],Version,WayTo(host)));
        if(!Settled(()=>host.Room.Chairs.All(c=>c.Here)))GD.PrintErr("Not everybody has come");
        host.Begin();if(!Settled(()=>Online&&friends.All(f=>f.World!=null)))GD.PrintErr("The match does not begin: "+host.BeginBlock());
    }
    // A picture of a room or of a match: room|match, two|four, guest, teams|together|closed, month40, hall81, offer, said, halt, over, and for a guest lost or cut.
    void MatchPreview(string[] args){
        int people=args.Contains("two")?1:args.Contains("four")?3:2,month=args.Where(a=>a.StartsWith("month")).Select(a=>int.Parse(a[5..])).DefaultIfEmpty(0).First();bool guest=args.Contains("guest");large=args.Contains("large");
        var rules=args.Contains("teams")?new Charter{Goal=Goal.Teams}:args.Contains("together")?Charter.Presets[3].Rules:args.Contains("closed")?new Charter{Open=false,Peace=0}:new Charter{Peace=Math.Min(12,month)};
        if(args.Contains("room")){
            RoomWith(people,rules,guest);
            friends[^1].Say("Привет! Давайте первый год без войны.");Settled(()=>party.Talk.Count(s=>s.From>=0)>0);party.Say("Хорошо, мир на год уже стоит в правилах.");
            if(friends[^1] is Guest f){f.Wish(f.Me.Studio,f.Me.Home,1,true);}(party as Host)?.SetRules(rules with{Pause=600});if(friends[^1] is Guest q)q.Wish(q.Me.Studio,q.Me.Home,1,true);
            Settled(()=>party.Room.Chairs[^1].Ready);foreach(var a in args)if(a.StartsWith("rules"))ruleShelf=a[5]-'0';return;
        }
        MatchWith(people,rules,month,guest);
        var one=friends[0].World;
        if(args.Contains("offer")){
            // The friend with the most free power lets some of it at a fair price.
            var from=friends.MaxBy(f=>one.Lendable(one.Studios[f.Mine]));var a=from.World.Studios[from.Mine];var me=from.World.Studios[g.Seat];
            var give=new Terms(PF:Math.Floor(Math.Min(from.World.Lendable(a),me.Cash*.15/(from.World.RentPrice()*6))));
            from.Do(Orders.From(from.World,()=>from.World.Offer(a,me,give,new Terms((long)from.World.Price(a,me,give,6)/100_000*100_000),6,true)));Settled(()=>Incoming().Length>0);
        }
        if(args.Contains("said")){friends[^1].Say("Кто строит в Техасе? Там осталось мало сети.");Settled(()=>party.Talk.Count(x=>x.From>=0)>0);party.Say("Я. Могу сдать вам мощность до лета.");}
        if(args.Contains("halt")){friends[^1].Halt(true);Settled(()=>party.Halted>=0);}
        if(args.Contains("over")){foreach(var f in friends)f.SetReady(true);party.SetReady(true);Settled(()=>g.Over);}
        if(args.Contains("lost")){friends[0].Dispose();Settled(()=>shut!="");}
        if(args.Contains("cut")){((Link)typeof(Guest).GetField("link",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(party)).Close();friends[0].Dispose();Settled(()=>party.Stand==Stand.Returning);}
        foreach(var a in args)if(a.StartsWith("hall"))OpenHall(a[4]-'0',a.Length>5?a[5]-'0':0);if(args.Contains("menu"))menu=true;if(args.Contains("settings"))settings=true;if(args.Contains("help"))guide=true;if(args.Contains("me"))peopleAt=g.Seat;
        foreach(var a in args)if(a.StartsWith("desk"))strikeAt=a[4]-'0';if(args.Contains("pact")&&Incoming().Length>0)pactAt=Incoming()[0].Id;
        note="";
    }

    // A picture of the menu: menu:2 is the third page, menu:43 its fourth shelf, pasts and copies fill the lists.
    void MenuPreview(string[] args){
        if(args.Contains("welcome"))Welcome();foreach(var a in args)if(a.StartsWith("menu:")){Welcome((Page)(a[5]-'0'));if(a.Length>6)settingsAt=guideAt=a[6]-'0';}if(args.Contains("fresh")){fresh=true;Form();}foreach(var a in args)if(a.StartsWith("start:")){PickStart((Mode)(a[6]-'0'));if(a.Length>7){startAt=a[7]-'0';TellCode();}}
        if(args.Contains("duel")){
            KeepPast();var mine=Epilogue.Of(g);var friend=mine with{Name="Северный ветер",Place=1,Stake=mine.Stake*1.3,Models=mine.Models-4,Firsts=mine.Firsts+2,Path=mine.Path.Select((v,i)=>v*(.5+.018*i)).ToArray()};
            pasts[^1]=pasts[^1] with{Friends=args.Contains("trio")?[friend.Encode(),(mine with{Name="Нейроцех",Place=4,Stake=mine.Stake*.4,Path=mine.Path.Select(v=>v*.4).ToArray()}).Encode()]:[friend.Encode()]};Welcome(Page.Past);if(!args.Contains("table"))OpenPast(pasts.Count-1);
        }
        if(args.Contains("brew"))brew=new(()=>null);if(args.Contains("pasts"))for(int i=0;i<6;i++)pasts.Add(new("Студия "+(i+1),1+i*3%8,10,3.2e11/(i+1),Dates.Last,i==4,20+i,1200/(i+1),"23.12.2026",i%2==1?"Аня, Пётр":"",i==1,(Mode)(i%5)));
        if(args.Contains("copies")){
            string[] nicks=["Аня","Лев","Пётр"],studios=["Северный ветер","Первый свет","Нейроцех"];var day=new DateTime(2026,12,26);
            copies=[new("A","Вечер пятницы",61,Dates.Last,nicks,studios,1,false,day,"K7M2-9QXW-4T"),new("B","Семья",26,Dates.Last,["Лев","Мира"],["Первый свет","Орбита"],0,false,day.AddDays(-6))];
            previewRooms=[new("Партия Мира","Мира",2,4,true,-1,Wire.Door,5,Wire.Rules,"C"),new("Долгая зима","Олег",3,3,false,48,Wire.Door,6,Wire.Rules,"D"),new("Старая версия","Вера",1,4,false,-1,Wire.Door,7,"?","E")];
        }
    }
    void Hit(Key key,char letter='\0')=>_Input(new InputEventKey{Keycode=key,Pressed=true,Unicode=letter});
    async System.Threading.Tasks.Task Write(string field,string text){await Press(field);Hit(Key.End);for(int i=0;i<90;i++)Hit(Key.Backspace);foreach(char c in text)Hit(Key.None,c);await Drawn();}
    // Two evenings from the first click to the last: in the first one this program is the host, in the second one a guest whose host goes away.
    async void NetTest(){
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        async System.Threading.Tasks.Task<bool> Until(Func<bool> done,string what){
            for(double end=Time.GetTicksMsec()+8000;Time.GetTicksMsec()<end&&!done();)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(!done())Expect(false,"waiting: "+what);return done();
        }
        World Of(int friend)=>friends[friend].World;bool Same()=>friends.All(f=>f.World!=null&&f.World.Encode()==g.Encode());
        async System.Threading.Tasks.Task Month(){int now=g.Month;foreach(var f in friends)f.SetReady(true);await Press("Готов?");await Until(()=>g.Month>now&&friends.All(f=>f.World?.Month==g.Month),"month "+(now+1));}
        preview=false;gate=false;Engine.MaxFps=0;RenderingServer.RenderLoopEnabled=false; // nobody looks at these pictures

        // The page and a room with a password.
        Welcome();await Press("Сетевая игра");Expect(page==Page.Net,"the page of matches");
        await Write("Имя игрока","Лев");await Write("Ваша студия","Первый свет");await Write("Название партии","Вечер пятницы");await Write("Пароль партии","кот");
        Expect(nick=="Лев"&&studioDraft=="Первый свет","words come into the lines");await Write("Код приглашения","это не код");Hit(Key.Enter);Expect(netTrouble!=""&&party==null,"a wrong code is explained");
        await Press("Открыть комнату");Expect(party is Host&&opening,"a room");if(party is not Host host){GetTree().Quit(1);return;}
        Expect(Invite.Read(Code()) is {} way&&way.Port==host.Port&&way.Room==host.Key,"the code leads here");
        var anna=new Guest(Friend(0),Version,WayTo(host));friends.Add(anna);await Until(()=>anna.Stand==Stand.Locked,"the door is locked");anna.Unlock("пёс");await Until(()=>anna.Trouble!="","a wrong password");anna.Unlock("кот");await Until(()=>anna.Stand==Stand.Table,"the right password");
        var peter=new Guest(Friend(1),Version,WayTo(host));friends.Add(peter);await Until(()=>peter.Stand==Stand.Locked,"the second guest");peter.Unlock("кот");await Until(()=>host.Room.Chairs.Length==3&&peter.Stand==Stand.Table,"three at the table");
        // The rules, a start, words.
        await Press("Мест: 3");Expect(host.Room.Rules.Seats==3,"three seats");await Press("Месяц длится: готовы все");await Press("Правила: Отношения");await Press("Мир в начале: Нет");await Press("Правила: Соперники");await Press("Соперник: Mistral AI");
        Expect(host.Room.Rules is {Seconds:0,Peace:0}&&!host.Room.Rules.Rivals.Contains("Mistral AI"),"rules follow the clicks");await Until(()=>anna.Room.Rules.Peace==0&&SameRules(anna.Room.Rules,host.Room.Rules),"guests see the rules");
        await Press("Старт: Орегон");Expect(host.Room.Chairs[0].Home=="OR","another state");await Write("Моя студия","Рассвет");Expect(host.Room.Chairs[0].Studio=="Рассвет","another name");await Press("Аня: Без форы");Expect(host.Room.Chairs[1].Odds>1,"more money for a friend");
        await Write("Сообщение","Всем привет");Hit(Key.Enter);await Until(()=>anna.Talk.Any(s=>s.Text=="Всем привет"),"words arrive");
        Expect(host.BeginBlock()!="","somebody is not ready");foreach(var f in friends)f.Wish(f.Me.Studio,f.Me.Home,0,true);await Until(()=>host.BeginBlock()=="","everybody is ready");
        await Press("Начать партию");await Until(()=>Online&&friends.All(f=>f.World!=null),"the match begins");Expect(!opening&&Us.Name=="Рассвет"&&Us.Sites[0].State=="OR"&&g.Studios.Count>=3&&Rail.Length==9,"the own studio");await Until(Same,"the same world everywhere");

        // Orders of the screens go to everybody.
        var taste=Enumerable.Repeat(1.0,Skills.Count).ToArray();var first_=Bot.Plan(g,Us,taste);var line=Bot.Family(g,Us,taste,.4);string brand=g.Brand(Us);Go(()=>g.Start(Us,first_,brand,null,line));await Until(()=>Us.Project!=null&&Of(0).Studios[0].Project!=null,"the training starts everywhere");
        await Month();Expect(g.Month==1&&Same(),"the first month is the same everywhere");
        // A pause belongs to everybody.
        await Press("Пауза ");await Until(()=>anna.Halted==0,"a pause for all");await Press("Продолжить");await Until(()=>anna.Halted<0,"the time goes on");
        anna.Halt(true);await Until(()=>party.Halted==1,"a friend stops the time");await Press("Продолжить");await Until(()=>party.Halted<0,"the host may end any pause");
        // An offer comes, waits in the hall of players and is signed.
        var hers=Of(0);anna.Do(Orders.From(hers,()=>hers.Offer(hers.Me,hers.Studios[0],new Terms(100_000,0,0,null,null,0,0),new Terms(90_000,0,0,null,null,0,0),12,true)));await Until(()=>Incoming().Length==1&&toasts.Count>0&&toasts[0].Tab==1,"an offer");
        await Press("Новое сообщение");Expect(hall==PartyHall&&shelf==1&&pactAt==Incoming()[0].Id,"the news lead to the agreement");long cash=Us.Cash;await Press("Принять");Expect(Us.Cash==cash+10_000&&g.Truce(Us,g.Studios[1])!=null,"signed");await Until(Same,"signed everywhere");
        // The own offer with a slider.
        await Press("Новая сделка");await Press("Кому: Пётр");Expect(mateAt==2,"to whom");await Sees("");var bar=hit.First(h=>Math.Abs(h.box.Size.Y-36)<.1&&h.box.Size.X>200).box;ClickAt(new(bar.Position.X+bar.Size.X*.45f,bar.GetCenter().Y));Expect(giving.Cash>0,"money on a slider");await Press("Перемирие: Да");await Press("Предложить");
        await Until(()=>Of(1).PactsOf(Of(1).Me).Any(p=>!p.Signed),"the offer arrives");var his=Of(1);int number=his.PactsOf(his.Me).FirstOrDefault(p=>!p.Signed)?.Id??0;peter.Do(Orders.From(his,()=>his.Decline(his.Me,number)));await Until(()=>!g.PactsOf(Us).Any(p=>!p.Signed),"the answer comes back");
        // Attacks: the button knows why it is not possible.
        await Press("Действия");await Press("Наступление");await Press("Чужие ответы");await Press("Жалоба");await Press("Переманить людей");await Press("У кого: Аня");await Sees("");Expect(footed&&g.PoachBlock(Us,g.Studios[1],minds_)!="","a truce protects");
        await Press("Игроки");await Press("Игрок: Лев");await Press("Удержание людей: Да");Expect(Us.Loyal,"people are kept");await Until(Same,"after all the orders");
        // Words.
        peter.Say("Кто первый?");await Until(()=>toasts.Any(t=>Tongue.Bare(t.Text)=="Кто первый?"),"a line above");Hit(Key.Enter);Expect(hall==PartyHall&&shelf==3&&typing=="Сообщение","Enter leads to the talk");await Sees("");foreach(char c in "Я")Hit(Key.None,c);await Sees("");Hit(Key.Enter);await Until(()=>peter.Talk.Any(s=>s.Text=="Я"),"an answer");
        // Somebody leaves, the studio lives on, the same person comes back.
        Hit(Key.Escape);Hit(Key.Escape);peter.Dispose();friends.Remove(peter);await Until(()=>Us!=null&&g.Studios[2].Away,"the studio of a friend runs by itself");await Month();
        peter=new Guest(Friend(1),Version,WayTo(host));friends.Add(peter);await Until(()=>!g.Studios[2].Away&&peter.World!=null,"the studio is given back");await Until(Same,"the same after the return");
        // To the last month with the button for everything, then once more.
        rolling=false;Hit(Key.Key1);for(int i=0;i<3;i++)await Month();Expect(Same(),"some months later "+string.Join(", ",friends.Select(f=>f.World.Month)));
        Expect(Copies().Length>0||new Func<bool>(()=>{copiesRead=0;return Copies().Length>0;})(),"a copy on the disk");
        host.World.Match.Charter=host.World.Match.Charter with{Last=g.Month+1};foreach(var f in friends)f.World.Match.Charter=f.World.Match.Charter with{Last=g.Month+1};await Month();await Until(()=>g.Over,"the end");
        Expect(await Sees("Сыграть ещё раз"),"the end of a match");Expect(pasts.Count>0&&pasts[^1].With!="","the match is in the list");await Press("Сыграть ещё раз");await Until(()=>opening&&party.Stand==Stand.Table&&friends.All(f=>f.Stand==Stand.Table),"the same people sit down again");
        await Press("Выйти");await Press("Точно выйти?");Expect(party==null&&page==Page.Net&&opening,"out of the room");friends.Clear();

        // The second evening: a friend is the host, this program is a guest with a code.
        copiesRead=0;foreach(var k in Copies())Archive.Delete(MatchFolder,k);copiesRead=0;
        var other=new Host(Friend(0),Version,"Суббота",new Charter{Seconds=0,Seats=3},48400){Visible=false};friends.Add(other);var second=new Guest(Friend(1),Version,WayTo(other));friends.Add(second);await Until(()=>second.Stand==Stand.Table,"a friend of a friend");second.Wish("Нейроцех","WA",0,true);
        await Write("Код приглашения",new Invite([System.Net.IPAddress.Loopback],other.Port,other.Key).Code());await Press("Войти");await Until(()=>party?.Stand==Stand.Table,"in by a code");
        Expect(!named.Any(b=>b.name.StartsWith("Мест: ")),"a guest only reads the rules");await Press("Старт: Невада");await Until(()=>other.Room.Chairs[2].Home=="NV","the start of a guest");await Press("Готов");await Until(()=>other.BeginBlock()=="","ready");
        other.Begin(5);await Until(()=>Online&&!opening,"the match of a friend begins");Expect(ownSeat==2&&Us==g.Studios[2]&&FirmTint(2)==Series[0],"the own colour");await Month();await Month();Expect(g.Month==2,"two months");
        await Until(()=>{copiesRead=0;return Copies().Any(k=>k.Month==2);},"the copy of a guest");other.Dispose();friends.Clear();await Until(()=>shut!="","the host has gone");
        // The friend is quicker and opens the match for everybody. The own network shows where.
        var copy=World.Read(second.Copy);copy.Seat=second.Mine;var heir=new Host(Friend(1),Version,copy,48600);second.Dispose();friends.Add(heir);await Until(()=>Heir()!=null,"somebody goes on");await Press("Войти");await Until(()=>party.Stand==Stand.Table&&heir.Room.Chairs[2].Here,"in the room of the heir");
        heir.Begin();await Until(()=>Online&&party.Stand==Stand.Playing&&g.Month==2&&ownSeat==2,"the match goes on at the heir");heir.Dispose();friends.Clear();await Until(()=>shut!="","the heir has gone as well");
        await Press("Продолжить как хозяин");Expect(party is Host{Room.Fixed:true},"a guest takes the match over");friends.Add(new Guest(Friend(0),Version,WayTo((Host)party)));friends.Add(new Guest(Friend(1),Version,WayTo((Host)party)));await Until(()=>party.Room.Chairs.All(c=>c.Here),"the old host comes as a guest");
        await Press("Продолжить партию");await Until(()=>Online&&friends[0].World!=null,"it goes on");Expect(g.Month==2&&Us==g.Studios[2]&&friends[0].World.Seat==0,$"everybody has the own studio: month {g.Month}, seats {g.Seat} and {friends[0].World.Seat}");await Month();Expect(g.Month==3&&Same(),"and one more month");
        await Press("Меню");await Press("Выйти из партии");await Press("Нажмите ещё раз");Expect(party==null&&opening&&page==Page.Net,"back in the menu");Expect(await Sees("Открыть: Суббота"),"the match waits on the page");
        foreach(var f in friends)f.Dispose();preview=true;GD.Print("Two evenings with friends, from the first click to the last: "+ok);GetTree().Quit(ok?0:1);
    }
}
