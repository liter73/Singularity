using static Singularity.Race.Calendar;
namespace Singularity.Race;

public sealed class Match {
    public int A {get;set;}
    public int B {get;set;}
    public int Cap {get;set;}
    public int Winner {get;set;}
    public bool Active {get;set;}=true;
    public string Message {get;set;}="";
}
public sealed partial class World {
    public bool Compare(Firm f,Spec candidate,int field,int node,int cap){
        var control=candidate with{Graph=null};
        if(!Firms.Contains(f)||candidate.Graph==null||candidate.Graph==CellGraph.Standard||candidate.Public)return false;
        if(f.Trials.Any(t=>t.Field==field&&(t.Model==candidate||t.Model==control)))return false;
        var a=PlanStage(f,control,field,node);var b=PlanStage(f,candidate,field,node);
        if(a.Block!=""||b.Block!=""||a.Cost+b.Cost>Math.Min(f.Cash,cap)||a.End+b.End-b.Start>=Month(Months-1))return false;
        if(!Experiment(f,control,field,node,cap,false))return false;
        if(!Experiment(f,candidate,field,node,cap,false))throw new InvalidOperationException("Inconsistent quote");
        f.Matches.Add(new(){A=f.Trials[^2].Id,B=f.Trials[^1].Id,Cap=cap});
        return true;
    }
    void AdvanceMatch(Firm f,Match duel){
        var a=f.Trials.Single(x=>x.Id==duel.A);var b=f.Trials.Single(x=>x.Id==duel.B);
        if(f.Research.Any(x=>x.TrialId==a.Id||x.TrialId==b.Id))return;
        int left=duel.Cap-a.Paid-b.Paid;
        void Stop(string text){
            duel.Active=false;duel.Message=text;
            if(f==Me)Announce($"Сравнение №{a.Id} и №{b.Id} · "+text);
        }
        bool Step(Trial t)=>Experiment(f,t.Model,t.Field,t.Node,t.Paid+left,false,0,true);
        if(duel.Winner==0){
            if(Math.Min(a.Percent,b.Percent)<20){
                if(!Step(a.Percent<=b.Percent?a:b))Stop("Пауза · проверьте лимит и доступность узла");
                return;
            }
            // Predeclared rule: for near ties keep the cheaper full run.
            var x=a.Points.Last();var y=b.Points.Last();
            bool cheap=PlanStage(f,b.Model,b.Field,b.Node).Total<PlanStage(f,a.Model,a.Field,a.Node).Total;
            duel.Winner=Math.Abs(y.Forecast-x.Forecast)<.5?(cheap?b.Id:a.Id):(y.Forecast>x.Forecast?b.Id:a.Id);
            (duel.Winner==a.Id?b:a).Status="В резерве";
            if(f==Me)Announce($"На 20% выбран опыт №{duel.Winner} · прогноз {x.Forecast:F1}% против {y.Forecast:F1}%");
        }
        var pick=duel.Winner==a.Id?a:b;
        if(pick.Percent==100){Stop($"Готова сеть №{pick.Id}");return;}
        if(!Step(pick))Stop($"№{pick.Id} на паузе · проверьте бюджет");
    }
}
