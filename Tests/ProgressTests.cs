using Singularity.Race;
using static Singularity.Race.Calendar;
public static class ProgressTests {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    public static void Run(){
        var w=World.Start();
        Check(w.Stage()==0,"orders only at the start");
        Check(w.Submit(w.Me,new(0,Presets[1],0,9000))&&w.Stage()==0,"a bid opens nothing");
        w.Advance(10*Day);
        Check(w.Me.Wins==1&&w.Me.Pending.Count==1&&w.Stage()==0,"an unpaid win opens nothing");
        w.Advance(w.Me.Pending[0].Due);
        Check(w.Stage()==1,"the first payment opens models and products");
        Check(w.Publish(w.Me,new(0,0,Presets[1],6,0,1))&&w.Stage()==2,"the first product opens the rest");

        var lost=World.Start();
        lost.Submit(lost.Me,new(0,Presets[1],0,Order(0,73).Limit));lost.Advance(10*Day);
        Check(lost.Me.Wins==0&&lost.Stage()==1,"a lost order still leaves a model to sell");

        var idle=World.Start();idle.Advance(Month(1));
        Check(idle.Stage()==0,"idle month");
        idle.Advance(Month(2));Check(idle.Stage()==1,"nobody stays locked");
        idle.Advance(Month(6));Check(idle.Stage()==2,"everything is open by July");
        Check(World.FreePlay(73).Stage()==2,"sandbox");
        var poor=World.Start();poor.Me.Cash=5000;
        Check(poor.Stage()==2,"funding is reachable when cash runs out");

        // "Next" stops at the player's own events and skips orders they did not bid for.
        var next=World.Start();next.NextOwnEvent();
        Check(next.Now==Month(1),"nothing of ours before February");
        next=World.Start();next.Submit(next.Me,new(0,Presets[1],0,9000));
        int ready=next.Me.Jobs[0].Quote.Finish,due=Order(0,73).Due,pay=Order(0,73).Pay;
        next.NextOwnEvent();Check(next.Now==ready,"training done");
        next.NextOwnEvent();Check(next.Now==due,"client decision");
        next.NextOwnEvent();Check(next.Now==pay,"payment");
        Console.WriteLine("Progress: unlocking and next event passed");
    }
}
