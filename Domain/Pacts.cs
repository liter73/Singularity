using System.Text.Json.Serialization;
namespace Singularity;

// What one side of an agreement gives. Money can be paid at once and every month, power is lent for the term, everything else is for good.
public sealed record Terms(long Cash=0,long Monthly=0,double PF=0,string[] Studies=null,string Model=null,double Fee=0,double Share=0){
    [JsonIgnore] public bool Empty=>Cash==0&&Monthly==0&&PF==0&&!(Studies?.Length>0)&&Model==null&&Share==0;
    [JsonIgnore] public bool Lasts=>Monthly>0||PF>0;
}
// An agreement of two players. While Until is below nothing the other side has not answered yet.
public sealed class Pact {
    public int Id {get;set;}
    public int From {get;set;}
    public int To {get;set;}
    public Terms Give {get;set;} // of the one who has offered it
    public Terms Take {get;set;}
    public int Months {get;set;}
    public bool Peace {get;set;}
    public int Made {get;set;}
    public int Until {get;set;}=-1;
    public List<int> Tired {get;set;}=new(); // those who want to end it early
    [JsonIgnore] public bool Signed=>Until>=0;
    public bool Between(int a,int b)=>From==a&&To==b||From==b&&To==a;
}
// A model of another player that may be sold for a part of its income.
public sealed record Grant(int From,int To,string Model,double Fee);
// Something given away without a fair return.
public sealed record Gifted(int Month,int From,int To,long Sum);
public sealed partial class Match {
    public List<Pact> Pacts {get;set;}=new();
    public int Numbers {get;set;}
    public List<Grant> Grants {get;set;}=new();
    public List<Gifted> Gifts {get;set;}=new();
}
public sealed partial class Studio {
    public SortedDictionary<int,double> Holdings {get;set;}=new(); // parts of other studios, by their place in the world
    public List<string> Entrusted {get;set;}=new(); // secrets learned from a partner, they are not published by themselves
}
public sealed partial class World {
    // How far a study is after an exchange, the least part that the founders keep, months an offer waits for an answer.
    public const double Told=.65,Core=.2,MostShare=.2,MostFee=.5;
    public const int Waiting=3,LongestPact=36;
    // A return worth two thirds of the gift is still trade, below that the difference counts as help.
    public const double Fairness=1.5;

    public Pact Truce(Studio a,Studio b)=>Match?.Pacts.Find(p=>p.Signed&&p.Peace&&p.Until>Month&&p.Between(Id(a),Id(b)));
    public IEnumerable<Pact> PactsOf(Studio s)=>Match==null?[]:Match.Pacts.Where(p=>p.From==Id(s)||p.To==Id(s));
    public Grant LicenceOf(Studio s,Model m)=>m.Own?null:Match?.Grants.Find(g=>g.To==Id(s)&&Studios[g.From].Name==m.Owner&&g.Model==m.Parent);

    string TermsBlock(Studio a,Studio b,Terms h){
        if(h.Cash<0||h.Monthly<0||!(h.PF>=0)||!(h.Share>=0)||!(h.Fee>=0)||h.Fee>MostFee||h.Cash>1e15||h.Monthly>1e14)return "Проверьте условия";
        string who=a==Me?"У вас":$"У {a.Name}";
        if(h.Cash>a.Purse)return who+" нет таких денег";
        if(h.PF>Lendable(a)+1e-6)return who+" нет столько свободной мощности";
        if(h.Share>MostShare)return $"За один раз продают не больше {MostShare:P0} студии";
        if(h.Share>0&&a.Owned-h.Share<Core)return $"Основателям должно остаться не меньше {Core:P0}";
        foreach(string code in h.Studies??[]){
            if(Array.Find(Science.Studies,x=>x.Code==code) is not {} x||!a.Has(code))return who+" нет такого открытия";
            if(StudyBlock(b,x) is {Length:>0} no)return $"«{x.Name}»: {char.ToLower(no[0])+no[1..]}";
        }
        if(h.Model!=null){
            var m=a.Models.Find(m=>m.Name==h.Model);if(m==null||!m.Own||m.Out<0)return "По лицензии отдают свою модель, которая уже вышла";
            if(m.Open>=Licence.Terms)return "Эта модель открыта, лицензия не нужна";
            if(Match.Grants.Any(g=>g.To==Id(b)&&!Studios[g.From].Closed))return $"{b.Name} уже продаёт чужую модель";
        }
        return "";
    }
    // What a half is worth to the one who gets it. Promises count only as far as the studio can keep them.
    public double Price(Studio a,Studio b,Terms h,int months){
        double sum=h.Cash+Math.Min((double)h.Monthly*months,Math.Max(0,a.Cash)+.5*a.Sales()*months)+h.PF*RentPrice()*.8*months+Valuation(a)*h.Share;
        foreach(string code in h.Studies??[])sum+=StudyNeed(Science.Get(code))*Math.Max(0,Told-b.Reached.GetValueOrDefault(code))*People.Wage(Month)*People.Senior;
        if(h.Model!=null&&a.Models.Find(m=>m.Name==h.Model) is {} m){
            var copy=Loan(b,m,a.Name);var mine=OnSale(b);
            sum+=Math.Max(0,Outlook(b,[..mine,copy]).Sum(l=>l.Third*l.Pick.Pay)-Outlook(b,mine).Sum(l=>l.Third*l.Pick.Pay))*12*Math.Max(0,.4-h.Fee);
        }
        return sum;
    }
    // What a studio may still give away this year.
    public double AidLeft(Studio s)=>Match==null?0:Match.Charter.Aid<0?double.PositiveInfinity:Math.Max(0,Math.Max(300_000,Match.Charter.Aid*12*s.Sales(12))-Match.Gifts.Where(g=>g.From==Id(s)&&Month-g.Month<12).Sum(g=>(double)g.Sum));
    // Help hidden in the terms: from the first to the second and back.
    public (double There,double Back) Help(Studio a,Studio b,Terms give,Terms take,int months){
        double x=Price(a,b,give,months),y=Price(b,a,take,months);return (Math.Max(0,x-Fairness*y),Math.Max(0,y-Fairness*x));
    }
    public string OfferBlock(Studio s,Studio to,Terms give,Terms take,int months,bool peace){
        if(Match==null)return "Это возможно только в сетевой партии";if(!Trading(s))return "Партия завершена";if(!Match.Charter.Deals)return "В этой партии нет сделок";
        if(to==null||to==s||!to.Human)return "Выберите игрока";if(to.Closed)return "Студия закрыта";
        if(give==null||take==null||give.Empty&&take.Empty&&!peace)return "Добавьте хотя бы одно условие";
        if((give.Lasts||take.Lasts||peace)&&months is <1 or >LongestPact)return $"Срок от одного месяца до {LongestPact}";
        if(give.PF>0&&take.PF>0)return "Мощность может давать только один";
        if(TermsBlock(s,to,give) is {Length:>0} mine)return mine;if(TermsBlock(to,s,take) is {Length:>0} theirs)return theirs;
        if(Mates(s,to))return "";
        var (there,back)=Help(s,to,give,take,months);
        return there>AidLeft(s)?$"Это подарок на {Dates.Short(there)} $, а помочь можно ещё на {Dates.Short(AidLeft(s))} $ за год":back>AidLeft(to)?$"Это подарок от {to.Name} на {Dates.Short(back)} $, а помочь можно ещё на {Dates.Short(AidLeft(to))} $ за год":"";
    }
    public bool Offer(Studio s,Studio to,Terms give,Terms take,int months,bool peace){
        if(OfferBlock(s,to,give,take,months,peace)!=""||Match.Pacts.Count(p=>!p.Signed&&p.From==Id(s))>=6)return false;
        Match.Pacts.Add(new(){Id=++Match.Numbers,From=Id(s),To=Id(to),Give=give,Take=take,Months=months,Peace=peace,Made=Month});
        Tell(to,$"{s.Name} предлагает сделку: {Say(give,take,months,peace,false)}.",false);return true;
    }
    Pact Pending(int id)=>Match?.Pacts.Find(p=>p.Id==id&&!p.Signed);
    public string AgreeBlock(Studio s,int id)=>Pending(id) is not {} p||p.To!=Id(s)?"Предложения больше нет":OfferBlock(Studios[p.From],s,p.Give,p.Take,p.Months,p.Peace);
    public bool Agree(Studio s,int id){
        if(AgreeBlock(s,id)!="")return false;
        var p=Pending(id);var a=Studios[p.From];
        if(!Mates(a,s)){
            var (there,back)=Help(a,s,p.Give,p.Take,p.Months);
            if(there>0)Match.Gifts.Add(new(Month,p.From,p.To,(long)there));if(back>0)Match.Gifts.Add(new(Month,p.To,p.From,(long)back));
        }
        Hand(p,a,s,p.Give);Hand(p,s,a,p.Take);
        p.Until=Month+(p.Give.Lasts||p.Take.Lasts||p.Peace?p.Months:0);p.Made=Month;
        Tell(a,$"{s.Name} принимает вашу сделку: {Say(p.Give,p.Take,p.Months,p.Peace,true)}.",false);
        Tell(s,$"{a.Name} и вы подписали сделку: {Say(p.Give,p.Take,p.Months,p.Peace,false)}.",true);
        Notes.Add(new(Month,"",$"{a.Name} и {s.Name} {(p.Peace&&p.Give.Empty&&p.Take.Empty?"заключили перемирие":"подписали соглашение")}.",true,Topic.Release));
        if(p.Until<=Month)Match.Pacts.Remove(p);return true;
    }
    // The one who has got an offer refuses it, the one who has made it takes it back.
    public bool Decline(Studio s,int id){
        if(Pending(id) is not {} p||p.From!=Id(s)&&p.To!=Id(s))return false;
        Match.Pacts.Remove(p);if(p.To==Id(s))Tell(Studios[p.From],$"{s.Name} отказывается от сделки: {Say(p.Give,p.Take,p.Months,p.Peace,true)}.",false);return true;
    }
    // A signed agreement ends early only when both want it.
    public bool Undo(Studio s,int id){
        if(Match?.Pacts.Find(p=>p.Id==id&&p.Signed) is not {} p||p.From!=Id(s)&&p.To!=Id(s))return false;
        if(p.Tired.Remove(Id(s)))return true;p.Tired.Add(Id(s));var other=Studios[p.From==Id(s)?p.To:p.From];
        if(p.Tired.Count<2){Tell(other,$"{s.Name} предлагает закончить сделку раньше срока. Она закончится, если вы согласитесь.",false);return true;}
        End(p);Tell(other,$"{s.Name} соглашается закончить сделку. Она закрыта раньше срока.",false);return true;
    }
    void End(Pact p){foreach(int i in new[]{p.From,p.To})Studios[i].Leases.RemoveAll(l=>l.Pact==p.Id);Match.Pacts.Remove(p);}
    void Hand(Pact p,Studio a,Studio b,Terms h){
        if(h.Cash>0){Pay(a,-h.Cash,Costs.Pacts);Pay(b,h.Cash,Costs.Pacts);}
        if(h.PF>0){double tb=h.PF*(a.OwnPF()>0?a.OwnTB()/a.OwnPF():Density(Month));a.Leases.Add(new(h.PF,tb,0,Month+p.Months,Month,true,p.Id));b.Leases.Add(new(h.PF,tb,0,Month+p.Months,Month,false,p.Id));}
        foreach(string code in h.Studies??[]){b.Reached[code]=Math.Max(Told,b.Reached.GetValueOrDefault(code));if(!Published(code)&&!b.Entrusted.Contains(code))b.Entrusted.Add(code);}
        if(h.Model!=null){var m=Loan(b,a.Models.Find(m=>m.Name==h.Model),a.Name);m.Price=Prices(b,m,Usual(b,m.Home));b.Models.Add(m);Match.Grants.Add(new(p.From==Id(a)?p.From:p.To,Id(b),h.Model,h.Fee));}
        if(h.Share>0){a.Owned-=h.Share;b.Holdings[Id(a)]=b.Holdings.GetValueOrDefault(Id(a))+h.Share;}
    }
    // The same model in other hands. People trust it a little less until the studio has taught it something of its own.
    Model Loan(Studio b,Model m,string owner)=>new(){Name=$"{m.Name} · {b.Name}",Family=m.Family,Gen=m.Gen,Minds=(double[])m.Minds.Clone(),Design=m.Design,Made=Month,Done=m.Done,Scores=(double[])m.Scores.Clone(),Load=m.Load,Speed=m.Speed,
        Kind=Origin.Recast,Tier=m.Tier,Trade=m.Trade,Parent=m.Name,Gift=m.Gift,Lift=m.Lift,Scars=m.Scars,Tunes=0,Fixes=m.Fixes,Owner=owner,Price=(double[])m.Price.Clone()};
    // New money makes every part of a studio smaller, also those that other players hold.
    void Dilute(Studio s,double left){s.Owned*=left;if(Match!=null)foreach(var x in Players)if(x.Holdings.TryGetValue(Id(s),out double part))x.Holdings[Id(s)]=part*left;}
    double Held(Studio s)=>Match==null?0:s.Holdings.Sum(h=>Studios[h.Key].Closed?0:Valuation(Studios[h.Key])*h.Value);
    bool Discreet(Studio s,string code)=>s.Entrusted.Contains(code);
    // Nothing is owed to a studio that has closed, and it owes nothing.
    void Free(Studio s){if(Match!=null)foreach(var p in PactsOf(s).ToArray())End(p);}

    void RunPacts(){
        var m=Match;
        void Move(int from,int to,double sum){long v=(long)sum;if(v<=0)return;Pay(Studios[from],-v,Costs.Pacts);Pay(Studios[to],v,Costs.Pacts);}
        foreach(var p in m.Pacts.ToArray()){
            if(!p.Signed){if(Month-p.Made>=Waiting||Studios[p.From].Closed||Studios[p.To].Closed)m.Pacts.Remove(p);continue;}
            Move(p.From,p.To,p.Give.Monthly);Move(p.To,p.From,p.Take.Monthly);
            if(p.Until<=Month)m.Pacts.Remove(p);
        }
        foreach(var g in m.Grants){
            var b=Studios[g.To];if(b.Closed||Studios[g.From].Closed)continue;
            Move(g.To,g.From,g.Fee*b.Offers.Where(o=>LicenceOf(b,b.Models[o.Model])==g).Sum(o=>o.Income));
        }
        m.Gifts.RemoveAll(g=>Month-g.Month>=12);
    }
    // Months of a match: agreements and attacks take effect before anything else happens.
    void RunMatch(){RunPacts();RunStrikes();}

    // Terms in words. Mine says whose eyes read them: those who have offered or those who have got the offer.
    public string Say(Terms give,Terms take,int months,bool peace,bool mine,bool term=true){
        var parts=new List<string>();
        string Words(Terms h)=>string.Join(", ",new[]{h.Cash>0?Dates.Short(h.Cash)+" $":null,h.Monthly>0?Dates.Short(h.Monthly)+" $ в месяц":null,h.PF>0?Dates.Short(h.PF)+" ПФ":null,h.Studies?.Length>0?string.Join(", ",h.Studies.Select(c=>$"«{Science.Get(c).Name}»")):null,
            h.Model!=null?$"лицензия на «{h.Model}»"+(h.Fee>0?$" за {h.Fee:P0} дохода":""):null,h.Share>0?$"{h.Share:P0} студии":null}.Where(t=>t!=null));
        var (ours,theirs)=mine?(give,take):(take,give);
        if(!ours.Empty)parts.Add("вы даёте "+Words(ours));if(!theirs.Empty)parts.Add("вы получаете "+Words(theirs));if(peace)parts.Add("перемирие");
        return string.Join(", ",parts)+(term&&(give.Lasts||take.Lasts||peace)?" на "+Span(months):"");
    }
    static string Span(int n)=>n+" "+(n%100 is >10 and <15?"месяцев":(n%10) switch{1=>"месяц",2 or 3 or 4=>"месяца",_=>"месяцев"});
}
