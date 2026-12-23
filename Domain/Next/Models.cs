namespace Singularity.Next;

public static class Skills {
    public const int Facts=0,Text=1,Talk=2,Code=3,Reason=4,Count=5;
    public static readonly string[] Names={"Знания","Тексты","Общение","Код","Рассуждения"};
}
// Size is billions of parameters. Focus says how the effort is divided between the tests.
public record Design(double Size,double[] Focus);
public sealed class Model {
    public string Name {get;set;}
    public Design Design {get;set;}
    public int Made {get;set;}
    public double[] Scores {get;set;}
}
public sealed class Project {
    public string Name {get;set;}
    public Design Design {get;set;}
    public double Need {get;set;}
    public double Done {get;set;}
    public int Started {get;set;}
}
// These are the rules of a game, not a calculation of real training.
public static class Rules {
    public const double Smallest=.1,Largest=100_000;
    public static double Memory(Design d)=>d.Size*.015;
    // Past a few hundred billion parameters every step up costs more and more.
    public static double Work(Design d)=>2*Math.Pow(d.Size,1.15)*(1+Math.Pow(d.Size/300,.55));
    // Points for size. Every doubling is worth the same.
    public static double Strength(double size)=>100+40*Math.Log2(1+size/.1);
    // An unfinished model knows only a part of what its size allows.
    public static double Ready(double done)=>.45+.55*Math.Pow(Math.Clamp(done,0,1),.6);
    public static double[] Scores(Design d,double done=1){
        double power=Strength(d.Size)*Ready(done),sum=Math.Max(1e-9,d.Focus.Sum());
        return d.Focus.Select(f=>Math.Round(power+130*(Math.Sqrt(f/sum)-.45))).ToArray();
    }
    // PF that a thousand clients keep busy.
    public static double Load(Design d)=>.022*Math.Pow(d.Size,.62);
}
public sealed partial class Studio {
    public List<Model> Models {get;set;}=new();
    public Project Project {get;set;}
}
public sealed partial class World {
    // The largest model that fits into memory and learns in the given number of months.
    public double SizeByMemory(Studio s)=>TB(s)/.015;
    public double SizeByTime(Studio s,double months){
        double have=s.PF()*s.Train*months,low=0,high=Rules.Largest*2;
        for(int i=0;i<60;i++){double mid=(low+high)/2;if(Rules.Work(new(mid,null))<=have)low=mid;else high=mid;}
        return low;
    }
    public double MonthsFor(Studio s,Design d)=>s.PF()*s.Train<=0?double.PositiveInfinity:Rules.Work(d)/(s.PF()*s.Train);
    public string TrainBlock(Studio s,Design d)=>!Trading(s)?"Партия завершена":
        d?.Focus?.Length!=Skills.Count||!(d.Size>=Rules.Smallest)||d.Size>Rules.Largest||d.Focus.Any(f=>!(f>=0))||d.Focus.Sum()<=0?"Проверьте настройки":
        s.Project!=null?"Дождитесь конца обучения":Rules.Memory(d)>TB(s)?"Не помещается в видеопамять":
        s.PF()*s.Train<=0?"Выделите мощность на обучение":"";
    public bool Start(Studio s,Design d,string name){
        if(TrainBlock(s,d)!="")return false;
        s.Project=new(){Design=d,Name=name,Need=Rules.Work(d),Started=Month};return true;
    }
    // Stopping early gives a weaker model at once.
    public bool Finish(Studio s){
        if(s.Project is not {} p||p.Done<p.Need*.2)return false;
        s.Models.Add(new(){Name=p.Name,Design=p.Design,Made=Month,Scores=Rules.Scores(p.Design,p.Done/p.Need)});
        s.Project=null;Tell(s,$"Модель «{p.Name}» готова.");return true;
    }
    void RunTraining(Studio s){
        if(s.Project is not {} p)return;
        // Without enough memory the training waits.
        if(Rules.Memory(p.Design)<=TB(s))p.Done+=s.PF()*s.Train;
        if(p.Done>=p.Need-1e-9)Finish(s);
    }
}
