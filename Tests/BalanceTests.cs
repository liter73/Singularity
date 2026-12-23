using System.Collections.Concurrent;
using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Niches;
// Plays the same campaigns along fixed paths through the niche market.
// Slow, so it is run by hand after a change of numbers: --balance [campaigns] [first seed]
public static class BalanceTests {
    static bool Within(NetPlan p,int skills)=>(p.Skills&~skills)==0;
    static readonly (string Name,Func<NetPlan,bool> Allow,double Appetite)[] Paths={
        ("Без ниш",null,0),
        ("Тексты",p=>Within(p,Writing),.7),
        ("Общение и учёба",p=>Within(p,Talk|Teaching),.7),
        ("Код",p=>Within(p,Code),.8),
        ("Бизнес",p=>Within(p,Reading|Talk|Code|Acting)&&(p.Skills&Reading)!=0,.8),
        ("Большая и лёгкие",p=>p.Kind==1||p.Kind==0&&p.Size==2&&Count(p.Skills)>=3,.9),
        ("Открытые модели",p=>p.Kind==2,.6)};
    static double Middle(IEnumerable<double> values){var a=values.Order().ToArray();return a[a.Length/2];}
    public static void Run(string[] args){
        var numbers=args.Select(a=>int.TryParse(a,out int n)?n:-1).Where(n=>n>=0).ToArray();
        int count=numbers.Length>0?numbers[0]:6,first=numbers.Length>1?numbers[1]:300;
        var options=new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount};
        // Paths part only when the first niches open, so the opening is played once per seed.
        var openings=new string[count];
        Parallel.For(0,count,options,s=>{
            var w=World.Start(first+s);w.Eras=w.Living=w.Labs=w.Eventful=true;Bot.Act(w,w.Me);
            while(Month(w.Period+1)<EraStart[1]){w.Advance(Month(w.Period+1));Bot.Act(w,w.Me);}
            openings[s]=new Session(11,w,0,Presets[1],0,9000,"").Encode();});
        var ends=new ConcurrentDictionary<(int Seed,int Path),World>();
        var games=(from s in Enumerable.Range(0,count) from p in Enumerable.Range(0,Paths.Length) select (s,p)).ToArray();
        Parallel.ForEach(Partitioner.Create(games,true),options,g=>{
            var w=Session.Decode(openings[g.s]).Race;var (_,allow,appetite)=Paths[g.p];
            while(!w.Over){
                w.Advance(Month(w.Period+1));
                if(w.Period>=w.Months||w.Me.Closed)continue;
                Bot.Operate(w,w.Me);
                if(allow!=null){w.PlanSales(w.Me);w.PlanTraining(w.Me,allow,appetite);}
            }
            ends[g]=w;});
        double Value(int s,int p)=>ends[(s,p)].Me.FounderValue();
        var best=Enumerable.Range(0,count).Select(s=>Enumerable.Range(0,Paths.Length).MaxBy(p=>Value(s,p))).ToArray();
        for(int p=0;p<Paths.Length;p++)Console.WriteLine($"{Paths[p].Name,-17} value {Middle(Enumerable.Range(0,count).Select(s=>Value(s,p)))/1000,5:F0}k, "+
            $"closed {ends.Count(e=>e.Key.Path==p&&e.Value.Me.Closed)}, best in {best.Count(b=>b==p)} of {count}, "+
            $"goals met in {ends.Count(e=>e.Key.Path==p&&e.Value.Victory)} (sales {ends.Count(e=>e.Key.Path==p&&e.Value.SalesLead)}, niches {ends.Count(e=>e.Key.Path==p&&e.Value.NicheLead)}, value {ends.Count(e=>e.Key.Path==p&&e.Value.CapitalLead)}), "+
            $"ahead of no niches in {Enumerable.Range(0,count).Count(s=>Value(s,p)>Value(s,0))}");
        Console.WriteLine("Strongest rival: "+string.Join(", ",Enumerable.Range(0,count).GroupBy(s=>ends[(s,5)].Firms.Skip(1).MaxBy(f=>f.FounderValue()).Name).Select(g=>g.Key+" "+g.Count())));
        for(int i=0;i<All.Length;i++){
            int sold=ends.Values.Sum(w=>w.Firms.Sum(f=>f.Listings.Where(l=>l.Niche==i).Sum(l=>l.Last?.Clients??0))),size=ends.Values.Sum(w=>w.NicheSize(i,w.Months-1));
            Console.WriteLine($"{All[i].Name,-21} {ends.Values.Average(w=>w.Firms.Count(f=>f.Listings.Any(l=>l.Niche==i))):F1} studios, {sold/(double)size:P0} of buyers");
        }
    }
}
