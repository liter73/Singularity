using System.Text.Json.Serialization;
namespace Singularity.Race;

// What the player is told about niches. Uses only posted prices and public models.
public sealed partial class World {
    static NicheBill Latest(Firm f,int niche)=>f.Listings.Find(l=>l.Niche==niche) is {} l?l.Bill??l.Last:null;
    public Firm Leader(int niche)=>Firms.Where(f=>!f.Closed&&Latest(f,niche)?.Clients>0).MaxBy(f=>Latest(f,niche).Clients);
    public int Led()=>Enumerable.Range(0,Niches.All.Length).Count(i=>Leader(i)==Me&&Latest(Me,i).Profit>0);
    [JsonIgnore] public bool NicheLead=>Eras&&Led()>=2;
    [JsonIgnore] public int ValueGoal=>Eras?3000000:1500000;
    // With a laboratory strength is absolute: models keep their points and buyers ask for more every year.
    public string Show(double quality)=>Labs?Points(quality+Norm(Now)).ToString():quality.ToString("F0");
    public static int Points(double power)=>(int)Math.Round(power*10);
    // The character most buyers of a niche ask for.
    public int Liked(int niche)=>Terms(niche).Tone?Enumerable.Range(0,3).MaxBy(t=>ToneShare(niche,t)):0;
    // Niches a model could serve well today.
    public int[] Suits(NetPlan p)=>Serves(Probe(Me,p));
    public int[] Serves(Net net){
        var p=net.Plan;
        return OpenFor(Era()).Where(i=>Niches.Bits(Terms(i).Skills).All(s=>(p.Skills&s)!=0&&Quality(net,s)>=Terms(i).Enough-4)).ToArray();
    }
    // Sales once buyers get used to the price, if rivals keep theirs.
    public NicheBill Estimate(Firm f,int niche,int net,int price){
        var r=Survey(f,niche,false);var item=f.Nets[net];int at=f.Listings.FindIndex(l=>l.Niche==niche);
        int clients=(int)Crowd(r,Worths(f,item,niche,r),price);
        return new(Period,clients,clients*price,(int)Math.Ceiling(clients*Serving(f,r.Terms,item)),DeskCost(f,at<0?f.Listings.Count:at));
    }
    // Sales some months ahead, if nobody changes a price or a model. Buyers move over gradually, so the first months are weaker than Estimate says.
    public NicheBill Outlook(Firm f,int niche,int net,int price,int months){
        var r=Survey(f,niche,false);var item=f.Nets[net];int at=f.Listings.FindIndex(l=>l.Niche==niche);
        var share=at<0?null:f.Listings[at].Share;double stay=Math.Pow(1-Moving(r.Terms),months);
        var goal=r.Tones.Select((_,t)=>Pull(r,Worths(f,item,niche,r),price,t)).ToArray();
        int size=NicheSize(niche,Period+months),clients=(int)r.Tones.Select((part,t)=>size*part*(goal[t]+stay*((share?[t]??0)-goal[t]))).Sum();
        return new(Period+months,clients,clients*price,(int)Math.Ceiling(clients*Serving(f,r.Terms,item)),DeskCost(f,at<0?f.Listings.Count:at));
    }
    public double WorthTo(Firm f,int niche,int net){
        var r=Survey(f,niche,false);return Worths(f,f.Nets[net],niche,r).Zip(r.Tones,(x,share)=>x*share).Sum();
    }
    // The factor that costs the offer most, or nothing when buyers have no reason to go elsewhere.
    public string Why(Firm f,int niche,int net,int price){
        var r=Survey(f,niche,false);var n=r.Terms;var item=f.Nets[net];
        var missing=Niches.Bits(n.Skills).Where(s=>(item.Plan.Skills&s)==0).ToArray();
        if(missing.Length>0)return "Модель не умеет: "+string.Join(", ",missing.Select(s=>Niches.SkillName(s).ToLower()))+". Клиенты готовы платить намного меньше.";
        double Mean(Func<int,double> worth)=>r.Tones.Select((share,t)=>share*worth(t)).Sum();
        double At(NetPlan plan,Func<int,double> quality,double trust)=>Mean(t=>Niches.Worth(n,plan,quality,trust,t,Slowness(f,item)));
        double Own(int s)=>Quality(item,s);
        double worth=At(item.Plan,Own,f.Trust[niche]);
        var rivals=Firms.Where(o=>o!=f&&!o.Closed).SelectMany(o=>o.Listings.Where(l=>l.Niche==niche).Select(l=>(Firm:o,l.Price,
            Surplus:Mean(t=>Appeal(o,o.Nets[l.Net],niche,t))-l.Price))).OrderByDescending(x=>x.Surplus).ToArray();
        double idle=.12*n.Budget,mine=worth-price;
        if(mine>=idle&&(rivals.Length==0||mine>=rivals[0].Surplus))return "";
        var reasons=new List<(double Loss,string Text)>();
        foreach(int s in Niches.Bits(n.Skills))if(Own(s)<n.Enough)
            reasons.Add((At(item.Plan,k=>k==s?n.Enough:Own(k),f.Trust[niche])-worth,$"Качество слабовато. {Niches.SkillName(s)}: {Show(Own(s))} из нужных {Show(n.Enough)}."));
        if(Slowness(f,item)>0)
            reasons.Add((worth/Math.Max(.2,1-.06*n.Speed*Slowness(f,item))-worth,"Модель отвечает медленно, а здесь ценят скорость. Подойдёт модель поменьше."));
        if(f.Trust[niche]<.6)
            reasons.Add((At(item.Plan,Own,.6)-worth,"Вас пока мало знают в этой нише. Доверие растёт каждый месяц, если качества хватает."));
        if(n.Tone){
            int liked=Liked(niche);
            if(item.Plan.Tone!=liked)reasons.Add((At(item.Plan with{Tone=liked},Own,f.Trust[niche])-worth,$"Здесь чаще любят другой характер: {Niches.Tones[liked].ToLower()}."));
        }
        var cheaper=rivals.Where(x=>x.Price<price).ToArray();
        reasons.Add(cheaper.Length>0?(price-cheaper[0].Price,$"Дорого: {cheaper[0].Firm.Name} берёт {cheaper[0].Price} $ в месяц."):
            (Math.Max(0,price-worth+idle),$"Дорого: такая модель стоит для клиента около {Math.Max(1,(int)worth)} $ в месяц."));
        return reasons.MaxBy(x=>x.Loss).Text;
    }
}
