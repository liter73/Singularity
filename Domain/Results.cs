using System.Text.Json.Serialization;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

// Money for several months ahead. Only campaigns saved while the game had events with a choice hold it.
public record Flow(int From,int Until,int Sum,string Reason,string Who=null);
public sealed partial class Firm {
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public List<Flow> Flows {get;set;}
}
public sealed partial class World {
    // Value of the player's share and of the strongest rival's, one point a month.
    public List<int> Trail {get;set;}=new();
    public List<int> Field {get;set;}=new();
    // For a studio that ran out of money: the month after which its value only fell.
    public int Peak()=>Trail.Count==0?0:Trail.LastIndexOf(Trail.Max());
    // The game has no events any more. Money promised to the player comes at once, what the player owed is forgiven.
    internal void SettleOldFlows(){
        foreach(var f in Firms.Where(f=>f.Flows!=null)){
            int due=f.Flows.Where(x=>x.Sum>0).Sum(x=>x.Sum*Math.Max(0,x.Until-Math.Max(x.From,Period+1)+1));
            if(due>0&&!f.Closed)Book(f,due,"Расчёт по старым договорам","capital");
            f.Flows=null;
        }
    }
}
