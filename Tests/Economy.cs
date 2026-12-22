using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Products;
static class Economy {
    static void Check(bool pass,string message){if(!pass)throw new Exception(message);}
    public static void CheckAll(){
        var w=World.Start();
        var me=w.Me;
        var p=new Plan(0,0,Presets[1],5,0,1);
        Check(!w.Publish(me,p),"must own model");
        Check(w.Develop(me,p.Model,0,0),"train");
        Check(w.Price(me,new(1,p.Model,0,10000)).Block!="","occupied");
        w.Advance(10*Day);
        Check(w.Publish(me,p),"publish");int cash=me.Cash;
        Check(w.Publish(me,p)&&me.Cash==cash,"no duplicate fee");
        Check(me.Revenue==0&&me.Products[0].Bill==null,"no phantom sales");
        w.Advance(Month(1));
        var b=me.Products[0].Bill;
        Check(b.Clients>0&&me.Cash==cash-12000,"unsettled");
        Check(w.Publish(me,p with{Price=30})&&me.Products[0].Live.Price==5,"locked");
        var checkpoint=new Session(11,w,0,p.Model,0,9000,"");
        var loaded=Session.Decode(checkpoint.Encode());
        w.Advance(Month(2)); loaded.Race.Advance(Month(2));
        Check(checkpoint.Encode()==loaded.Encode(),"replay products");
        Check(me.Cash==cash-24000+b.Profit&&me.ProductSales==b.Sales,"settled once");
        Check(me.Products[0].Bill.Lost>0,"churn");
        Check(w.Withdraw(me,0),"withdraw");w.Advance(Month(3));Check(me.Products.Count==0,"delisted");
        var bad=Report(new(0,1,Presets[2],80,10,1),2,90,2200);
        Check(bad.Profit<0&&bad.Sales>5000,"high volume loss");
        Console.WriteLine($"High volume: revenue {bad.Sales}, review {bad.Labor}, GPU {bad.Inference}, support {bad.Service}, net {bad.Profit}");
        var a=Audit(new(new(8,768,15),0,85),0,0);
        var z=Audit(new(new(36,1280,15),0,85),0,0);
        Check(a.Risk(.1)<z.Risk(.1)&&a.Risk(.9)>z.Risk(.9),"rank reversal");
        Check(Audit(new(p.Model,0,85),0,10).Miss<.15,"review effect");
        Check(Report(p with{Channel=2},0,3,200).Inference==0,"on-premise");
        Check(Report(p,0,30,500).Inference>Report(p with{Model=Presets[0]},0,30,500).Inference,"variable inference");
        Check(Products.MaxUnits(p with{Capacity=2})>=2*Products.MaxUnits(p),"replicas scale");
        Check(double.IsPositiveInfinity(BuyerCost(p,a,new Customer(0,1,true,.5,20,20,1))),"privacy barrier");
        var migrated=Session.Decode(new Session(2,w,0,p.Model,0,12000,"").Encode());
        Check(migrated.Version==11&&migrated.Race.Now==w.Now,"migration");
        var stressSeed=Enumerable.Range(1,100).MaxBy(s=>Audience(s,29,1).Where(c=>!c.Private).Sum(c=>c.Units));
        var switcher=new World{Seed=stressSeed,Now=Month(28),Period=28,Firms=new(){new Firm{Name="A"},new Firm{Name="B"}}};
        var other=switcher.Firms[1];
        var heavy=new Spec(36,1280,32);
        foreach(var f in switcher.Firms)f.Models.Add(new Weights(heavy,1,92));
        var low=new Plan(1,0,heavy,1,0,1);
        Check(switcher.Publish(switcher.Me,low)&&switcher.Publish(other,low with{Price=3}),"two active competitors");
        switcher.Advance(Month(29));
        var original=switcher.Me.Products.Single().Accounts.ToHashSet();
        Console.WriteLine(switcher.Me.Products.Single().Bill);
        Check(switcher.Me.Products.Single().Bill.Refused>0&&switcher.Me.Products.Single().Bill.Volume<=MaxUnits(low),"peak overload");
        switcher.Publish(switcher.Me,low with{Price=30});
        switcher.Publish(other,low with{Price=1,Capacity=4});
        switcher.Advance(Month(30));
        Check(other.Products.First(x=>x.Key==low.Key).Accounts.Any(original.Contains),"real switch");
        foreach(bool mixed in new[]{false,true})foreach(int rate in new[]{4,7,10}){
            w=World.Start(months:36);me=w.Me;
            me.AutoSales=mixed;
            for(int month=0;month<37&&!w.Over;month++){
                // The diversified business now competes on all of the same markets as its rivals.
                if(mixed){
                    w.PlanService(me);
                    w.GrowBot(me);
                    if(me.Models.Count>0&&me.App==null)w.Subscribe(me,new(0,14,1000));
                }
                if(mixed)foreach(var o in w.Market.ToArray()){
                    foreach(var spec in new[]{new Spec(24,1024,40),new Spec(12,768,40),Presets[1],Presets[0]}){
                        var proposal=new Proposal(o.Id,spec,0,14500);
                        if(w.Submit(me,proposal)||w.Submit(me,proposal with{Node=1}))break;
                    }
                }
                if(month is >=23 and <=25)w.Develop(me,new(36,1280,40),month-23,0);
                for(int i=0;i<3;i++){
                    if(!me.Models.Any(x=>x.Field==i))w.Develop(me,new(24,1024,40),i,i%2);
                    var m=me.Models.Where(x=>x.Field==i).OrderByDescending(x=>x.AtMonth(month)).FirstOrDefault();
                    if(m==null)continue;
                    for(int j=0;j<3;j++)if(!mixed||!me.Products.Any(p=>p.Key==i*3+j&&(p.Draft??p.Live).Model==m.Spec))w.Publish(me,new(i,j,m.Spec,rate*Step[j],0,2));
                }
                w.Advance(Month(month+1));
                var ids=w.Firms.Where(f=>!f.Closed).SelectMany(f=>f.Products).SelectMany(x=>x.Accounts).ToArray();
                Check(ids.Distinct().Count()==ids.Length,"exclusive buyers");
            }
            Check(w.Firms[1].ProductSales>0&&w.Firms[1].Reports.Select(x=>x.Key).Distinct().Count()>1,"autonomous rivals");
            Check(me.ProductSales==me.Reports.Sum(x=>x.Sales),"revenue");
            Check(me.Cash==300000+me.Ledger.Sum(x=>x.Sum),"balanced");
            Console.WriteLine($"{mixed} {rate} victory={w.Victory} peak={me.BestAudience} sales={me.ProductSales} cash={me.Cash} quarter={w.Quarter(me)} rivalQ={w.Quarter(w.Firms[1])} total={me.Revenue} rival={w.Firms[1].Revenue}");
            if(rate==7)Check(w.Victory&&(mixed?w.SalesLead:w.ProductLead),"two paths");
        }
    }
}
