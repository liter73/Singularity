using static Singularity.Race.Calendar;
using static Singularity.Race.CellGraph;
namespace Singularity.Race;

public record Pair(double Baseline,double Candidate){
    public double Delta=>Candidate-Baseline;
}
public record Protocol(int Start,int ComputeEnd,int End,int Cost,int Sample,string Block);
public sealed class Project {
    public int Id {get;set;}
    public string Author {get;set;}
    public Spec Model {get;set;}
    public int Field {get;set;}
    public int Runs {get;set;}
    public int Node {get;set;}
    public string Machine {get;set;}
    public int[] Crew {get;set;}
    public int Began {get;set;}
    public Protocol Plan {get;set;}
    public Pair[] Data {get;set;}
    public int Submitted {get;set;}
    public int Released {get;set;}
    public double Mean()=>Data.Average(x=>x.Delta);
    public double Radius(){
        double mean=Mean();
        return (Runs==3?4.303:2.776)*Math.Sqrt(Data.Sum(x=>Math.Pow(x.Delta-mean,2))/(Runs*(Runs-1)));
    }
    public string Verdict()=>Mean()>Radius()?"Преимущество в пробе":Mean() < -Radius()?"База лучше в пробе":"Различие не доказано";
    public string Label()=>Areas[Field]+" · "+Model.Graph[..4].TrimEnd('-')+" · "+Model.Size+"M";
}

public sealed partial class World {
    public IEnumerable<Project> Papers()=>Firms.SelectMany(x=>x.Studies).Where(p=>p.Released>0).OrderByDescending(p=>p.Released);
    public IEnumerable<Project> Evidence(Firm f)=>f.Studies.Where(x=>x.Data!=null).Concat(Papers().Where(x=>x.Author!=f.Name));
    public Protocol Design(Firm f,Spec s,int field,int runs,int node){
        Protocol Fail(string why)=>new(Now,Now,Now,0,0,why);
        if(!Firms.Contains(f)||Over||f.Closed||Period>=Months-1)return Fail("Исследования закрыты");
        if(s==null||s.Public||s.Graph==null||field is <0 or >2||runs is not(3 or 5))return Fail("Выберите схему, отличную от базовой");
        var c=f.Hardware.Get(node,Now);
        var control=s with{Graph=null};
        if(Check(s.Graph)!=""||Normal(s.Graph)!=s.Graph)return Fail("Проверьте схему в лаборатории");
        if(c.Block!="")return Fail(c.Block);
        if(c.Problem(s)!="")return Fail(c.Problem(s));
        if(!Shape(s)||c.Problem(control)!="")return Fail("Недостаточно памяти для пары");
        if(f.Active()!=null||f.Build!=null)return Fail("Команда уже ведёт исследование");
        if(f.Studies.Any(x=>x.Model==s&&x.Field==field&&x.Runs==runs))return Fail("Эта серия уже есть в отчётах");
        // Small pilots use identical token budgets, varying compute by cell.
        int scientist=f.Experience(0),engineer=f.Experience(1),analyst=f.Experience(2);
        bool reuse=Papers().Any(p=>p.Model==s&&p.Field==field);
        int prep=(reuse?1:scientist>0?Math.Max(2,6-scientist/2):9)*Day;
        int review=(scientist>0?2:5)*Day;
        int sample=analyst==0?1000:3000+500*analyst;
        int start=Math.Max(Now+prep,f.Available(node,Now));
        int setup=engineer>0?Math.Max(30,110-engineer*9):180;
        int minutes=runs*(c.Minutes(s,.2*s.Tokens)+c.Minutes(control,.2*s.Tokens)+2*setup);
        int cost=(int)Math.Ceiling(minutes*c.Hourly/60)+(reuse?600:2200)+sample/2;
        int end=start+minutes+review;
        return new(start,start+minutes,end,cost,sample,end>=Month(Months)?"До финала не хватит времени":f.Cash<cost?"Не хватает средств":"");
    }
    public bool Investigate(Firm f,Spec model,int field,int runs,int node){
        var q=Design(f,model,field,runs,node);
        if(q.Block!="")return false;
        var c=f.Hardware.Get(node,Now);
        var p=new Project{Id=f.Studies.Count+1,Author=f.Name,Model=model,Field=field,Runs=runs,Node=node,Plan=q,Began=Now,
            Machine=c.Name,Crew=f.Team.Where(x=>!x.Leaving).GroupBy(x=>x.Person.Role).Select(g=>g.MaxBy(x=>x.Person.Years).Person.Id).ToArray()};
        f.Studies.Add(p);
        f.Hardware.Meter(node,Now,q.ComputeEnd-q.Start);
        Book(f,-q.Cost,$"Серия №{p.Id} · {runs} пар · {c.Name}");
        Record(f,$"Серия №{p.Id} · {p.Label()} · {runs} пар до {Date(q.End)}");
        return true;
    }
    void FinishProject(Firm f){
        var p=f.Active();
        if(p==null||p.Plan.End!=Now)return;
        var s=p.Model;var b=s with{Graph=null};
        // The paired split induces a shared error. The remaining training and
        // validation errors are independent between arms and between pairs.
        int seed=unchecked(Seed*711+Firms.IndexOf(f)*3599+p.Id*179+p.Field);
        var rng=new Random(seed);
        double NormalDraw()=>Math.Sqrt(-2*Math.Log(1-rng.NextDouble()))*Math.Cos(Math.Tau*rng.NextDouble());
        double Pilot(Spec m){
            double gap=Curves.At(m.Size,m.Tokens*.2e9).Loss-Curves.At(m.Size,m.Tokens*1e9).Loss;
            return Science.Base(m,p.Field)-2.6*gap+.2*(Science.Truth(m,p.Field,Seed)-Science.Base(m,p.Field));
        }
        double a=Pilot(b),z=Pilot(s);
        double Score(double center,double shared){
            double sigma=Math.Sqrt(center*(100-center)/p.Plan.Sample);
            return Math.Clamp(center+shared+NormalDraw()*.65+NormalDraw()*sigma*.8,0,100);
        }
        p.Data=Enumerable.Range(0,p.Runs).Select(_=>{
            double split=NormalDraw()*.6*Math.Sqrt(a*(100-a)/p.Plan.Sample);
            return new Pair(Score(a,split),Score(z,split));
        }).ToArray();
        Record(f,$"Серия №{p.Id} · {p.Verdict()} · Δ {p.Mean():+0.00;-0.00;0} ± {p.Radius():F2} п.п.");
    }
    public const int PaperCost=900,Writing=5*Day;
    void PostPapers(Firm f){
        foreach(var p in f.Studies.Where(x=>x.Submitted==Now&&x.Released==0)){
            p.Released=Now;
            Record(f,"Препринт · "+p.Label()+" · "+p.Verdict(),true);
        }
    }
    public bool Release(Firm f,int id){
        var p=f.Studies.Find(x=>x.Id==id);
        if(!Firms.Contains(f)||f.Closed||Over||Period>=Months||p?.Data==null||p.Submitted>0||p.Released>0||Now+Writing>=Month(Months)||f.Cash<PaperCost)return false;
        p.Submitted=Now+Writing;
        Book(f,-PaperCost,"Препринт · "+p.Label());
        Record(f,"Подготовка препринта · "+p.Label()+" до "+Date(p.Submitted));
        return true;
    }
    public (double Score,double Width) Prior(Firm f,Spec model,int field){
        double center=Science.Base(model,field);
        if(!Novel(model))return (center,3);
        var evidence=Evidence(f).Where(x=>x.Field==field&&x.Model==model).ToArray();
        if(evidence.Length==0)return (center,7.5);
        // A guarded update. A 20% pilot cannot certify the full training result.
        double precision=0,total=0;
        var b=model with{Graph=null};
        double Gap(Spec m)=>Curves.At(m.Size,m.Tokens*.2e9).Loss-Curves.At(m.Size,m.Tokens*1e9).Loss;
        double expected=center-Science.Base(b,field)-2.6*(Gap(model)-Gap(b));
        foreach(var p in evidence){
            double weight=1/(.4+Math.Pow(p.Radius()/(p.Runs==3?4.303:2.776),2));
            precision+=weight;total+=weight*(p.Mean()-expected);
        }
        return (Math.Clamp(center+Math.Clamp(total/(1+precision)*2,-4,4),0,100),3+4.5/Math.Sqrt(1+precision));
    }
}
