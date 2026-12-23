using Singularity.Race;
using static Singularity.Race.Calendar;
// The log in plain words, its signals, the forecast of a niche and the exchange of a server.
public static class TalesTests {
    static int failed;
    static void Check(string name,Func<bool> test){
        bool ok;string why="";
        try{ok=test();}catch(Exception e){ok=false;why=" ("+e.GetType().Name+")";}
        if(!ok){failed++;Console.WriteLine("FAIL "+name+why);}
    }
    static World Season(int seed,Action<World> each){
        var w=World.Start(seed);w.Eras=w.Living=w.Labs=true;Bot.Act(w,w.Me);
        while(!w.Over){each(w);w.Advance(Month(w.Period+1));if(w.Period<w.Months)Bot.Act(w,w.Me);}
        return w;
    }
    public static void Run(){
        var said=new List<(int At,NicheOffer Item,int Net,int Price,int Clients)>();var close=new List<double>();
        var w=Season(711,w=>{
            foreach(var (at,item,net,price,clients) in said.Where(s=>s.At==w.Period-1))
                if(item.Net==net&&item.Price==price&&(item.Bill??item.Last) is {} b&&b.Month==w.Period&&clients>50)close.Add(b.Clients/(double)clients);
            if(w.Period<w.Months-1)foreach(var l in w.Me.Listings)said.Add((w.Period,l,l.Net,l.Price,w.Outlook(w.Me,l.Niche,l.Net,l.Price,1).Clients));
        });
        var tales=w.Log.Select(l=>(Line:l,Tale:w.Tell(l))).ToArray();
        Check("every line of the log reads as a sentence",()=>tales.All(t=>t.Tale.Text.Length>5&&!t.Tale.Text.Contains(" · ")&&!t.Tale.Text.Contains("  ")&&".!".Contains(t.Tale.Text[^1])));
        Check("every line of every studio is told without the short form",()=>w.Firms.All(f=>w.ArchiveEntries(f).All(l=>!w.Tell(f,l).Text.Contains(" · "))));
        Check("important lines are rare enough to read",()=>tales.Count(t=>t.Tale.Weight==2) is >=6*25 and <=6*110);
        Check("the player's own lines are marked",()=>tales.Any(t=>t.Tale.Mine)&&tales.Where(t=>t.Tale.Mine).All(t=>!t.Tale.Text.StartsWith("OpenAI")||t.Tale.Text.Contains(" вас")));
        Check("every signal is heard in a campaign, and rivals are silent",()=>{
            var heard=tales.Select(t=>Tales.Signal(t.Tale)).ToHashSet();
            return Tales.Signals.Except(["month"]).All(heard.Contains)&&tales.Where(t=>!t.Tale.Mine&&!t.Line.Text.Contains(" эпоха")).All(t=>Tales.Signal(t.Tale)=="");});
        Check("the forecast for the next month comes true",()=>close.Count>20&&close.Average() is >.9 and <1.1);
        Check("a server is exchanged in one step",()=>{
            var c=World.Start(73);c.Advance(Month(2));c.Me.Cash=900000;int old=c.Me.Hardware.Bays[0].Model,cash=c.Me.Cash,back=c.Me.Hardware.Resale(0,c.Now);
            int other=Enumerable.Range(0,Hardware.Catalog.Length).First(m=>c.SwapBlock(c.Me,0,m)=="");
            return other!=old&&c.SwapBlock(c.Me,0,old)!=""&&c.Swap(c.Me,0,other)&&c.Me.Hardware.Bays[0]==null&&c.Me.Hardware.Orders.Single().Model==other&&c.Me.Cash==cash+back-Hardware.Price(other,c.Now);});
        Check("no exchange without money",()=>{
            var c=World.Start(73);c.Advance(Month(2));c.Me.Cash=0;int back=c.Me.Hardware.Resale(0,c.Now);
            return Enumerable.Range(0,Hardware.Catalog.Length).Where(m=>Hardware.Price(m,c.Now)>back).All(m=>!c.Swap(c.Me,0,m))&&c.Me.Hardware.Bays[0]!=null;});
        if(failed>0)throw new Exception(failed+" checks of the log failed");
        Console.WriteLine($"Log: {tales.Length} lines told, {tales.Count(t=>t.Tale.Weight==2)} important, {close.Count} forecasts passed");
    }
}
