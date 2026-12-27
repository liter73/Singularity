using Godot;
using Singularity;
using System;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;

// Places for campaigns of one player on the disk, the beginning of a new one and the list of finished ones. The pages themselves are in Menu.cs.
public partial class Main {
    const int Slots=3;
    const string PastPath="user://finished.json";
    static string SlotPath(int i)=>i==0?"user://studio-v5.json":$"user://studio-v5-{i+1}.json";
    string StudioPath=>SlotPath(slot);
    int slot,slotAt; // the place of the campaign in play and the one chosen in the menu
    bool fresh; // a new campaign is about to take a place that is not empty
    string nameDraft="";
    // How a new campaign begins, which purse it gets and the number of its world. All three together are the code that a friend may type in.
    Mode startMode;
    int startAt=1,startSeed;
    string codeDraft=""; // what is written in the line of the code
    System.Threading.Tasks.Task<World> brew; // a world that has to live some years before its player comes
    // What a place holds. Month below zero means that this version cannot read it.
    sealed record Saved(string Name,int Month,int Place,int Of,long Cash,int Models,bool Over,bool Closed,Lamp[] Lamps,int Seat=0,Mode Mode=Mode.Usual,string Code="");
    readonly Saved[] cards=new Saved[Slots];
    // A finished campaign as it stays in the list. With names the other players of a match.
    public sealed record Past(string Name,int Place,int Of,double Stake,int Month,bool Closed,int Models,double Largest,string Day,string With="",bool Won=false,Mode Mode=Mode.Usual,string Line="",string[] Friends=null);
    static bool Solo(Past p)=>string.IsNullOrEmpty(p.With);
    int? BestPlace(Mode mode)=>pasts.Where(p=>Solo(p)&&p.Mode==mode&&!p.Closed).Select(p=>(int?)p.Place).Min();
    List<Past> pasts=new();
    // What the three purses of every start mean.
    static readonly string[] Wallets={"Денег мало, ошибки обходятся дорого.","Хватит на спокойное начало.","Можно пробовать разные идеи и не бояться первых неудач."};
    static Saved CardOf(World w)=>new(w.Me.Name,w.Month,w.Place(w.Me),w.Studios.Count,w.Me.Cash,w.Me.Models.Count,w.Over,w.Me.Closed,LampsOf(w),w.Seat,w.Mode,Codes.Of(w));
    void ReadCards(){
        for(int i=0;i<Slots;i++){
            if(i==slot&&g!=null){cards[i]=CardOf(g);continue;}
            cards[i]=null;if(preview)continue;
            foreach(string path in new[]{SlotPath(i),SlotPath(i)+".bak"})if(cards[i] is not {Month:>=0}&&FileAccess.FileExists(path))
                try{cards[i]=CardOf(World.Decode(FileAccess.GetFileAsString(path)));}catch(Exception){cards[i]=new("Другая версия",-1,0,0,0,0,true,false,[]);}
        }
        ReadPasts();
    }
    void ReadPasts(){if(!preview&&FileAccess.FileExists(PastPath))try{pasts=JsonSerializer.Deserialize<List<Past>>(FileAccess.GetFileAsString(PastPath))??new();}catch(JsonException){pasts=new();}}
    // The last month puts the campaign on the list.
    void KeepPast(){
        var s=Us;ReadPasts();string with=Online?string.Join(", ",party.Room.Chairs.Where((_,i)=>i!=party.Mine).Select(c=>c.Nick)):"";
        pasts.Add(new(s.Name,g.Place(s),g.Studios.Count,g.Standing(s),g.Month,s.Closed,s.Made.Count(),s.Made.Select(m=>m.Design.Size).DefaultIfEmpty(0).Max(),DateTime.Now.ToString("dd.MM.yyyy"),with,Online&&g.Results().Any(r=>r.Won&&r.Studios.Contains(s)),g.Mode,Online?"":Epilogue.Of(g).Encode()));
        KeepPasts();
    }
    void KeepPasts(){if(preview)return;using var file=FileAccess.Open(PastPath,FileAccess.ModeFlags.Write);file?.StoreString(JsonSerializer.Serialize(pasts));}
    bool Filling=>cards[slotAt]==null||fresh;
    // The form for a new campaign gets a world of its own every time.
    void Form(){NewSeed();Fill("Название студии");}
    void NewSeed(){startSeed=preview?73:Random.Shared.Next(1,Codes.Seeds);TellCode();}
    void TellCode()=>codeDraft=Codes.Write(new(startMode,startAt,startSeed));
    void PickStart(Mode mode){startMode=mode;TellCode();}
    // A code of a friend chooses the start and the purse as well.
    void TypeCode(string text){codeDraft=text;if(Codes.Read(text) is {} key){startMode=key.Mode;startAt=key.Purse;startSeed=key.Seed;}}
    string FormBlock()=>nameDraft!=""&&World.NameBlock(nameDraft) is {Length:>0} name?name:Codes.Fault(codeDraft);
    void StartCampaign(){
        if(brew!=null||FormBlock()!="")return;
        var key=new Codes.Key(startMode,startAt,startSeed);string name=nameDraft==""?World.NoName:nameDraft.Trim();typing="";
        if(Starts.Of(key.Mode).From==0)Enter(World.Create(key,name));else brew=System.Threading.Tasks.Task.Run(()=>World.Create(key,name));
    }
    // The years without the player take a second or two, the menu says so meanwhile.
    void Brew(){if(brew is not {IsCompleted:true} done)return;brew=null;if(done.IsCompletedSuccessfully)Enter(done.Result);else settled="мир";}
    void Enter(World w){
        slot=slotAt;BeginStudio(w);gear=firstGear;SaveStudio();KeepSettings();Signal("money");
        if(Ready().FirstOrDefault() is {} first)Present(first); // whoever comes late has a model to release on the first day
    }
    void ContinueCampaign(){
        if(cards[slotAt] is not {Month:>=0})return;
        if(slotAt==slot&&g!=null){opening=false;typing="";return;}
        int from=slot;slot=slotAt;if(LoadStudio()){opening=false;KeepSettings();}else slot=from;
    }
    // The place becomes free, the copy goes too.
    void Erase(int at){
        cards[at]=null;if(at==slot){g=null;within=false;}if(preview)return;
        using var dir=DirAccess.Open("user://");foreach(string end in new[]{"",".bak",".tmp"})if(FileAccess.FileExists(SlotPath(at)+end))dir.Remove(SlotPath(at)+end);
    }
}
