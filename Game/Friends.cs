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
        var all=Enumerable.Range(0,people).Select(Friend).Prepend(Myself()).ToArray();var w=World.Gather(73,rules,all.Select((p,i)=>new Singularity.Entry(p.Studio,p.Home,i%2)).ToArray());
        w.Match.Tag=tag;w.Match.Title="Вечер пятницы";w.Match.Nicks=all.Select(p=>p.Nick).ToArray();w.Match.Keys=all.Select(p=>Person.Print(p.KeyFor(tag))).ToArray();
        while(w.Month<month&&!w.Over){foreach(var s in w.Players)if(!s.Closed)Bot.Play(w,s,Enumerable.Range(0,Skills.Count).Select(k=>.7+.6*new Random(w.Id(s)*31+k).NextDouble()).ToArray());w.Step();}
        w.Seat=guest?1:0;var host=new Host(guest?all[1]:all[0],Version,w,48300){Visible=false};
        if(guest){friends.Add(host);Join(WayTo(host));}else Seat(host);
        for(int i=guest?2:1;i<all.Length;i++)friends.Add(new Guest(all[i],Version,WayTo(host)));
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
        var one=friends[0].World;var s=one.Studios[guest?0:1];
        if(args.Contains("offer")){friends[0].Do(Orders.From(one,()=>one.Offer(s,one.Studios[guest?1:0],new Terms(0,0,0,s.Reached.Where(r=>r.Value>=1).Select(r=>r.Key).Take(1).ToArray()),new Terms(s.Cash/40),6,true)));Settled(()=>Incoming().Length>0);}
        if(args.Contains("said")){friends[^1].Say("Кто строит в Техасе? Там осталось мало сети.");Settled(()=>party.Talk.Count(x=>x.From>=0)>0);party.Say("Я. Могу сдать вам мощность до лета.");}
        if(args.Contains("halt")){friends[^1].Halt(true);Settled(()=>party.Halted>=0);}
        if(args.Contains("over")){foreach(var f in friends)f.SetReady(true);party.SetReady(true);Settled(()=>g.Over);}
        if(args.Contains("lost")){friends[0].Dispose();Settled(()=>shut!="");}
        if(args.Contains("cut")){((Link)typeof(Guest).GetField("link",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(party)).Close();friends[0].Dispose();Settled(()=>party.Stand==Stand.Returning);}
        foreach(var a in args)if(a.StartsWith("hall"))OpenHall(a[4]-'0',a.Length>5?a[5]-'0':0);if(args.Contains("menu"))menu=true;if(args.Contains("settings"))settings=true;if(args.Contains("help"))guide=true;if(args.Contains("me"))peopleAt=g.Seat;
        note="";
    }
}
