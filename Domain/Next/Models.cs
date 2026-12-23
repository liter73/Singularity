namespace Singularity.Next;

public sealed class Model {
    public string Name {get;set;}
    public Design Design {get;set;}
    public int Made {get;set;}
    public double Done {get;set;}=1;
    public double[] Scores {get;set;}
    public double Load {get;set;} // PF that a thousand clients keep busy
    public double Speed {get;set;} // words in a second
    public int Home=>Design.Set[Knobs.Home];
}
public sealed class Project {
    public string Name {get;set;}
    public Design Design {get;set;}
    public double Need {get;set;}
    public double Done {get;set;}
    public int Started {get;set;}
    public int Failures {get;set;}
}
// A small copy of a model that measures one setting.
public sealed class Trial {
    public int Knob {get;set;}
    public double Need {get;set;}
    public double Done {get;set;}
}
public sealed partial class Studio {
    public List<Model> Models {get;set;}=new();
    public Project Project {get;set;}
    public List<Trial> Trial {get;set;}=new();
    // How well the studio knows the peak of every setting, from nothing to one.
    public double[] Known {get;set;}=new double[Knobs.Count];
}
public sealed partial class World {
    // Peaks of a campaign are hidden, a studio sees the part that it has measured.
    double[] bends;
    double[] Bends=>bends??=Enumerable.Range(0,Knobs.Count).Select(k=>new Random(unchecked(Seed*7919+k*104729+13)).NextDouble()*2-1).ToArray();
    public double[] Guess(Studio s)=>Bends.Select((b,k)=>b*s.Known[k]).ToArray();
    // The lowest and the highest place where the peak of a setting can still be.
    public (double Low,double High) Doubt(Studio s,int knob){double b=Bends[knob]*s.Known[knob],off=1-s.Known[knob];return (Math.Max(-1,b-off),Math.Min(1,b+off));}
    public double[] Truth(Model m,List<Part> parts=null)=>Rules.Scores(m.Design,Bends,m.Done,parts);

    static int Largest(Func<int,bool> fits){
        if(!fits(0))return -1;
        int low=0,high=Knobs.SizeSteps;
        while(low<high){int mid=(low+high+1)/2;if(fits(mid))low=mid;else high=mid-1;}
        return low;
    }
    // Levels of size that fit into memory, learn in time, have enough texts and fit the device. -1 when even the smallest does not.
    public (int Memory,int Time,int Texts,int Device) Limits(Studio s,Design d,double months){
        double tb=TB(s),have=s.PF()*s.Train*months,books=Rules.Library(Month),room=Rules.DeviceRoom(d.Set[Knobs.Home],Month);var flat=Guess(s);
        Demand At(int i)=>Rules.Needs(d.With(Knobs.Size,i),flat);
        return (Largest(i=>At(i).Memory<=tb),Largest(i=>At(i).Work<=have),Largest(i=>At(i).Texts<=books),Largest(i=>At(i).Device<=room));
    }
    // The same limits for one size, without the time.
    public bool Fits(Studio s,Design d,Demand n)=>n.Memory<=TB(s)&&n.Texts<=Rules.Library(Month)&&n.Device<=Rules.DeviceRoom(d.Set[Knobs.Home],Month);
    public int LargestSize(Studio s,Design d,double months){var l=Limits(s,d,months);return Math.Min(Math.Min(l.Memory,l.Time),Math.Min(l.Texts,l.Device));}
    public double MonthsFor(Studio s,Design d)=>s.PF()*s.Train<=0?double.PositiveInfinity:Rules.Needs(d,Guess(s)).Work/(s.PF()*s.Train);
    public string TrainBlock(Studio s,Design d){
        if(!Trading(s))return "Партия завершена";
        if(d?.Set?.Length!=Knobs.Count||d.Set.Where((v,k)=>v<0||v>=Knobs.All[k].Levels.Length).Any()||Knobs.Sources.All(k=>d.Set[k]==0))return "Проверьте настройки";
        int early=Array.FindIndex(d.Set.Select((v,k)=>Knobs.Known(k,v,Month)).ToArray(),known=>!known);
        if(early>=0)return $"{Knobs.All[early].Name}: такое ещё не изобрели";
        if(s.Project!=null)return "Дождитесь конца обучения";
        var n=Rules.Needs(d,Guess(s));
        return n.Memory>TB(s)?"Не помещается в видеопамять":n.Texts>Rules.Library(Month)?"В мире не хватит текстов":n.Device>Rules.DeviceRoom(d.Set[Knobs.Home],Month)?"Не помещается в устройство":
            s.PF()*s.Train<=0?"Выделите мощность на обучение":(long)n.Money>s.Cash?"Не хватает денег на людей и права":"";
    }
    public bool Start(Studio s,Design d,string name){
        if(TrainBlock(s,d)!="")return false;
        var n=Rules.Needs(d,Guess(s));Pay(s,-(long)n.Money,Costs.People);
        s.Project=new(){Design=d,Name=name,Need=n.Work,Started=Month};return true;
    }
    // Stopping early gives a weaker model at once. A finished model teaches a little about every setting.
    public bool Finish(Studio s){
        if(s.Project is not {} p||p.Done<p.Need*.2)return false;
        double done=Math.Min(1,p.Done/p.Need);var n=Rules.Needs(p.Design,Bends);
        s.Models.Add(new(){Name=p.Name,Design=p.Design,Made=Month,Done=done,Scores=Rules.Scores(p.Design,Bends,done),Load=n.Load,Speed=Rules.SpeedOf(p.Design,n,Month)});
        for(int k=0;k<Knobs.Count;k++)s.Known[k]+=.05*done*(1-s.Known[k]);
        s.Project=null;Tell(s,$"Модель «{p.Name}» готова.");return true;
    }
    void RunTraining(Studio s){
        RunTrials(s);
        if(s.Project is not {} p)return;
        var n=Rules.Needs(p.Design,Bends);
        // Without enough memory the training waits.
        if(n.Memory>TB(s))return;
        p.Done+=s.PF()*s.Train;
        if(p.Done>=p.Need-1e-9){Finish(s);return;}
        if(new Random(unchecked(Seed*31+Month*1009+s.Name.Sum(c=>c)*17)).NextDouble()*100<n.Risk){
            double loss=Rules.Setback(p.Design);p.Done*=1-loss;p.Failures++;
            Tell(s,$"Обучение «{p.Name}» сорвалось. Запасная копия вернула {1-loss:P0} сделанного.");
        }
    }
    // Trials share the part of the pool that is left after training and clients.
    public double TrialWork(Design d)=>.1+.03*Rules.Needs(d,Bends).Work;
    public string TrialBlock(Studio s,int knob)=>!Trading(s)?"Партия завершена":!Knobs.All[knob].Smooth||knob==Knobs.Size?"Здесь нечего измерять":s.Known[knob]>.95?"Вершина уже известна":
        s.Trial.Any(t=>t.Knob==knob)?"Опыт уже идёт":s.Trial.Count>=5?"Сразу можно вести пять опытов":s.Trials()<=0?"Выделите мощность на опыты":"";
    public bool Try(Studio s,Design d,int knob){
        if(TrialBlock(s,knob)!="")return false;
        s.Trial.Add(new(){Knob=knob,Need=TrialWork(d)});return true;
    }
    void RunTrials(Studio s){
        double have=s.PF()*s.Trials();
        while(have>1e-9&&s.Trial.Count>0){
            var t=s.Trial[0];double use=Math.Min(have,t.Need-t.Done);t.Done+=use;have-=use;
            if(t.Done<t.Need-1e-9)break;
            s.Known[t.Knob]=1-(1-s.Known[t.Knob])*.35;s.Trial.RemoveAt(0);
            Tell(s,$"Опыт закончен: «{Knobs.All[t.Knob].Name}» изучено на {s.Known[t.Knob]:P0}.");
        }
    }
}
