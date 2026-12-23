using System.Text.Json;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

public record Snapshot(int Clock,int Cash,int Receivable,int Wins,int Revenue,int OwnFree,int CloudFree,string Latest);
public static class Readout {
    public static Snapshot View(this World w)=>new(w.Now,w.Me.Cash,w.Me.Pending.Sum(x=>x.Amount),w.Me.Wins,w.Me.Revenue,
        w.Me.Available(0,w.Now),w.Me.Available(1,w.Now),w.Log.LastOrDefault()?.Text??"");
}
public record Session(int Version,World Race,int Slot,Spec Model,int Node,int Bid,string Legacy){
    static readonly JsonSerializerOptions Options=new(){MaxDepth=64};
    public string Encode()=>JsonSerializer.Serialize(this,Options);
    public static Session Decode(string json){
        var s=JsonSerializer.Deserialize<Session>(json,Options);
        if(s?.Version is not(2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11)||s.Race?.Firms.Count<2||s.Race==null||s.Model==null||s.Slot is <0 or >2||s.Node is <0 or >5)throw new FormatException();
        if(s.Version<7&&(s.Race.Period>=36||s.Race.Me.Closed))s.Race.Months=36;
        if(s.Race.Months is not (36 or 72))throw new FormatException();
        if(s.Version<6)s.Race.RefreshMarket();
        if(s.Version<8)foreach(var f in s.Race.Firms)f.Opening=f.Cash;
        if(s.Version<10)foreach(var site in s.Race.Firms.SelectMany(f=>f.Sites))site.PublicBid=site.Bid;
        s.Race.SettleOldFlows();
        return s with{Version=11};
    }
    public static Session New(int seed,string oldJson=null){
        string summary="";
        if(oldJson!=null)try{
            using var d=JsonDocument.Parse(oldJson);
            var old=d.RootElement.GetProperty("Game").Deserialize<Campaign>();
            summary=$"Архив 0.2 · {old.Index} раундов · {old.You.Wins} побед · {old.You.Cash} $ · сетей {old.You.Models.Count}";
        }catch(Exception){summary="Старое сохранение оставлено без изменений";}
        var world=World.Start(seed);world.Eras=world.Living=world.Labs=true;
        return new(11,world,0,Presets[1],0,10000,summary);
    }
    public static Session Sandbox(int seed){
        var world=World.FreePlay(seed);world.Eras=world.Living=world.Labs=true;
        return new(11,world,0,Presets[1],0,10000,"");
    }
}
