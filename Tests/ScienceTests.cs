using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.CellGraph;
static class ScienceTests {
    static void Check(bool b,string why){if(!b)throw new Exception(why);}
    public static void Run(){
        Check(Curves.Data.Length==86,"reference count");
        double[] abs(ReferencePoint r,int excluded){
            var p=Curves.At(r.Size,r.Step<0?143000d*2097152:r.Step*2097152d,excluded);
            return new[]{Math.Abs(p.Loss-r.Value.Loss),Math.Abs(p.Completion-r.Value.Completion),Math.Abs(p.Reasoning-r.Value.Reasoning)};
        }
        // Calibrate on leave-one-size-out interior profiles. The other sets never set the radius.
        var cal=Curves.Data.Where(x=>x.Series=="base"&&x.Size is 160 or 410).Select(r=>abs(r,r.Size)).ToArray();
        double[] radius=Enumerable.Range(0,3).Select(i=>cal.Select(e=>e[i]).Order().ElementAt((int)Math.Ceiling(.9*(cal.Length+1))-1)).ToArray();
        Console.WriteLine("Empirical radii (log PPL, LAMBADA pp, PIQA pp): "+string.Join(" ",radius.Select(x=>x.ToString("F3"))));
        foreach(string family in new[]{"dedup","opt","bloom"}){
            var es=Curves.Data.Where(x=>x.Series==family).Select(r=>abs(r,0)).ToArray();
            Console.WriteLine($"{family} n={es.Length} MAE/hits: "+string.Join(" | ",Enumerable.Range(0,3).Select(i=>$"{es.Average(a=>a[i]):F3} / {es.Count(a=>a[i]<=radius[i])}")));
        }
        var hidden=Curves.Data.Where(r=>r.Series=="dedup"&&r.Step==13000).ToArray();
        foreach(int early in new[]{1000,3000}){
            double model=0,flat=0;
            foreach(var end in hidden){
                var obs=Curves.Data.Single(x=>x.Series=="dedup"&&x.Size==end.Size&&x.Step==early);
                double baseline=Curves.At(end.Size,early*2097152d).Completion;
                double predicted=obs.Value.Completion+Curves.At(end.Size,13000*2097152d).Completion-baseline;
                model+=Math.Abs(predicted-end.Value.Completion);
                flat+=Math.Abs(obs.Value.Completion-end.Value.Completion);
            }
            Console.WriteLine($"LAMBADA dedup {early}->13000 n={hidden.Length}: reference increment MAE {model/hidden.Length:F3} vs persisted {flat/hidden.Length:F3} pp");
        }
        var s=Presets[1] with{Graph=Local};
        Check(Span(s)==1024&&Parameters(s)==355&&Minutes(s,22)<Minutes(Presets[1],22),"local kernel");
        Check(Span(s with{Graph=Make("CF--",1,12,25)})==49,"receptive field");
        Check(CheckGraph(Make("AF--",1,25))&&CheckGraph(Make("F---",1,15))&&CheckGraph(Make("AC--",1,15)),"invalid");
        Check(!Valid(new(36,1280,22,false,Make("AFFF",1,12,23,34,45))),"OOM");
        Check(Normal(Make("--AF",3,4,5,34,35,45))==null,"renumbered base");
        Check(Normal(Make("FA--",1,2,5,15,25))==CellGraph.Parallel,"isomorphic parallel");
        int seed=73;
        var w=World.Start(seed);var f=w.Me;
        var q=w.PlanStage(f,s,0,1);
        Check(!w.Experiment(f,s,0,1,q.Cost-1,false)&&f.Cash==300000,"budget");
        Check(w.Experiment(f,s,0,1,q.Cost,true),"one step");
        w.Advance(q.End);
        var t=f.Trials.Single();
        Check(t.Percent==5&&t.Paid==q.Cost&&f.Models.Count==0&&t.Status=="Лимит расходов","stop");
        Check(w.Experiment(f,s,0,1,q.Total,true),"continue");
        string Encode(World x)=>new Session(10,x,0,s,0,9000,"").Encode();
        var copy=Session.Decode(Encode(w)).Race;
        w.Advance(12*Day);
        while(copy.Now<12*Day)copy.Advance(Math.Min(copy.Now+137,12*Day));
        Check(Encode(copy)==Encode(w),"checkpoint save");
        Check(t.Percent==100&&t.Paid==q.Total&&f.Models.Single().Quality==t.Points.Last().Validation,"bill");
        Check(!w.Experiment(f,s,0,1,q.Total,true),"no reroll");
        Check(w.Publish(f,new Plan(0,0,s,5,0,1)),"serve graph");
        Console.WriteLine($"Single {q.Total} $ / {t.Elapsed} min");
        var a=World.Start();var b=World.Start();
        Check(!a.Compare(a.Me,s,0,0,4000)&&a.Me.Research.Count==0,"atomic budget");
        Check(a.Compare(a.Me,s,0,0,6000),"compare");
        Check(b.Compare(b.Me,s,0,0,6000),"compare repeated");
        a.Advance(Month(1));while(b.Period<1)b.NextPublicEvent();
        Check(Encode(a)==Encode(b),"duel timing");
        Check(a.Me.Trials.Count==2&&a.Me.Trials.Sum(x=>x.Paid)<=6000&&a.Me.Trials.Count(x=>x.Percent==100)==1&&a.Me.Trials.Any(x=>x.Percent==20),"selection");
        var win=a.Me.Models.Single();
        Console.WriteLine($"A/B winner {a.Me.Matches.Single().Winner}, cost {a.Me.Trials.Sum(x=>x.Paid)}, validation {win.Quality:F2}");
        a.Advance(Month(2));
        Check(a.Price(a.Me,new(7,win.Spec,0,11000)).Reuse,"tender reuses winner");
        var d=World.Start();
        Check(d.Experiment(d.Me,s,1,0,5000,true,99),"target");
        d.Advance(4*Day);Check(d.Me.Trials[0].Percent==5&&!d.Me.Trials[0].Auto,"early stop");
        var bots=World.Start();
        bots.Advance(Month(18));
        Console.WriteLine("Bot trials: "+bots.Firms[1].Trials.Count);
        Check(bots.Firms[1].Trials.Any(x=>x.Percent==100),"rival experiments");
        Console.WriteLine("0.5 checks passed");
    }
    static bool CheckGraph(string code)=>CellGraph.Check(code)!="";
}
