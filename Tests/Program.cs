using Singularity.Race;
using static Singularity.Race.Calendar;
if(args.Contains("--next")){Environment.Exit(NextTests.Run());}
if(args.Contains("--next-makers")){NextTests.Makers();return;}
if(args.Contains("--next-labs")){NextTests.Lab();return;}
if(args.Contains("--next-kits")){NextTests.Kits();return;}
if(args.Contains("--next-open")){NextTests.Open();return;}
if(args.Contains("--next-report")){NextTests.Report();return;}
if(args.Contains("--progress")){ProgressTests.Run();return;}
if(args.Contains("--niches")){NicheTests.Run();return;}
if(args.Contains("--rivals")){RivalTests.Run();return;}
if(args.Contains("--affairs")){AffairTests.Run();return;}
if(args.Contains("--choices")){AffairTests.Choices(args);return;}
if(args.Contains("--stats")){StatsTests.Run();return;}
if(args.Contains("--tales")){TalesTests.Run();return;}
if(args.Contains("--labs")){LabTests.Run();return;}
if(args.Contains("--balance")){BalanceTests.Run(args);return;}
if(args.Contains("--benchmarks")){BenchmarkTests.Run();return;}
if(args.Contains("--tree")){TechnologyTests.Run();return;}
if(args.Contains("--sales")){AcquisitionTests.Run();return;}
if(args.Contains("--economy")){Economy.CheckAll();return;}
if(args.Contains("--diversified")){HistoryTests.Season(73,false,true);return;}
if(args.Contains("--challenge")){HistoryTests.Season(74,true);HistoryTests.Season(75,true);return;}
if(args.Contains("--strategy")){StrategyTests.Run();return;}
if(args.Contains("--release")){FacilitiesTests.Run();TycoonTests.Run();return;}
if(args.Contains("--tycoon")){TycoonTests.Run();return;}
if(args.Contains("--history")){HistoryTests.Run();if(args.Contains("--season"))HistoryTests.Season();return;}
if(args.Contains("--community")){CommunityTests.Run();return;}
Legacy.Check();
ProgressTests.Run();
static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
var first=World.Start();
var p1=new Proposal(0,Presets[1],0,9000);
var p2=new Proposal(1,Presets[1],0,9000);
Check(first.Submit(first.Me,p1),"first");
Check(first.Price(first.Me,p2).Block=="Не успеете к приёмке","deadline");
Check(first.Submit(first.Me,p2 with{Node=1}),"parallel");
Check(!first.Submit(first.Me,p1),"duplicate");
Check(!first.Submit(first.Me,new(2,Presets[1],1,10000)),"no early API");
first.Advance(2*Day);
string Encode(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
var loaded=Session.Decode(Encode(first)).Race;
var jump=Session.Decode(Encode(first)).Race;
var stepped=Session.Decode(Encode(first)).Race;
first.Advance(10*Day);
Check(first.Results.Count==2,"two decisions");
foreach(var f in first.Results){foreach(var a in f.Bids) Console.WriteLine($"{f.Id} {a.Name} {a.Total} {a.Quality} {a.Status}");}
Check(first.Me.Pending.Count==2&&first.Me.Wins==2&&first.Me.Pending[1].Amount>first.Me.Ledger.Skip(2).Sum(l=>-l.Sum),"receivables");
Check(first.Me.Cash==300000+first.Me.Ledger.Sum(l=>l.Sum),"balance");
first.Advance(Month(2));
loaded.Advance(Month(2));
while(jump.Period<2)jump.NextDecision();
while(stepped.Now<Month(2))stepped.Advance(Math.Min(stepped.Now+77,Month(2)));
Check(Encode(loaded)==Encode(first)&&Encode(first)==Encode(stepped)&&Encode(first)==Encode(jump),"replay");
Check(first.Me.Pending.Count==0,"invoice");
Check(first.Firms.Count==2,"duopoly");
var repeat=new Proposal(7,Presets[1],0,11000);
Check(first.Price(first.Me,repeat).Reuse,"reuse");
var legacy=Session.New(73,System.Text.Json.JsonSerializer.Serialize(new{Game=new Singularity.Campaign()}));
Check(legacy.Legacy.Contains("0.2"),"legacy");
var poor=World.Start();poor.Advance(Month(37));Check(poor.Me.Closed&&!poor.Victory,"insolvency");
foreach(int ask in new[]{9000,12000,15000,18000,21000}){
 var w=World.Start(months:36);
 for(int m=0;m<37&&!w.Over;m++){
    foreach(var o in w.Market.ToArray()){
        var choices= new[]{new Spec(24,1024,40),new Spec(12,768,40),Presets[1],new Spec(20,1024,20),Presets[0]};
        foreach(var spec in choices){
            var p=new Proposal(o.Id,spec,0,ask);
            if(w.Submit(w.Me,p)||w.Submit(w.Me,p with{Node=1}))break;
        }
    }
    w.Advance(Month(m+1));
    if(m==23)Check(w.Firms.Count==2,"two years");
    if(m==31)Check(w.Firms.Count==3,"AI21 entry");
    if(m==34)Check(w.Firms.Count==4,"Cohere entry");
 }
 foreach(var f in w.Firms){
    Check(f.Cash==300000+f.Ledger.Sum(x=>x.Sum),"ledger");
    Check(f.Revenue==f.Ledger.Where(x=>x.Sum>0&&x.Kind=="ops").Sum(x=>x.Sum)+f.Pending.Sum(x=>x.Amount),"unpaid");
 }
 Console.WriteLine("Product sales: "+string.Join(",",w.Firms.Select(x=>x.ProductSales)));
 Check(w.Results.Count==90 && w.Firms.Count==4 && w.Me.Pending.Count==0,"whole season");
 Console.WriteLine($"{ask} {w.Victory} {string.Join(" / ",w.Firms.Select(x=>$"{x.Name} {x.Wins} {x.Revenue} {x.Cash}"))}");
}

var single=World.Start();
Check(single.Submit(single.Me,p1 with{Spec=Presets[0]})&&single.Submit(single.Me,p2 with{Spec=Presets[0]}),"own node queue");
Check(single.Me.Jobs[0].Quote.Finish==single.Me.Jobs[1].Quote.Start,"no overlap");
var publicModel=Presets[0] with{Public=true};
Check(!Available(publicModel,At(2019,2,13))&&Available(publicModel,At(2019,2,14)),"public date");
var next=World.Start();next.NextPublicEvent();
Check(next.Log.Count>1,"public clock");
var reuse=World.Start();reuse.Submit(reuse.Me,p1);reuse.Advance(Month(2));
var cheap=reuse.Price(reuse.Me,repeat);
Check(cheap.Reuse&&cheap.Compute<World.Start().Price(new Firm(),p1).Compute/10,"cheap transfer");
Console.WriteLine("Calendar checks passed");


Economy.CheckAll();
Protocols.Check();Console.WriteLine("0.4 all checks passed");
ScienceTests.Run();


HardwareTests.Run();


CommunityTests.Run();


HistoryTests.Run();
