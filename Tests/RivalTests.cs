using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Niches;
public static class RivalTests {
    static int failed;
    static void Check(string name,Func<bool> test){
        bool ok;string why="";
        try{ok=test();}catch(Exception e){ok=false;why=" ("+e.GetType().Name+")";}
        if(!ok){failed++;Console.WriteLine("FAIL "+name+why);}
    }
    static string Encode(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    static World Copy(World w)=>Session.Decode(Encode(w)).Race;
    static World Play(int seed,int year,int month,bool living=true){
        var w=World.Start(seed);w.Eras=true;w.Living=living;
        int goal=At(year,month,1);
        while(w.Now<goal&&!w.Over){w.Me.Cash=Math.Max(w.Me.Cash,200000);w.Advance(Month(w.Period+1));}
        return w;
    }
    static Firm Named(World w,string name)=>w.Firms.Single(f=>f.Name==name);
    // Closes a rival at the next settlement by emptying its account.
    static void Ruin(World w,Firm f){f.Cash=-5000000;w.Advance(Month(w.Period+1));}

    public static void Run(){
        failed=0;
        var spring=Play(73,2023,4);var late=Play(73,2024,2);
        Check("every studio of the calendar has a character",()=>News.Where(n=>n.Entry!="").Select(n=>n.Entry).Append("OpenAI").All(n=>Rivals.Find(n)!=null));
        Check("characters differ in taste, price and risk",()=>Rivals.All.Select(p=>p.Title).Distinct().Count()==6&&Rivals.All.Select(p=>string.Join(",",p.Likes)).Distinct().Count()==6
            &&Rivals.All.Max(p=>p.Margin)>1.1&&Rivals.All.Min(p=>p.Margin)<.9);
        Check("campaigns saved before characters keep their rules",()=>{
            var w=Play(73,2023,4,false);return Named(w,"Anthropic").Ledger.All(l=>l.Kind!="capital"||l.Text.StartsWith("Раунд")||l.Text.StartsWith("Кредит"))&&w.Firms.All(f=>w.Character(f)==null);});
        Check("a late studio arrives with its own money and debt",()=>{
            var f=Named(late,"Google");var p=Rivals.Find("Google");
            return f.Ledger.Where(l=>l.At==f.Joined&&l.Kind=="capital").Sum(l=>l.Sum)==p.Own+p.Debt&&p.Own>Rivals.Find("AI21").Own;});
        Check("borrowed capital is repaid every month",()=>{
            var p=Rivals.All.First(x=>x.Debt>0);var f=Named(late,p.Name);
            return f.Closed||f.Loan<p.Debt&&f.Ledger.Any(l=>l.Text=="Тело кредита");});
        Check("a large studio pays for a large staff and the player does not",()=>late.Me.Overhead==0&&late.Me.Ledger.All(l=>l.Text!="Штат")
            &&Named(late,"Google").Overhead>0&&Named(late,"Google").Ledger.Any(l=>l.Text=="Штат"&&l.Sum==-Named(late,"Google").Overhead));
        Check("the late giant arrives with a finished universal model",()=>Named(late,"Google").Nets.Any(n=>n.Plan.Size==2&&Count(n.Plan.Skills)>=4));
        Check("the player has no character",()=>late.Character(late.Me)==null&&late.Character(late.Firms[1]).Title!="");
        Check("the books of every studio still add up",()=>late.Firms.Skip(1).All(f=>f.Cash==300000+f.Ledger.Sum(l=>l.Sum)));
        Check("a grown pioneer leaves small orders",()=>{
            double Share(World w){var r=w.Results.Where(x=>x.Bids.Any(b=>b.Name=="OpenAI")&&Order(x.Id,w.Seed).Due>At(2021,6,1)).ToArray();return r.Average(x=>x.Bids.Single(b=>b.Name=="OpenAI").Bid/(double)w.Tender(x.Id).Limit);}
            return Share(spring)>Share(Play(73,2023,4,false));});

        // Closing a studio.
        Check("models of a closed studio go on sale at half price for three months",()=>{
            var w=Copy(late);var f=w.Firms.Skip(1).First(x=>!x.Closed&&x.Nets.Count>0);Ruin(w,f);
            var lot=w.Lots.FirstOrDefault(l=>l.Seller==f.Name);
            return f.Closed&&lot!=null&&lot.Seller==f.Name&&lot.Price==w.TrainingCost(lot.Net.Plan with{Kind=0})/2&&lot.Until==w.Period+3;});
        Check("a bought model can be sold in a niche and leaves the list",()=>{
            var w=Copy(late);var f=w.Firms.Skip(1).First(x=>!x.Closed&&x.Nets.Count>0);Ruin(w,f);w.Me.Cash=2000000;
            var lot=w.Lots[0];int cash=w.Me.Cash,count=w.Lots.Count;
            return w.BuyLot(w.Me,0)&&w.Me.Cash==cash-lot.Price&&w.Me.Nets[^1].Plan==lot.Net.Plan&&w.Lots.Count==count-1;});
        Check("a lot cannot be bought without money or after its term",()=>{
            var w=Copy(late);var f=w.Firms.Skip(1).First(x=>!x.Closed&&x.Nets.Count>0);Ruin(w,f);
            w.Me.Cash=1;bool poor=!w.BuyLot(w.Me,0);for(int i=0;i<3;i++){w.Me.Cash=500000;w.Advance(Month(w.Period+1));}
            return poor&&w.Lots.All(l=>l.Seller!=f.Name)&&!w.BuyLot(w.Me,w.Lots.Count);});
        Check("buyers of a closed studio move to the ones left",()=>{
            static int Sold(Firm f,int niche)=>f.Listings.Find(l=>l.Niche==niche)?.Bill?.Clients??0;
            var a=Copy(late);var b=Copy(late);
            var (niche,pair)=Enumerable.Range(0,All.Length).Select(i=>(i,a.Firms.Where(f=>!f.Closed).OrderByDescending(f=>Sold(f,i)).Take(2).ToArray())).MaxBy(x=>Sold(x.Item2[1],x.i));
            pair[0].Closed=true;a.Advance(Month(a.Period+1));b.Advance(Month(b.Period+1));
            return Sold(pair[1],niche)>Sold(Named(b,pair[1].Name),niche);});
        Check("the closing is news",()=>{
            var w=Copy(late);var f=w.Firms.Skip(1).First(x=>!x.Closed&&x.Nets.Count>0);Ruin(w,f);return w.Log.Any(l=>l.At==w.Now&&l.Text.Contains(f.Name)&&l.Text.Contains("закрывается"));});
        Check("a save with lots plays out the same",()=>{
            var w=Copy(late);Ruin(w,w.Firms.Skip(1).First(x=>!x.Closed&&x.Nets.Count>0));var a=Copy(w);w.Me.Cash=a.Me.Cash=500000;
            w.Advance(Month(w.Period+3));a.Advance(Month(a.Period+3));return Encode(w)==Encode(a);});
        Check("new campaigns and sandboxes are living",()=>Session.New(5).Race.Living&&Session.Sandbox(5).Race.Living);
        if(failed>0)throw new Exception(failed+" rival checks failed");
        Console.WriteLine("Rivals: characters, capital, closings and lots passed");
    }
}
