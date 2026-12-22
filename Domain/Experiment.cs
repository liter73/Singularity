using static Singularity.Race.Calendar;
using static Singularity.Race.CellGraph;
namespace Singularity.Race;

public record Checkpoint(int Percent,int Clock,Probe Tests,double Validation,double Forecast,double Width);
public sealed class Trial {
    public int Id {get;set;}
    public Spec Model {get;set;}
    public int Field {get;set;}
    public int Node {get;set;}
    public int Paid {get;set;}
    public int Elapsed {get;set;}
    public int Limit {get;set;}
    public int Target {get;set;}
    public bool Auto {get;set;}
    public string Status {get;set;}="";
    public List<Checkpoint> Points {get;set;}=new();
    public int Percent=>Points.LastOrDefault()?.Percent??0;
}
public record Stage(int Percent,int Start,int End,int Cost,int Total,string Block);

public static class Science {
    public static readonly string[] Sources={"Смешанный корпус","Форумы и диалоги","Статьи и книги"};
    // Text shares: conversational, expository, subjective. No benchmark examples in training.
    public static readonly TextMix[] Mix={new(34,33),new(60,10),new(10,75)};
    static readonly double[,] Relevance={{1,.18,.3},{.18,1,.12},{.35,.08,1}};
    static double Effective(Spec s,int field){
        if(s.Corpus==null)return 1;
        var mix=s.Corpus;
        return (mix.Dialogue*Relevance[field,0]+mix.Articles*Relevance[field,1]+mix.Reviews*Relevance[field,2])/50;
    }
    public static double Base(Spec s,int field){
        double ordinary=(s.Public?75:77)+4.2*Math.Log(s.Size/124d)+3*Math.Log(s.Tokens/10d);
        if(s.Corpus!=null){
            ordinary+=4.5*Math.Log(Effective(s,field));
            ordinary+=field switch{1=>-5+Math.Log(s.Size/355d),2=>2.5, _=>0};
        }
        if(!Novel(s))return Math.Clamp(ordinary,60,94);
        double seen=Math.Min(1,Span(s)/(double)Products.Length[field]);
        double effective=Math.Min(1,Span(s)/(double)s.Context);
        double risk=!Residual(s)?s.Layers/4d:0;
        double missingFfn=s.Graph[..4].Contains('F')?0:3;
        // A task-dependent inductive-bias prior, not an empirical accuracy law.
        double prior=ordinary-risk-missingFfn-12*(1-seen)-1.5*(1-effective);
        return Math.Clamp(prior,40,94);
    }
    static double Noise(int seed){
        var r=new Random(seed);
        return (r.NextDouble()+r.NextDouble()+r.NextDouble()-1.5)/1.5;
    }
    public static double Truth(Spec s,int field,int seed){
        double center=Base(s,field);
        int key=unchecked(seed*701+s.Layers*73+s.Width+s.Tokens*11+field*37);
        if(!Novel(s))return center+(new Random(key).NextDouble()-.5)*4;
        // Features, not arbitrary graph IDs: permuting equivalent parallel nodes
        // does not buy a new draw. Nearby widths and budgets share family effects.
        int family=unchecked(seed*443+field*117+Mixers(s)*7+Depth(s)*193+Span(s)/64*13+
            (Residual(s)?0:601)+s.Graph[..4].Count(x=>x=='F')*99);
        double bias=Noise(family)*6+Noise(seed+field*39+s.Width)*1.5;
        return Math.Clamp(center+bias,30,97);
    }
    public static Checkpoint Observe(Spec s,int field,int seed,int percent,int clock){
        double t=percent/100d;
        double prior=Base(s,field),actual=Truth(s,field,seed);
        var refPoint=Curves.At(s.Size,s.Tokens*t*1e9);
        var anchor=Curves.At(s.Size,s.Tokens*1e9);
        double disturbance=Noise(unchecked(seed*31+field*313+percent*17+s.Width+s.Layers))*Math.Sqrt(1-t);
        double deviation=(actual-prior)*Math.Sqrt(t)+disturbance;
        double penalty=(1-Math.Min(1,Span(s)/(double)s.Context))*1.6;
        var tests=new Probe(Math.Max(.1,refPoint.Loss+penalty-deviation*.045),
            Math.Clamp(refPoint.Completion-penalty*4+deviation*.65,0,100),
            Math.Clamp(refPoint.Reasoning-penalty+deviation*.28,0,100));
        double gap=Math.Max(-.6,refPoint.Loss-anchor.Loss);
        double observed=Math.Clamp(prior-2.6*gap+(actual-prior)*t+disturbance*2,0,100);
        double forecast=percent==100?actual:prior+(observed+2.6*gap-prior)*(.5+.5*t);
        double spread=percent==100?0:(Novel(s)?7.5:3.0)*Math.Sqrt(1-t);
        return new(percent,clock,tests,observed,forecast,spread);
    }
}
public sealed partial class World {
    void Register(Firm f,Spec s,int field,double quality,int vintage){
        for(int i=0;i<3;i++){
            if(i!=field&&s.Corpus==null||f.Models.Any(m=>m.Spec==s&&m.Field==i))continue;
            f.Models.Add(new(s,i,i==field?quality:Science.Truth(s,i,Seed),vintage));
        }
    }
    public static readonly int[] Milestones={5,10,20,40,60,80,100};
    public Stage PlanStage(Firm f,Spec s,int field,int node){
        var route=f.Hardware.Get(node,Now);
        string problem=Check(s.Graph);
        if(problem=="")problem=route.Problem(s);
        if(problem!=""||Normal(s.Graph)!=s.Graph||!Shape(s)||s.Public||field is <0 or >2)
            return new(0,Now,Now,0,0,problem!=""?problem:"Схема выходит за пределы узла");
        var t=f.Trials.Find(x=>x.Model==s&&(s.Corpus!=null||x.Field==field));
        int current=t?.Percent??0;
        int next=Milestones.FirstOrDefault(x=>x>current,100);
        int compute=route.Minutes(s,s.Tokens);
        int Elapsed(int pct)=>(int)Math.Ceiling(compute*pct/100d)+(pct==0?0:180);
        int Bill(int pct)=>pct==0?0:(f.Knows(4)?1500:2200)+(int)Math.Ceiling(Elapsed(pct)*route.Hourly/60);
        int begin=f.StartFor(node,Now,Elapsed(next)-Elapsed(current));
        int end=begin+Elapsed(next)-Elapsed(current);
        int cost=Bill(next)-Bill(current);
        string reason=f.Closed||Over?"Компания закрыта":
            t!=null&&s.Corpus!=null&&t.Field!=field?"Продолжите опыт в журнале":current==100||f.Models.Any(m=>m.Spec==s&&m.Field==field)?"Готовая сеть в библиотеке":
            f.Research.Any(x=>x.Model==s&&(s.Corpus!=null||x.Field==field))||f.Jobs.Any(j=>j.Plan.Spec==s&&Order(j.Plan.RequestId,Seed).Field==field)?"Уже в работе":
            end>=Month(Months-1)?"До конца кампании мало времени":cost>f.Cash?"Не хватает средств":"";
        return new(next,begin,end,cost,(t?.Paid??0)+Bill(100)-Bill(current),reason);
    }
    public bool Experiment(Firm f,Spec s,int field,int node,int cap,bool auto,int target=0)=>Experiment(f,s,field,node,cap,auto,target,false);
    bool Experiment(Firm f,Spec s,int field,int node,int cap,bool auto,int target,bool inMatch){
        if(!Firms.Contains(f)||s==null||target is <0 or >100)return false;
        if(s.Corpus!=null&&f.Trials.Any(t=>t.Model==s&&t.Field!=field))return false;
        var quote=PlanStage(f,s,field,node);
        if(quote.Block!="")return false;
        var trial=f.Trials.Find(x=>x.Model==s&&(s.Corpus!=null||x.Field==field));
        if(!inMatch&&trial!=null&&f.Matches.Any(m=>m.Active&&(m.A==trial.Id||m.B==trial.Id)))return false;
        if((trial?.Paid??0)+quote.Cost>cap)return false;
        if(trial==null){
            trial=new(){Id=f.Trials.Count+1,Model=s,Field=field,Node=node};
            f.Trials.Add(trial);
        }
        trial.Node=node;
        f.Hardware.Meter(node,Now,quote.End-quote.Start,quote.Cost-(trial.Paid==0?(f.Knows(4)?1500:2200):0));
        trial.Auto=auto;trial.Limit=cap;trial.Target=target;
        trial.Paid+=quote.Cost;trial.Status="В очереди";
        f.Research.Add(new(s,field,node,quote.Start,quote.End,quote.Cost,0,trial.Id));
        Book(f,-quote.Cost,$"Опыт {trial.Id} · {quote.Percent}% · "+Areas[field]);
        return true;
    }
    void FinishStage(Firm f,Study study){
        var trial=f.Trials.Single(x=>x.Id==study.TrialId);
        int percent=Milestones[trial.Points.Count];
        var point=Science.Observe(study.Model,study.Field,Seed,percent,Now);
        if(percent<100&&Novel(study.Model)){
            var prior=Prior(f,study.Model,study.Field);
            point=point with{Forecast=point.Forecast+(prior.Score-Science.Base(study.Model,study.Field))*(1-percent/100d),Width=point.Width*prior.Width/7.5};
        }
        trial.Points.Add(point);trial.Elapsed+=study.End-study.Start;
        if(percent==100){
            trial.Status="Готово";
            Register(f,study.Model,study.Field,point.Validation,Period);
        }else if(!trial.Auto)trial.Status="На паузе";
        else if(point.Forecast+point.Width<trial.Target)trial.Status="Цель маловероятна";
        else if(Experiment(f,study.Model,study.Field,study.Node,trial.Limit,true,trial.Target))return;
        else{
            var plan=PlanStage(f,study.Model,study.Field,study.Node);
            trial.Status=plan.Block!=""?plan.Block:"Лимит расходов";
        }
        trial.Auto=false;
        var match=f.Matches.Find(m=>m.Active&&(m.A==trial.Id||m.B==trial.Id));
        if(match!=null){AdvanceMatch(f,match);return;}
        if(f==Me)Announce($"Опыт {trial.Id} · {percent}% · {trial.Status} · проверка {point.Validation:F1}%");
    }
}
