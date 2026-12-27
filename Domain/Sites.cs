namespace Singularity;

// An office of the first days, a rented hall of somebody else's data center or a data center of one's own.
public enum Plot{Office,Hall,Own}
public enum Job{Found,Expand,Refit}
// Work on a site is paid month by month until it is done.
public record Works(Job Job,double MW,int Cooling,int Since,int Due,long Monthly);
public sealed class Site {
    public Plot Kind {get;set;}
    public string State {get;set;}
    public double MW {get;set;} // power that the servers may take
    public int Cooling {get;set;}
    public int Since {get;set;}
    public List<Batch> Racks {get;set;}=new();
    public List<Shipment> Coming {get;set;}=new();
    public Works Work {get;set;}
    [System.Text.Json.Serialization.JsonIgnore] public State Land=>States.Get(State);
    // Half of the halls stand still while new pipes are laid.
    [System.Text.Json.Serialization.JsonIgnore] public double Online=>Work?.Job==Job.Refit?.5:1;
    public double Draw()=>(Racks.Sum(b=>b.Count*Power.Machines[b.Machine].KW)+Coming.Sum(b=>b.Count*Power.Machines[b.Machine].KW))/1000;
    public double Free()=>Math.Max(0,MW-Draw());
    public double PF()=>Online*Racks.Sum(b=>b.Count*Power.Machines[b.Machine].PF);
    public double TB()=>Online*Racks.Sum(b=>b.Count*Power.Machines[b.Machine].TB);
    public double Pue()=>Power.Pue(Land,Cooling);
    // What the site takes from the grid, now or after the work.
    public double Claim()=>Kind==Plot.Own?MW+(Work is {Job:not Job.Refit} w?w.MW:0):0;
}
// The rules a studio gives to the people who run its sites. They follow them every month.
public sealed class Policy {
    public bool On {get;set;}=true;
    public double Spend {get;set;}=.5; // the part of free money that may be spent in a month
    public int Reserve {get;set;}=6; // months of expenses that stay untouched
    public double Aim {get;set;} // how much larger the next model will be, nothing when the money of the studio decides it
    public double Bet {get;set;}=.4; // the part of the sales that goes into the next large model
    public double Ahead {get;set;}=1; // power next to what clients and trainings ask for
    public int Renew {get;set;}=1; // old servers: never, two generations later, at once
    public bool Fill {get;set;}=true;
    public bool Expand {get;set;}=true;
    public bool Found {get;set;}=true;
    public bool Refit {get;set;}=true;
    public bool Cloud {get;set;}=true; // rent by the month
    public bool Long {get;set;}=true; // contracts when they are cheaper than the rent
    public bool Sell {get;set;}=true; // spare power goes to strangers
    public int Taste {get;set;} // where to build: balance, cheap electricity, quick connection
    public List<string> Avoid {get;set;}=new(); // states where nothing may be built
}
public sealed partial class Studio {
    public List<Site> Sites {get;set;}=new();
    public Policy Policy {get;set;}=new();
    public List<Note> Done {get;set;}=new(); // what the rules have done lately
}
public sealed partial class World {
    public const double HallMost=2,OwnLeast=5;
    public const double HallFee=130; // dollars for a kilowatt a month, electricity apart
    public static readonly string[] Plots={"Офис","Арендованный зал","Датацентр"};
    // One megawatt of a new building with air cooling: about seven and a half millions in 2019, eleven in 2026.
    public static double Cost(int month)=>7_500_000*(1+.065*Math.Min(month,96)/12);
    public long BuildCost(State t,double mw,int cooling)=>(long)(mw*(Cost(Month)*t.Build+Power.Standards[cooling].Extra));
    public int BuildMonths(State t,double mw,Job job)=>job switch{
        Job.Refit=>3+(int)Math.Round(Math.Min(5,mw/120)),
        Job.Expand=>5+(int)Math.Round(States.Wait(t,Month)*.5+Math.Min(4,mw/200)),
        _=>8+(int)Math.Round(States.Wait(t,Month)*.8+Math.Min(4,mw/200))};
    // Megawatts that the grid of a state still has for new buildings.
    public double Vacant(State t)=>Math.Max(0,States.Grid(t,Month)-Studios.Where(s=>!s.Closed).Sum(s=>s.Sites.Where(x=>x.State==t.Code).Sum(x=>x.Claim())));
    // Dollars for a kilowatt of servers a month: the bill counts everything the site takes from the grid.
    public static double Current(State t,int cooling)=>Power.Pue(t,cooling)*Power.Hours*t.Tariff/100;
    public static double Bill(Site x)=>x.Racks.Sum(b=>b.Count*Power.Machines[b.Machine].KW)*x.Online*Current(x.Land,x.Cooling);
    public static double Fee(Site x)=>x.Kind==Plot.Hall?x.MW*1000*HallFee:0;
    long PowerBill(Studio s)=>(long)s.Sites.Sum(Bill);
    long HallBill(Studio s)=>(long)s.Sites.Sum(Fee);
    long WorkBill(Studio s)=>s.Sites.Sum(x=>x.Work?.Monthly??0);
    Site Start(State t)=>new(){Kind=Plot.Office,State=t.Code,MW=.03,Since=Month,Racks=[new(0,1,0,149_000)]};

    public string FoundBlock(Studio s,State t,Plot kind,double mw,int cooling){
        if(!Trading(s))return "Партия завершена";
        if(cooling<0||cooling>=Power.Standards.Length||Power.Standards[cooling].From>Month)return "Такое охлаждение ещё не делают";
        if(kind==Plot.Hall)return s.Sites.Any(x=>x.State==t.Code&&x.Kind==Plot.Hall)?"Зал в этом штате уже есть":!(mw>0)||mw>HallMost?$"Залы сдают до {HallMost:0} МВт":cooling>1?"В залах нет такого охлаждения":"";
        if(kind!=Plot.Own)return "Выберите площадку";
        if(s.Sites.Any(x=>x.State==t.Code&&x.Kind==Plot.Own))return "В этом штате уже есть датацентр, его можно расширить";
        if(!(mw>=OwnLeast))return $"Датацентр строят от {OwnLeast:0} МВт";
        if(mw>Vacant(t)+1e-6)return $"Сеть штата даст не больше {Dates.Short(Vacant(t))} МВт";
        return BuildCost(t,mw,cooling)/BuildMonths(t,mw,Job.Found)>s.Cash?"Не хватает денег на первый месяц стройки":"";
    }
    public bool Found(Studio s,State t,Plot kind,double mw,int cooling){
        if(FoundBlock(s,t,kind,mw,cooling)!="")return false;
        int months=kind==Plot.Hall?2:BuildMonths(t,mw,Job.Found);
        s.Sites.Add(new(){Kind=kind,State=t.Code,Cooling=cooling,Since=Month,Work=new(Job.Found,mw,cooling,Month,Month+months,kind==Plot.Hall?0:BuildCost(t,mw,cooling)/months)});return true;
    }
    public string ExpandBlock(Studio s,Site x,double mw)=>!Trading(s)?"Партия завершена":x.Kind==Plot.Office?"Офис не расширить":x.Work!=null?"Дождитесь конца работ":!(mw>0)?"Выберите мощность":
        x.Kind==Plot.Hall?(x.MW+mw>HallMost+1e-6?$"Залы сдают до {HallMost:0} МВт":""):mw>Vacant(x.Land)+1e-6?$"Сеть штата даст не больше {Dates.Short(Vacant(x.Land))} МВт":
        BuildCost(x.Land,mw,x.Cooling)/BuildMonths(x.Land,mw,Job.Expand)>s.Cash?"Не хватает денег на первый месяц стройки":"";
    public bool Expand(Studio s,Site x,double mw){
        if(ExpandBlock(s,x,mw)!="")return false;
        int months=x.Kind==Plot.Hall?1:BuildMonths(x.Land,mw,Job.Expand);
        x.Work=new(Job.Expand,mw,x.Cooling,Month,Month+months,x.Kind==Plot.Hall?0:BuildCost(x.Land,mw,x.Cooling)/months);return true;
    }
    // New pipes are dearer than the same pipes in a new building.
    public long RefitCost(Site x,int cooling)=>(long)(x.MW*(Power.Standards[cooling].Refit-.5*Power.Standards[x.Cooling].Refit));
    public string RefitBlock(Studio s,Site x,int cooling)=>!Trading(s)?"Партия завершена":x.Kind!=Plot.Own?"Переоборудовать можно только свой датацентр":x.Work!=null?"Дождитесь конца работ":cooling<=x.Cooling||cooling>=Power.Standards.Length?"Здесь уже такое охлаждение":
        Power.Standards[cooling].From>Month?"Такое охлаждение ещё не делают":RefitCost(x,cooling)/BuildMonths(x.Land,x.MW,Job.Refit)>s.Cash?"Не хватает денег на первый месяц работ":"";
    public bool Refit(Studio s,Site x,int cooling){
        if(RefitBlock(s,x,cooling)!="")return false;
        int months=BuildMonths(x.Land,x.MW,Job.Refit);x.Work=new(Job.Refit,0,cooling,Month,Month+months,RefitCost(x,cooling)/months);return true;
    }
    // The money already spent is lost.
    public bool Abandon(Studio s,Site x){
        if(!Trading(s)||x.Work==null)return false;
        x.Work=null;if(x.MW<=0)s.Sites.Remove(x);return true;
    }
    // Buildings sell badly, servers at the price of old ones.
    public long Worth(Site x)=>(x.Kind==Plot.Own?(long)(x.MW*Cost(Month)*x.Land.Build*.35):0)+x.Racks.Sum(b=>Resale(b));
    public bool Leave(Studio s,Site x){
        if(!Trading(s)||!s.Sites.Contains(x)||x.Work!=null||s.Sites.Count==1||s.PF()-x.PF()<=0)return false;
        Pay(s,Worth(x),Costs.Places);s.Sites.Remove(x);return true;
    }

    // Servers for the free power of a site. People choose how much money, the newest fitting server is taken.
    public int Best(Site x)=>Power.Newest(Month,x.Cooling);
    public int Fits(Studio s,Site x,double money)=>(int)Math.Max(0,Math.Min(Allowed(s,Best(x)),Math.Min(x.Free()*1000/Power.Machines[Best(x)].KW+1e-6,money/Price(Best(x)))));
    public string FillBlock(Studio s,Site x,int count)=>!Trading(s)?"Партия завершена":x.MW<=0?"Площадка ещё строится":count<1?"Выберите количество":x.Free()*1000+1e-6<count*Power.Machines[Best(x)].KW?"Не хватает электричества на площадке":
        count>Allowed(s,Best(x))?"Заводы продадут вам в этом месяце меньше":s.Cash<Price(Best(x))*count?"Не хватает денег":"";
    public bool Fill(Studio s,Site x,int count){
        if(FillBlock(s,x,count)!="")return false;
        int id=Best(x);long cost=Price(id)*count;Order(s,count*Power.Machines[id].PF);
        x.Coming.Add(new(id,count,Month+Power.Lead(count),cost));Pay(s,-cost,Costs.Machines);return true;
    }
    // Old servers leave, the newest take their electricity. The site is weaker until they arrive.
    public (int Out,int In,long Cost) SwapPlan(Studio s,Site x,int older,double money){
        int id=Best(x);var old=x.Racks.Where(b=>b.Machine<=id-older).OrderBy(b=>b.Machine).ToArray();if(old.Length==0||x.MW<=0)return default;
        var m=Power.Machines[id];double kw=x.Free()*1000;int gone=0;long back=0;int most=Allowed(s,id);
        foreach(var b in old)for(int k=0;k<b.Count;k++){
            // A few at a time: as many old ones as the new ones need.
            int now=(int)Math.Min(most,kw/m.KW+1e-6);if(now>=1&&(now>=most||(now+1)*(double)Price(id)-back>money))break;
            kw+=Power.Machines[b.Machine].KW;gone++;back+=Resale(b with{Count=1});
            if(gone>20_000)break;
        }
        int count=(int)Math.Min(Math.Min(most,kw/m.KW+1e-6),(money+back)/Price(id));
        return count<1?default:(gone,count,count*Price(id)-back);
    }
    public bool Swap(Studio s,Site x,int older,double money){
        var (gone,count,cost)=SwapPlan(s,x,older,money);if(!Trading(s)||count<1||cost>s.Cash)return false;
        int id=Best(x);
        foreach(var b in x.Racks.Where(b=>b.Machine<=id-older).OrderBy(b=>b.Machine).ToArray()){
            int part=Math.Min(gone,b.Count);if(part<1)break;
            gone-=part;x.Racks.Remove(b);if(part<b.Count)x.Racks.Add(b with{Count=b.Count-part,Paid=b.Paid/b.Count*(b.Count-part)});
        }
        Order(s,count*Power.Machines[id].PF);x.Coming.Add(new(id,count,Month+Power.Lead(count),count*Price(id)));Pay(s,-cost,Costs.Machines);return true;
    }

    void RunPower(Studio s){
        foreach(var x in s.Sites){
            foreach(var c in x.Coming.Where(c=>c.Due<=Month).ToArray()){
                x.Coming.Remove(c);int same=x.Racks.FindIndex(b=>b.Machine==c.Machine&&Month-b.Since<12);
                if(same<0)x.Racks.Add(new(c.Machine,c.Count,Month,c.Paid));else x.Racks[same]=x.Racks[same] with{Count=x.Racks[same].Count+c.Count,Paid=x.Racks[same].Paid+c.Paid};
                Tell(s,$"{x.Land.Name}: доставлены серверы, {c.Count} × {Power.Machines[c.Machine].Name}.",true,Topic.Servers);
            }
            if(x.Work is not {} w)continue;
            Pay(s,-w.Monthly,Costs.Places);
            if(w.Due>Month)continue;
            x.Work=null;
            if(w.Job==Job.Refit){x.Cooling=w.Cooling;Tell(s,$"{x.Land.Name}: датацентр переоборудован, теперь {Power.Standards[w.Cooling].Name.ToLower()}.",false,Topic.Servers);continue;}
            x.MW+=w.MW;Tell(s,$"{x.Land.Name}: {(w.Job==Job.Found?x.Kind==Plot.Hall?"зал готов":"датацентр построен":"площадка расширена")}, {Dates.Short(x.MW)} МВт.",x.Kind==Plot.Hall,Topic.Servers);
        }
        Pay(s,-PowerBill(s),Costs.Current);
        Pay(s,-HallBill(s)-(long)((s.Rented+(Lent(s)?s.Boost:0))*RentPrice())-LeaseBill(s),Costs.Rent);
        Balance(s);Pay(s,(long)Aside(s),Costs.Spare);
        s.Leases.RemoveAll(l=>l.Until<=Month);
    }
    // Contracts with the clouds, and what strangers pay for the power of the studio.
    static long LeaseBill(Studio s)=>s.Leases.Where(l=>!l.Out).Sum(l=>l.Monthly);
    public double Aside(Studio s)=>s.Leases.Where(l=>l.Out).Sum(l=>l.Monthly)+(s.Policy.Sell?Idle(s)*RentPrice()*Hourly:0);
    // Rented for a training, so it is paid for only while the model reads.
    static bool Lent(Studio s)=>s.Project?.Now?.Kind==Phase.Read;

    // PF a studio needs soon: for its clients and for the next model of the wanted size.
    public (double Clients,double Training) Wanted(Studio s){
        double size=Target(s);return (s.Busy*1.25,Math.Max(Asked(s),Hunger(s,Knobs.StepOf(size))));
    }
    // PF that the reading of an ordinary model of this size takes.
    double Hunger(Studio s,int step){
        var plan=Design.Basic(step).With(Knobs.Digits,s.Can(Knobs.Digits,2)?2:1);return Rules.Needs(plan,Bends).Work*s.Craft.Work/Rules.Reading(plan.Size);
    }
    // The size of the next large model: what the player has asked for, or what a part of the sales and of the purse can pay for.
    public double Target(Studio s){
        return Math.Min(Timely(),Tried(s)*(s.Policy.Aim>0?s.Policy.Aim:Affords(s)));
    }
    // The campaign ends one day: the largest model that still comes out early enough to be sold for some months.
    public double Timely(){int i=Largest(i=>Engineer.Road(Knobs.SizeOf(i))<=Left-Check);return i<0?0:Knobs.SizeOf(i);}
    // The end is too near for one more generation. A flagship that is a bit smaller than the last one still wins by what the studio has learned since then, a much smaller one does not.
    public bool Closing(Studio s)=>Timely()<.4*Tried(s);
    // Months that the engineer gives to the reading of the next large model, at the power of today. The first one is made in a hurry: until it comes out, there is nothing to sell.
    public double Haste(Studio s)=>s.Made.Any(m=>m.Kind==Origin.New)?1.35:1;
    public double Reads(Studio s,double size)=>Haste(s)*Rules.Reading(size)*Growth(s,size);
    // The same next to the largest model of the studio so far. Power of its own costs a studio about half of the rent.
    // Money alone does not train a model: a size that waits for servers which nobody can deliver in time comes out later than a smaller one and sells no better.
    const double Mine=.5;
    public double Affords(Studio s){
        double pf=(s.Policy.Bet*s.Sales()+s.Purse/18d)/(Fair()*Mine),now=Force(s);return Math.Clamp(Knobs.SizeOf(Math.Max(0,Largest(i=>Hunger(s,i)<=Math.Min(pf,.9*now*Growth(s,Knobs.SizeOf(i))))))/Tried(s),1.6,5);
    }
    // The power of the middle of the next reading beside the power of today: servers on their way and those that the rules will buy for the money of the next months.
    public double Growth(Studio s,double size)=>Grown(s,1+Rules.Reading(size)*.5);
    double Grown(Studio s,double months){
        double coming=s.Sites.Sum(x=>x.Coming.Sum(c=>c.Count*Power.Machines[c.Machine].PF));
        double sales=Hope(s);if(s.Policy.On&&s.Policy.Fill&&sales>0){
            // Servers of the later months are better, the factories make more of them, and the sales grow with the market by a fifteenth in a month.
            int best=Power.Newest(Month,1),mid=Month+(int)Math.Round(months*.5);double price=Price(best)/Power.Machines[best].PF*Math.Pow(Fair(mid)/Fair(),.75),made=Output()*Power.Output(mid)/Power.Output(Month);
            coming+=Math.Min(made*Power.Part*months,(Spendable(s)+sales*.4*months*Math.Pow(1.07,months*.5))/price);
        }
        return Math.Clamp(1+coming*.7/Math.Max(1,Force(s)),1,10);
    }
    // Where to build. Dollars a year for a megawatt: a tenth of the building and the electricity; waiting costs money too.
    public double Rate(State t,int cooling,int taste){
        double build=Cost(Month)*t.Build*.1,power=Current(t,cooling)*12_000,wait=States.Wait(t,Month)*90_000;
        return taste switch{1=>build*.5+power*2+wait*.5,2=>build*.5+power*.5+wait*3,_=>build+power+wait};
    }
    public State Advise(Studio s,double mw,int cooling)=>States.All.Where(t=>!s.Policy.Avoid.Contains(t.Code)&&Vacant(t)>=mw&&s.Sites.All(x=>x.State!=t.Code||x.Kind!=Plot.Own))
        .OrderBy(t=>Rate(t,cooling,s.Policy.Taste)*(s.Human?1:.8+.4*new Random(unchecked(Seed*31+s.Name.Sum(c=>c)*17+t.Code[0]*131+t.Code[1])).NextDouble())).FirstOrDefault();
    public long Running(Studio s)=>Payroll(s)+PowerBill(s)+HallBill(s)+WorkBill(s)+LeaseBill(s)+(long)(s.Rented*RentPrice());
    public double Spendable(Studio s)=>Math.Max(0,s.Cash-s.Policy.Reserve*(double)Math.Max(0,Running(s)-s.Sales()*.7)-Payroll(s))*s.Policy.Spend;

    // The same people serve the player and the rivals: they renew, fill, refit and build as the rules say.
    void Manage(Studio s){
        var o=s.Policy;if(!o.On||!Trading(s))return;
        double purse=Spendable(s);var (clients,training)=Wanted(s);double want=(clients+training)*1.1*o.Ahead;int newest=Power.Newest(Month);
        void Say(string text){s.Done.Add(new(Month,s.Name,text));if(s.Done.Count>24)s.Done.RemoveAt(0);}
        // New standards first: without them the newest servers do not work.
        int next=Power.Machines[newest].Cooling;bool busy=s.Sites.Any(x=>x.Work?.Job==Job.Refit);
        if(o.Refit&&!busy&&s.Sites.Where(x=>x.Kind==Plot.Own&&x.Cooling<next&&x.Work==null).MaxBy(x=>x.MW) is {} dry&&RefitCost(dry,next)<purse*2&&Refit(s,dry,next))
            Say($"{dry.Land.Name}: переоборудование, {Power.Standards[next].Name.ToLower()}");
        if(o.Renew>0)foreach(var x in s.Sites.Where(x=>x.MW>0&&x.Work?.Job!=Job.Refit)){
            long had=s.Cash;int older=o.Renew==1?2:1;if(purse<=0||Month-Power.Machines[Best(x)].From<3||!Swap(s,x,older,purse*.6))continue;
            purse-=Math.Max(0,had-s.Cash);Say($"{x.Land.Name}: старые серверы заменены на {Power.Machines[Best(x)].Name}");
        }
        double coming=s.Sites.Sum(x=>x.Coming.Sum(c=>c.Count*Power.Machines[c.Machine].PF)),own=s.OwnPF()+coming+s.LeasedPF()-s.Given();
        if(o.Fill)foreach(var x in s.Sites.Where(x=>x.MW>0).OrderByDescending(Best).ThenBy(x=>Current(x.Land,x.Cooling))){
            var m=Power.Machines[Best(x)];int count=Math.Min(Fits(s,x,purse),(int)Math.Ceiling(Math.Max(0,want-own)/m.PF));if(count<1)continue;
            long cost=Price(Best(x))*count;if(!Fill(s,x,count))continue;
            purse-=cost;own+=count*m.PF;Say($"{x.Land.Name}: заказано {count} × {m.Name}");
        }
        // Room for the servers of the coming years.
        var best=Power.Machines[newest];double each=best.KW/1000/best.PF,room=s.Sites.Sum(x=>x.Free()+(x.Work is {Job:not Job.Refit} w?w.MW:0)),lack=Math.Max(0,want*3-own)*each-room;
        if(lack>0&&s.Sites.Count(x=>x.Work is {Job:not Job.Refit})<(lack>=OwnLeast?3:1))Build(s,o,lack,purse,next,Say);
        // A building takes a year. Servers that are needed now go to rented halls.
        double soon=Math.Max(0,want-own)*each-s.Sites.Sum(x=>x.Free());
        if(soon>.1&&s.Sites.Any(x=>x.Kind==Plot.Own&&x.Work is {Job:not Job.Refit})&&s.Sites.All(x=>x.Kind!=Plot.Hall||x.Work==null))Shelter(s,o,soon,purse,next,Say);
        // The cloud covers what is missing today.
        if(o.Cloud){
            // Clients pay for their servers. A training gets no more than it can take, and less when the money runs out.
            double mine=s.OwnPF()+s.LeasedPF()-s.Given(),serve=Math.Max(0,s.Busy*1.2-mine),study=Math.Max(0,s.Busy*1.2+Useful(s,training)-mine)-serve;
            // A studio that does not build lives in the cloud and pays more for it.
            double most=Math.Max(0,Math.Max(s.Purse*.06+s.Sales()*.4,o.Found||o.Expand?0:purse*.5))/RentPrice(),part=Math.Clamp((Runway(s)-Tight)/(Calm-Tight),0,1);
            double need=Math.Min(serve+study*part,Pays(s)?Math.Max(serve,most):most);
            // What the clients will need for long goes into a contract when it is cheaper than the rent of the same months.
            if(o.Long&&Math.Min(serve,need)*.7 is var steady&&steady>.05*s.PF()&&Term() is >0 and var term){
                Rent(s,Math.Min(s.Rented,Math.Max(0,need-steady)));double pf=Math.Min(steady,Vacant(s));
                if(pf>0&&Sign(s,pf,term)){need-=pf;Say($"Договор с облаком: {Dates.Short(pf)} ПФ на {term} мес.");}
            }
            Rent(s,Math.Min(Math.Max(0,need),Vacant(s)+s.Rented));
        }
    }
    // Clients who pay more than their servers cost in the cloud are never sent away.
    bool Pays(Studio s)=>s.Wish>s.Busy*RentPrice()*1.05;
    // A crowd does not wait for the end of the month: the cloud adds servers at once.
    void Cover(Studio s){
        double have=s.PF()*s.Serve,more=Math.Min(s.Busy-have,Vacant(s));if(!s.Policy.On||!s.Policy.Cloud||more<=0||!Pays(s))return;
        double learn=s.PF()*s.Train;s.Rented+=more;Pay(s,-(long)(more*RentPrice()),Costs.Rent);s.Serve=(have+more)/s.PF();s.Train=learn/s.PF();
    }
    // The contract that saves most against the rent the analysts expect. Nothing when the rent is as good.
    int Term(){
        var ahead=Quotes(Bourse.Terms[^1]);int best=0;double most=.07;
        foreach(int t in Bourse.Terms){double rent=ahead.Take(t).Average(),save=1-Forward(t)/rent;if(save>most+.02*(t/12)){most=save;best=t;}}
        return best;
    }
    // PF that the work of the next month can take: the reading that goes on or is about to begin.
    double Useful(Studio s,double training){
        if(s.Project==null)return training*.25;
        bool ready=s.Project.Now is {Kind:Phase.Prepare}&&Ahead(s,s.Project)[0]<=1&&s.Project.Stages.Count>1;
        return Math.Max(Asked(s),ready&&s.Project.Stages[1] is var next?next.Work/next.Months:0);
    }
    void Shelter(Studio s,Policy o,double lack,double purse,int next,Action<string> say){
        // No more of a hall than the servers of the next months will fill.
        int id=Power.Newest(Month,1);double empty=s.Sites.Where(x=>x.Kind==Plot.Hall).Sum(x=>x.Free()+(x.Work?.MW??0));
        double soon=Math.Min(purse*4/Price(id),Math.Max(1,Output()*Power.Part/Power.Machines[id].PF)*8)*Power.Machines[id].KW/1000-empty;if(soon<.05)return;
        var hall=s.Sites.Where(x=>x.Kind==Plot.Hall&&x.Work==null&&x.MW<HallMost).MaxBy(x=>x.MW);double add=Math.Max(.05,Math.Round(Math.Min(lack,soon),2));
        if(hall!=null&&o.Expand){add=Math.Min(add,HallMost-hall.MW);if(Expand(s,hall,add))say($"{hall.Land.Name}: зал станет больше на {Dates.Short(add*1000)} кВт");return;}
        if(!o.Found)return;
        var spot=States.All.Where(t=>!o.Avoid.Contains(t.Code)&&s.Sites.All(x=>x.State!=t.Code||x.Kind!=Plot.Hall)).OrderBy(t=>Current(t,0)).FirstOrDefault();
        if(spot!=null&&Found(s,spot,Plot.Hall,Math.Min(HallMost,add),Math.Min(1,next)))say($"{spot.Name}: арендован зал на {Dates.Short(Math.Min(HallMost,add)*1000)} кВт");
    }
    void Build(Studio s,Policy o,double lack,double purse,int next,Action<string> say){
        int cooling=Array.FindLastIndex(Power.Standards,t=>t.From<=Month);
        // A building is paid for in months, so it may cost more than there is today.
        double most=purse*2.5/Cost(Month),mw=Math.Floor(Math.Min(lack,most));
        if(lack<OwnLeast*.6||mw<OwnLeast){Shelter(s,o,lack,purse,next,say);return;}
        var site=s.Sites.Where(x=>x.Kind==Plot.Own&&x.Work==null&&Vacant(x.Land)>=OwnLeast).OrderBy(x=>Rate(x.Land,x.Cooling,o.Taste)).FirstOrDefault();
        if(o.Expand&&site!=null){double add=Math.Min(mw,Vacant(site.Land));if(Expand(s,site,add)){say($"{site.Land.Name}: датацентр растёт на {Dates.Short(add)} МВт");return;}}
        if(!o.Found)return;
        var land=Advise(s,Math.Min(mw,60),cooling);if(land==null)return;double size=Math.Min(mw,Vacant(land));
        if(Found(s,land,Plot.Own,size,cooling))say($"{land.Name}: началась стройка датацентра на {Dates.Short(size)} МВт");
    }
}
