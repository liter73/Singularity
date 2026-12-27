namespace Singularity;

// What one model of a generation promises before anybody has trained it. Wait counts the months until its release, clients and money are those of the third month on sale.
public sealed record Berth(Follow What,string Name,Design Design,double[] Scores,double[] Spent,double Wait,double Clients,double Income,double Profit){
    public Tier Tier=>What.Tier;
    public double Cost=>Spent.Sum();
    // Months of such sales that return what the model has cost.
    public double Back=>Profit<=0?double.PositiveInfinity:Cost/Profit;
}
// The large model comes first, the others in the order of their release.
public sealed record Preview(List<Berth> Berths){
    public double Cost=>Berths.Sum(b=>b.Cost);
    public double Income=>Berths.Sum(b=>b.Income);
    public double Profit=>Berths.Sum(b=>b.Profit);
    public double Back=>Profit<=0?double.PositiveInfinity:Cost/Profit;
}
// What a release would bring: people and money of the first and of the third month, what is left after the answers, the power they take, and the money of every model that comes out.
public sealed record Debut(double Clients,double First,double Third,double Profit,double Power,double[] Parts);
public sealed partial class World {
    // Finished smaller models that come out on the same day.
    public Model[] Crew(Studio s,Model m)=>m.Kind==Origin.New&&s.Ship?s.Models.Where(x=>x!=m&&x.Fresh&&x.Family==m.Family&&x.Gen==m.Gen).ToArray():[];
    // Prices of all that comes out together: the engineer sets them again for the day of the release, those of the player stay.
    public double[][] Tags(Studio s,Model m){
        Model[] fresh=[m,..Crew(s,m)];var was=fresh.Select(x=>x.Price).ToArray();
        try{
            for(int pass=0;pass<2;pass++)foreach(var x in fresh.Where(x=>x.Auto))x.Price=Prices(s,x,x.Price.Select(v=>v>0).ToArray(),null,[..OnSale(s),..fresh.Where(y=>y!=x)]);
            return fresh.Select(x=>x.Price).ToArray();
        }finally{for(int i=0;i<fresh.Length;i++)fresh[i].Price=was[i];}
    }
    public Debut Debut(Studio s,Model m,double buzz,int star,double[][] tags=null){
        tags??=Tags(s,m);Model[] fresh=[m,..Crew(s,m)];var was=fresh.Select(x=>x.Price).ToArray();double noise=m.Buzz,unit=UnitCost(s);int old=m.Star;
        for(int i=0;i<fresh.Length;i++)fresh[i].Price=tags[i];m.Buzz=buzz;m.Star=star;
        try{
            double clients=0,first=0,profit=0,power=0;var parts=new double[fresh.Length];
            foreach(var l in Outlook(s,[..OnSale(s).Except(fresh),..fresh])){
                int at=Array.IndexOf(fresh,l.Pick.Model);if(at<0)continue;
                clients+=l.Third;first+=l.Soon*l.Pick.Pay;parts[at]+=l.Third*l.Pick.Pay;profit+=l.Third*(Earn(l.Niche,l.Sort,l.Pick,unit)-l.Pick.Pay*Support);power+=l.Third*Weight(l.Niche,l.Sort,l.Pick)/1000;
            }
            return new(clients,first,parts.Sum(),profit,power,parts);
        }finally{for(int i=0;i<fresh.Length;i++)fresh[i].Price=was[i];m.Buzz=noise;m.Star=old;}
    }
    // How much people talk about a large model when a studio spends on it what everybody spends.
    public const double Loud=.45;
    // Trades that buyers ask for by name.
    public static readonly int[] Trades=[Skills.Code,Skills.Talk,Skills.Reason];
    // Everything the second team could make of a large model that exists only on paper: smaller ones, lessons of one trade and an update.
    public List<Follow> Options(Studio s,Design big){
        var list=new List<Follow>();var top=Sketch(s,big,Origin.New,Tier.Flagship);int ready=Month+(int)(2*Rules.Reading(big.Size));
        bool mentor=top.Home==0&&Bound(s,Mode.Devices);
        if(top.Home==0&&s.Has("distil"))foreach(var t in Enum.GetValues<Tier>()){
            int home=Tiers.Of(t).Home;if(t==Tier.Flagship||mentor&&home==0||!s.Can(Knobs.Home,home)||!Market.Niches.Where((n,i)=>n.Home==home&&Dawns[i]<=ready).Any())continue;
            if(Small(s,top,t)!=null)list.Add(new(t));
        }
        // Nobody buys lessons for a mentor, so every device gets a version of its own.
        if(mentor){foreach(var f in list.ToArray())if(Calling(Tiers.Of(f.Tier).Home,ready,top) is >=0 and var skill)list.Add(new(f.Tier,Origin.Tuned,skill));return list;}
        list.AddRange(Trades.Where(i=>top.Scores[i]>0).Select(i=>new Follow(Tier.Flagship,Origin.Tuned,i)));list.Add(new(Tier.Flagship,Origin.Update));return list;
    }
    // The test that buyers of a place pay for most, among those the model can take.
    int Calling(int home,int then,Model m){
        var sums=new double[Skills.Count];
        for(int k=0;k<Market.Niches.Length;k++){var n=Market.Niches[k];if(n.Home==home&&Dawns[k]<=then)for(int i=0;i<sums.Length;i++)if(m.Scores[i]>0)sums[i]+=Math.Sqrt(Size(k,then)*n.Budget)*n.Needs[i];}
        return sums.Max()<=0?-1:Array.IndexOf(sums,sums.Max());
    }
    // The model that this large one would teach for a place of its generation. Nothing when it is too small for that.
    public Model Pupil(Studio s,Design big,Tier t){var top=Sketch(s,big,Origin.New,Tier.Flagship);return Small(s,top,t) is {} d?Sketch(s,d,Origin.Student,t,top):null;}
    // One more model is worth the work when it returns its price in a year, or before the campaign ends, and comes out while the generation is still young.
    public bool Worthy(Preview was,Preview now){
        double wait=now.Berths.Where(b=>was.Berths.All(x=>x.What!=b.What)).Select(b=>b.Wait).DefaultIfEmpty(double.PositiveInfinity).Max();
        return wait<=now.Berths[0].Wait+12&&wait<Left&&now.Cost-was.Cost<=Math.Min(12,Left-wait)*(now.Profit-was.Profit);
    }
    // The line-up of the engineer: one model after another joins it as long as it is worth the work.
    public List<Follow> Lineup(Studio s,Design big,string family){
        var line=new List<Follow>();var was=Foresee(s,big,family,line);
        foreach(var f in Options(s,big)){var now=Foresee(s,big,family,[..line,f]);if(Worthy(was,now)){line.Add(f);was=now;}}
        return line;
    }
    // A generation on paper: the studio knows its own power, prices and rivals and guesses the rest. Nothing in the world changes.
    public Preview Foresee(Studio s,Design big,string family,IReadOnlyList<Follow> line){
        var bend=Guess(s);int gen=NextGen(s,family);double unit=UnitCost(s),force=Force(s),hands=s.Crew.Engineers;var live=OnSale(s);double repute=s.Kin(family)?.Repute??0;bool mentor=big.Set[Knobs.Home]==0&&Bound(s,Mode.Devices);
        Model Ghost(Design d,Origin kind,Tier tier,Model teacher,double[] scores=null){
            var m=Sketch(s,d,kind,tier,teacher);m.Name=Label(family,gen,Tiers.Word(s.Name,tier));m.Family=family;m.Gen=gen;m.Repute=repute;if(scores!=null)m.Scores=scores;return m;
        }
        double[] Costs(List<Stage> way,double[] span,double from,Design d,Model teacher,bool rights)=>Estimate(s,way,rights?Needs(s,d,bend,teacher).Money:0,span,from);
        var top=Ghost(big,Origin.New,Tier.Flagship,null);var road=Stages(s,Origin.New,big,bend);double[] span=Road(s,road,force,hands);double ready=span.Sum(),next=Math.Max(span[0]+span[1],s.Side==null?0:Ahead(s,s.Side).Sum());
        // The large model comes out with the usual advertising.
        top.Star=Enumerable.Range(0,Skills.Count).Where(i=>top.Scores[i]>0).MaxBy(i=>top.Scores[i]-Record(i,s));top.Buzz=Loud;var first=Costs(road,span,0,big,null,true);if(!mentor)first[Book.Ads]=AdScale(s);
        var rows=new List<(Follow What,Model Model,double[] Spent,double Wait)>{(new(Tier.Flagship,Origin.New),top,first,ready)};
        // The second team begins after the reading and makes one model after another. The update needs fresh texts, so it waits.
        foreach(var f in line.OrderBy(f=>f.Kind switch{Origin.Student=>0,Origin.Update=>2,_=>1})){
            Model m;List<Stage> way;
            if(f.Kind==Origin.Student){
                if(!s.Has("distil")||!s.Can(Knobs.Home,Tiers.Of(f.Tier).Home)||Small(s,top,f.Tier) is not {} d)continue;
                m=Ghost(d,Origin.Student,f.Tier,top);m.Lift=Lesson(top,d);way=Stages(s,Origin.Student,d,bend,top);
            }else if(f.Kind==Origin.Update){
                var d=Refreshed(s,top);m=Ghost(d,Origin.Update,Tier.Flagship,null,Rules.Tests(d,Sum(d,bend,1,s.Craft.Points,Fresh,Origin.Update,0,null,null)));m.Name=Label(family,gen,Tiers.Word(s.Name,Tier.Flagship),Origin.Update);way=Stages(s,Origin.Update,d,bend,top);next=Math.Max(next,ready+Ripe);
            }else{
                var own=f.Tier==Tier.Flagship?top:rows.Where(r=>r.What.Kind==Origin.Student&&r.What.Tier==f.Tier).Select(r=>r.Model).FirstOrDefault();if(own==null||own.Scores[f.Skill]<=0)continue;
                var d=own.Design;m=Ghost(d,Origin.Tuned,f.Tier,null,Rules.Tests(d,Sum(d,bend,1,s.Craft.Points,Lessons(own,f.Skill),Origin.Tuned,0,null,null)));m.Name=Label(family,gen,own==top?"":Tiers.Word(s.Name,f.Tier),Origin.Tuned,f.Skill);m.Trade=f.Skill;way=Stages(s,Origin.Tuned,d,bend,own);next=Math.Max(next,ready);
            }
            // Until the next large model begins to read, almost all the power is free.
            var time=Road(s,way,force*(next<ready+span[0]?.9:.5),hands*.5,next);var spent=Costs(way,time,next,m.Design,f.Kind==Origin.Student?top:null,f.Kind==Origin.Student);next+=time.Sum();rows.Add((f,m,spent,mentor?next:Math.Max(ready,next)));
        }
        // Every model gets the price that is best next to the others.
        var shelf=rows.Skip(mentor?1:0).Where(r=>r.What.Kind!=Origin.Update).Select(r=>r.Model).ToArray();
        for(int pass=0;pass<2;pass++)foreach(var m in shelf)m.Price=Prices(s,m,Usual(s,m.Home),null,[..live,..pass==0?shelf.TakeWhile(x=>x!=m):shelf.Where(x=>x!=m)],Lead(ready));
        (double Clients,double Income,double Profit) Sum3(IEnumerable<Look> looks){
            double clients=0,income=0,profit=0;foreach(var l in looks){clients+=l.Third;income+=l.Third*l.Pick.Pay;profit+=l.Third*(Earn(l.Niche,l.Sort,l.Pick,unit)-l.Pick.Pay*Support);}
            return (clients,income,profit);
        }
        int Lead(double wait)=>double.IsFinite(wait)?(int)Math.Round(wait):0;
        var sold=Outlook(s,[..live,..shelf],Lead(ready));var list=new List<Berth>();
        foreach(var (what,m,spent,wait) in rows){
            var (clients,income,profit)=what.Kind==Origin.Update?Fresher(m,wait):Sum3(sold.Where(l=>l.Pick.Model==m));
            list.Add(new(what,m.Name,m.Design,m.Scores,spent,wait,clients,income,profit));
        }
        return new(list);
        // An update takes the buyers of the large model over, so only what it adds is counted.
        (double,double,double) Fresher(Model m,double wait){
            int lead=Lead(wait);m.Price=Prices(s,m,Usual(s,0),null,[..live,..shelf.Where(x=>x!=top)],lead);
            var with_=Sum3(Outlook(s,[..live,..shelf,m],lead));var without=Sum3(Outlook(s,[..live,..shelf],lead));
            return (Math.Max(0,with_.Clients-without.Clients),Math.Max(0,with_.Income-without.Income),with_.Profit-without.Profit);
        }
    }
}
