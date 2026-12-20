using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Hardware;
static class HardwareTests {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
    public static void Run(){
        var w=World.Start();var f=w.Me;var h=f.Hardware;
        Check(!w.Buy(f,1,2)&&!w.Buy(f,1,3)&&!h.Routes(0).Contains(4),"calendar");
        Check(!w.Buy(f,0,1)&&w.Buy(f,1,1)&&!w.Buy(f,1,1)&&f.Cash==151000,"one paid order");
        Check(!w.Develop(f,Presets[1],1,2),"in transit");
        var restored=Session.Decode(new Session(5,w,0,Presets[1],0,9000,"").Encode()).Race;
        restored.Advance(18*Day);Check(restored.Me.Hardware.Bays[1]?.Model==1,"delivery after load");
        w.Advance(18*Day);Check(h.Reserved()==7,"power");
        var m=Presets[1];var single=w.StudyQuote(f,m,0,0);var slow=w.StudyQuote(f,m,0,3);
        Check(w.Upgrade(f,false)&&!w.Upgrade(f,false),"network upgrade");
        var fast=w.StudyQuote(f,m,0,3);
        Check(fast.End<slow.End&&slow.End<single.End,"scaling");
        Check(w.Develop(f,m,0,3)&&!w.Sell(f,0)&&!w.Sell(f,1),"protect hardware");
        Check(f.Available(0,w.Now)==fast.End&&f.Available(2,w.Now)==fast.End&&f.Available(1,w.Now)==w.Now,"cluster lock");
        Console.WriteLine($"355M 22B min incl setup: DGX-1 {single.End-w.Now}, pair 10G {slow.End-w.Now}, 100G {fast.End-w.Now}");
        w.Advance(fast.End);
        Check(w.Sell(f,1)&&!w.Sell(f,1)&&h.Kwh>0&&f.Cash==300000+f.Ledger.Sum(x=>x.Sum),"sell once");
        var late=World.Start();late.Me.Cash=600000;
        int launch=At(2020,5,14);late.Advance(launch-1);
        Check(!late.Buy(late.Me,1,2),"early A100");
        late.Advance(launch);
        Check(!late.Buy(late.Me,1,2)&&late.Upgrade(late.Me,true)&&late.Buy(late.Me,1,2),"circuit");
        late.Advance(launch+49*Day);
        var large=new Spec(36,1280,22,false,CellGraph.Normal(CellGraph.Make("AFFF",1,12,23,34,45)));
        Check(late.PlanStage(late.Me,large,0,0).Block!=""&&late.PlanStage(late.Me,large,0,2).Block=="","per GPU memory");
        Check(!late.Me.Hardware.Routes(P4-1).Contains(4)&&late.Me.Hardware.Routes(P4).Contains(4),"P4");
        Check(late.Experiment(late.Me,m,1,0,8000,false),"probe");
        late.Advance(late.Me.Research.Single().End);
        Check(late.Experiment(late.Me,m,1,2,8000,true),"move checkpoint");
        late.Advance(late.Now+6*Day);Check(late.Me.Trials.Single().Percent==100&&late.Me.Trials.Single().Paid<2400,"no double setup");
        int id=Enumerable.Range(18,70).First(i=>Private(i,73));
        var closed=World.Start();closed.Advance(Month(id/3));
        Check(!closed.Submit(closed.Me,new(id,Presets[0],1,6000))&&closed.Submit(closed.Me,new(id,Presets[0],0,6000)),"local tender");
        var bot=World.Start();bot.Advance(Month(6));var rival=bot.Firms[1];rival.Hardware.CloudSpend=90000;
        Bot.Act(bot,rival);Check(rival.Hardware.Orders.Count>0||rival.Hardware.Bays[1]!=null,"bot capacity decision");
        Console.WriteLine("0.6 checks passed");
    }
}
