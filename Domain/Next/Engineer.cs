namespace Singularity.Next;

// Chooses levels one setting after another. It knows only what the studio knows, so a curious player can do better.
public static class Engineer {
    // How good a model is for a niche: fit, speed and care against the price of an answer.
    public static double Value(World w,Design d,double[] scores,Demand n,int niche){
        var m=Market.Niches[niche];if(m.Home!=d.Set[Knobs.Home])return -3;
        // Half a year ahead: the model still has to learn and to sell.
        double fit=(Market.Points(m,scores)-Market.Floor(m,w.Month+6))/m.Span;
        fit=Math.Min(fit,1.5+.1*(fit-1.5));
        double ease=Market.Ease(m,Rules.SpeedOf(d,n,w.Month),d.Set[Knobs.Care]);
        return (fit>0?fit*ease:fit)-n.Load*m.Usage/1000*w.RentPrice()*.6/m.Budget;
    }
    public static double Judge(World w,Design d,double[] bend,Func<double[],Demand,Design,double> aim){var n=Rules.Needs(d,bend);return aim(Rules.Scores(d,bend),n,d)-.02*n.Risk*(.1+Rules.Setback(d));}
    // The ability a test asks for.
    public static readonly (int Skill,int Knob,int Level)[] Abilities={(Skills.Sight,Knobs.Images,1),(Skills.Docs,Knobs.Images,2),(Skills.Draw,Knobs.Images,3),(Skills.Voice,Knobs.Voice,1),(Skills.Video,Knobs.Video,1),(Skills.Act,Knobs.Act,1)};
    // Locked settings stay as they are. Size grows to the limit of the given number of months.
    public static Design Tune(World w,Studio s,Design d,double months,Func<double[],Demand,Design,double> aim,bool[] locked=null,int passes=2){
        var bend=w.Guess(s);long purse=s.Cash/6;
        Design Sized(Design x){
            if(locked?[Knobs.Size]==true)return w.Fits(s,x,Rules.Needs(x,bend))?x:null;
            int most=w.LargestSize(s,x,months);return most<0?null:x.With(Knobs.Size,most);
        }
        for(int k=1;k<Knobs.Count;k++)if(!Knobs.Known(k,d.Set[k],w.Month))d=d.With(k,Knobs.Choices(k,w.Month)[0]);
        var best=Sized(d)??d;double score=Judge(w,best,bend,aim);
        for(int pass=0;pass<passes;pass++)for(int k=1;k<Knobs.Count;k++){
            if(locked?[k]==true)continue;
            foreach(int level in Knobs.Choices(k,w.Month)){
                if(level==best.Set[k])continue;
                var x=best.With(k,level);if(Knobs.Sources.All(q=>x.Set[q]==0))continue;
                x=Sized(x);if(x==null||Rules.Needs(x,bend).Money>purse)continue;
                double v=Judge(w,x,bend,aim);if(v>score+1e-9){score=v;best=x;}
            }
        }
        return best;
    }
    public static Design ForNiche(World w,Studio s,Design d,int niche,double months,bool[] locked=null){
        if(locked?[Knobs.Home]!=true)d=d.With(Knobs.Home,Market.Niches[niche].Home);
        // The ability a niche needs is switched on first, otherwise a single step never pays.
        foreach(var (skill,knob,level) in Abilities)
            if(Market.Niches[niche].Needs[skill]>0&&d.Set[knob]<level&&locked?[knob]!=true&&Knobs.Known(knob,level,w.Month))d=d.With(knob,level);
        return Tune(w,s,d,months,(t,n,x)=>Value(w,x,t,n,niche),locked);
    }
}
