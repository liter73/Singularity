using static Singularity.Race.Calendar;
namespace Singularity.Race;
public static class Bot {
    public static void Act(World w,Firm f){
        foreach(var o in w.Market.Where(x=>x.Due>w.Now).OrderByDescending(x=>x.Limit)){
            Proposal best=null;double value=0;
            foreach(var spec in Presets.Concat(new Spec[]{new(12,768,35),new(20,1024,27),new(24,1024,32),new(32,1280,24)}).Concat(Presets.Take(2).Select(x=>x with{Public=true})).Concat(f.Models.Select(x=>x.Spec)).Distinct())
            foreach(int node in f.Hardware.Routes(w.Now)){
                var p=new Proposal(o.Id,spec,node,1000);
                var q=w.Price(f,p);
                if(q.Block!=""||q.Forecast<o.Pass-1)continue;
                int cap=o.Limit-(int)Math.Ceiling((100-q.Forecast)*o.ErrorCost);
                int ask=(int)Math.Floor(cap*f.Ask/500)*500;
                double chance=Math.Clamp((q.Forecast-o.Pass+2)/4,.05,1);
                double v=chance*ask-q.Cost;
                if(q.FreeCash<12000+f.Payroll() && chance<.75) continue;
                if(ask>=1000&&v>value){best=p with{Price=ask};value=v;}
            }
            if(best!=null)w.Submit(f,best);
        }
        // Compare avoided rentals over the remaining campaign to capital tied up.
        var h=f.Hardware;
        if(h.Bays[1]==null&&h.Orders.Count==0&&w.Period is >=2 and <30){
            double projected=h.CloudSpend*(35-w.Period)/(double)w.Period;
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
        PlanScience(w,f);
    }
    static void PlanScience(World w,Firm f){
        var last=f.Studies.LastOrDefault(x=>x.Data!=null);
        bool liquid=f.Cash>5*(12000+f.Payroll());
        // Seek a team when collaboration can still amortize; release idle contracts.
        int horizon=35-w.Period;
        int field=Enumerable.Range(0,3).OrderBy(i=>f.Models.Where(x=>x.Field==i)
            .Select(x=>x.Quality).DefaultIfEmpty(72).Max()+f.Studies.Count(p=>p.Field==i)*3).First();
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
        // Don't maintain a staff between projects when sales can't cover payroll.
        if(f.Team.Count>0&&f.Reports.Where(r=>r.Month>=w.Period-3).Sum(r=>r.Profit)<-f.Payroll())return;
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
        var options=graphs.Where(g=>CellGraph.Check(g)=="").Select(CellGraph.Normal).Where(g=>g!=null).Distinct()
            .Select(g=>new Spec(20,1024,30,false,g)).Where(s=>!f.Studies.Any(p=>p.Model==s&&p.Field==field))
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
