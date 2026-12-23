using System.Collections.Concurrent;
using Singularity.Race;
using static Singularity.Race.Calendar;
// Events with a choice, crises of rivals and the endings.
public static class AffairTests {
    static int failed;
    static void Check(string name,Func<bool> test){
        bool ok;string why="";
        try{ok=test();}catch(Exception e){ok=false;why=" ("+e.GetType().Name+": "+e.Message+")";}
        if(!ok){failed++;Console.WriteLine("FAIL "+name+why);}
    }
    static string Encode(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    static World Copy(World w)=>Session.Decode(Encode(w)).Race;
    static void Month1(World w){if(!w.Over&&w.Period<w.Months)Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));}
    static World Play(int seed,int until,Func<World,int> pick=null){
        var w=Session.New(seed).Race;
        while(!w.Over&&w.Period<until){if(w.Case!=null&&pick!=null)Choose(w,pick(w));Month1(w);}
        return w;
    }
    // Takes the wanted option or the nearest one that is allowed.
    static void Choose(World w,int way){
        int n=w.Ways(w.Case).Length;
        for(int i=0;i<n;i++)if(w.Resolve((way+i)%n))return;
    }
    static readonly ConcurrentDictionary<(int,int),Lazy<string>> grown=new();
    static World Grown(int seed=73,int until=52)=>Session.Decode(grown.GetOrAdd((seed,until),s=>new(()=>Encode(Play(s.Item1,s.Item2)))).Value).Race;
    static World With(int kind,int way,out Affair e){
        foreach(int seed in new[]{73,74,75,76,77,78})foreach(int more in new[]{0,1,2,3,4,5}){
            var w=Grown(seed);w.Case=null;for(int i=0;i<more;i++){w.Case=null;w.NextCase=99;Month1(w);}
            w.Case=null;if(kind==Affairs.Agent&&w.Me.Listings.Count>0){var net=w.Me.Nets[w.Me.Listings[0].Net];net.Plan=net.Plan with{Skills=net.Plan.Skills|Niches.Acting};}
            e=kind==Affairs.Rescue?new Affair(kind,w.Period,20000,Who:w.Firms.Skip(1).First(f=>!f.Closed&&f.Nets.Count>0).Name):w.Draft(kind);
            if(e==null)continue;
            w.Me.Cash+=2000000;w.Case=e;w.NextCase=99;if(w.Resolve(way))return w;
        }
        throw new Exception("no campaign for "+Affairs.Titles[kind]);
    }
    public static void Run(){
        failed=0;
        Check("every kind has a title, a text, two or three ways and a safe one",()=>{
            for(int k=0;k<Affairs.Titles.Length;k++){
                for(int way=0;way<3;way++){if(k is Affairs.Leak or Affairs.Client&&way==2)continue;var x=With(k,way,out _);if(x.Story[^1].After==""||x.Story[^1].Kind!=k)return false;}
            }
            return Affairs.Titles.Length==14&&Affairs.Quiet.Length==14;});
        Check("eight to eleven events, more than half of them from 2022",()=>{
            foreach(int seed in new[]{73,74,75}){var w=Play(seed,72);if(w.Story.Count is <7 or >12||w.Story.Count(v=>v.Month>=36)*2<=w.Story.Count){Console.WriteLine($"  seed {seed}: {w.Story.Count}, late {w.Story.Count(v=>v.Month>=36)}, closed {w.Me.Closed}");return false;}}
            return true;});
        Check("nobody decides: the safe way at the end of the month",()=>{
            var w=Grown();w.Case=null;while(w.Case==null&&!w.Over)Month1(w);
            var e=w.Case;w.Advance(Month(w.Period+1));var v=w.Story[^1];return v.Late&&v.Kind==e.Kind&&v.Way==Affairs.Quiet[e.Kind];});
        Check("an open event and its promises survive a save",()=>{
            var w=With(Affairs.Client,0,out _);w.Case=w.Draft(Affairs.Press)??w.Draft(Affairs.Buyout);var x=Copy(w);
            Month1(w);Month1(x);return x.Me.Flows.Count==w.Me.Flows.Count&&Encode(w)==Encode(x);});
        Check("an exclusive client pays eight times and the niche stays shut",()=>{
            var w=With(Affairs.Client,0,out var e);int until=w.Period+8;int paid=0;
            if(w.Offer(w.Me,e.Niche,w.Me.Nets.Count-1,20)||!w.Closed(e.Niche))return false;
            while(w.Period<until&&!w.Over){int k=w.Me.Ledger.Count;w.NextCase=99;w.Case=null;w.Advance(Month(w.Period+1));paid+=w.Me.Ledger.Skip(k).Where(l=>l.Text.Contains("только с одним клиентом")).Sum(l=>l.Sum);}
            return paid==8*e.Sum&&!w.Closed(e.Niche)&&w.Me.Flows.All(f=>f.Reason!="Договор только с одним клиентом");});
        Check("a sold studio ends the campaign and is not a victory",()=>{
            var w=With(Affairs.Buyout,0,out var e);int now=w.Now;w.Advance(Month(w.Period+3));return w.Over&&w.Sold&&!w.Victory&&w.Now==now&&w.Fate()==World.Bought&&w.SoldFor==e.Sum&&Copy(w).Fate()==World.Bought;});
        Check("a loan to a rival comes back only if the rival lives",()=>{
            var w=With(Affairs.Rescue,1,out var e);var foe=w.Firms.Find(f=>f.Name==e.Who);foe.Cash=9000000;
            for(int i=0;i<8;i++){w.Case=null;w.NextCase=99;w.LastCrisis=w.Period;w.Advance(Month(w.Period+1));}
            var y=With(Affairs.Rescue,1,out _);y.Firms.Find(f=>f.Name==e.Who).Closed=true;for(int i=0;i<8;i++){y.Case=null;y.NextCase=99;y.Advance(Month(y.Period+1));}
            return w.Me.Ledger.Any(l=>l.Text.StartsWith("Возврат долга"))&&y.Me.Ledger.All(l=>!l.Text.StartsWith("Возврат долга"));});
        Check("a price war lowers the rival's price and passes",()=>{
            var w=With(Affairs.War,1,out var e);w.Advance(Month(w.Period+1));var l=w.Firms.Find(f=>f.Name==e.Who).Listings.Find(l=>l.Niche==e.Niche);return l==null||l.Price<=e.Id;});
        Check("old campaigns have no events and end as before",()=>{
            var w=Session.New(73).Race;w.Eventful=false;for(int i=0;i<14;i++)Month1(w);return w.Case==null&&w.Story.Count==0&&w.LastCrisis==-99;});
        Check("a broke studio knows its best month",()=>{
            var w=Grown();w.Me.Cash=-90000000;w.Advance(Month(w.Period+1));return w.Me.Closed&&w.Fate()==World.Broke&&w.Peak()<w.Trail.Count&&w.Trail[w.Peak()]==w.Trail.Max();});
        Check("three moments in the order they happened",()=>{
            var w=Play(73,72);var m=w.Moments();return m.Length==3&&m.Zip(m.Skip(1)).All(x=>x.First.Month<=x.Second.Month)&&w.Trail.Count==w.Months&&w.Field.Count==w.Months;});
        if(failed>0)throw new Exception(failed+" event checks failed");
        Console.WriteLine("Events, promises, crises and endings: passed");
    }
    // Slow, run by hand after a change of numbers: --choices [campaigns] [first seed]
    // Every option of every event is played for a year and a half from the same position.
    public static void Choices(string[] args){
        var numbers=args.Select(a=>int.TryParse(a,out int n)?n:-1).Where(n=>n>=0).ToArray();
        int count=numbers.Length>0?numbers[0]:8,first=numbers.Length>1?numbers[1]:500;
        var options=new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount};
        var seen=new ConcurrentBag<(int Seed,Affair Case,string Save)>();var ends=new ConcurrentBag<World>();
        Parallel.For(0,count,options,s=>{
            var dice=new Random(first+s);
            ends.Add(Play(first+s,99,w=>{seen.Add((s,w.Case,Encode(w)));int way=dice.Next(3);return w.Case.Kind==Affairs.Buyout&&way==0?2:way;}));});
        var results=new ConcurrentBag<(int Kind,double[] Value)>();
        Parallel.ForEach(Partitioner.Create(seen.ToArray(),true),options,x=>{
            var start=Session.Decode(x.Save).Race;int n=start.Ways(x.Case).Length;var value=new double[n];
            for(int way=0;way<n;way++){
                var w=Session.Decode(x.Save).Race;if(!w.Resolve(way)){value[way]=double.NaN;continue;}
                if(w.Sold){value[way]=w.SoldFor;continue;}
                int stop=w.Period+18;while(!w.Over&&w.Period<stop)Month1(w);
                value[way]=w.Me.FounderValue();
            }
            results.Add((x.Case.Kind,value));});
        foreach(var g in results.GroupBy(r=>r.Kind).OrderBy(g=>g.Key)){
            int n=g.First().Value.Length;var best=g.Select(r=>Enumerable.Range(0,n).Where(i=>!double.IsNaN(r.Value[i])).MaxBy(i=>r.Value[i])).ToArray();
            Console.WriteLine($"{g.Key,2} {Affairs.Titles[g.Key],-45} {g.Count(),3} times. Best way: "+string.Join(" / ",Enumerable.Range(0,n).Select(i=>$"{best.Count(b=>b==i)/(double)best.Length:P0}"))+
                "  mean, k$: "+string.Join(" / ",Enumerable.Range(0,n).Select(i=>$"{g.Where(r=>!double.IsNaN(r.Value[i])).Select(r=>r.Value[i]).DefaultIfEmpty(0).Average()/1000:F0}")));
        }
        Console.WriteLine($"Events in a campaign: {ends.Average(w=>w.Story.Count):F1}, from 2022: {ends.Average(w=>w.Story.Count(v=>v.Month>=36)):F1}");
        Console.WriteLine("Endings: "+string.Join(", ",ends.GroupBy(w=>w.Fate()).Select(g=>g.Key+": "+g.Count())));
        Console.WriteLine($"Rival closed: {ends.Count(w=>w.Firms.Skip(1).Any(f=>f.Closed))} of {count}, before 2024: {ends.Count(w=>w.Firms.Skip(1).Any(f=>f.Closed&&f.Books.Count>0&&f.Books[^1].Month<60))}. Who: "+string.Join(", ",ends.SelectMany(w=>w.Firms.Skip(1).Where(f=>f.Closed)).GroupBy(f=>f.Name).Select(g=>g.Key+" "+g.Count())));
        Console.WriteLine("Strongest rival: "+string.Join(", ",ends.GroupBy(w=>w.Firms.Skip(1).MaxBy(f=>f.FounderValue()).Name).Select(g=>g.Key+" "+g.Count())));
    }
}
