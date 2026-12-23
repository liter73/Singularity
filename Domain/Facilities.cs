using static Singularity.Race.Calendar;
namespace Singularity.Race;
public record Region(string Code,string Name,int BuildCost,int Months,double Pue,int BaseDemand,int[] Power,int Market){
    public double Rate(int period)=>Power[Math.Clamp(period/12,0,5)]/100d;
    public static Region[] Load(){
        using var input=new StreamReader(typeof(Region).Assembly.GetManifestResourceStream("Domain.States.txt"));
        return input.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(line=>{
            var p=line.Trim().Split('|');var code=p[0];var sales=int.Parse(p[2]);
            int[] rates=p.Skip(3).Select(int.Parse).ToArray();
            int months=code switch{"VA" or "TX"=>5,"OR" or "HI" or "AK" or "CA" or "NY"=>7,_=>sales>30000?6:5};
            int cost=code switch{"VA"=>108000,"TX"=>84000,"OR"=>96000,_=>(months+1)*Math.Clamp(10500+rates[0]*5+sales/20,12000,24000)};
            int demand=code switch{"VA"=>8400,"TX"=>6000,"OR"=>4800,_=>Math.Clamp(500+sales/16,650,7600)};
            double pue=code switch{"VA"=>1.48,"TX"=>1.60,"OR"=>1.38,"AZ" or "FL" or "LA" or "HI" or "NV"=>1.63,
                "AK" or "WA" or "ME" or "ND" or "MN" or "MT"=>1.36,_=>1.50};
            return new Region(code,p[1],cost,months,pue,demand,rates,sales);
        }).ToArray();
    }
}
public sealed partial class Site {
    public int Halls {get;set;}=1;
    public int Stages {get;set;}
    public bool Cooling {get;set;}
    public int Retiring {get;set;}=-1;
    public Delivery Replacement {get;set;}
    public int Slots()=>Halls*2;
    public int Limit()=>16*Halls;
    public double Pue()=>Zone().Pue-(Cooling?.16:0);
    public int Extension()=>Zone().BuildCost/5+(Cooling?1500:0);
    public int NextPayment()=>Paused||Closing?0:!Ready()?Draw():Stages>0?Extension():0;
    public int FixedCost()=>650+(Halls-1)*380+Invested/600;
    public int Value(Delivery d,int now)=>(int)(Math.Min(d.Cost,Hardware.Price(d.Model,now))*.64*Math.Pow(.78,Math.Max(0,now-d.Due)/(365d*Day))/100)*100;
    public double Planned()=>Reserved()+(Replacement==null?0:Hardware.Catalog[Replacement.Model].KW-Hardware.Catalog[Servers[Retiring].Model].KW);
}
public sealed partial class Firm {
    public int Forecast(int period)=>Cash+Pending.Where(p=>p.Due<=Calendar.Month(period+1)).Sum(p=>p.Amount)
        +ServiceCash()+Products.Sum(p=>p.Bill?.Profit??0)+(Usage?.Contribution??0)+Listings.Sum(l=>l.Bill?.Profit??0)+Sites.Sum(s=>(s.Bill?.Sales??0)-(s.Bill?.Cost??0)-s.NextPayment())
        -12000-Payroll()-Overhead-DebtDue()+Promised(period+1);
}
public sealed partial class World {
    public int Booked(int zone)=>Firms.Where(f=>!f.Closed).SelectMany(f=>f.Sites).Where(s=>s.Region==zone).Sum(s=>s.Bill?.Rented??0);
    public int Buyers(int zone,int cents){
        if(cents>MaxBid()||cents<5)return 0;
        // Outside clouds win progressively more price-sensitive accounts as alternatives mature.
        double maturity=Math.Clamp((Period-6)/36d,0,1);
        double cutoff=MaxBid()*(.72-.28*maturity);
        double fraction=1-(.55+.33*maturity)*Math.Max(0,cents-cutoff)/(MaxBid()-cutoff);
        return (int)(Demand(zone)*fraction);
    }
    public int Locality(int id){
        int pick=new Random(unchecked(Seed*473+id*197)).Next(TotalMarket);
        for(int i=0;i<Zones.Length;i++)if((pick-=Zones[i].Market)<0)return i;
        return 0;
    }
    bool Manage(Firm f,Site s)=>Trading(f)&&f.Sites.Contains(s)&&s.Ready()&&!s.Closing;
    public bool Expand(Firm f,Site s){
        if(!Manage(f,s)||s.Halls>=4||s.Stages!=0||f.Cash<s.Extension()||Period+4>=Months)return false;
        s.Stages=2;s.Paused=false;PayExtension(f,s);Record(f,"Расширение ЦОД · "+s.Zone().Name,true);return true;
    }
    void PayExtension(Firm f,Site s){
        Book(f,-s.Extension(),"Новый зал · "+s.Zone().Name,"capex");s.Invested+=s.Extension();
    }
    public bool Cool(Firm f,Site s){
        if(!Manage(f,s)||s.Cooling||f.Cash<4500*s.Halls||s.Stages>0)return false;
        int cost=4500*s.Halls;Book(f,-cost,"Охлаждение · "+s.Zone().Name,"capex");s.Invested+=cost;s.Cooling=true;return true;
    }
    public bool Refit(Firm f,Site s,int index,int model){
        if(!Manage(f,s)||s.Retiring>=0||index<0||index>=s.Servers.Count||model< -1||model>=Hardware.Catalog.Length)return false;
        var old=s.Servers[index];if(old.Due>Now||old.Model==model)return false;
        if(model>=0){
            var unit=Hardware.Catalog[model];int price=Hardware.Price(model,Now),due=Now+Hardware.Lead(model,Now)*Day;
            if(unit.Release>Now||due>Month(Months-1)||s.Reserved()-Hardware.Catalog[old.Model].KW+unit.KW>s.Limit()||f.Cash<price)return false;
            Book(f,-price,"Замена сервера · "+s.Zone().Name,"capex");s.Invested+=price;
            s.Replacement=new(old.Slot,model,price,due);
        }
        s.Retiring=index;return true;
    }
    void Modernize(Firm f,Site s){
        if(s.Retiring>=0&&(s.Replacement==null||s.Replacement.Due<=Now)){
            var old=s.Servers[s.Retiring];Book(f,s.Value(old,Now),"Продажа сервера · "+s.Zone().Name,"capex");
            s.Invested-=old.Cost;
            if(s.Replacement==null)s.Servers.RemoveAt(s.Retiring);else s.Servers[s.Retiring]=s.Replacement;
            s.Replacement=null;s.Retiring=-1;
            Record(f,"Состав серверов изменён · "+s.Zone().Name);
        }
        if(s.Stages==0||s.Paused)return;
        if(f.Cash<s.Extension()){s.Paused=true;Record(f,"Не хватает денег на новый зал · "+s.Zone().Name);return;}
        PayExtension(f,s);
        if(--s.Stages==0){s.Halls++;Record(f,"Подключено ещё 16 кВт · "+s.Zone().Name,true);}
    }
}
