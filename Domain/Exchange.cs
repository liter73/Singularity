using static Singularity.Race.Calendar;
using static Singularity.Race.Products;
namespace Singularity.Race;
public sealed partial class World {
    public Study StudyQuote(Firm f,Spec s,int field,int node){
        int minutes=f.Hardware.Get(node,Now).Minutes(s,s.Public?.6:s.Tokens)+180;
        int begin=f.StartFor(node,Now,minutes);
        int cost=(int)Math.Ceiling(minutes/60d*f.Hardware.Get(node,Now).Hourly)+(s.Public?1100:2200);
        double quality=Science.Base(s,field);
        return new(s,field,node,begin,begin+minutes,cost,quality);
    }
    public bool Develop(Firm f,Spec s,int field,int node){
        if(!Firms.Contains(f)||f.Hardware.Get(node,Now).Problem(s)!=""||!CellGraph.Valid(s,f.Hardware.Get(node,Now).GB)||s.Graph!=null||f.Trials.Any(t=>t.Model==s&&t.Field==field)||Over||f.Closed||field is <0 or >2||node is <0 or >4||
           !Available(s,Now)||s.Layers is <8 or >36||s.Width is not (768 or 1024 or 1280)||s.Tokens is <5 or >40||
           f.Models.Any(m=>m.Field==field&&m.Spec==s)||f.Research.Any(x=>x.Model==s&&x.Field==field)||
           f.Jobs.Any(j=>j.Plan.Spec==s&&Order(j.Plan.RequestId,Seed).Field==field))return false;
        var q=StudyQuote(f,s,field,node);
        if(q.Cost>f.Cash||q.End>=Month(35))return false;
        var rng=new Random(unchecked(Seed*701+s.Layers*73+s.Width+s.Tokens*11+field*37));
        f.Hardware.Meter(node,Now,q.End-q.Start);
        f.Research.Add(q with{Skill=q.Skill+(rng.NextDouble()-.5)*4});
        Book(f,-q.Cost,"Разработка · "+Areas[field]);return true;
    }
    public bool Publish(Firm f,Plan p){
        if(!Firms.Contains(f)||Over||f.Closed||Period>=35||p.Channel is <0 or >2||p.Field is <0 or >2||
           p.Price<Step[p.Channel]||p.Price>Step[p.Channel]*30||p.Review is not(0 or 5 or 10)||
           p.Capacity is <1 or >4||p.Channel==2&&p.Review!=0||
           !f.Models.Any(m=>m.Spec==p.Model&&m.Field==p.Field))return false;
        var item=f.Products.FirstOrDefault(x=>x.Key==p.Key);
        if(item==null){
            int cost=Launch(p.Channel);
            if(f.Cash<cost)return false;
            Book(f,-cost,"Запуск · "+Names[p.Channel]+" / "+Areas[p.Field]);
            item=new Product();f.Products.Add(item);
        }
        item.Draft=p;item.Retire=false;return true;
    }
    public bool Withdraw(Firm f,int key){
        var item=f.Products.FirstOrDefault(x=>x.Key==key);
        if(!Firms.Contains(f)||Over||f.Closed||item==null||Period>=35)return false;
        item.Retire=true;item.Draft=null;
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
    sealed class Pool {
        public Product Item; public Metrics Quality; public string Owner;
        public HashSet<int> Old;
        public int Units,Rejected;
    }
    void OpenMarket(){
        var pools=new List<Pool>();
        foreach(var f in Firms.Where(x=>!x.Closed)){
            f.Products.RemoveAll(x=>x.Retire);
            foreach(var item in f.Products){
                item.Live=item.Draft??item.Live;item.Draft=null;
                var p=item.Live;
                var m=f.Models.First(x=>x.Spec==p.Model&&x.Field==p.Field);
                pools.Add(new(){Item=item,Quality=Audit(m,Period,p.Review),Owner=f.Name,Old=item.Accounts.ToHashSet()});
                item.Accounts.Clear();
            }
        }
        for(int field=0;field<3;field++){
            var choices=pools.Where(x=>x.Item.Live.Field==field).ToArray();
            if(choices.Length==0)continue;
            var customers=Audience(Seed,Period,field);
            var rng=new Random(Seed+Period*137+field);
            rng.Shuffle(customers);
            foreach(var c in customers.OrderByDescending(c=>choices.Any(x=>x.Old.Contains(c.Id)))){
                Pool prior=choices.FirstOrDefault(x=>x.Old.Contains(c.Id));
                double outside=c.Manual*c.Units;
                var ranked=choices.Select(x=>(Pool:x,Cost:BuyerCost(x.Item.Live,x.Quality,c)+
                    (prior!=null&&prior.Owner!=x.Owner?c.Migration:0),Tie:rng.Next()))
                    .Where(x=>x.Cost<outside).OrderBy(x=>x.Cost).ThenBy(x=>x.Tie);
                foreach(var option in ranked){
                    var b=option.Pool;
                    if(b.Units+c.Units>MaxUnits(b.Item.Live)){b.Rejected++;continue;}
                    b.Item.Accounts.Add(c.Id);b.Units+=c.Units;break;
                }
            }
        }
        foreach(var x in pools){
            int kept=x.Item.Accounts.Count(x.Old.Contains),count=x.Item.Accounts.Count;
            x.Item.Bill=Report(x.Item.Live,Period,count,x.Units,count-kept,x.Old.Count-kept,x.Rejected);
        }
        foreach(var f in Firms.Where(x=>!x.Closed)){
            int count=f.Products.Sum(x=>x.Accounts.Count);
            f.BestAudience=Math.Max(count,f.BestAudience);
            if(f==Me&&f.Products.Count>0)Announce($"Продукты · {count} клиентов, ожидаемый итог {f.Products.Sum(x=>x.Bill.Profit):+0;-0;0} $");
        }
    }
}
