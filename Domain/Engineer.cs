namespace Singularity;

// Chooses levels one setting after another. It knows only what the studio knows, so a curious player can do better.
public static class Engineer {
    // How good a model is for a niche: fit, speed and care against the price of an answer. Mix says which buyers the studio thinks of.
    // Lead is how many months pass before most of them see the model.
    public static double Value(World w,Design d,double[] scores,Demand n,int niche,double[] mix,int lead){
        var m=Market.Niches[niche];if(m.Home!=d.Set[Knobs.Home])return -3;
        double ease=Market.Ease(m,Rules.SpeedOf(d,n,w.Month),d.Set[Knobs.Care]),points=Market.Points(m,scores),rent=w.RentPrice()*.6,sum=0;int then=Math.Max(w.Month+lead,w.Dawn(niche));
        for(int k=0;k<mix.Length;k++){
            if(mix[k]<=0)continue;var b=Market.Sorts[k];
            double fit=(points-w.Floor(niche,k,then))/(m.Span*b.Span);fit=Math.Min(fit,b.Cap+.1*(fit-b.Cap));
            // Tools make a good model worth more, and they need power too.
            double cost=n.Load*Market.Usage(niche,k,w.Month)/1000*rent/Market.Budget(niche,k);
            if(fit>0)foreach(var t in Tools.Best(niche,d,scores,w.Month+6,cost)){fit+=fit*Tools.Worth(t,niche)*Tools.Skill(t,scores);cost*=1+t.Load;}
            sum+=mix[k]*((fit>0?fit*ease:fit)-cost);
        }
        return sum;
    }
    // Months between the first drawing of a large model and the middle of its life on the market.
    public static int Lead(double size)=>(int)Math.Round(1.7*Rules.Reading(size)+4);
    // Months from the first drawing to the release in an ordinary campaign.
    public static double Road(double size)=>2.45*Rules.Reading(size)-3.6;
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
    // Buyers of the pupils that a teacher could have, with their part of the money. The chosen niche counts for half.
    static (int Niche,double Weight)[] Pupils(World w,Studio s,double months,int niche){
        int then=w.Month+(int)Math.Round(months)+6;
        var all=Enumerable.Range(0,Market.Niches.Length).Where(k=>Market.Niches[k].Home>0&&s.Can(Knobs.Home,Market.Niches[k].Home)&&w.Near(s,k)).
            Select(k=>(Niche:k,Weight:Math.Sqrt(w.Size(k,Math.Max(then,w.Dawn(k)+3))*Market.Niches[k].Budget))).ToArray();double sum=all.Sum(a=>a.Weight);bool chosen=all.Any(a=>a.Niche==niche);
        return [..all.Select(a=>(a.Niche,a.Weight/sum*(chosen?1-Others:1)+(a.Niche==niche?Others:0)))];
    }
    static double Lesson((int Niche,double Weight)[] aims,double[] scores)=>aims.Sum(a=>a.Weight*Market.Points(Market.Niches[a.Niche],scores)/Market.Niches[a.Niche].Span);
    // How much the marks of a teacher are worth to the buyers of its pupils.
    public static double Lesson(World w,Studio s,double[] scores,double months,int niche=-1)=>Lesson(Pupils(w,s,months,niche),scores);
    // A model that only teaches is judged by the buyers of its pupils. Nobody pays for its own answers, so only its marks count.
    public static Design Teacher(World w,Studio s,Design d,double months,bool[] locked=null,double cap=double.PositiveInfinity,int passes=2,int niche=-1){
        var aims=Pupils(w,s,months,niche);
        foreach(var (skill,knob,level) in Abilities)if(aims.Any(a=>Market.Niches[a.Niche].Needs[skill]>0)&&d.Set[knob]<level&&locked?[knob]!=true&&s.Can(knob,level))d=d.With(knob,level);
        var keep=locked==null?new bool[Knobs.Count]:(bool[])locked.Clone();keep[Knobs.Home]=true;
        return Tune(w,s,d.With(Knobs.Home,0),months,(t,n,x)=>Lesson(aims,t),keep,passes,null,cap);
    }
    // The other buyers count too: a model that pleases only one niche seldom feeds a studio.
    public const double Others=.5;
    public static (int Niche,double Weight)[] Crowd(World w,Studio s,int niche,double others=Others){
        var n=Market.Niches[niche];if(others<=0)return [(niche,1)];
        double Money(int k)=>Math.Sqrt(w.Size(k,Math.Max(w.Month+12,w.Dawn(k)+3))*Market.Niches[k].Budget);
        var rest=Enumerable.Range(0,Market.Niches.Length).Where(k=>k!=niche&&Market.Niches[k].Home==n.Home&&w.Dawn(k)<=w.Month+8&&Abilities.All(a=>Market.Niches[k].Needs[a.Skill]<=0||n.Needs[a.Skill]>0)).OrderByDescending(Money).Take(3).ToArray();
        double all=rest.Sum(Money);return all<=0?[(niche,1)]:[(niche,1-others),..rest.Select(k=>(k,others*Money(k)/all))];
    }
    public static Design ForNiche(World w,Studio s,Design d,int niche,double months,bool[] locked=null,Model teacher=null,double others=Others,double cap=double.PositiveInfinity){
        if(locked?[Knobs.Home]!=true)d=d.With(Knobs.Home,Market.Niches[niche].Home);
        // The ability a niche needs is switched on first, otherwise a single step never pays.
        foreach(var (skill,knob,level) in Abilities)
            if(Market.Niches[niche].Needs[skill]>0&&d.Set[knob]<level&&locked?[knob]!=true&&s.Can(knob,level))d=d.With(knob,level);
        var crowd=Crowd(w,s,niche,others);
        return Tune(w,s,d,months,(t,n,x)=>{
            var mix=Tiers.Of(teacher==null?Tier.Flagship:World.TierOf(x,teacher)).Mix;int lead=teacher==null?Lead(x.Size):6;double sum=0;
            foreach(var c in crowd)sum+=c.Weight*Math.Max(-1,Value(w,x,t,n,c.Niche,mix,lead));return sum;},locked,2,teacher,cap);
    }
}
