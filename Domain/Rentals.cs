using static Singularity.Race.Calendar;
namespace Singularity.Race;

public readonly record struct RatePoint(int Cents,int Hours,int Net);
public sealed partial class World {
    static int Energy(double kw,int used,int cap,double pue)=>
        (int)Math.Ceiling(720*pue*kw*(.25+.75*used/Math.Max(1d,cap)));
    static int PowerBill(int kwh,double rate)=>(int)Math.Ceiling(kwh*rate/100);

    // Price-taking scenario: current demand, own workload and competitors' posted
    // prices. Assume equal-price peers serve first. Never read a pending rival bid.
    public RatePoint[] RentCurve(Site site,int add=-1,int remove=-1,bool extend=false){
        var peers=Firms.Where(f=>!f.Closed).SelectMany(f=>f.Sites)
            .Where(s=>s!=site&&s.Region==site.Region&&s.Bill!=null).ToArray();
        int cap=0,invested=site.Invested;
        double kw=0;
        void Include(int model){cap+=Site.Hours(model);kw+=Hardware.Catalog[model].KW;}
        for(int i=0;i<site.Servers.Count;i++){
            var d=site.Servers[i];
            if(i==remove){invested-=d.Cost;continue;}
            if(i==site.Retiring&&(site.Replacement==null||site.Replacement.Due<=Month(Period+1))){
                invested-=d.Cost;
                if(site.Replacement!=null)Include(site.Replacement.Model);
            }else if(d.Due<=Month(Period+1))Include(d.Model);
        }
        if(add>=0){Include(add);invested+=Hardware.Price(add,Now);}
        if(extend)invested+=site.Extension()*3;
        int own=Math.Min(cap,site.Bill?.Own??0);
        int fixedCost=site.FixedCost()-site.Invested/600+invested/600+(extend?380:0);
        var curve=new RatePoint[60];
        for(int i=0;i<curve.Length;i++){
            int cents=(i+1)*5;
            int volume=Buyers(site.Region,cents);
            foreach(var peer in peers)if(peer.PublicBid<=cents)volume-=peer.Bill.Capacity-peer.Bill.Own;
            volume=Math.Clamp(volume,0,cap-own);
            int kwh=Energy(kw,own+volume,cap,site.Pue());
            int net=volume*cents/100-fixedCost-PowerBill(kwh,site.Zone().Rate(Period));
            curve[i]=new(cents,volume,net);
        }
        return curve;
    }
    public RatePoint FirstHall(int region,int model){
        var site=new Site{Region=region,Invested=Zones[region].BuildCost};
        return RentCurve(site,model).MaxBy(p=>p.Net);
    }
    void PlanFleet(Firm f,Site s,int reserve){
        if(!s.Ready()||s.Closing)return;
        var current=RentCurve(s).MaxBy(p=>p.Net);
        if(current.Hours>0)s.Bid=current.Cents;
        if(s.Retiring>=0||s.Servers.Any(d=>d.Due>Now)||s.Stages>0)return;
        if(s.Last is {} l&&s.Bill is {} b&&l.Capacity>0&&l.Sales+l.Own*3.06<l.Cost&&
            b.Sales+b.Own*3.06<b.Cost&&current.Net+b.Own*3.06<0){
            ExitSite(f,s);return;
        }
        if(s.Bill?.Kwh*s.Zone().Rate(Period)*.0016/s.Pue()*(Months-Period)>4500*s.Halls&&f.Cash>reserve+4500*s.Halls&&Cool(f,s))return;
        int selected=-1,replace=-1;
        bool expand=false;
        double best=0;
        for(int id=0;id<Hardware.Catalog.Length;id++){
            var unit=Hardware.Catalog[id];
            if(unit.Release>Now)continue;
            int price=Hardware.Price(id,Now);
            if(f.Cash<reserve+price)continue;
            // Evaluate a new unit, the extra hall it may require and replacements independently.
            for(int i=-1;i<s.Servers.Count;i++){
                var old=i<0?null:s.Servers[i];
                if(old!=null&&Site.Hours(id)<=Site.Hours(old.Model))continue;
                double power=s.Reserved()+unit.KW-(old==null?0:Hardware.Catalog[old.Model].KW);
                bool extra=power>s.Limit()||old==null&&s.Servers.Count>=s.Slots();
                if(extra&&(old!=null||s.Halls>=4||f.Cash<reserve+price+s.Extension()*3))continue;
                int lead=(Hardware.Lead(id,Now)+29)/30+(extra?2:0);
                double cost=price+(extra?3*s.Extension():0)-(old==null?0:s.Value(old,Now));
                var scenario=RentCurve(s,id,i,extra).MaxBy(p=>p.Net);
                int horizon=Math.Min(Months-Period-lead,36);
                if(horizon<=0)continue;
                double surplus=(scenario.Net-current.Net)*horizon-cost*(1+.04*Buffer(f));
                if(surplus>best){best=surplus;selected=id;replace=i;expand=extra;}
            }
        }
        if(selected<0)return;
        if(expand){Expand(f,s);return;}
        bool accepted=replace<0?Equip(f,s,selected):Refit(f,s,replace,selected);
        if(accepted){
            s.Bid=RentCurve(s).MaxBy(p=>p.Net).Cents;
            if(s.Bid==5)s.Bid=180;
            Record(f,$"{s.Zone().Name} · {Hardware.Catalog[selected].Name}, оценка после возврата вложений {best:F0} $");
        }
    }
}
