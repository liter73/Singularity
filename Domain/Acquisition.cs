using static Singularity.Race.Products;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

// One first-invoice offer per firm and month. Budget is a ceiling on rebates, not advertising spend.
public record Intro(int Key,bool Switchers,int Percent,int Budget);
public record Impact(int Clients,int Extra,int Credit,int Change,int FullPriceChange);
public record Pilot(int Month,Intro Offer,Impact Effect,int[] Active,int Second=-1,int Third=-1);
public record Transfer(int Month,int From,int OldKey,int To,int NewKey,int Count);
public sealed partial class Firm {
    public bool AutoSales {get;set;}
    public bool AutoIntro {get;set;}
    public Intro NextIntro {get;set;}
    public List<Pilot> Pilots {get;set;}=new();
}
public sealed partial class World {
    public List<Transfer> Transfers {get;set;}=new();
    public Dictionary<int,int> NextDiscount {get;set;}=new();
    public IEnumerable<Line> ArchiveEntries(Firm f){
        if(!Firms.Contains(f))return Array.Empty<Line>();
        // Empty bookings, such as a month without advertising, say nothing.
        return f==Me||Over||f.Closed?f.Diary.Concat(f.Ledger.Where(l=>l.Sum!=0)):f.Diary.Where(l=>l.At<Month(Period));
    }
    public string PromoBlock(Firm f,Intro promo){
        if(!Trading(f))return "На пробный месяц уже нет времени";
        if(promo==null||promo.Percent is not (25 or 50 or 75)||promo.Budget is not (500 or 1500 or 4000))
            return "Проверьте размер скидки и лимит";
        if(!f.Products.Any(x=>x.Key==promo.Key&&!x.Retire))return "Сначала запустите продажи этого продукта";
        return "";
    }
    public bool DelegateSales(Firm f,bool enabled){
        if(!Trading(f))return false;
        f.AutoSales=enabled;
        if(!enabled){
            foreach(var item in f.Products.Where(p=>p.AutoPrice)){item.Draft=null;item.AutoPrice=false;}
            if(f.AutoIntro){f.NextIntro=null;f.AutoIntro=false;}
        }
        return true;
    }
    public bool ScheduleIntro(Firm f,Intro promo){
        if(!Trading(f)||promo!=null&&PromoBlock(f,promo)!="")return false;
        f.NextIntro=promo;f.AutoIntro=false;return true;
    }
    // Same market clearing for actual sales, rival planning and the player's comparison.
    // Preview uses current buyer volumes and posted offers. Only the observer sees its own drafts.
    sealed record Listing(Firm Company,int Firm,Product Item,Plan Plan,Metrics Quality,int Capacity,Intro Promo);
    sealed record Previous(int Firm,int Key,int Price);
    sealed class Basket(Listing offer){
        public readonly Listing Offer=offer;
        public List<int> Accounts=new(),Discounted=new();
        public int Units,Rejected,Credit;
        public int Contribution(int month)=>Report(Offer.Plan,month,Accounts.Count,Units,owner:Offer.Company).Profit-Credit;
        public Statement Bill(int month){
            var live=Offer.Item;
            int kept=Accounts.Count(live.Accounts.Contains);
            var bill=Report(Offer.Plan,month,Accounts.Count,Units,Accounts.Count-kept,live.Accounts.Count-kept,Rejected,Offer.Company);
            return bill with{Sales=bill.Sales-Credit};
        }
    }
    sealed class Board {
        readonly int month,seed,wMonths;
        readonly List<Listing> listings=new();
        readonly Dictionary<int,Previous> prior=new();
        readonly Dictionary<int,int> cooldown;
        readonly Customer[] buyers;
        readonly int shuffle;
        public Board(World w,int field,Firm observer=null,Plan test=null){
            bool preview=observer!=null;
            wMonths=w.Months;seed=w.Seed;month=w.Period+(preview?1:0);
            cooldown=w.NextDiscount;
            for(int i=0;i<w.Firms.Count;i++){
                var f=w.Firms[i];if(f.Closed)continue;
                bool ownPlan=!preview||observer==f;
                var offers=f.Products.Where(p=>p.Key/3==field);
                if(f==observer&&test!=null&&!offers.Any(x=>x.Key==test.Key))
                    offers=offers.Append(new Product{Draft=test});
                foreach(var item in offers){
                    if(item.Live!=null)foreach(int id in item.Accounts)prior[id]=new(i,item.Key,item.Live.Price);
                    var p=ownPlan?item.Draft??item.Live:item.Live;
                    if(f==observer&&test?.Key==item.Key)p=test;
                    else if(p==null||ownPlan&&item.Retire)continue;
                    var m=f.Models.First(x=>x.Spec==p.Model&&x.Field==p.Field);
                    var promo=!preview&&f.NextIntro?.Key==p.Key?f.NextIntro:null;
                    listings.Add(new(f,i,item,p,Audit(m,month,p.Review),MaxUnits(p),promo));
                }
            }
            var sample=w.Clientele(w.Seed,field);
            if(preview){
                int observerId=w.Firms.IndexOf(observer);
                var prospects=w.Clientele(unchecked(w.Seed+1093*(observerId+1)),field);
                for(int i=0;i<sample.Length;i++)
                    if(!prior.TryGetValue(sample[i].Id,out var owner)||owner.Firm!=observerId)sample[i]=prospects[i];
            }
            shuffle=unchecked(w.Seed+w.Period*137+field);
            new Random(shuffle).Shuffle(sample);
            buyers=sample.OrderByDescending(c=>prior.ContainsKey(c.Id)).ToArray();
        }
        // Every buyer has a quarterly review date. A price rise, capacity shortage,
        // unaffordable renewal or an actual introductory offer can reopen a decision sooner.
        public Basket[] Clear(int change=-1,Intro substitute=null){
            var pools=listings.Select(x=>new Basket(x.Firm==change?x with{Promo=substitute?.Key==x.Plan.Key?substitute:null}:x)).ToArray();
            if(pools.Length==0)return pools;
            var random=new Random(shuffle);
            foreach(var c in buyers){
                prior.TryGetValue(c.Id,out var old);
                double outside=c.Manual*c.Units,best=outside;
                bool review=old==null||(c.Id+month)%3==0||cooldown.GetValueOrDefault(c.Id)==month+5;
                if(!review){
                    var current=Array.Find(pools,b=>b.Offer.Firm==old.Firm&&b.Offer.Plan.Key==old.Key);
                    review=current==null||current.Offer.Plan.Price>old.Price||current.Units+c.Units>current.Offer.Capacity||
                        BuyerCost(current.Offer.Plan,current.Offer.Quality,c)+Integration(seed,old.Firm,c)>=outside;
                }
                Basket winner=null;int rebate=0,tie=int.MaxValue;
                bool eligible=cooldown.GetValueOrDefault(c.Id)<=month;
                foreach(var b in pools){
                    int rank=random.Next();
                    var x=b.Offer;var p=x.Plan;
                    if(c.Private!=(p.Channel==2))continue;
                    bool incumbent=old?.Firm==x.Firm;
                    int credit=0;
                    if(eligible&&!incumbent&&x.Promo is {} a&&a.Switchers==(old!=null)){
                        int amount=Charge(p,c.Units)*a.Percent/100;
                        if(b.Credit+amount<=a.Budget)credit=amount;
                    }
                    if(!review&&credit==0&&(!incumbent||p.Key!=old.Key))continue;
                    double cost=BuyerCost(p,x.Quality,c)+Integration(seed,x.Firm,c)+(old!=null&&!incumbent?c.Migration:0)-credit/Math.Min(3d,Math.Max(1,wMonths-month));
                    if(cost>=outside||cost>best||cost==best&&rank>=tie)continue;
                    if(b.Units+c.Units>x.Capacity)continue;
                    winner=b;best=cost;tie=rank;rebate=credit;
                }
                foreach(var b in pools){
                    var x=b.Offer;
                    if(b.Units+c.Units<=x.Capacity||c.Private!=(x.Plan.Channel==2))continue;
                    if(!review&&(old.Firm!=x.Firm||old.Key!=x.Plan.Key))continue;
                    double alternative=BuyerCost(x.Plan,x.Quality,c)+Integration(seed,x.Firm,c)+(old!=null&&old.Firm!=x.Firm?c.Migration:0);
                    if(alternative<best)b.Rejected++;
                }
                if(winner==null)continue;
                winner.Accounts.Add(c.Id);winner.Units+=c.Units;
                if(rebate>0){winner.Credit+=rebate;winner.Discounted.Add(c.Id);}
            }
            return pools;
        }
        public void Track(World w,Basket[] baskets){
            var newOwners=new Dictionary<int,(int Firm,int Key)>();
            foreach(var b in baskets)foreach(int id in b.Accounts)newOwners[id]=(b.Offer.Firm,b.Offer.Plan.Key);
            var flows=new Dictionary<(int from,int before,int to,int after),int>();
            foreach(var c in buyers){
                prior.TryGetValue(c.Id,out var pre);
                var post=newOwners.GetValueOrDefault(c.Id,(-1,-1));
                var key=(pre?.Firm??-1,pre?.Key??-1,post.Item1,post.Item2);
                if(key.Item1!=key.Item3||key.Item2!=key.Item4)flows[key]=flows.GetValueOrDefault(key)+1;
            }
            foreach(var (k,n) in flows)w.Transfers.Add(new(month,k.from,k.before,k.to,k.after,n));
        }
    }
    static Impact Difference(Basket[] regular,Basket[] sale,int owner,int month){
        int count=0,total=0,credit=0,extra=0;
        foreach(var b in sale.Where(b=>b.Offer.Firm==owner)){
            count+=b.Discounted.Count;credit+=b.Credit;extra+=b.Accounts.Count;
            total+=b.Contribution(month);
        }
        foreach(var b in regular.Where(b=>b.Offer.Firm==owner)){
            total-=b.Contribution(month);extra-=b.Accounts.Count;
        }
        return new(count,extra,credit,total,total+credit);
    }
    // Hold competitor offers fixed and substitute one unpublished price without mutating accounts.
    public (Statement Bill,int Gain) QuoteSales(Firm f,Plan p){
        var before=new Board(this,p.Field,f).Clear();
        var after=new Board(this,p.Field,f,p).Clear();
        int id=Firms.IndexOf(f);
        var bill=after.Single(b=>b.Offer.Firm==id&&b.Offer.Plan.Key==p.Key).Bill(Period+1);
        return (bill,Difference(before,after,id,Period+1).Change);
    }
    public Impact PreviewIntro(Firm f,Intro promo){
        if(PromoBlock(f,promo)!="")return null;
        int id=Firms.IndexOf(f);
        var board=new Board(this,promo.Key/3,f);
        return Difference(board.Clear(),board.Clear(id,promo),id,Period+1);
    }
    void OpenMarket(){
        for(int field=0;field<3;field++){
            var board=new Board(this,field);
            var sales=board.Clear();
            board.Track(this,sales);
            foreach(var b in sales.Where(b=>b.Offer.Promo!=null)){
                int id=b.Offer.Firm;var f=Firms[id];
                var effect=Difference(board.Clear(id),sales,id,Period);
                f.Pilots.Add(new(Period,f.NextIntro,effect,b.Discounted.ToArray()));
                Record(f,$"{Areas[field]} · пробный месяц. Скидки {effect.Credit} $, клиентов сверх обычного {effect.Extra:+0;-0;0}, результат {effect.Change:+0;-0;0} $");
            }
            foreach(var b in sales){
                foreach(int id in b.Discounted)NextDiscount[id]=Period+6;
                var item=b.Offer.Item;
                item.Bill=b.Bill(Period);item.Accounts=b.Accounts;
                item.Live=b.Offer.Plan;item.Draft=null;item.AutoPrice=false;
            }
        }
        foreach(var f in Firms.Where(x=>!x.Closed)){
            f.Products.RemoveAll(x=>x.Retire);f.NextIntro=null;f.AutoIntro=false;
            f.BestAudience=Math.Max(f.BestAudience,f.Products.Sum(x=>x.Accounts.Count));
            for(int i=f.Pilots.Count-1;i>=0&&f.Pilots[i].Month>=Period-2;i--){
                var p=f.Pilots[i];if(p.Month==Period)continue;
                var retained=p.Active.Where(id=>f.Products.Any(x=>x.Accounts.Contains(id))).ToArray();
                f.Pilots[i]=Period==p.Month+1?p with{Active=retained,Second=retained.Length}:p with{Active=retained,Third=retained.Length};
            }
        }
    }
}
