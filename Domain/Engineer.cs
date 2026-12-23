namespace Singularity;

// Chooses levels one setting after another. It knows only what the studio knows, so a curious player can do better.
public static class Engineer {
    // How good a model is for a niche: fit, speed and care against the price of an answer.
    public static double Value(World w,Design d,double[] scores,Demand n,int niche){
        var m=Market.Niches[niche];if(m.Home!=d.Set[Knobs.Home])return -3;
        // Half a year ahead: the model still has to learn and to sell.
        double fit=(Market.Points(m,scores)-w.Floor(niche,Math.Max(w.Month+6,w.Dawn(niche))))/m.Span;
        fit=Math.Min(fit,1.5+.1*(fit-1.5));
        double ease=Market.Ease(m,Rules.SpeedOf(d,n,w.Month),d.Set[Knobs.Care]);
        // Tools make a good model worth more, and they need power too.
        double cost=n.Load*m.Usage/1000*w.RentPrice()*.6/m.Budget;
        if(fit>0)foreach(var t in Tools.Best(niche,d,scores,w.Month+6,cost)){fit+=fit*Tools.Worth(t,niche)*Tools.Skill(t,scores);cost*=1+t.Load;}
        return (fit>0?fit*ease:fit)-cost;
    }
    public static double Judge(World w,Studio s,Design d,double[] bend,Func<double[],Demand,Design,double> aim,Model teacher=null){var n=w.Needs(s,d,bend,teacher);return aim(w.Scores(s,d,bend,1,teacher),n,d)-.02*n.Risk*(.1+Rules.Setback(d));}
    // The ability a test asks for.
    public static readonly (int Skill,int Knob,int Level)[] Abilities={(Skills.Sight,Knobs.Images,1),(Skills.Docs,Knobs.Images,2),(Skills.Draw,Knobs.Images,3),(Skills.Voice,Knobs.Voice,1),(Skills.Video,Knobs.Video,1),(Skills.Act,Knobs.Act,1)};
    // Locked settings stay as they are. Size grows to the limit of the given number of months.
    public static Design Tune(World w,Studio s,Design d,double months,Func<double[],Demand,Design,double> aim,bool[] locked=null,int passes=2,Model teacher=null,double cap=double.PositiveInfinity){
        var bend=w.Guess(s);long purse=s.Purse/6;
        Design Sized(Design x){
            if(locked?[Knobs.Size]==true)return w.Fits(s,x,w.Needs(s,x,bend,teacher))?x:null;
            int most=Math.Min(w.LargestSize(s,x,months,teacher),Knobs.StepOf(cap));return most<0?null:x.With(Knobs.Size,most);
        }
        for(int k=1;k<Knobs.Count;k++)if(!s.Can(k,d.Set[k]))d=d.With(k,s.Choices(k).Last(v=>v<=d.Set[k]||v==s.Choices(k)[0]));
        var best=Sized(d)??d;double score=Judge(w,s,best,bend,aim,teacher);
        for(int pass=0;pass<passes;pass++)for(int k=1;k<Knobs.Count;k++){
            if(locked?[k]==true)continue;
            foreach(int level in s.Choices(k)){
                if(level==best.Set[k])continue;
                var x=best.With(k,level);if(Knobs.Sources.All(q=>x.Set[q]==0))continue;
                x=Sized(x);if(x==null||w.Needs(s,x,bend,teacher).Money>purse)continue;
                double v=Judge(w,s,x,bend,aim,teacher);if(v>score+1e-9){score=v;best=x;}
            }
        }
        return best;
    }
    // The other buyers count too: a model that pleases only one niche seldom feeds a studio.
    public const double Others=.5;
    public static (int Niche,double Weight)[] Crowd(World w,Studio s,int niche,double others=Others){
        var n=Market.Niches[niche];if(others<=0)return [(niche,1)];
        double Money(int k)=>Math.Sqrt(w.Size(k,Math.Max(w.Month+12,w.Dawn(k)+3))*Market.Niches[k].Budget);
        var rest=Enumerable.Range(0,Market.Niches.Length).Where(k=>k!=niche&&Market.Niches[k].Home==n.Home&&w.Dawn(k)<=w.Month+8&&Abilities.All(a=>Market.Niches[k].Needs[a.Skill]<=0||n.Needs[a.Skill]>0)).OrderByDescending(Money).Take(3).ToArray();
        double all=rest.Sum(Money);return all<=0?[(niche,1)]:[(niche,1-others),..rest.Select(k=>(k,others*Money(k)/all))];
    }
    public static Design ForNiche(World w,Studio s,Design d,int niche,double months,bool[] locked=null,Model teacher=null,double others=Others){
        if(locked?[Knobs.Home]!=true)d=d.With(Knobs.Home,Market.Niches[niche].Home);
        // The ability a niche needs is switched on first, otherwise a single step never pays.
        foreach(var (skill,knob,level) in Abilities)
            if(Market.Niches[niche].Needs[skill]>0&&d.Set[knob]<level&&locked?[knob]!=true&&s.Can(knob,level))d=d.With(knob,level);
        var crowd=Crowd(w,s,niche,others);
        return Tune(w,s,d,months,(t,n,x)=>crowd.Sum(c=>c.Weight*Math.Max(-1,Value(w,x,t,n,c.Niche))),locked,2,teacher);
    }
}
