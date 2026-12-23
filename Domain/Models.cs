namespace Singularity;

// Where a model comes from: its own training, lessons of a larger model, extra lessons or another form of release.
public enum Origin{New,Student,Tuned,Recast}
public sealed partial class Model {
    public string Name {get;set;}
    public Design Design {get;set;}
    public int Made {get;set;}
    public double Done {get;set;}=1;
    public double[] Scores {get;set;}
    public double Load {get;set;} // PF that a thousand clients keep busy
    public double Speed {get;set;} // words in a second
    public Origin Kind {get;set;}
    public string Parent {get;set;}
    public double[] Gift {get;set;} // points of the studies known at the start
    public double[] Lift {get;set;} // points of the parent and of extra lessons
    public int Tunes {get;set;}
    public int Scars {get;set;}
    public int Home=>Design.Set[Knobs.Home];
}
public sealed class Project {
    public string Name {get;set;}
    public Design Design {get;set;}
    public double Need {get;set;}
    public double Done {get;set;}
    public int Started {get;set;}
    public int Failures {get;set;}
    public Origin Kind {get;set;}
    public string Parent {get;set;}
    public double[] Gift {get;set;}
    public double[] Lift {get;set;}
    public int Tunes {get;set;}
    public int Scars {get;set;}
    public double[] Fixes {get;set;}
    public string Owner {get;set;}
    public double Kept {get;set;}=1; // how complete the parent was
    public double[] Price {get;set;} // how the finished model will be sold
    public bool Auto {get;set;}=true;
    public Licence Open {get;set;}
    public List<string> Barred {get;set;}=new();
    public bool Long=>Kind is Origin.New or Origin.Student;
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
    public double Plan {get;set;}=.6; // the part of the pool that the next release gets
    public double Skilled {get;set;} // billions of parameters its people have already trained elsewhere
    public double Boost {get;set;} // PF rented only for this training
    public int Rescue {get;set;} // what to do when a training falls apart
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
    public double[] Truth(Model m,List<Part> parts=null)=>Sum(m.Design,Bends,m.Done,m.Gift,m.Lift,m.Kind,m.Scars,m.Fixes,parts);
    // The rules of the maker, then everything the studio adds to them.
    static double[] Sum(Design d,double[] bend,double done,double[] gift,double[] lift,Origin kind,int scars,double[] fixes,List<Part> parts){
        var t=Rules.Scores(d,bend,done,parts);
        void Add(double[] more,string why){
            if(more==null)return;
            for(int i=0;i<t.Length;i++)if(t[i]>0&&more[i]!=0){t[i]=Math.Max(1,Math.Round(t[i]+more[i]));parts?.Add(new(i,why,more[i]));}
        }
        Add(gift,"Открытия лаборатории");Add(lift,kind==Origin.Student?"Уроки большой модели":"Дообучение");
        if(scars>0)Add(Enumerable.Repeat(-(double)Scar*scars,t.Length).ToArray(),"След от срыва");
        Add(fixes,"Правки после выпуска");
        return t;
    }
    public const int Scar=18;
    public double[] Scores(Studio s,Design d,double[] bend,double done=1,List<Part> parts=null,Model teacher=null)=>Sum(d,bend,done,s.Craft.Points,teacher==null?null:Lesson(teacher,d),Origin.Student,0,null,parts);
    public double[] Scores(Project p,double[] bend,double done,List<Part> parts=null)=>Sum(p.Design,bend,p.Long?done:p.Kept,p.Gift,p.Lift,p.Kind,p.Scars,p.Fixes,parts);
    public Demand Needs(Studio s,Design d,double[] bend,Model teacher=null){
        var n=Rules.Needs(d,bend);var c=s.Craft;bool taught=teacher!=null;double leap=taught?0:Leap(s,d.Size);
        return n with{Memory=n.Memory*c.Memory,Work=n.Work*c.Work*(taught?.4:1)*(1+.5*leap),Load=n.Load*c.Load,Risk=n.Risk*c.Risk*(taught?.6:1)+5*leap,Texts=n.Texts*c.Texts*(taught?.5:1)};
    }
    // Good texts that a studio can find.
    public double Library(Studio s)=>Rules.Library(Month)*s.Craft.Library;
    // A pupil gets a part of the strength that separates it from the teacher.
    static double[] Lesson(Model teacher,Design d){
        double gap=.4*Math.Max(0,Rules.Strength(teacher.Design.Size)*Rules.Ready(teacher.Done)-Rules.Strength(d.Size));
        return teacher.Scores.Select((v,i)=>v<=0?0:Math.Round(gap+.5*(teacher.Lift?[i]??0))).ToArray();
    }

    // Power and memory of the next training: a part of the pool and the cloud rented for it.
    public double Force(Studio s)=>s.PF()*s.Plan+s.Boost;
    public double Room(Studio s)=>TB(s)+s.Boost*Density(Month);
    // The largest size a studio has already managed. A step far beyond it costs more and falls apart more often.
    public const double Stride=3;
    public double Tried(Studio s)=>Math.Max(Math.Max(1,s.Skilled),s.Made.Where(m=>m.Kind==Origin.New).Select(m=>m.Design.Size).DefaultIfEmpty(0).Max());
    public double Leap(Studio s,double size)=>Math.Max(0,Math.Log2(size/(Stride*Tried(s))));
    static int Largest(Func<int,bool> fits){
        if(!fits(0))return -1;
        int low=0,high=Knobs.SizeSteps;
        while(low<high){int mid=(low+high+1)/2;if(fits(mid))low=mid;else high=mid-1;}
        return low;
    }
    // Levels of size that fit into memory, learn in time, have enough texts and fit the device. -1 when even the smallest does not.
    public (int Memory,int Time,int Texts,int Device) Limits(Studio s,Design d,double months,Model teacher=null){
        double tb=Room(s),have=Force(s)*months,books=Library(s),room=Rules.DeviceRoom(d.Set[Knobs.Home],Month);var flat=Guess(s);
        Demand At(int i)=>Needs(s,d.With(Knobs.Size,i),flat,teacher);
        return (Largest(i=>At(i).Memory<=tb),Largest(i=>At(i).Work<=have),Largest(i=>At(i).Texts<=books),Largest(i=>At(i).Device<=room));
    }
    // The same limits for one size, without the time.
    public bool Fits(Studio s,Design d,Demand n)=>n.Memory<=Room(s)&&n.Texts<=Library(s)&&n.Device<=Rules.DeviceRoom(d.Set[Knobs.Home],Month);
    // A pupil is at most half as large as its teacher.
    public static int Below(Model teacher)=>teacher==null?Knobs.SizeSteps:Math.Max(0,(int)Math.Floor(Knobs.SizeSteps*Math.Log(teacher.Design.Size/2/Rules.Smallest)/Math.Log(Rules.Largest/Rules.Smallest)+1e-9));
    public int LargestSize(Studio s,Design d,double months,Model teacher=null){var l=Limits(s,d,months,teacher);return Math.Min(Below(teacher),Math.Min(Math.Min(l.Memory,l.Time),Math.Min(l.Texts,l.Device)));}
    public double MonthsFor(Studio s,Design d,Model teacher=null)=>Force(s)<=0?double.PositiveInfinity:Needs(s,d,Guess(s),teacher).Work/Force(s);
    public string TrainBlock(Studio s,Design d,Model teacher=null){
        if(!Trading(s))return "Партия завершена";
        if(d?.Set?.Length!=Knobs.Count||d.Set.Where((v,k)=>v<0||v>=Knobs.All[k].Levels.Length).Any()||Knobs.Sources.All(k=>d.Set[k]==0))return "Проверьте настройки";
        int early=Array.FindIndex(d.Set.Select((v,k)=>s.Can(k,v)).ToArray(),can=>!can);
        if(early>=0)return $"{Knobs.All[early].Name}: сначала нужно исследование «{Science.Studies[Science.Gate(early,d.Set[early])].Name}»";
        if(teacher!=null&&!s.Has("distil"))return $"Учитель: сначала нужно исследование «{Science.Get("distil").Name}»";
        if(teacher!=null&&!Teaches(s,teacher))return "Лицензия не разрешает учить по этой модели";
        if(teacher!=null&&d.Set[Knobs.Size]>Below(teacher))return "Ученик должен быть хотя бы вдвое меньше учителя";
        if(s.Project!=null)return "Дождитесь конца обучения";
        var n=Needs(s,d,Guess(s),teacher);
        return n.Memory>Room(s)?"Не помещается в видеопамять":n.Texts>Library(s)?"В мире не хватит текстов":n.Device>Rules.DeviceRoom(d.Set[Knobs.Home],Month)?"Не помещается в устройство":
            Force(s)<=0?"Выделите мощность на обучение":(long)n.Money>s.Cash?"Не хватает денег на людей и права":"";
    }
    // Power goes to the training from the laboratory first, then from the clients.
    void Begin(Studio s,Project p){
        s.Project=p;s.Train=s.Plan;if(s.Train+s.Serve>1)s.Serve=1-s.Train;
        p.Price??=Usual(s,p.Design.Set[Knobs.Home]).Select(on=>on?1.0:0).ToArray();
    }
    // Ways to sell that suit most models of this kind.
    public static bool[] Usual(Studio s,int home)=>home>0?[false,false,false,true]:[true,true,s.Trust>=.4,false];
    public bool Start(Studio s,Design d,string name,Model teacher=null){
        if(TrainBlock(s,d,teacher)!="")return false;
        var n=Needs(s,d,Guess(s),teacher);Pay(s,-(long)n.Money,Costs.People);
        Begin(s,new(){Design=d,Name=name,Need=n.Work,Started=Month,Kind=teacher==null?Origin.New:Origin.Student,Parent=teacher?.Name,Gift=(double[])s.Craft.Points.Clone(),Lift=teacher==null?null:Lesson(teacher,d)});return true;
    }
    // Extra lessons: one test grows, the others fade a little. Every next lesson of the same model gives less.
    public double[] Lessons(Model m,int skill){
        double gain=Math.Round(60*Math.Pow(.55,m.Tunes));
        return Enumerable.Range(0,Skills.Count).Select(i=>(m.Kind==Origin.Student||m.Lift==null?0:m.Lift[i])+(i==skill?gain:m.Scores[i]>0?-Math.Round(gain*.12):0)).ToArray();
    }
    public double[] Tuned(Model m,int skill){var lift=Lessons(m,skill);return m.Scores.Select((v,i)=>v<=0?0:Math.Max(1,v+lift[i]-(m.Kind==Origin.Student||m.Lift==null?0:m.Lift[i]))).ToArray();}
    public double TuneWork(Studio s,Model m)=>.02+.12*Rules.Needs(m.Design,Bends).Work*s.Craft.Work*s.Craft.Tune;
    public string TuneBlock(Studio s,Model m,int skill)=>!Trading(s)?"Партия завершена":m.Scores[skill]<=0?"Модель этого не умеет":m.Tunes>=3?"Эту модель уже не дообучить":s.Project!=null?"Дождитесь конца обучения":Force(s)<=0?"Выделите мощность на обучение":"";
    public bool Tune(Studio s,Model m,int skill,string name){
        if(TuneBlock(s,m,skill)!="")return false;
        // Lessons of a teacher stay with the pupil for good.
        bool pupil=m.Kind==Origin.Student&&m.Lift!=null;var lift=Lessons(m,skill);
        Begin(s,new(){Price=m.Price.Any(v=>v>0)?(double[])m.Price.Clone():null,Barred=m.Barred.ToList(),Design=m.Design,Name=name,Need=TuneWork(s,m),Started=Month,Kind=Origin.Tuned,Parent=m.Own?m.Name:m.Parent,Owner=m.Owner,Fixes=m.Fixes,Kept=m.Done,Scars=m.Scars,Tunes=m.Tunes+1,Gift=m.Gift,Lift=pupil?lift.Zip(m.Lift,(a,b)=>a+b).ToArray():lift});return true;
    }
    // The same model in another form: compression, a helper for speed, another place of work.
    public Design Recut(Model m,int squeeze,int draft,int home)=>m.Design.With(Knobs.Squeeze,squeeze).With(Knobs.Draft,draft).With(Knobs.Home,home);
    public double RecastWork(Model m)=>.02+.015*Rules.Needs(m.Design,Bends).Work;
    public string RecastBlock(Studio s,Model m,Design d){
        if(!Trading(s))return "Партия завершена";
        if(d.Same(m.Design))return "Выберите другую форму";
        foreach(int k in new[]{Knobs.Squeeze,Knobs.Draft,Knobs.Home})if(!s.Can(k,d.Set[k]))return $"Сначала нужно исследование «{Science.Studies[Science.Gate(k,d.Set[k])].Name}»";
        return Rules.Needs(d,Bends).Device>Rules.DeviceRoom(d.Set[Knobs.Home],Month)?"Не помещается в устройство":s.Project!=null?"Дождитесь конца обучения":Force(s)<=0?"Выделите мощность на обучение":"";
    }
    public bool Recast(Studio s,Model m,Design d,string name){
        if(RecastBlock(s,m,d)!="")return false;
        Begin(s,new(){Design=d,Name=name,Need=RecastWork(m),Started=Month,Kind=Origin.Recast,Parent=m.Own?m.Name:m.Parent,Owner=m.Owner,Fixes=m.Fixes,Kept=m.Done,Scars=m.Scars,Tunes=m.Tunes,Gift=m.Gift,Lift=m.Lift});return true;
    }
    public double[] Recasted(Model m,Design d)=>Sum(d,Bends,m.Done,m.Gift,m.Lift,m.Kind,m.Scars,m.Fixes,null);
    // Stopping early gives a weaker model at once. A finished model teaches a little about every setting.
    public bool Finish(Studio s){
        if(s.Project is not {} p||p.Done<p.Need*(p.Long?.2:1)-1e-9)return false;
        double done=p.Long?Math.Min(1,p.Done/p.Need):p.Kept;var n=Needs(s,p.Design,Bends);
        var m=new Model{Name=p.Name,Design=p.Design,Made=Month,Done=done,Scores=Scores(p,Bends,done),Load=n.Load,Speed=Rules.SpeedOf(p.Design,n,Month),Kind=p.Kind,Parent=p.Parent,Gift=p.Gift,Lift=p.Lift,Tunes=p.Tunes,Scars=p.Scars,Owner=p.Owner,Fixes=p.Fixes,Price=p.Price,Auto=p.Auto,Wish=p.Open,Barred=p.Barred};
        if(m.Auto)m.Price=Prices(s,m,m.Price.Select(v=>v>0).ToArray());
        s.Models.Add(m);
        if(p.Long)for(int k=0;k<Knobs.Count;k++)s.Known[k]+=.05*done*(1-s.Known[k]);
        s.Project=null;s.Train=0;s.Boost=0;Tell(s,$"Модель «{p.Name}» готова к выпуску.",false,Topic.Model);return true;
    }
    void RunTraining(Studio s){
        if(s.Project is not {} p)return;
        var n=Needs(s,p.Design,Bends);
        // Without enough memory the training waits.
        if(p.Long&&n.Memory>Room(s))return;
        p.Done+=s.PF()*s.Train+s.Boost;
        if(p.Done>=p.Need-1e-9){Finish(s);return;}
        if(p.Long&&new Random(unchecked(Seed*31+Month*1009+s.Name.Sum(c=>c)*17)).NextDouble()*100<n.Risk*(p.Kind==Origin.Student?.6:1)){
            p.Failures++;Recover(s,s.Rescue);
            if(s==Me)Tell(s,$"Обучение «{p.Name}» сорвалось. "+(s.Rescue switch{0=>"Оно продолжается с запасной копии.",1=>"Оно продолжается с копии в более спокойном темпе.",_=>$"Модель учится дальше, но теряет {Scar} очков в каждом тесте."}),true,Topic.Model);
        }
    }
    // The studio chooses in advance. Ways out of a setback: back to the backup, back with calmer steps, or on with a damaged model.
    public bool Recover(Studio s,int way){
        if(s.Project is not {} p||way is <0 or >2)return false;
        double loss=Rules.Setback(p.Design),part=p.Done/p.Need;
        if(way==2){p.Scars++;return true;}
        if(way==1){var calm=p.Design.With(Knobs.Pace,Math.Max(0,p.Design.Set[Knobs.Pace]-2));p.Need*=Rules.Needs(calm,Bends).Work/Rules.Needs(p.Design,Bends).Work;p.Design=calm;}
        p.Done=part*(1-loss)*p.Need;return true;
    }
    // Trials and studies share the part of the pool that is left after training and clients. Trials go first.
    public double TrialWork(Studio s,Design d)=>(.1+.03*Rules.Needs(d,Bends).Work)*s.Craft.Trial;
    public string TrialBlock(Studio s,int knob)=>!Trading(s)?"Партия завершена":!Knobs.All[knob].Smooth||knob==Knobs.Size?"Здесь нечего измерять":s.Known[knob]>.95?"Вершина уже известна":
        s.Trial.Any(t=>t.Knob==knob)?"Опыт уже идёт":s.Trial.Count>=5?"Сразу можно вести пять опытов":s.Trials()<=0?"Выделите мощность лаборатории":"";
    public bool Try(Studio s,Design d,int knob){
        if(TrialBlock(s,knob)!="")return false;
        s.Trial.Add(new(){Knob=knob,Need=TrialWork(s,d)});return true;
    }
    double RunTrials(Studio s,double have){
        while(have>1e-9&&s.Trial.Count>0){
            var t=s.Trial[0];double use=Math.Min(have,t.Need-t.Done);t.Done+=use;have-=use;
            if(t.Done<t.Need-1e-9)break;
            s.Known[t.Knob]=1-(1-s.Known[t.Knob])*.35;s.Trial.RemoveAt(0);
            Tell(s,$"Опыт закончен: «{Knobs.All[t.Knob].Name}» изучено на {s.Known[t.Knob]:P0}.",false,Topic.Science);
        }
        return have;
    }
}
