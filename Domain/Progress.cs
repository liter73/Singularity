namespace Singularity.Race;

public static class Progress {
    // 0 orders only, 1 models and products, 2 everything.
    // Computed from the race itself, so old saves need no migration.
    public static int Stage(this World w){
        var a=w.Me;
        bool selling=a.Products.Count>0||a.Reports.Count>0||a.App!=null||a.LiveApp!=null||a.Usage!=null;
        bool grown=a.Sites.Count>0||a.Clients.Count>0||a.Offer!=null||a.Team.Count>0||a.Bids.Count>0||a.Rounds>0||a.Loan>0||
            a.Hardware.Orders.Count>0||a.Hardware.Bays[1]!=null;
        if(w.Sandbox||w.Over||selling||grown||w.Period>=6||a.Forecast(w.Period)<0)return 2;
        bool paid=a.Wins>a.Pending.Count;
        bool lost=w.Results.Any(r=>r.Winner!=a.Name&&r.Bids.Any(b=>b.Name==a.Name));
        return paid||lost||w.Period>=2||w.Period==1&&a.Models.Count>0?1:0;
    }
}
public sealed partial class World {
    // Runs to the next event that concerns the player, a news item or the start of a month.
    // Results of orders the player skipped do not stop the clock.
    public void NextOwnEvent(){
        int month=Period;
        while(!Over){
            int log=Log.Count,results=Results.Count;
            Advance(Next);
            int foreign=Results.Skip(results).Count(r=>!r.Bids.Any(b=>b.Name==Me.Name));
            if(Period!=month||Log.Count-log>foreign)return;
        }
    }
}
