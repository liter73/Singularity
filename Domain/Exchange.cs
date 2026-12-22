using static Singularity.Race.Calendar;
using static Singularity.Race.Products;
namespace Singularity.Race;
public sealed partial class World {
    public Study StudyQuote(Firm f,Spec s,int field,int node){
        int minutes=f.Hardware.Get(node,Now).Minutes(s,s.Public?.6:s.Tokens)+180;
        int begin=f.StartFor(node,Now,minutes);
        int cost=(int)Math.Ceiling(minutes/60d*f.Hardware.Get(node,Now).Hourly)+(s.Public?(f.Knows(5)?650:1100):f.Knows(4)?1500:2200);
        double quality=Science.Base(s,field);
        return new(s,field,node,begin,begin+minutes,cost,quality);
    }
    public bool Develop(Firm f,Spec s,int field,int node){
        if(!Firms.Contains(f)||f.Hardware.Get(node,Now).Problem(s)!=""||!CellGraph.Shape(s)||s.Graph!=null||f.Trials.Any(t=>t.Model==s&&(s.Corpus!=null||t.Field==field))||Over||f.Closed||field is <0 or >2||node is <0 or >5||
           !Available(s,Now)||
           f.Models.Any(m=>m.Field==field&&m.Spec==s)||f.Research.Any(x=>x.Model==s&&(s.Corpus!=null||x.Field==field))||
           f.Jobs.Any(j=>j.Plan.Spec==s&&Order(j.Plan.RequestId,Seed).Field==field))return false;
        var q=StudyQuote(f,s,field,node);
        if(q.Cost>f.Cash||q.End>=Month(Months-1))return false;
        var rng=new Random(unchecked(Seed*701+s.Layers*73+s.Width+s.Tokens*11+field*37));
        f.Hardware.Meter(node,Now,q.End-q.Start);
        f.Research.Add(q with{Skill=s.Corpus!=null?Science.Truth(s,field,Seed):q.Skill+(rng.NextDouble()-.5)*4});
        Book(f,-q.Cost,"Разработка · "+Areas[field]);return true;
    }
    public bool Publish(Firm f,Plan p){
        if(!Firms.Contains(f)||Over||f.Closed||Period>=Months-1||p.Channel is <0 or >2||p.Field is <0 or >2||
           p.Price<Step[p.Channel]||p.Price>Step[p.Channel]*30||p.Review is not(0 or 5 or 10)||
           p.Capacity is <1 or >4||p.Channel==2&&p.Review!=0||
           !f.Models.Any(m=>m.Spec==p.Model&&m.Field==p.Field))return false;
        var item=f.Products.FirstOrDefault(x=>x.Key==p.Key);
        if(item==null){
            int cost=f.SetupFee(p.Channel);
            if(f.Cash<cost)return false;
            Book(f,-cost,"Запуск · "+Names[p.Channel]+" / "+Areas[p.Field]);
            item=new Product();f.Products.Add(item);
        }
        item.Draft=p;item.Retire=item.AutoPrice=false;return true;
    }
    public bool Withdraw(Firm f,int key){
        var item=f.Products.FirstOrDefault(x=>x.Key==key);
        if(!Firms.Contains(f)||Over||f.Closed||item==null||Period>=Months-1)return false;
        item.AutoPrice=false;item.Retire=true;item.Draft=null;
        if(f.NextIntro?.Key==key){f.NextIntro=null;f.AutoIntro=false;}
        if(item.Live==null)f.Products.Remove(item);
        return true;
    }
    void Settle(Firm f){
        foreach(var item in f.Products.Where(p=>p.Bill!=null)){
            var r=item.Bill;
            string suffix=" · "+Names[r.Key%3]+" / "+Areas[r.Key/3];
            if(r.Sales!=0)Book(f,r.Sales,"Продажи"+suffix);
            if(r.Inference>0)Book(f,-r.Inference,"GPU"+suffix);
            if(r.Labor>0)Book(f,-r.Labor,"Проверка"+suffix);
            Book(f,-r.Service,"Поддержка"+suffix);
            f.ProductSales+=r.Sales;f.Revenue+=r.Sales;f.Reports.Add(r);item.Bill=null;
        }
    }
}
