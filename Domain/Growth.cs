using static Singularity.Race.Calendar;
namespace Singularity.Race;

public record SiteLoad(int Capacity,int Own,int Rented,int Sales,int Cost,int Kwh);
public sealed partial class Site {
    public int Region {get;set;}
    public int Paid {get;set;}
    public bool Closing {get;set;}
    public int Salvage(int now)=>Servers.Sum(d=>Value(d,now));
    public bool Paused {get;set;}
    public int Invested {get;set;}
    public int PublicBid {get;set;}=180;
    public int Bid {get;set;}=180;
    public List<Delivery> Servers {get;set;}=new();
    public SiteLoad Bill {get;set;}
    public SiteLoad Last {get;set;}
    public Region Zone()=>World.Zones[Region];
    public bool Ready()=>Paid==Zone().Months+1;
    public int Draw()=>Zone().BuildCost/(Zone().Months+1);
    public double Reserved()=>Servers.Sum(d=>Hardware.Catalog[d.Model].KW);
    public static int Hours(int model)=>(int)(720*.8*Hardware.Catalog[model].Peak/125);
}
public record Tariff(int Model,int Price,int Ads);
public record AudienceBill(int Customers,int Lost,int New,int Sales,int Support,int Cloud,int Ads,int Hours){
    public int Contribution=>Sales-Support-Cloud-Ads;
}
public sealed partial class Firm {
    public List<Site> Sites {get;set;}=new();
    public Tariff App {get;set;}
    public Tariff LiveApp {get;set;}
    public List<int> Users {get;set;}=new();
    public AudienceBill Usage {get;set;}
    public AudienceBill Previous {get;set;}
    public int Commitments()=>12000+Payroll()+Overhead+DebtDue()+Sites.Sum(s=>(s.Bill?.Cost??0)+s.NextPayment())+(App?.Ads??0);
}
public sealed partial class World {
    public static readonly Region[] Zones=Region.Load();
    static readonly int TotalMarket=Zones.Sum(z=>z.Market);
    public int Demand(int region)=>Zones[region].BaseDemand*(100+Period*3)/100;
    public int MaxBid()=>260-Period;
    bool Trading(Firm f)=>Firms.Contains(f)&&!Over&&!f.Closed&&Period<Months-1;
    public bool Construct(Firm f,int region){
        if(!Trading(f)||region<0||region>=Zones.Length||f.Sites.Any(s=>s.Region==region))return false;
        var site=new Site{Region=region};
        if(f.Cash<site.Draw()||Period+site.Zone().Months+1>=Months)return false;
        f.Sites.Add(site);BuildStage(f,site);Record(f,"Стройка ЦОД · "+site.Zone().Name,true);return true;
    }
    void BuildStage(Firm f,Site s){
        if(s.Ready()){Modernize(f,s);return;}
        if(s.Paused)return;
        if(f.Cash<s.Draw()){s.Paused=true;Record(f,"Стройка приостановлена · "+s.Zone().Name);return;}
        Book(f,-s.Draw(),"Монтаж · "+s.Zone().Name,"capex");s.Invested+=s.Draw();s.Paid++;
        if(s.Ready())Record(f,"Площадка готова · "+s.Zone().Name,true);
    }
    public bool Equip(Firm f,Site site,int model){
        if(!Trading(f)||!f.Sites.Contains(site)||!site.Ready()||site.Closing||model<0||model>=Hardware.Catalog.Length)return false;
        var unit=Hardware.Catalog[model];int price=Hardware.Price(model,Now),due=Now+Hardware.Lead(model,Now)*Day;
        if(site.Servers.Count>=site.Slots()||unit.Release>Now||Math.Max(site.Reserved(),site.Planned())+unit.KW>site.Limit()||f.Cash<price||due>Month(Months-1))return false;
        Book(f,-price,"ЦОД · "+unit.Name,"capex");site.Invested+=price;
        site.Servers.Add(new(site.Servers.Select(d=>d.Slot+1).DefaultIfEmpty(0).Max(),model,price,due));return true;
    }
    public bool ExitSite(Firm f,Site s){
        if(!Trading(f)||!f.Sites.Contains(s)||s.Closing||s.Retiring>=0||s.Servers.Any(d=>d.Due>Now))return false;
        s.Closing=true;return true;
    }
    public bool Subscribe(Firm f,Tariff plan){
        if(!Trading(f))return false;
        if(plan!=null){
            if(plan.Price is <4 or >40||plan.Model<0||plan.Model>=f.Models.Count||plan.Ads is not(0 or 1000 or 4000))return false;
            if(f.App==null&&f.LiveApp==null){
                if(f.Cash<f.AppFee())return false;Book(f,-f.AppFee(),"Запуск приложения");
            }
        }
        f.App=plan;return true;
    }
    void SettleGrowth(Firm f){
        if(f.Usage is {} u){
            Book(f,u.Sales,"Подписка · частные клиенты");Book(f,-u.Support,"Поддержка и эквайринг");
            Book(f,-u.Cloud,"Обработка в облаке");Book(f,-u.Ads,"Продвижение");
            f.Revenue+=u.Sales;f.Previous=u;f.Usage=null;
        }else f.Previous=null;
        foreach(var s in f.Sites){
            s.Last=s.Bill;s.Bill=null;
            if(s.Last is {} l){
                Book(f,l.Sales,"Арендаторы · "+s.Zone().Name);Book(f,-l.Cost,"Питание и эксплуатация · "+s.Zone().Name);
                f.Revenue+=l.Sales;
            }
        }
        foreach(var s in f.Sites.Where(s=>s.Closing).ToArray()){
            Book(f,s.Salvage(Now),"Ликвидация ЦОД · "+s.Zone().Name,"capex");
            Record(f,"Закрытие ЦОД · "+s.Zone().Name,true);f.Sites.Remove(s);
        }
        foreach(var s in f.Sites)BuildStage(f,s);
    }
    // A cohort is ten seats. Stable needs, changing awareness and outside option.
    void OpenGrowth(){
        var firms=Firms.Where(f=>!f.Closed).ToArray();
        var owners=firms.SelectMany(f=>f.Users.Select(id=>(id,f))).ToDictionary(t=>t.id,t=>t.f);
        foreach(var f in firms){f.LiveApp=f.App;f.Users.Clear();}
        var apps=firms.Where(f=>f.LiveApp!=null).ToArray();
        for(int id=0;apps.Length>0&&id<360+Period*15;id++){
            var profile=new Random(unchecked(Seed*771+id*197));
            int field=id%3,region=Locality(id);
            double budget=8+profile.NextDouble()*19,best=0;
            owners.TryGetValue(id,out var previous);Firm winner=null;
            foreach(var f in apps){
                var p=f.LiveApp;var m=f.Models[p.Model];if(m.Field!=field)continue;
                var r=new Random(unchecked(Seed*971+id*661+Period*233+Firms.IndexOf(f)*137));
                if(r.NextDouble()>(previous==f?.94:.05+Math.Sqrt(p.Ads)*.004))continue;
                double value=budget+(m.AtMonth(Period)-85)*.65-p.Price+(previous==f?3:0)+
                    (f.Sites.Any(s=>s.Region==region&&s.Servers.Any(d=>d.Due<=Now))?2:0)+r.NextDouble()*4-2;
                if(value>best){winner=f;best=value;}
            }
            winner?.Users.Add(id);
        }
        var spare=new Dictionary<Site,int>();
        foreach(var f in firms){
            var sites=f.Sites.Where(s=>s.Ready()).OrderBy(s=>s.Bid).ToArray();
            foreach(var s in sites)spare[s]=s.Servers.Where(d=>d.Due<=Now).Sum(d=>Site.Hours(d.Model));
            int Local(int hours){
                foreach(var s in sites){int take=Math.Min(hours,spare[s]);hours-=take;spare[s]-=take;}
                return hours;
            }
            foreach(var product in f.Products.Where(p=>p.Bill?.Inference>0)){
                var bill=product.Bill;
                int hours=(int)Math.Ceiling(bill.Inference/3.06);
                product.Bill=bill with{Inference=(int)Math.Ceiling(bill.Inference*(double)Local(hours)/hours)};
            }
            AllocateServices(f,Local);
            if(f==Me&&f.Products.Count>0)Announce($"Продукты · {f.Products.Sum(x=>x.Accounts.Count)} клиентов, прибыль за месяц {Sum(f.Products.Sum(x=>x.Bill.Profit))}");
            if(f.LiveApp is {} p){
                int seats=f.Users.Count*10,retained=f.Users.Count(id=>owners.GetValueOrDefault(id)==f)*10;
                int sales=seats*p.Price;var m=f.Models[p.Model];
                // 2,000 documents per seat. Same throughput convention as the API.
                int hours=(int)Math.Ceiling(2*CellGraph.Work(m.Spec,Products.Length[m.Field])*Products.Length[m.Field]*seats*2000/4e12/3600);
                f.Usage=new(seats,owners.Values.Count(v=>v==f)*10-retained,seats-retained,sales,
                    350+seats*2+(int)Math.Ceiling(.03*sales),(int)Math.Ceiling(Local(hours)*3.06),p.Ads,hours);
            }
        }
        for(int i=0;i<Zones.Length;i++){
            int allocated=0;
            foreach(var s in spare.Keys.Where(s=>s.Region==i).OrderBy(s=>s.Bid).ThenBy(s=>(Period+firms.ToList().FindIndex(f=>f.Sites.Contains(s)))%firms.Length)){
                var installed=s.Servers.Where(d=>d.Due<=Now).ToArray();
                int cap=installed.Sum(d=>Site.Hours(d.Model)),own=cap-spare[s];
                int sold=Math.Min(Math.Max(0,Buyers(i,s.Bid)-allocated),spare[s]);allocated+=sold;
                int kwh=Energy(installed.Sum(d=>Hardware.Catalog[d.Model].KW),sold+own,cap,s.Pue());
                s.PublicBid=s.Bid;
                s.Bill=new(cap,own,sold,sold*s.Bid/100,s.FixedCost()+PowerBill(kwh,s.Zone().Rate(Period)),kwh);
            }
        }
    }
    public void GrowBot(Firm f){
        if(!Trading(f)||f.Books.Count<3)return;
        int reserve=f.Commitments()*Buffer(f);
        if(f.Cash<reserve&&f.MonthlySales()>5000&&!Finance(f,true,0)&&f.Books.Last().Operating>0)Finance(f,false,0);
        if(f.Loan>0&&f.Cash>reserve+f.Loan*2)Repay(f);
        PlanSubscription(f,reserve);
        InvestInRegion(f,reserve);
        foreach(var s in f.Sites){
            if(s.Closing)continue;
            if(!s.Ready()||s.Stages>0)s.Paused=f.Cash<reserve/2;
            PlanFleet(f,s,reserve);
        }
    }
}
