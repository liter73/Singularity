using static Singularity.Race.Calendar;
namespace Singularity.Race;

public sealed partial class World {
    // Variation comes from risk tolerance, measured results and public competition.
    // The policy has no branch keyed to a company's identity.
    int Buffer(Firm f)=>3+new Random(unchecked(Seed*173+f.Joined*41+Firms.IndexOf(f))).Next(3);
    public void PlanService(Firm f){
        if(!Trading(f))return;
        int buffer=Buffer(f);
        foreach(var c in f.Clients.Where(x=>x.Bill!=null&&x.End()>Period&&!x.Leaving())){
            double best=double.NegativeInfinity;
            ServiceBid plan=c.Plan;
            foreach(var m in f.Models.Where(x=>x.Field==c.Order.Field))
            foreach(bool review in new[]{false,true}){
                var p=c.Plan with{Model=f.Models.IndexOf(m),Review=review};
                var bill=ServiceEstimate(f,c.Order,p,Period+1,c.Order.Volume,c.Bill.Credit>0?-1.5:-.6);
                double net=bill.Net-(bill.Credit>0&&c.Bill.Credit>0?p.Fee:0);
                if(net>best){best=net;plan=p;}
            }
            if(c.Plan!=plan&&ChangeService(f,c,plan.Model,plan.Review))Record(f,c.Order.Client+" · пересмотр обработки по итогам месяца");
        }
        var o=Contract();
        if(o==null||f.Clients.Count(c=>c.End()>Period&&!c.Leaving())>=2)return;
        var recent=RecentAwards(o.Field);
        double ratio=PriceRatio(recent);
        int losses=recent.Count(a=>a.Scores[0].Company!=f.Name&&a.Scores.Any(x=>x.Company==f.Name));
        double value=0;ServiceBid bid=null;
        foreach(var m in f.Models.Where(x=>x.Field==o.Field))
        foreach(bool review in new[]{false,true}){
            double q=Accuracy(m,Period+1,review);
            int room=o.Budget-(int)Math.Ceiling((100-q)*o.ErrorPrice);
            int ask=(int)(room-o.Budget*Math.Clamp(1-ratio+.025*losses+.015*(5-buffer),.035,.42))/250*250;
            var proposal=new ServiceBid(o.Id,f.Models.IndexOf(m),ask,review);
            if(ServiceBlock(f,proposal)!="")continue;
            var ordinary=ServiceEstimate(f,o,proposal,Period+1,o.Volume);
            var stress=ServiceEstimate(f,o,proposal,Period+o.Months,o.Volume*13/10,-1.6);
            double contribution=ordinary.Net+f.Onboarding()-(double)f.Onboarding()/o.Months;
            double utility=contribution+(stress.Net-contribution)*(.13*buffer);
            if(f.Forecast(Period)<Math.Max(0,-ordinary.Net)||utility<=value)continue;
            value=utility;bid=proposal;
        }
        if(bid!=null&&bid!=f.Offer&&BidService(f,bid))
            Record(f,$"{o.Client} · предложение {bid.Fee} $/мес. По истории торгов ожидаем {value:F0} $ в месяц после затрат.");
    }
    // Compare offering incentives with leaving the very same business at list price.
    // Experience changes how much of a second and third invoice the planner relies on.
    public void PlanOutreach(Firm f){
        if(!Trading(f))return;
        int id=Firms.IndexOf(f),spare=f.Forecast(Period)-f.Commitments()*(Buffer(f)-2);
        int cap=spare>40000?4000:spare>15000?1500:500;
        Intro best=null;double gain=0;
        if(spare>0)foreach(var group in f.Products.Where(p=>!p.Retire).GroupBy(p=>p.Key/3)){
            var board=new Board(this,group.Key,f);
            var regular=board.Clear();
            foreach(var item in group){
                var old=f.Pilots.Where(x=>x.Offer.Key==item.Key&&x.Third>=0&&x.Effect.Clients>0).TakeLast(4).ToArray();
                double retained=(3d+old.Sum(x=>x.Third))/(6+old.Sum(x=>x.Effect.Clients));
                foreach(bool switchers in new[]{false,true})
                foreach(int discount in new[]{25,50,75}){
                    var offer=new Intro(item.Key,switchers,discount,cap);
                    var estimate=Difference(regular,board.Clear(id,offer),id,Period+1);
                    if(estimate.Extra<=0||estimate.Credit==0||estimate.Change< -spare)continue;
                    double value=estimate.Change+Math.Min(2,Months-Period-2)*retained*estimate.FullPriceChange;
                    if(value>gain){best=offer;gain=value;}
                }
            }
        }
        if(best!=f.NextIntro)ScheduleIntro(f,best);
    }
    void PlanSubscription(Firm f,int reserve){
        if(f.Models.Count==0)return;
        var contenders=Firms.Where(v=>!v.Closed&&v!=f&&v.LiveApp!=null).ToArray();
        double Potential(Weights m)=>m.AtMonth(Period)-3*contenders.Count(v=>v.Models[v.LiveApp.Model].Field==m.Field);
        var best=f.Models.MaxBy(Potential);
        if(f.App==null){
            if(f.Cash>reserve+10000&&best.AtMonth(Period)>74)Subscribe(f,new(f.Models.IndexOf(best),14,1000));
            return;
        }
        if(f.Previous is not {} u)return;
        var p=f.App;var current=f.Models[p.Model];
        if(u.Contribution<0&&Potential(best)>Potential(current)+1){
            Subscribe(f,new(f.Models.IndexOf(best),12,1000));
            Record(f,"Убыточное приложение · переходим на "+Areas[best.Field]);return;
        }
        int delta=u.Lost>u.New?-1:u.New>u.Lost+60?1:0;
        var upgrade=f.Models.Where(m=>m.Field==current.Field).MaxBy(m=>m.AtMonth(Period));
        Subscribe(f,p with{Model=f.Models.IndexOf(upgrade),Price=Math.Clamp(p.Price+delta,8,21),
            Ads=f.Cash<reserve?0:u.Customers<300||u.Lost>u.New?1000:0});
    }
    void InvestInRegion(Firm f,int reserve){
        if(Period+16>=Months||f.Sites.Any(s=>!s.Ready()||s.Bill?.Sales<=s.Bill?.Cost*2||s.Stages>0))return;
        // A second location must justify its cost even after ongoing overhead and a safety margin.
        int model=Now>=Hardware.Catalog[3].Release?3:0;
        double best=0;int selected=-1,capital=0;
        for(int i=0;i<Zones.Length;i++){
            if(f.Sites.Any(s=>s.Region==i))continue;
            var z=Zones[i];int cost=z.BuildCost+Hardware.Price(model,Now);
            int months=Months-Period-z.Months-1;
            int entrants=Firms.Count(c=>!c.Closed&&c.Sites.Any(s=>s.Region==i&&!s.Ready()));
            int wh=Site.Hours(model);
            int share=Math.Min(wh,Math.Max(0,Buyers(i,150)-Booked(i))/(entrants+1));
            double monthly=share*1.50-650-cost/600d-z.Rate(Period)*z.Pue*Hardware.Catalog[model].KW*7.2;
            double surplus=monthly*months-cost*(1+.07*f.Sites.Count);
            if(surplus>best){selected=i;best=surplus;capital=cost;}
        }
        if(selected<0)return;
        if(f.Cash<reserve+capital&&f.Cash>reserve&&f.MonthlySales()>15000)Finance(f,true,0);
        if(f.Cash>reserve+capital&&Construct(f,selected))
            Record(f,$"Ожидаемый запас после окупаемости {best:F0} $ · {Zones[selected].Name}");
    }
}
