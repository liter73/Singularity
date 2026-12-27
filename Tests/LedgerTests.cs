using Singularity;
// What a model has cost and brought, how good a release was and what would make it better.
static partial class CampaignTests {
    static void Books(){
        // A model pays for the power, the people and the raters it has really taken.
        var w=Alone();var s=w.Me;s.Cash=90_000_000;s.Helper=false;w.Rent(s,20);var d=Design.Basic().With(Knobs.Raters,0);
        Expect(w.Start(s,d,"Север"),"a training "+w.TrainBlock(s,d));var p=s.Project;double work=p.Stages.Sum(t=>t.Work),hands=p.Stages.Sum(t=>t.Labour),rights=p.Book.Spent[Book.Rights],unit=w.UnitCost(s);
        Expect(Math.Abs(rights-w.Needs(s,d,w.Guess(s)).Money)<1,$"rights are paid at once {rights}");Pass(w,2);Expect(p.Book.Spent[Book.People]>0,"people cost money from the first month");int months=2;
        while(s.Project!=null){Pass(w);months++;}var m=s.Models[^1];Expect(m.Book.Took==months,$"months of the work {m.Book.Took} of {months}");
        Expect(Near(m.Book.Spent[Book.Power],work*unit,.4)&&m.Book.Spent[Book.Power]>0,$"power of the training {m.Book.Spent[Book.Power]:F0} and about {work*unit:F0}");
        Expect(Near(m.Book.Spent[Book.People],hands*People.Wage(w.Month),.25),$"people of the training {m.Book.Spent[Book.People]:F0} and about {hands*People.Wage(w.Month):F0}");
        // Rented power costs its rent. Own servers cost their electricity, their price and their building, spread over the years.
        var rent=Alone();rent.Me.Sites[0].Racks.Clear();rent.Rent(rent.Me,10);Expect(Near(rent.UnitCost(rent.Me),rent.RentPrice(),.01),"a studio in the cloud pays the rent");
        var (big,own)=Rich(Dates.At(2025,1));own.Sites[^1].Racks=[..own.Sites[^1].Racks.Select(b=>b with{Paid=Power.Price(b.Machine,big.Month)*b.Count})];own.Sites[^1].MW=own.Sites[^1].Draw();Expect(big.UnitCost(own)>.3*big.Fair()&&big.UnitCost(own)<1.1*big.Fair(),$"own servers {big.UnitCost(own):F0} against {big.Fair():F0}");
        // Every dollar of the clients is in the books of some model.
        m.Price=w.Prices(s,m,World.Usual(s,0));Expect(w.Launch(s,m,200_000,0)&&m.Book.Spent[Book.Ads]==200_000&&m.Book.Income.Count==0,"advertising is a part of the price of a model");
        var second=Sell(w,s,Design.Basic(20),"Мини");long before=s.Pages.Sum(x=>x.Income);Pass(w,9);
        double sold=s.Models.Sum(x=>x.Book.Income.Sum());long paid=s.Pages.Sum(x=>x.Income)-before;Expect(Near(sold,paid,.01)&&paid>0,$"books of the models {sold:F0} and of the studio {paid}");
        Expect(m.Book.Income.Count==9&&m.Book.Costs.Count==9&&m.Book.Clients.Count==9&&m.Book.Costs.All(v=>v>=0)&&m.Book.Costs.Sum()>0,"every month is written down");
        w.Withdraw(s,second,true);Pass(w,3);Expect(second.Book.Income.Count==9&&m.Book.Income.Count==12,"a model off the shelf has no more months");
        // The month when a model has returned what was spent on it.
        var b=new Book{Spent=[70,20,10,0],Income=[60,60,60],Costs=[10,10,10]};Expect(b.Made==100&&b.Profit==50&&b.Back==2,$"paid back in the second month {b.Back}");
        Expect(new Book{Spent=[1000,0,0,0],Income=[60],Costs=[10]}.Back==0&&new Book{Spent=[100,0,0,0],Income=[10,10],Costs=[20,20]}.Back==0,"not yet, and never");
    }
    // A strong release brings a crowd in its first month. The rules rent power for it at once, as long as the crowd pays more than the rent.
    static void Crowds(){
        (World,Studio,Model) Day(bool cloud){
            var w=World.Create(4);while(w.Month<Dates.At(2024,6)){Bot.Play(w,w.Me);w.Step();}
            var s=w.Me;var top=w.Studios.SelectMany(x=>x.Models).Where(m=>m.Live&&m.Tier==Tier.Flagship&&m.Home==0).MaxBy(World.Mark);foreach(var x in s.Models)x.Off=true;s.Project=s.Side=null;s.Line.Clear();
            var m=top.Copy();m.Name=m.Family="Проба";m.Owner=null;m.Out=-1;m.Off=false;m.Kind=Origin.New;m.Scores=m.Scores.Select(v=>v>0?v+60:0).ToArray();s.Models.Add(m);
            foreach(var x in s.Sites)x.Racks=[..x.Racks.Select(b=>b with{Count=Math.Max(1,b.Count/8)})];s.Leases.Clear();w.Rent(s,0);s.Cash=60_000_000;s.Policy.Cloud=cloud;s.Policy.Long=false;
            m.Price=w.Prices(s,m,World.Usual(s,0));Expect(w.Launch(s,m),"a release "+w.LaunchBlock(s,m,0,0));return (w,s,m);
        }
        var (w,s,m)=Day(true);var served=new List<double>();
        for(int i=0;i<World.Check;i++){
            w.Step();served.Add(s.Offers.Sum(o=>w.LoadOf(s,o))/s.Busy);if(i>0)continue;
            long paid=-s.Pages[^1].Sums[(int)Costs.Rent];double due=(s.Busy-s.OwnPF())*w.RentPrice();
            Expect(s.Rented>s.OwnPF()&&paid>.7*due&&paid<1.5*due&&paid<s.Pages[^1].Income,$"rented for the crowd of the first month {s.Rented:F0} beside {s.OwnPF():F0} of its own, paid {Dates.Short(paid)} against {Dates.Short(due)}");
        }
        Expect(served[0]>.6&&served[1]>.85&&served[2]>.95&&m.Came[1]>.7*m.Hoped[1],$"nobody waits: {string.Join(" ",served.Select(v=>v.ToString("F2")))}, {m.Came[1]/m.Hoped[1]:P0} of the forecast");
        // Versions made from a model work for it: their buyers came for what it can do.
        var (z,u,first)=Day(true);z.Step();var tuned=first.Copy();tuned.Name="Проба Код";tuned.Kind=Origin.Tuned;tuned.Parent="Проба";tuned.Trade=Skills.Code;tuned.Out=-1;tuned.Scores=tuned.Scores.Select((v,i)=>i==Skills.Code?v+60:v).ToArray();u.Models.Add(tuned);
        Expect(z.Launch(u,tuned),"a version "+z.LaunchBlock(u,tuned,0,0));for(int i=1;i<World.Check;i++)z.Step();double both=u.Offers.Where(o=>u.Models[o.Model]==first||u.Models[o.Model]==tuned).Sum(o=>o.Income),alone=u.Offers.Where(o=>u.Models[o.Model]==first).Sum(o=>o.Income);
        Expect(Near(first.Came[1],both,.001)&&alone<both&&first.Verdict.Contains("Проба Код"),$"a model and its versions {Dates.Short(first.Came[1])} of {Dates.Short(both)}, alone {Dates.Short(alone)}: {first.Verdict}");
        var (x,own,_)=Day(false);x.Step();Expect(own.Rented==0&&own.Late==x.Month,"no cloud without permission: clients wait");
        // Clients who pay less than their servers cost get no servers.
        var (y,t,poor)=Day(true);y.Charge(t,poor,[1,0,0,0]);t.Policy.Spend=.1;for(int i=0;i<2;i++)y.Step();
        Expect(t.Offers.Sum(o=>o.Clients)>0&&t.Rented*y.RentPrice()<t.Purse*.07+t.Sales()*.41,$"nobody rents at a loss: {Dates.Short(t.Rented*y.RentPrice())} beside {Dates.Short(t.Sales())}");
    }
    // Whatever has earned nothing for a year leaves the shelf when there is something newer.
    static void Shelf(){
        var w=Person(6,2_500_000,0,84);var s=w.Me;var idle=s.Models.Where(m=>m.Live&&m.Book.Income.Count>=15&&m.Book.Income.TakeLast(15).Sum()<=0&&s.Models.Any(x=>x.Live&&x.Home==m.Home&&x.Out>m.Out)).ToArray();
        Expect(!s.Closed&&idle.Length==0&&s.Models.Any(m=>m.Off),$"still on sale: {string.Join(", ",idle.Select(m=>m.Name))}");
        // The money of a model comes and goes in steps that a person can follow.
        int steps=0;var falls=new List<string>();
        foreach(var m in s.Models.Where(m=>m.Out>=0))for(int t=1;t<m.Book.Income.Count;t++){
            double was=m.Book.Income[t-1],now=m.Book.Income[t];int at=m.Out+t;if(s.Pages.Find(q=>q.Month==at-1) is not {} page||was<.05*page.Income)continue;steps++;if(now<.5*was)falls.Add($"{m.Name} {Dates.Short(was)} > {Dates.Short(now)}");
        }
        Expect(steps>40&&falls.Count<=1,$"the money of a model does not vanish in a month, {falls.Count} of {steps}: {string.Join(", ",falls.Take(6))}");
        // Nobody signs a contract that pays less than its answers and its people cost.
        var deals=w.Studios.Where(x=>!x.Closed).SelectMany(x=>x.Offers.Where(o=>o.Way==Way.Deal&&o.Clients>0).Select(o=>(Who:x,Offer:o,Left:o.Clients*o.Price*(1-Market.Staff-World.Support)-w.LoadOf(x,o)*x.Unit))).ToArray();var lossy=deals.Where(d=>d.Left<0).ToArray();
        Expect(deals.Length>5&&lossy.Length==0,$"{lossy.Length} of {deals.Length} contracts lose money: {string.Join(", ",lossy.Take(4).Select(d=>$"{d.Who.Models[d.Offer.Model].Name} {Market.Niches[d.Offer.Niche].Name} {Dates.Short(d.Left)}"))}");
        var old=s.Models.FirstOrDefault(m=>m.Off)??s.Models[0];Expect(w.Notes.Any(n=>n.Text.Contains($"«{old.Name}» снята с продажи")&&n.Quiet),"the player is told quietly");
        Expect(w.Withdraw(s,old,false),"back on sale");Pass(w,4);Expect(old.Live,"what the player has put back stays");
    }
    // Buyers get used to a model: a newer one of the same studio takes them over month after month, and models that are about equal share them.
    static void Handover(){
        (World,Studio,Model) Day(){
            var (w,s)=Rich(Dates.At(2024,6));w.Studios.RemoveRange(1,w.Studios.Count-1);w.Commons.Clear();s.Helper=s.Policy.Sell=false;s.Trust=.6;s.Sites[^1].Racks.Add(new(Power.Newest(w.Month,2),200_000,w.Month,0));
            s.Skilled=400;var m=Sell(w,s,Engineer.ForNiche(w,s,Design.Basic(),6,8),"Старая");Pass(w,12);return (w,s,m);
        }
        Model Next(World w,Studio s,Model old,double more){
            var m=old.Copy();m.Name=m.Family="Новая";m.Made=w.Month;m.Out=-1;m.Scores=m.Scores.Select(v=>v>0?v+more:0).ToArray();s.Models.Add(m);m.Price=w.Prices(s,m,World.Usual(s,0));Expect(w.Launch(s,m),"a release "+w.LaunchBlock(s,m,0,0));return m;
        }
        double All(Studio s)=>s.Offers.Sum(o=>o.Clients);
        var (w,s,old)=Day();double all=All(s);var fresh=Next(w,s,old,60);var look=w.Outlook(s,w.OnSale(s)).ToLookup(l=>l.Pick.Model,l=>l.Third);
        Expect(look[old].Sum()>0&&look[fresh].Sum()>0,"the forecast sees both of them");double lost=0,fell=0;
        for(int i=1;i<=12;i++){
            Pass(w);var b=old.Book.Clients;lost=Math.Max(lost,1-b[^1]/b[^2]);fell=Math.Max(fell,1-All(s)/all);all=All(s);if(i>1&&i<7)Expect(fresh.Book.Clients[^1]>=fresh.Book.Clients[^2],"the new one grows month after month");
            if(i==World.Check)foreach(var m in new[]{old,fresh})Expect(Near(m.Book.Clients[^1],look[m].Sum(),.15),$"the forecast of «{m.Name}» {Dates.Short(look[m].Sum())} and {Dates.Short(m.Book.Clients[^1])}");
        }
        Expect(lost is >.02 and <.4&&fell<.03,$"nobody changes a habit overnight: {lost:P0} of the buyers of the old model leave in a month, {fell:P0} leave the studio");
        Expect(old.Book.Clients[^1]<.35*all&&old.Book.Clients[^1]>.05*all,$"a year later the new one leads: {Dates.Short(fresh.Book.Clients[^1])} beside {Dates.Short(old.Book.Clients[^1])}");
        // Two copies of one model share its buyers and bring nobody else.
        var (x,me,one)=Day();var two=Next(x,me,one,0);var (y,lone,_)=Day();Pass(x,12);Pass(y,12);double both=All(me),part=two.Book.Clients[^1]/both;
        Expect(part is >.3 and <.7&&Near(both,All(lone),.06),$"equal models share the buyers: {part:P0} of {Dates.Short(both)}, alone it had {Dates.Short(All(lone))}");
        // A model that is taken off the shelf or gets a mad price leaves its buyers to the other one.
        both=All(me);two.Auto=false;Expect(x.Charge(me,one,[900,900,0,0]),"a mad price");Pass(x,2);Expect(one.Book.Clients[^1]<.1*both&&All(me)>.9*both,$"a mad price: {Dates.Short(one.Book.Clients[^1])} stay of {Dates.Short(both)}, the studio keeps {Dates.Short(All(me))}");
        x.Withdraw(me,one,true);Pass(x);Expect(All(me)>.9*both&&Near(two.Book.Clients[^1],All(me),.01),"the other model has them all");
    }
    // One number and four reasons: strength, demand, money and what was hoped for.
    static void Judging(){
        World Field(double more){
            var w=World.Create(4);while(w.Month<Dates.At(2022,1)){Bot.Play(w,w.Me);w.Step();}
            var s=w.Me;var top=w.Studios.SelectMany(x=>x.Models).Where(m=>m.Live&&m.Tier==Tier.Flagship&&m.Home==0).MaxBy(World.Mark);
            foreach(var x in s.Models)x.Off=true;s.Project=s.Side=null;s.Line.Clear();s.Helper=false;
            var m=top.Copy();m.Name=m.Family="Проба";m.Owner=null;m.Out=-1;m.Off=false;m.Kind=Origin.New;m.Tier=Tier.Flagship;m.Scores=m.Scores.Select(v=>v>0?v+more:0).ToArray();m.Book=new(){Spent=[2_000_000,500_000,0,0]};s.Models.Add(m);
            m.Price=w.Prices(s,m,World.Usual(s,0));Expect(w.Launch(s,m),"a release "+w.LaunchBlock(s,m,0,0));return w;
        }
        var strong=Field(60);var weak=Field(-90);Model Mine(World w)=>w.Me.Models[^1];
        Expect(Mine(strong).Book.Place==1&&Mine(strong).Book.Edge is >30 and <=61&&Mine(weak).Book.Place>1&&Mine(weak).Book.Edge<0,$"the place on the day of the release {Mine(strong).Book.Place} {Mine(weak).Book.Place} {Mine(strong).Book.Edge:F0}");
        Expect(strong.Judge(strong.Me,Mine(strong)).Bars.Length==4&&strong.Judge(strong.Me,Mine(strong)).Early,"it is too early to say");
        foreach(var w in new[]{strong,weak})for(int i=0;i<World.Check;i++)w.Step();
        var a=strong.Judge(strong.Me,Mine(strong));var z=weak.Judge(weak.Me,Mine(weak));
        Expect(!a.Early&&a.Score>z.Score+20&&a.Bars.All(b=>b.Value is >=0 and <=100&&b.Why.EndsWith('.')),$"a strong release {a.Score} {a.Word}, a weak one {z.Score} {z.Word}: "+string.Join(", ",a.Bars.Select(b=>b.Value))+" and "+string.Join(", ",z.Bars.Select(b=>b.Value)));
        Expect(Mine(strong).Book.Part>Mine(weak).Book.Part,"a strong model has more of its buyers");
        Expect(strong.Notes.Any(n=>n.About==Topic.Release&&n.Text.StartsWith("Итог релиза «Проба»")&&n.Text.Contains(a.Word.ToLower())),"the result is told: "+strong.Notes.LastOrDefault(n=>n.Text.StartsWith("Итог"))?.Text);
        // The same for a whole generation and for the rivals.
        var gen=strong.Generations(strong.Me)[^1];Expect(gen.Models.Contains(Mine(strong))&&gen.Models.All(m=>m.Gen==gen.Gen&&m.Family==gen.Family)&&Near(gen.Income,gen.Models.Sum(m=>m.Book.Income.Sum()),.001),"a generation is the sum of its models");
        foreach(var x in strong.Studios.Skip(1).Where(x=>x.Made.Any(m=>m.Out>=0)))Expect(strong.Generations(x) is {Count:>0} l&&l.All(g=>g.Models.Count>0&&g.Made>0),"generations of "+x.Name);
    }
    // What a studio could do better, in dollars.
    static void Hints(){
        // A real field of rivals, and a flagship that is as good as the best of them everywhere but in talks.
        var w=World.Create(4);while(w.Month<Dates.At(2025,2)){Bot.Play(w,w.Me);w.Step();}
        var s=w.Me;foreach(var x in s.Models)x.Off=true;s.Project=s.Side=null;s.Line.Clear();s.Helper=false;
        var m=w.Studios.Skip(1).SelectMany(x=>x.Models).Where(x=>x.Live&&x.Kind==Origin.New&&x.Home==0).MaxBy(World.Mark).Copy();m.Name=m.Family="Проба";m.Gen=1;m.Out=-1;m.Tier=Tier.Flagship;m.Scores=m.Scores.Select((v,i)=>i==Skills.Talk?v-150:v).ToArray();s.Models.Add(m);
        m.Price=w.Prices(s,m,World.Usual(s,0));Expect(w.Launch(s,m),"a release");
        string was=w.Encode();var tips=w.Improve(s,m,99);Expect(w.Encode()==was,"advice changes nothing");
        Expect(tips.Count>2&&tips.All(t=>t.Gain>0&&t.What.Length>0&&t.How.EndsWith('.'))&&tips.Zip(tips.Skip(1)).All(p=>p.First.Gain>=p.Second.Gain)&&w.Improve(s,m,3).Count==3,"the most useful comes first");
        Expect(tips.First(t=>t.Skill>=0).Skill==Skills.Talk,"a weak side is found: "+string.Join("; ",tips.Select(t=>$"{t.What} {t.Gain:F0}")));
        Expect(tips.Any(t=>t.Place==Tier.Small||t.Place==Tier.Middle),"a generation of one model lacks the others");
        // The next large model takes a year and a half, so the empty places are still worth the work. Shortly before its release they are not.
        var next=Engineer.ForNiche(w,s,Design.Basic(),6,16);Expect(w.Start(s,next,"Проба"),"the next generation "+w.TrainBlock(s,next));Expect(w.Improve(s,m,99).Any(t=>t.Place!=null),$"{w.Road(s,s.Project).Sum():F0} months are long enough for a small model");
        foreach(var x in s.Project.Stages)x.Done=.97;Expect(!w.Improve(s,m,99).Any(t=>t.Place!=null),"a last month is not");s.Project=null;
        // A price that nobody pays is found at once.
        double[] fair=m.Price;Expect(!tips.Any(t=>t.Price),"the engineer keeps good prices");w.Charge(s,m,fair.Select(v=>v>0?(v<1?.9:v*5):0).ToArray());Expect(w.Improve(s,m,99).Any(t=>t.Price),"a mad price");w.Charge(s,m,fair,true);
        // Tools that the player has switched off.
        var kit=Enumerable.Range(0,Market.Niches.Length).SelectMany(i=>w.BestKit(i,Market.Keen,m)).Distinct().ToArray();Expect(kit.Length>0,"tools");foreach(var c in kit)w.Equip(m,c,false);Expect(w.Improve(s,m,99).Any(t=>t.Tool!=null),"tools that stand idle");
    }
    // The window of a release tells what the whole generation that is ready will bring.
    static void Premiere(){
        (World,Studio,Model,Model) Eve(){
            var (w,s)=Rich(Dates.At(2025,1));w.Studios.RemoveRange(1,w.Studios.Count-1);s.Helper=false;s.Trust=.6;s.Sites[^1].MW=s.Sites[^1].Draw();
            var big=Ready(Late(),"Север");big.Tier=Tier.Flagship;big.Kind=Origin.New;big.Gen=1;big.Family="Север";s.Models.Add(big);
            var small=Ready(Design.Basic(130),"Север Мини");small.Tier=Tier.Small;small.Kind=Origin.Student;small.Gen=1;small.Family="Север";s.Models.Add(small);
            foreach(var m in s.Models)m.Price=w.Prices(s,m,World.Usual(s,0));return (w,s,big,small);
        }
        var (w,s,big,small)=Eve();Expect(w.Crew(s,big).SequenceEqual([small])&&w.Crew(s,small).Length==0,"the small one comes out with its flagship");s.Ship=false;Expect(w.Crew(s,big).Length==0,"unless the player releases everything alone");s.Ship=true;
        string was=w.Encode();var quiet=w.Debut(s,big,0,Skills.Code);var loud=w.Debut(s,big,.5,Skills.Code);Expect(w.Encode()==was,"a forecast of a release changes nothing");
        Expect(loud.First>quiet.First&&quiet.Third>0&&quiet.Clients>0&&quiet.Power>0,$"advertising brings people sooner {Dates.Short(quiet.First)} {Dates.Short(loud.First)}");
        Expect(quiet.Profit<quiet.Third&&quiet.Profit>quiet.Third*.2,$"answers cost money {Dates.Short(quiet.Third)} {Dates.Short(quiet.Profit)}");
        Expect(quiet.Parts.Length==2&&quiet.Parts.All(v=>v>0)&&Near(quiet.Parts.Sum(),quiet.Third,.001),"what each of them brings "+string.Join(" ",quiet.Parts.Select(v=>Dates.Short(v))));
        s.Models.Remove(small);double lone=w.Debut(s,big,0,Skills.Code).Third;s.Models.Add(small);Expect(quiet.Third>lone,$"two models bring more than one {Dates.Short(lone)} {Dates.Short(quiet.Third)}");
        Expect(w.Launch(s,big)&&small.Out==w.Month&&Near(quiet.Third,big.Hoped[1]+small.Hoped[1],.2),$"the window promised {Dates.Short(quiet.Third)}, the books expect {Dates.Short(big.Hoped[1]+small.Hoped[1])}");
    }
    // The strongest model of the world makes a name for all models of its studio.
    static void Crown(){
        var (w,s)=Rich(Dates.At(2025,1));w.Studios.RemoveRange(1,w.Studios.Count-1);s.Helper=false;w.Commons.Clear();
        var big=Sell(w,s,Late(),"Север");big.Tier=Tier.Flagship;var small=Sell(w,s,Design.Basic(130),"Север Мини");small.Family="Север";small.Tier=Tier.Small;
        Expect(w.Halo(s)>.05,$"all records belong to it {w.Halo(s):F2}");double Best()=>Enumerable.Range(0,Market.Niches.Length).Max(i=>w.Worth(i,Market.Thrifty,small,.5,0,[]));double with=Best();small.Glow=0;Expect(with>0&&with>1.04*Best(),"and the small one is worth more with it");
        var rival=new Studio{Name="Соперник"};w.Studios.Add(rival);var better=big.Copy();better.Scores=big.Scores.Select(v=>v>0?v+40:0).ToArray();rival.Models.Add(better);better.Out=w.Month;w.Step();
        Expect(w.Halo(s)<.02&&w.Halo(rival)>.05,$"the crown goes to the stronger one {w.Halo(s):F2} {w.Halo(rival):F2}");w.Studios.Remove(rival);
        Expect(big.Book.Reign==0&&better.Book.Reign==1&&big.Book.Podium==1,$"months at the top {big.Book.Reign} {better.Book.Reign}");
    }
    // The next model is as large as the money allows, or as large as the player says.
    static void Aims(){
        var (w,s)=Rich(Dates.At(2025,1));s.Skilled=100;s.Policy.Aim=2.5;Expect(Math.Abs(w.Target(s)-250)<1e-6,"the player decides the size");
        s.Policy.Aim=0;double At(long cash,double bet){s.Cash=cash;s.Policy.Bet=bet;return w.Target(s);}
        double poor=At(1_000_000,.4),fair=At(60_000_000,.4),rich=At(3_000_000_000_000,.4);
        Expect(Math.Abs(poor-160)<1&&poor<fair&&fair<=rich&&rich<400,$"money decides the size, one step after another {poor:F0} {fair:F0} {rich:F0}");
        // Money alone does not train a model: its servers have to be there in time.
        var few=s.Sites[^1].Racks[0];s.Sites[^1].Racks[0]=few with{Count=few.Count*8};double vast=At(3_000_000_000_000,.4);s.Sites[^1].Racks[0]=few;Expect(vast>1.3*rich&&vast<=500+1e-6,$"with more servers the same money makes a larger one {vast:F0}");
        // A part of the sales goes into it.
        var sums=new long[Studio.Kinds];sums[(int)Costs.Clients]=8_000_000;s.Pages.Add(new(w.Month-1,s.Cash,sums));double low=At(1_000_000,.1),high=At(1_000_000,.6);Expect(low<high,$"a bolder studio builds a larger model {low:F0} {high:F0}");s.Pages.Clear();
        // The pool that people want follows the size.
        At(60_000_000,.4);double want=w.Wanted(s).Training;At(1_000_000,.4);Expect(w.Wanted(s).Training<want,"the pool follows the money");
        // Every year clients ask for more words.
        int early=Dates.At(2022,6),late=Dates.At(2028,1);Expect(Market.Usage(0,1,early)==Market.Usage(0,1)&&Market.Usage(0,1,late)>2.5*Market.Usage(0,1),"people get used to models");
        Expect(Market.Pay(0,1,Way.Api,2,10,late)>Market.Pay(0,1,Way.Api,2,10,early)&&Market.Pay(0,1,Way.Plan,2,10,late)==2,"words cost more, a subscription does not");
        // A studio with much money lays several foundations at once.
        var (v,m)=Rich(Dates.At(2026,1));v.Studios.RemoveRange(1,v.Studios.Count-1);m.Policy.On=true;m.Policy.Aim=0;m.Skilled=2_000;m.Cash=60_000_000_000;m.Sites.RemoveAll(x=>x.Kind==Plot.Own);int most=0;
        for(int i=0;i<4;i++){v.Step();most=Math.Max(most,m.Sites.Count(x=>x.Work is {Job:Job.Found}));}
        Expect(most is >1 and <=3,$"several buildings at once {most}");
    }
    // What a generation promises before its training begins, and what the books say afterwards.
    static void Foresight(){
        var (w,s)=Rich(Dates.At(2025,1));s.Skilled=400;s.Trust=.6;s.Sites[^1].Racks.Add(new(Power.Newest(w.Month,2),20_000,w.Month,0));
        var big=Engineer.ForNiche(w,s,Design.Basic(),6,8);string before=w.Encode();
        List<Follow> line=[new(Tier.Middle),new(Tier.Small),new(Tier.Flagship,Origin.Tuned,Skills.Code),new(Tier.Flagship,Origin.Update)];
        var all=w.Foresee(s,big,"Север",line);var lone=w.Foresee(s,big,"Север",[]);
        Expect(w.Encode()==before,"a forecast changes nothing");
        Expect(all.Berths.Select(b=>b.Name).SequenceEqual(["Север","Север Миди","Север Мини","Север Код","Север 1.5"]),"names of the line "+string.Join(", ",all.Berths.Select(b=>b.Name)));
        var b=all.Berths;Expect(b.All(x=>x.Cost>0&&double.IsFinite(x.Wait))&&b[0].Cost>b[1].Cost&&b[1].Cost>b[2].Cost,"the larger the dearer "+string.Join(" ",b.Select(x=>Dates.Short(x.Cost))));
        Expect(b.Skip(1).All(x=>x.Wait>=b[0].Wait-1e-9)&&b[4].Wait>=b[0].Wait+World.Ripe-1,"nobody comes out before the flagship "+string.Join(" ",b.Select(x=>x.Wait.ToString("F1"))));
        Expect(b.All(x=>x.Income>0&&x.Profit<x.Income&&x.Back>0),"everybody brings something "+string.Join(" ",b.Select(x=>Dates.Short(x.Income))));
        Expect(all.Income>lone.Income*1.03&&Math.Abs(all.Cost-b.Sum(x=>x.Cost))<1,$"a line-up reaches more buyers {Dates.Short(lone.Income)} {Dates.Short(all.Income)}");
        // The line-up of the engineer: only what can be made and what returns its price in a year.
        var ways=w.Options(s,big);var idea=w.Lineup(s,big,"Север");var best=w.Foresee(s,big,"Север",idea);
        Expect(w.Encode()==before&&idea.Count>1&&idea.Distinct().Count()==idea.Count&&idea.All(ways.Contains)&&idea.Any(f=>f.Kind==Origin.Student),"the engineer proposes a line-up of "+idea.Count);
        Expect(best.Cost-lone.Cost<=12*(best.Profit-lone.Profit)&&best.Berths.All(x=>x.Wait<=best.Berths[0].Wait+12),"it returns its price in a year");
        Expect(ways.Any(f=>f.Kind==Origin.Update)&&ways.Any(f=>f.Kind==Origin.Tuned)&&ways.Where(f=>f.Kind==Origin.Student).All(f=>w.Small(s,new Model{Design=big,Family="Север",Load=1,Minds=w.Minds(s,big,w.Guess(s)),Scores=w.Scores(s,big,w.Guess(s))},f.Tier)!=null),"all of it can be made");
        var young=World.Create(7);Expect(young.Options(young.Me,Design.Basic()).All(f=>f.Kind!=Origin.Student),"no pupils before the study of teaching");
        // Generations of ordinary campaigns against what was promised at their start.
        var marks=new List<(bool First,double Part)>();
        var came=Enumerable.Range(2,4).AsParallel().SelectMany(seed=>{
            var v=World.Create(seed);var m=v.Me;var seen=new List<(Project P,Preview Was,int At)>();var said=new List<(Project P,int At,double Left)>();
            while(!v.Over){Bot.Play(v,m);if(m.Project is {} p){if(seen.All(x=>x.P!=p))seen.Add((p,v.Foresee(m,p.Design,p.Family,p.Line),v.Month));said.Add((p,v.Month,v.Road(m,p).Sum()));}v.Step();}
            lock(marks)foreach(var x in said)if(m.Models.Find(y=>y.Name==x.P.Name) is {} y&&y.Made-x.At>=3)marks.Add((x.At==seen.Find(z=>z.P==x.P).At,x.Left/(y.Made-x.At)));
            return seen.Select(x=>(x.Was,x.At,Top:m.Models.Find(y=>y.Name==x.P.Name))).Where(x=>x.Top?.Book.Income.Count>=World.Check).Select(x=>(x.At,Wait:(x.Top.Made-x.At)/x.Was.Berths[0].Wait,Cost:x.Top.Book.Made/x.Was.Berths[0].Cost,Income:Whole(m,x.Top)/Math.Max(1,x.Was.Income))).ToArray();}).ToArray();
        // The forecast speaks about the shelf with the whole line-up on it, so the books are read a quarter after its last model has come out.
        static double Whole(Studio s,Model top){
            var kin=s.Models.Where(y=>y.Out>=0&&y.Family==top.Family&&y.Gen==top.Gen).ToArray();int last=kin.Where(y=>y.Out<=top.Out+12).Max(y=>y.Out)+World.Check-1;
            return kin.Sum(y=>last-y.Out is >=0 and var i&&i<y.Book.Income.Count?y.Book.Income[i]:0);
        }
        double Mid(Func<(int At,double Wait,double Cost,double Income),double> f,int from=0){var all=came.Where(x=>x.At>=from).Select(f).Order().ToArray();return all[all.Length/2];}
        int grown=Dates.At(2024,6);string said=$"{came.Length} generations: time {Mid(x=>x.Wait):F2}, cost {Mid(x=>x.Cost):F2}, income {Mid(x=>x.Income):F2} of the forecast, after 2024 time {Mid(x=>x.Wait,grown):F2}, cost {Mid(x=>x.Cost,grown):F2}";Console.WriteLine("Forecasts, "+said);
        Expect(came.Length>=20&&Mid(x=>x.Wait) is >.8 and <1.25&&Mid(x=>x.Cost) is >.7 and <1.4&&Mid(x=>x.Income) is >1 and <2.5,"forecasts of generations come true: "+said);
        Expect(Mid(x=>x.Wait,grown) is >.88 and <1.15&&Mid(x=>x.Cost,grown) is >.75 and <1.3,"a large studio counts on the servers and prices of the years to come: "+said);
        // The months left that the player reads every month count the servers that are still to come.
        double At_(IEnumerable<double> all,double part)=>all.Order().ElementAt((int)(part*(all.Count()-1)));var first=marks.Where(x=>x.First).Select(x=>x.Part).ToArray();var any=marks.Select(x=>x.Part).ToArray();
        string left=$"at the start {At_(first,.5):F2}, later {At_(any,.25):F2} {At_(any,.5):F2} {At_(any,.75):F2} of the real time";Console.WriteLine("Months left, "+left);
        Expect(At_(first,.5) is >.75 and <1.35&&At_(any,.25)>.75&&At_(any,.75)<1.35,"the months left are honest: "+left);
    }
}
