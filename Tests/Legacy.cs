using Singularity; static class Legacy {public static void Check(){
void Assert(bool b){if(!b)throw new Exception();}
var a=new Campaign();var b=new Campaign();
foreach(var c in Campaign.Kits){
    var q=a.Plan(a.You,c);var probe=new Run(Library.Default(),c);probe.Advance(200);
    Console.WriteLine($"{c} {probe.Score:F2} {q.Minutes} min {q.Cost}$");
}
string k=Campaign.Kits[1];
Assert(a.Train(a.You,k,20)&&a.Train(a.You,k,200)&&b.Train(b.You,k,200));
Assert(a.You.Cash==b.You.Cash&&a.You.Minutes==b.You.Minutes);
Assert(!a.Train(a.You,k,200)&&!a.Train(a.You,Campaign.Kits[3],200));
while(!a.Finished){
    var choice=a.Index==1?Campaign.Kits[4]:a.Index==3?Campaign.Kits[0]:k;
    if(a.You.Epoch(choice)<200)Assert(a.Train(a.You,choice,200));
    var r=a.Submit(choice,new[]{200,140,200,120,180}[a.Index]);
    Console.WriteLine($"{r.Reason} {r.Player.Total} vs {r.Rival.Total}, {a.You.Cash}");
}
Assert(a.Victory);
while(!b.Finished)b.Submit(null,100);
Assert(!b.Victory);
var json=System.Text.Json.JsonSerializer.Serialize(a);
var loaded=System.Text.Json.JsonSerializer.Deserialize<Campaign>(json);
Assert(loaded.Victory&&loaded.History.Count==5&&loaded.You.Cash==a.You.Cash);
Assert(new Cell("0000000").F[0]==0);
Assert(new Run(Library.Default(),"3311313").Experimental);
for(int seed=73;seed<90;seed++){
    var c=new Campaign{Seed=seed};
    while(!c.Finished){
        var k2=Campaign.Kits[seed%5];
        if(c.Train(c.You,k2,200)||c.You.Epoch(k2)==200)c.Submit(k2,180);else c.Submit(null,100);
    }
    Assert(c.You.Cash==550+c.History.Sum(r=>r.Delta));
}
Console.WriteLine("Simulation checks OK");


}}
