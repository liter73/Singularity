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
    int startAt=1;
    // What a place holds. Month below zero means that this version cannot read it.
    sealed record Saved(string Name,int Month,int Place,int Of,long Cash,int Models,bool Over,bool Closed,Lamp[] Lamps,int Seat=0);
    readonly Saved[] cards=new Saved[Slots];
    // A finished campaign as it stays in the list. With names the other players of a match.
    public sealed record Past(string Name,int Place,int Of,double Stake,int Month,bool Closed,int Models,double Largest,string Day,string With="",bool Won=false);
    List<Past> pasts=new();
    static readonly (string Name,string About,long Cash)[] Starts={
        ("Скромный","Хватит на одну небольшую модель. Ошибки обходятся дорого.",1_600_000),
        ("Обычный","Хватит на первую модель и спокойный поиск покупателей.",2_500_000),
        ("С запасом","Можно пробовать разные идеи и не бояться первых неудач.",6_000_000)};
    static Saved CardOf(World w)=>new(w.Me.Name,w.Month,w.Place(w.Me),w.Studios.Count,w.Me.Cash,w.Me.Models.Count,w.Over,w.Me.Closed,LampsOf(w),w.Seat);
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
        pasts.Add(new(s.Name,g.Place(s),g.Studios.Count,g.Standing(s),g.Month,s.Closed,s.Made.Count(),s.Made.Select(m=>m.Design.Size).DefaultIfEmpty(0).Max(),DateTime.Now.ToString("dd.MM.yyyy"),with,Online&&g.Results().Any(r=>r.Won&&r.Studios.Contains(s))));
        KeepPasts();
    }
    void KeepPasts(){if(preview)return;using var file=FileAccess.Open(PastPath,FileAccess.ModeFlags.Write);file?.StoreString(JsonSerializer.Serialize(pasts));}
    bool Filling=>cards[slotAt]==null||fresh;
    void StartCampaign(){
        if(nameDraft!=""&&World.NameBlock(nameDraft)!="")return;
        int seed=preview?73:Random.Shared.Next(1,1_000_000);slot=slotAt;
        BeginStudio(World.Create(seed,nameDraft==""?World.NoName:nameDraft.Trim(),Starts[startAt].Cash));gear=firstGear;SaveStudio();KeepSettings();Signal("money");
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
