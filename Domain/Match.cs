using System.Text.Json.Serialization;
namespace Singularity;

// Several people in one world. Nothing in this file and in Pacts.cs and Strikes.cs works in the campaign of one player: there Match is null.
// How a match is won: everybody for himself, team against team, or all together against the rivals.
public enum Goal{Alone,Teams,Together}
// What happens to the studio of somebody who has left.
public enum Absent{Autopilot,Wait}
// The rules of a match. The host sets them before the start and nobody can change them later.
public sealed record Charter {
    public Goal Goal {get;init;}
    public int Seats {get;init;}=4;
    public int Last {get;init;}=Dates.Last; // the month when the match ends
    public int Seconds {get;init;}=40; // the longest month, nothing means that everybody has to be ready
    public int Prepare {get;init;}=180; // the first month may last longer: everybody puts the first model together
    public int Pause {get;init;}=300; // seconds of pause that every player has for the whole match
    public Absent Absent {get;init;}
    public long Cash {get;init;}=2_500_000;
    public bool Second {get;init;}=true; // investors save a studio once
    public string[] Rivals {get;init;}=Bot.All.Select(p=>p.Name).ToArray();
    public double Force {get;init;}=1; // of the rivals
    public double Crowd {get;init;}=1; // how many buyers there are
    public bool Deals {get;init;}=true;
    public double Aid {get;init;}=.1; // the part of a yearly income that may be given away, below nothing there is no limit
    public bool Poach {get;init;}=true;
    public bool Distil {get;init;}=true;
    public bool Push {get;init;}=true;
    public bool Accuse {get;init;}=true;
    public int Peace {get;init;}=12; // months without attacks at the start
    public bool Open {get;init;}=true; // everybody sees the books of the others

    // What the host may choose, one step after another.
    public static readonly int[] Ends=[Dates.At(2025,1),Dates.At(2027,1),Dates.At(2029,1),Dates.At(2031,1)],Clocks=[20,30,40,60,90,0],Prepares=[0,120,180,300],Pauses=[0,120,300,600],Truces=[0,6,12,24];
    public static readonly long[] Purses=[1_600_000,2_500_000,6_000_000,15_000_000];
    public static readonly double[] Forces=[.7,1,1.3],Crowds=[.75,1,1.3],Aids=[0,.05,.1,.25,-1],Odds=[.5,1,2,4];
    public static readonly (string Name,string About,Charter Rules)[] Presets=[
        ("Обычная","Каждый за себя. Разрешено всё, первый год мирный.",new()),
        ("Дружеская","Помогать можно много, нападать нельзя, время идёт спокойно.",new(){Seconds=60,Aid=.25,Poach=false,Distil=false,Accuse=false,Cash=6_000_000}),
        ("Жёсткая","Мало денег, сильные соперники, мира нет с первого дня.",new(){Cash=1_600_000,Force=1.3,Aid=.05,Peace=0,Second=false,Open=false,Crowd=.75}),
        ("Вместе","Все игроки против соперников. Побеждаете или проигрываете вы тоже вместе.",new(){Goal=Goal.Together,Force=1.3,Aid=-1,Seconds=60}),
        ("Быстрая","До конца 2026 года, месяц идёт двадцать секунд.",new(){Seconds=20,Prepare=120,Last=Ends[1],Cash=6_000_000,Peace=6,Pause=120})];
    // The host may send anything, so the rules are read with care.
    public string Block()=>Seats is <2 or >4?"В партии от двух до четырёх игроков":Last<12||Last>Dates.Last?"Проверьте последний год":Seconds is <0 or >600||Prepare is <0 or >3600||Pause is <0 or >3600||Cash is <100_000 or >1_000_000_000||Peace is <0 or >Dates.Last?"Проверьте правила":
        !(Force is >=.3 and <=3)||!(Crowd is >=.3 and <=3)||!(Aid<=10)||Rivals==null||Rivals.Any(r=>Bot.All.All(p=>p.Name!=r))?"Проверьте правила":Goal==Goal.Together&&Rivals.Length==0?"Чтобы победить вместе, нужен хотя бы один соперник":"";
}
// A person who takes part: the studio, the state where it starts, the team and how much more money it has at the start.
public sealed record Entry(string Name,string Home="CA",int Team=0,double Odds=1);
public sealed partial class Match {
    public Charter Charter {get;set;}
    public int Players {get;set;} // the first studios of the world belong to people
    public int[] Teams {get;set;}
    public double Scale {get;set;}=1; // buyers next to the campaign of one player
    [JsonIgnore] public int Count=>Players+Charter.Rivals.Length;
}
public sealed partial class Studio {
    public bool Away {get;set;} // its player is gone, the studio lives by itself
    public bool Saved {get;set;} // investors have already saved it
}
public sealed partial class World {
    public Match Match {get;set;}
    [JsonIgnore] public int Seat {get;set;} // whose eyes look at the world, it is not part of the world
    [JsonIgnore] public Studio Me=>Studios[Seat];
    [JsonIgnore] public int Last=>Match?.Charter.Last??Dates.Last;
    [JsonIgnore] public bool Over=>Month>=Last||(Match==null?Me is {Human:true,Closed:true}:Players.All(s=>s.Closed));
    [JsonIgnore] public IEnumerable<Studio> Players=>Match==null?[Studios[0]]:Studios.Take(Match.Players);
    // The market of the campaign feeds eight studios. With fewer of them it would be a gift, with more a desert.
    static double Fill(int studios)=>Math.Clamp(Math.Pow(studios/8.0,.9),.25,1.6);

    public static string GatherBlock(Charter c,IReadOnlyList<Entry> who){
        if(c==null||who==null)return "Проверьте правила";if(c.Block() is {Length:>0} bad)return bad;
        if(who.Count<2)return "Нужен хотя бы один друг";if(who.Count>c.Seats)return "Игроков больше, чем мест";
        foreach(var e in who){
            if(NameBlock(e.Name) is {Length:>0} wrong)return $"«{e.Name}»: {char.ToLower(wrong[0])+wrong[1..]}";
            if(who.Count(x=>x.Name.Trim().Equals(e.Name.Trim(),StringComparison.OrdinalIgnoreCase))>1)return $"Два игрока назвали студию «{e.Name}»";
            if(States.All.All(t=>t.Code!=e.Home)||!(e.Odds is >=.1 and <=10))return "Проверьте игроков";
        }
        return c.Goal==Goal.Teams&&who.Select(e=>e.Team).Distinct().Count()<2?"Командам нужен хотя бы один игрок с каждой стороны":"";
    }
    // A world for several people. Their studios come first, in the order of their seats.
    public static World Gather(int seed,Charter c,IReadOnlyList<Entry> who){
        if(GatherBlock(c,who) is {Length:>0} bad)throw new ArgumentException(bad);
        var w=new World{Seed=seed,Edition=Now,Match=new(){Charter=c,Players=who.Count,Teams=who.Select((e,i)=>c.Goal==Goal.Teams?e.Team:c.Goal==Goal.Together?0:i).ToArray()}};
        w.Match.Scale=c.Crowd*Fill(w.Match.Count);w.Bourse=w.Quiet();
        foreach(var e in who)w.Studios.Add(new(){Name=e.Name.Trim(),Human=true,Cash=(long)(c.Cash*e.Odds),Sites=[w.Start(States.Get(e.Home))]});
        foreach(var s in w.Studios.ToArray())w.Tell(s,"Студия открыта. Первая задача: собрать свою модель и выпустить её.");
        w.Arrive();foreach(var s in w.Players)w.Suggest(s,null,0);return w;
    }
    // Rivals that the host has left out never appear.
    bool Plays(Persona p)=>Match==null||Match.Charter.Rivals.Contains(p.Name);
    public double Might=>Match?.Charter.Force??1;
    // Until a player thinks of a name for the models, every seat has its own, or four studios would sell four different "Атлас 1".
    static readonly string[] Brands=["Атлас","Орион","Вега","Сириус"];
    public string Brand(Studio s)=>Match==null?Brands[0]:Brands[Id(s)%Brands.Length];
    // People of one team never fight each other and may give as much as they like.
    public bool Mates(Studio a,Studio b)=>Match!=null&&a!=b&&a.Human&&b.Human&&Match.Teams[Id(a)]==Match.Teams[Id(b)];
    public int Id(Studio s)=>Studios.IndexOf(s);
    // The makers of servers and the clouds serve everybody who plays, and those who are under inspection get half.
    double Cut(Studio s)=>Match==null?1:Math.Min(1,8.0/Match.Count)*(s.Curbed>Month?.5:1);

    // What a player may read: the news of the world, his own ones and what others have said aloud.
    public bool Heard(Note n)=>Match==null||n.Studio==""||n.Studio==Me.Name||n.Text.StartsWith(n.Studio)||Players.All(s=>s.Name!=n.Studio);

    // The studio of a player who has left goes on, but nothing is sold or decided for good.
    public bool Leave(Studio s,bool away){if(Match==null||s.Away==away)return false;s.Away=away;Notes.Add(new(Month,"",away?$"Игрок студии {s.Name} вышел, ею управляет автоматика.":$"Игрок студии {s.Name} вернулся.",false,Topic.Release));return true;}
    // Investors save a studio of a player once: for half of what is left to the founders.
    bool Spare(Studio s){
        if(Match is not {Charter.Second:true}||!s.Human||s.Saved)return false;
        long fresh=Math.Clamp(6*Math.Max(0,Running(s)-s.Sales()),Match.Charter.Cash,500_000_000);
        s.Saved=true;s.Owes=-1;s.Limit=0;s.Warned=false;Dilute(s,.5);Pay(s,fresh-s.Cash,Costs.Investors);Free(s);
        Tell(s,$"Инвесторы спасли студию: долг закрыт, на счёте {Dates.Short(fresh)} $. За это они забрали половину вашей доли. Второго раза не будет.",false,Topic.Money);
        Notes.Add(new(Month,"",$"Инвесторы спасли студию {s.Name} от закрытия.",true,Topic.Release));return true;
    }
    void Mourn(Studio s){if(Match!=null&&s.Human){Free(s);Notes.Add(new(Month,"",$"{s.Name} закрывается: закончились деньги.",false,Topic.Release));}}

    // The end of a match. One line for a player, a team or a rival, the best one first.
    public sealed record Result(string Name,double Sum,Studio[] Studios,bool Won,bool People);
    public Result[] Results(){
        var c=Match?.Charter;var people=Players.ToArray();var rivals=Studios.Skip(people.Length).Select(s=>new Result(s.Name,Standing(s),[s],false,false));
        var ours=c?.Goal switch{
            Goal.Teams=>people.GroupBy(s=>Match.Teams[Id(s)]).OrderBy(g=>g.Key).Select(g=>new Result(TeamName(g.Key),g.Sum(Standing),g.ToArray(),false,true)),
            Goal.Together=>[new Result("Игроки",people.Average(Standing),people,false,true)],
            _=>people.Select(s=>new Result(s.Name,Standing(s),[s],false,true))};
        var all=ours.Concat(rivals).OrderByDescending(r=>r.Sum).ToArray();
        // Players and teams compete with each other, rivals decide only when everybody plays together.
        var best=c?.Goal==Goal.Together?all[0]:all.First(r=>r.People);
        return all.Select(r=>r==best&&r.People&&r.Sum>0?r with{Won=true}:r).ToArray();
    }
    public static string TeamName(int team)=>team==0?"Синие":"Рыжие";
}
