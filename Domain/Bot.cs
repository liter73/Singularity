using static Singularity.Race.Calendar;
namespace Singularity.Race;
public static class Bot {
    public static void Act(World w,Firm f){
        w.PlanSales(f);w.PlanTraining(f);
        Operate(w,f);
    }
    // Everything except the niche market.
    public static void Operate(World w,Firm f){
        w.PlanService(f);
        PlanInfrastructure(w,f);
        w.GrowBot(f);
        // Some studios outgrow small orders and stop fighting for them on price.
        bool grown=w.Character(f)?.Floor>0&&w.Now-f.Joined>=730*Day;
        double eager=grown?Math.Max(f.Ask,w.Character(f).Floor):f.Ask;
        foreach(var o in w.Market.Where(x=>x.Due>w.Now).OrderByDescending(x=>x.Limit)){
            Proposal best=null;double value=0;
            var past=w.Results.Where(r=>r.Winner!="Нет победителя"&&Order(r.Id,w.Seed).Field==o.Field)
                .TakeLast(6).Select(r=>r.Bids.Single(x=>x.Name==r.Winner).Total/(double)w.Tender(r.Id).Limit).ToArray();
            var routes=f.Hardware.Routes(w.Now).ToArray();
            var options=Presets.Concat(o.Pass>=83||o.Context>1024?new[]{new Spec(24,1024,40),new Spec(36,1280,40),new Spec(32,1024,35)}:Array.Empty<Spec>()).Concat(new Spec[]{new(12,768,35),new(20,1024,27),new(24,1024,32),new(32,1280,24)}).Select(s=>s with{Context=o.Context})
                .Concat(Calendar.Weights.Where(x=>x.Date<=w.Now).Select(x=>x.Model)).Concat(f.Models.Where(x=>x.Field==o.Field).Select(x=>x.Spec))
                .Where(s=>s.Size<=o.MaxSize&&CellGraph.Span(s)>=o.Context).Distinct();
            foreach(var spec in options)
            foreach(int node in routes){
                var p=new Proposal(o.Id,spec,node,1000);
                var q=w.Price(f,p);
                if(q.Block!=""||q.Forecast<o.Pass-1)continue;
                int cap=o.Limit-(int)Math.Ceiling((100-q.Forecast)*o.ErrorCost);
                int ask=(int)Math.Floor(cap*eager/500)*500;
                if(!grown&&past.Length>=2&&w.Results.Count>=12){
                    int target=(int)Math.Floor((past.Average()*o.Limit-(100-q.Forecast)*o.ErrorCost)/500)*500;
                    ask=Math.Min(cap,Math.Max(q.Cost+1000,(ask+target)/2-(f.Wins<3?1500:0)));
                }
                double chance=Math.Clamp((q.Forecast-o.Pass+2)/4,.05,1);
                double v=chance*ask-q.Cost;
                if(q.FreeCash<f.Commitments()&&f.Forecast(w.Period)<q.Cost)continue;
                if(ask>=1000&&v>value){best=p with{Price=ask};value=v;}
            }
            if(best!=null&&w.Submit(f,best))
                w.Record(f,$"{o.Name} · {best.Spec.Label} · {f.Hardware.Get(best.Node,w.Now).Name} · по итогам {past.Length} торгов");
        }
        // Compare avoided rentals over the remaining campaign to capital tied up.
        var h=f.Hardware;
        if(h.Bays[1]==null&&h.Orders.Count==0&&w.Period>=2&&w.Period<Math.Min(w.Months-6,36)){
            double projected=h.CloudSpend*(w.Months-1-w.Period)/(double)w.Period;
            foreach(int id in new[]{3,1,0}){
                int price=Hardware.Price(id,w.Now);
                if(f.Cash-price<60000||projected*Math.Min(1,Hardware.Catalog[id].Speed/75)<price*.6)continue;
                if(w.Buy(f,1,id)){
                    w.Record(f,$"Оценка аренды до финала {projected:F0} $ · своя очередь за {price} $");
                    break;
                }
            }
        }
        Portfolio.Decide(w,f);
        if(w.Labs){w.PlanLab(f);w.Hire(f);}
        else if(f.Build==null)PlanScience(w,f);
    }
    static void PlanInfrastructure(World w,Firm f){
        int left=w.Months-w.Period;
        if(left<2||f.Cash<4*(12000+f.Payroll()))return;
        var h=f.Hardware;
        var longJob=w.Market.FirstOrDefault(o=>o.Context>1024&&o.Due>w.Now);
        var local=h.Bays.Where(x=>x!=null).Select(x=>Hardware.Catalog[x.Model]).ToArray();
        // Compare a new server to historical rental burn and unserved long-document work.
        if(longJob!=null&&w.Now-f.Joined>=90*Day&&left>=5&&h.Orders.Count==0&&local.All(x=>x.Gpu=="V100")){
            int target=w.Now>=Hardware.Catalog[4].Release&&h.CloudSpend>200000&&f.Cash>650000?4:2;
            int price=Hardware.Price(target,w.Now);
            double avoided=h.CloudSpend/Math.Max(1,(w.Now-f.Joined)/(30d*Day))*left;
            int missed=w.Results.TakeLast(12).Count(r=>Order(r.Id,w.Seed).Due>=f.Joined&&Order(r.Id,w.Seed).Context>1024&&!r.Bids.Any(b=>b.Name==f.Name));
            if(f.Cash>price+Hardware.PowerCost+10*(12000+f.Payroll())&&avoided+missed*longJob.Limit*.35*left/4>price*.65){
                int bay=h.Bays[1]==null?1:h.Bays[0]==null?0:1;
                if(f.Available(bay*2,w.Now)==w.Now){
                    if(!h.Power)w.Upgrade(f,true);
                    if(h.Bays[bay]!=null)w.Sell(f,bay);
                    if(w.Buy(f,bay,target))w.Record(f,$"Оценка аренды {avoided:F0} $ · пропущено архивных заказов {missed}");
                }
            }
        }
        if(f.Active()!=null||f.Build!=null)return;
        // Score only presently feasible plans. The controller cannot see competing bids.
        var feasible=from id in Enumerable.Range(0,Methods.All.Length)
            from n in h.Routes(w.Now)
            let plan=w.PlanTool(f,id,n)
            where plan.Block==""&&plan.Job.Cost<f.Cash/6
            let need=id>=3?id switch{
                3=>w.Market.Count(),4=>f.Trials.Count+f.Studies.Count,5=>f.Models.Count(m=>m.Spec.Public),
                6=>f.Models.Select(m=>m.Field).Distinct().Count(),7=>f.Products.Where(p=>p.Key%3==0).Sum(p=>p.Accounts.Count)/20,
                8=>f.Clients.Count,9=>f.App==null?1:0,10=>f.ServiceHistory.Count/3,11=>f.Products.Count,_=>0}:
                id==Methods.Lora?f.Models.Count(m=>m.Spec.Public)+w.Market.Count(o=>o.MaxSize>=Calendar.XL.Size&&Calendar.Available(Calendar.XL,w.Now)):
                id==Methods.Flash?(longJob==null?0:longJob.Context/1024):
                f.Trials.Count(t=>t.Percent==100)+f.Studies.Count/3
            let value=(id<3?need*left*320:id switch{3=>need*left*140,4=>need*450,5=>need*450,6=>need*800+f.Products.Count*200,7=>need*40*left,8=>need*36*left,9=>need*2000+f.ServiceHistory.Count*500,10=>need*750,11=>need*18*left,_=>0})-plan.Job.Cost-(plan.Job.End-w.Now)/(double)Day*80
            orderby value descending select (id,n,value);
        var first=feasible.FirstOrDefault();
        if(first.value>0&&w.Implement(f,first.id,first.n))
            w.Record(f,"Выбор метода · "+Methods.All[first.id].Name+" · оценка выгоды "+(int)first.value+" $");
    }
    static void PlanScience(World w,Firm f){
        var last=f.Studies.LastOrDefault(x=>x.Data!=null);
        bool liquid=f.Cash>5*(12000+f.Payroll());
        // Seek a team when collaboration can still amortize; release idle contracts.
        int horizon=w.Months-1-w.Period;
        int field=Enumerable.Range(0,3).OrderBy(i=>f.Models.Where(x=>x.Field==i)
            .Select(x=>x.AtMonth(w.Period)).DefaultIfEmpty(72).Max()+f.Studies.Count(p=>p.Field==i)*3).First();
        int outreach=f.Studies.Count(p=>p.Submitted>0);
        bool hiring=f.Team.Count==0&&horizon>=5&&f.Cash>150000;
        if(last!=null&&last.Submitted==0&&liquid&&last.Mean()<=last.Radius()){
            bool recruit=hiring&&outreach<3;
            bool replicate=w.Papers().Any(p=>p.Author!=f.Name&&p.Model==last.Model&&p.Field==last.Field);
            if((recruit||replicate||last.Mean() < -last.Radius()&&outreach<5)&&w.Release(f,last.Id))
                w.Record(f,replicate?"Открываем повторную проверку":recruit?"Публикуем для привлечения специалистов":"Делимся отрицательным результатом");
        }
        if(f.Active()==null){
            foreach(var c in f.Team.Where(c=>!c.Leaving).ToArray())
                if(!liquid||horizon<3||last!=null&&last.Crew.Contains(c.Person.Id))w.Notice(f,c.Person.Id);
        }
        if(!liquid||horizon<2)return;
        var routes=f.Hardware.Routes(w.Now).Where(n=>n is not (1 or 4)).ToArray();
        if(routes.Length==0)return;
        int node=routes.OrderBy(n=>f.Available(n,w.Now)+f.Hardware.Get(n,w.Now).Minutes(Presets[1],22)).First();
        // Spend on a fresh production run only after reading evidence available to this firm.
        var pick=w.Evidence(f).Where(p=>!f.Models.Any(m=>m.Spec==p.Model&&m.Field==p.Field)
            &&!f.Trials.Any(t=>t.Model==p.Model&&t.Field==p.Field))
            .Select(p=>(Study:p,Value:w.Prior(f,p.Model,p.Field).Score-.25*p.Radius()))
            .OrderByDescending(x=>x.Value).FirstOrDefault();
        if(pick.Study!=null&&pick.Value>Science.Base(pick.Study.Model,pick.Study.Field)-1
            &&f.Available(node,w.Now)<w.Now+8*Day&&w.Experiment(f,pick.Study.Model,pick.Study.Field,node,5000,true)){
            w.Record(f,$"Полный запуск · автор серии {pick.Study.Author} · оценка с учётом риска {pick.Value:F1}%");
            return;
        }
        if(f.Active()!=null||horizon<3)return;
        if(f.Cash<10*(12000+f.Payroll())&&w.Quarter(f)<36000)return;
        // Don't maintain a staff between projects when sales can't cover payroll.
        if(f.Team.Count>0&&w.Quarter(f)<-f.Payroll()){
            foreach(var c in f.Team.Where(c=>!c.Leaving).ToArray())w.Notice(f,c.Person.Id);
            return;
        }
        if(hiring&&f.Bids.Count==0){
            var person=w.Applicants.OrderByDescending(x=>(x.Interest==field?1:0)+(x.Role==0?2:0)+x.Years*.18-x.Ask/8500d).FirstOrDefault();
            if(person!=null)w.OfferJob(f,person.Id,person.Ask+100*(1+Math.Min(8,f.Wins/5)));
        }
        if(f.Available(node,w.Now)>w.Now+14*Day)return;
        if(f.Bids.Count>0&&f.Team.Count==0&&w.Period>0)return;
        // Mutate the cell of a previously measured design. The planner has no access to Truth.
        var parent=f.Models.Where(x=>x.Field==field&&x.Spec.Graph!=null).OrderByDescending(x=>x.Quality).FirstOrDefault()?.Spec.Graph??CellGraph.Standard;
        var graphs=new List<string>{CellGraph.Parallel,CellGraph.Hybrid,CellGraph.Local};
        foreach(char op in "ACL")for(int id=1;id<=2;id++)
            graphs.Add(CellGraph.Change(parent,id,op));
        graphs.AddRange(w.Papers().Where(x=>x.Field==field).Select(x=>x.Model.Graph));
        if(f.Installed[Methods.Gqa]>0)graphs.Add(CellGraph.Grouped);
        var options=graphs.Where(g=>CellGraph.Check(g)=="").Select(CellGraph.Normal).Where(g=>g!=null).Distinct()
            .Select(g=>new Spec(20,1024,30,false,g,w.Period>=36&&g==CellGraph.Grouped?4096:1024)).Where(s=>!f.Studies.Any(p=>p.Model==s&&p.Field==field))
            .Select(s=>(Model:s,Eval:w.Prior(f,s,field),Plan:w.Design(f,s,field,3,node)))
            .Where(x=>x.Plan.Block=="").OrderByDescending(x=>x.Eval.Score+.1*x.Eval.Width-(x.Plan.End-w.Now)/(double)Day*.08).FirstOrDefault();
        if(options.Model!=null&&w.Investigate(f,options.Model,field,3,node)){
            w.Record(f,$"Проверяем {Areas[field]} · оценка {options.Eval.Score:F1} ± {options.Eval.Width:F1} п.п. · свободный бюджет {f.Cash} $");
            return;
        }
        var h=f.Hardware;
        if(h.Bays[0]?.Model==h.Bays[1]?.Model&&h.Bays[0]!=null&&!h.Fabric&&Hardware.Catalog[h.Bays[0].Model].Cards==8
            &&h.LocalHours>1000&&horizon>6)w.Upgrade(f,false);
    }
}
