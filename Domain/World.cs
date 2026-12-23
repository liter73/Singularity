using System.Text.Json.Serialization;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

public sealed partial class World {
    public int Months {get;set;}=72;
    [JsonIgnore] public int LastYear=>Origin.AddMonths(Months-1).Year;
    public int Seed {get;set;}=73;
    public int Now {get;set;}
    public int Period {get;set;}
    public List<Firm> Firms {get;set;}=new();
    public List<Line> Log {get;set;}=new();
    public List<Result> Results {get;set;}=new();
    [JsonIgnore] public Firm Me=>Firms[0];
    [JsonIgnore] public bool Over=>Me.Closed||Sold||Now>=Month(Months+1);
    [JsonIgnore] public bool SalesLead=>Me.Wins>=18&&Me.Revenue>Firms.Skip(1).Max(f=>f.Revenue);
    public int Quarter(Firm f)=>f.Reports.Where(r=>r.Month>=Math.Min(Months,Period)-3).Sum(r=>r.Profit);
    [JsonIgnore] public bool ProductLead=>Me.Products.Sum(p=>p.Accounts.Count)>=100&&Quarter(Me)>36000&&Quarter(Me)>Firms.Skip(1).Max(Quarter);
    [JsonIgnore] public bool CapitalLead=>Me.Books.Count>=3&&Me.Books.TakeLast(3).All(b=>b.Operating>0)&&Me.FounderValue()>=ValueGoal&&Me.FounderValue()>Firms.Skip(1).Max(f=>f.FounderValue());
    // Goals in the order of the goals tab.
    public bool Reached(int goal)=>goal switch{0=>SalesLead,1=>Eras?NicheLead:ProductLead,2=>CapitalLead,_=>ModelLead};
    [JsonIgnore] public bool Victory=>Over&&!Sandbox&&!Me.Closed&&!Sold&&Enumerable.Range(0,4).Any(Reached);
    [JsonIgnore] public IEnumerable<Request> Market=>Enumerable.Range(Period*3,Period>=Months?0:Period>=18?3:2).Select(Tender);
    public Dictionary<int,int> TenderLimits {get;set;}=new();
    public Request Tender(int id){
        var basic=Order(id,Seed);
        return TenderLimits.TryGetValue(id,out int limit)?basic with{Limit=limit}:basic;
    }
    // Set only at the start of a new month. Existing and imported bids keep their terms.
    void SetTenderLimits(){
        static int Kind(Request o)=>o.Context>1024?2:o.Id%3==2?1:0;
        var past=Results.Where(r=>r.Winner!="Нет победителя").TakeLast(36)
            .Select(r=>(Order:Order(r.Id,Seed),Total:r.Bids.First(x=>x.Name==r.Winner).Total)).ToArray();
        foreach(var o in Market){
            var ratios=past.Where(p=>Kind(p.Order)==Kind(o)).TakeLast(6)
                .Select(p=>p.Total/(double)p.Order.Limit).Order().ToArray();
            if(ratios.Length<3)continue;
            double median=(ratios[(ratios.Length-1)/2]+ratios[ratios.Length/2])*.5;
            TenderLimits[o.Id]=Math.Clamp((int)Math.Round(o.Limit*1.12*median/250)*250,o.Limit*4/5,o.Limit);
        }
    }
    public static World Start(int seed=73,int months=72){
        var w=new World{Seed=seed,Months=months is 36 or 72?months:throw new ArgumentOutOfRangeException(nameof(months))};
        w.Firms.Add(new Firm{Name="Ваша студия"});
        w.Record(w.Me,"Стартовый капитал 300 000 $ · один DGX-1");w.RefreshMarket();w.Enter("OpenAI");w.Announce("Начало гонки. Ваш соперник · OpenAI.");
        return w;
    }
    void Enter(string name){
        var f=new Firm{Name=name,Joined=Now,Ask=.59+new Random(unchecked(Seed*31+Now)).Next(10)*.01};
        Firms.Add(f);Record(f,"Стартовый капитал 300 000 $ · один DGX-1",true);Endow(f);Bot.Act(this,f);
    }
    void Announce(string message)=>Log.Add(new(Now,0,message));
    void Book(Firm f,int sum,string reason,string kind="ops"){
        if(kind=="capital")f.CapitalIn+=sum;else if(kind=="debt")f.DebtPaid-=sum;else if(kind=="capex")f.Capex-=sum;else if(sum>0)f.Receipts+=sum;
        f.Cash+=sum;f.Ledger.Add(new(Now,sum,reason,kind));
    }
    public Estimate Price(Firm f,Proposal p){
        var o=Tender(p.RequestId);var s=p.Spec;var node=f.Hardware.Get(p.Node,Now);
        var old=f.Models.FirstOrDefault(m=>m.Spec==s&&m.Field==o.Field);
        bool reuse=old!=null;
        double tokens=reuse?.15:s.Public?.6:s.Tokens;
        int compute=node.Minutes(s,tokens);
        int start=f.StartFor(p.Node,Now,compute+180);
        int finish=start+compute+180;
        int cost=(int)Math.Ceiling((compute+180)/60.0*node.Hourly)+(reuse?500:s.Public?(f.Knows(5)?650:1100):f.Knows(3)?1800:2200)+(o.Id%3==2?1800:0);
        double forecast=old?.AtMonth(Period)??Science.Base(s,o.Field);
        int cash=f.Cash-cost;
        string block=Over||f.Closed?"Компания закрыта":Period>=Months||p.RequestId/3!=Period||p.RequestId%3==2&&Period<18||o.Due<=Now?"Приём закрыт":
            f.Jobs.Any(j=>j.Plan.RequestId==o.Id)?"Заявка уже есть":
            Hardware.Private(o.Id,Seed)&&p.Node is 1 or 4 or 5?"Закрытые данные · нужен свой сервер":
            !Available(s,Now)?"Веса ещё не открыты":!(reuse&&NetOf(f,s)!=null)&&!CellGraph.Shape(s)?"Недопустимая схема":
            (!reuse&&(s.Graph!=null||s.Corpus!=null))?"Сначала завершите опыт в лаборатории":
            !reuse&&f.Trials.Any(t=>t.Model==s&&t.Field==o.Field)?"Продолжите начатый опыт":
            node.Problem(s)!=""?node.Problem(s):CellGraph.Span(s)<o.Context?$"Нужен охват {o.Context} токенов":s.Size>o.MaxSize?"Превышен лимит параметров":
            finish>o.Due?"Не успеете к приёмке":cash<0?"Недостаточно средств":
            p.Price<1000||p.Price>o.Limit?"Цена вне бюджета":"";
        return new(start,finish,cost,compute,forecast,reuse,cash,block);
    }
    public bool Submit(Firm f,Proposal p){
        if(!Firms.Contains(f)||p.RequestId<0||p.Node<0||p.Node>5)return false;
        var q=Price(f,p);
        if(q.Block.Length!=0)return false;
        var o=Order(p.RequestId,Seed);
        var s=p.Spec;
        var rnd=new Random(unchecked(Seed*701+s.Layers*73+s.Width+s.Tokens*11+o.Field*37));
        var old=f.Models.Find(m=>m.Spec==s&&m.Field==o.Field);
        double skill=old?.Quality??q.Forecast+(rnd.NextDouble()-.5)*4;
        f.Jobs.Add(new(p,q,skill,old?.Vintage??Period));
        int hardware=(int)Math.Ceiling((q.Compute+180)/60.0*f.Hardware.Get(p.Node,Now).Hourly);
        int api=o.Id%3==2?1800:0;
        f.Hardware.Meter(p.Node,Now,q.Compute+180);
        Book(f,-hardware,(p.Node is 1 or 4 or 5?"Аренда · ":"Энергия · ")+f.Hardware.Get(p.Node,Now).Name+" / "+o.Name);
        Book(f,-(q.Cost-hardware-api),"Подготовка данных · "+o.Name);
        if(api>0)Book(f,-api,"Внедрение API · "+o.Name);
        if(f==Me)Announce(o.Name+" · заявка принята, готовность "+Date(q.Finish));
        return true;
    }
    public double Actual(Job j){
        // Same client split for all firms. Difficulty drifts as newer batches arrive.
        return Math.Round(Math.Clamp(j.Quality-Math.Max(0,j.Plan.RequestId/3-j.Vintage)/18.0+(new Random(Seed+j.Plan.RequestId*311).NextDouble()-.5)*3,1,99),2);
    }
    void Accept(Request o){
        var offers=new List<Offer>();
        foreach(var f in Firms){
            var j=f.Jobs.FirstOrDefault(x=>x.Plan.RequestId==o.Id);
            if(j==null||f.Closed)continue;
            double a=Actual(j);int loss=(int)Math.Round((100-a)*o.ErrorCost);
            offers.Add(new(f.Name,j.Plan.Price,loss,a,a<o.Pass?"качество":loss+j.Plan.Price>o.Limit?"бюджет":"допуск"));
            f.Jobs.Remove(j);
        }
        var win=offers.Where(x=>x.Status=="допуск").OrderBy(x=>x.Total).ThenByDescending(x=>x.Quality).ThenBy(x=>(Firms.FindIndex(f=>f.Name==x.Name)+o.Id)%Firms.Count).FirstOrDefault();
        Results.Add(new(o.Id,win?.Name??"Нет победителя",offers.ToArray()));
        if(win!=null){
            var f=Firms.Single(f=>f.Name==win.Name);
            f.Wins++;f.Revenue+=win.Bid;f.Pending.Add(new(o.Id,o.Pay,win.Bid));
        }
        foreach(var f in Firms.Skip(1).Where(f=>offers.Any(x=>x.Name==f.Name)))
            f.Ask=Math.Clamp(f.Ask+(win?.Name==f.Name?.035:-.04),.35,.86);
        Announce("«"+o.Name+"» "+(win==null?"отклонил все заявки":win.Name==Me.Name?"выбрал вас · "+Sum(win.Bid):"выбрал "+win.Name+" · "+Sum(win.Bid)));
    }
    [JsonIgnore] public int Next {
        get{
            int next=Month(Period+1);
            void Consider(int time){if(time>Now&&time<next)next=time;}
            foreach(var n in News)if(n.Time<Month(Months))Consider(n.Time);
            foreach(var o in Market)Consider(o.Due);
            foreach(var f in Firms.Where(f=>!f.Closed)){
                if(f.Build!=null)Consider(f.Build.End);
                if(f.Active() is Project p){Consider(p.Plan.ComputeEnd);Consider(p.Plan.End);}
                foreach(var pending in f.Studies.Where(x=>x.Submitted>0&&x.Released==0))Consider(pending.Submitted);
                foreach(var d in f.Hardware.Orders)Consider(d.Due);
                foreach(var study in f.Research)Consider(study.End);
                foreach(var j in f.Jobs)Consider(j.Quote.Finish);
                foreach(var i in f.Pending)Consider(i.Due);
            }
            return next;
        }
    }
    public void Advance(int target){
        while(!Over&&Now<target){
            int next=Next;
            Now=Math.Min(next,target);
            if(Now<next)return;
            foreach(var f in Firms.Where(f=>!f.Closed)){
                Deliver(f);CompleteTool(f);FinishProject(f);PostPapers(f);
                if(f==Me&&f.Active()?.Plan.ComputeEnd==Now)Announce("Серия · расчёты завершены, начался анализ.");
                int known=f.Models.Count;
                foreach(var study in f.Research.Where(x=>x.End==Now).ToArray()){
                    f.Research.Remove(study);
                    if(study.TrialId>0){FinishStage(f,study);continue;}
                    if(!f.Models.Any(x=>x.Spec==study.Model&&x.Field==study.Field))Register(f,study.Model,study.Field,study.Skill,Period);
                    if(f==Me)Announce("Сеть готова · "+Areas[study.Field]+" · откройте «Продукты»");
                }
                foreach(var j in f.Jobs.Where(j=>j.Quote.Finish==Now)){
                    var o=Order(j.Plan.RequestId,Seed);
                    if(!j.Quote.Reuse&&!f.Models.Any(x=>x.Spec==j.Plan.Spec&&x.Field==o.Field))f.Models.Add(new(j.Plan.Spec,o.Field,j.Quality,j.Vintage));
                    if(f==Me)Announce(o.Name+" · модель готова, точность "+Actual(j).ToString("F1")+"%");
                }
                if(f!=Me&&known!=f.Models.Count&&Now!=Month(Period+1))PlanService(f);
                if(f!=Me&&known==0&&f.Models.Count>0&&Now!=Month(Period+1))Portfolio.Decide(this,f);
                foreach(var i in f.Pending.Where(x=>x.Due==Now).ToArray()){
                    Book(f,i.Amount,"Оплата · "+Order(i.Id,Seed).Name);f.Pending.Remove(i);
                    if(f==Me)Announce("На счёт поступило "+Sum(i.Amount));
                }
            }
            foreach(var o in Market.Where(o=>o.Due==Now))Accept(o);
            if(Now==Month(Period+1)){
                Expire();var order=Contract();
                Period++;
                if(Period<=Months)foreach(var f in Firms.Where(f=>!f.Closed)){
                    SnapshotIncome(f);Settle(f);PayServices(f);SettleGrowth(f);foreach(var l in f.Listings)PayNiche(f,l);PayFlows(f);
                    int payroll=f.Payroll();PayTeam(f);Book(f,-10000,"Зарплаты");Book(f,-2000,"Офис и обслуживание");PayStaff(f);
                    CloseBooks(f);
                    if(f.Cash<0){
                        f.Closed=true;f.Offer=null;f.NextIntro=null;f.Clients.Clear();
                        Record(f,$"Банкротство · дефицит {Sum(-f.Cash)} после выплат {Sum(12000+payroll)} и расчётов по продуктам",true);
                        Alumni.AddRange(f.Team.Select(c=>c.Person));f.Team.Clear();Liquidate(f);
                    }
                }
                if(Period<=Months){Trail.Add(Me.FounderValue());Field.Add(Firms.Skip(1).Max(f=>f.FounderValue()));}
                Lots.RemoveAll(l=>l.Until<=Period);RunLabs();Judge();
                if(Period<Months&&!Me.Closed){SetTenderLimits();AwardService(order);Recruit();OpenMarket();OpenGrowth();PlayEchoes();OpenNiches();}
                if(!Me.Closed&&Period<Months&&Me.AutoSales)Portfolio.Decide(this,Me,true);
                if(!Me.Closed&&Period<Months)foreach(var f in Firms.Skip(1).Where(x=>!x.Closed))Bot.Act(this,f);
                Happen();
                // After everything the first day of a month brings, so the last point equals what the screens show.
                if(Period<=Months)foreach(var f in Firms.Where(f=>!f.Closed))Remember(f,Period-1);
                if(Period==Months)Announce("Последние платежи поступят в январе.");
            }
            foreach(var n in News.Where(n=>n.Time==Now&&Now<Month(Months))){
                Announce(n.Text);
                if(n.Entry!="")Enter(n.Entry);
            }
        }
    }
    // Do not leak rival compute schedules through the time controls.
    public void NextPublicEvent(){
        int month=Period,log=Log.Count;
        do{Advance(Next);}while(!Over&&Period==month&&Log.Count==log);
    }
    public void NextDecision(){
        int month=Period,news=News.Count(x=>x.Time<=Now);
        do{Advance(Next);}while(!Over&&Period==month&&News.Count(x=>x.Time<=Now)==news);
    }
}
