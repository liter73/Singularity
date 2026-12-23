using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Niches;
// The laboratory: studies, recipes, records and the arch-rival.
public static class LabTests {
    static int failed;
    static void Check(string name,Func<bool> test){
        bool ok;string why="";
        try{ok=test();}catch(Exception e){ok=false;why=" ("+e.GetType().Name+": "+e.Message+")";}
        if(!ok){failed++;Console.WriteLine("FAIL "+name+why);}
    }
    // Events have their own checks and would shift the dates of a training here.
    static World Fresh(int cash=2000000){var w=Session.New(73).Race;w.Eventful=false;w.Me.Cash=cash;return w;}
    static string Encode(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    static World Copy(World w)=>Session.Decode(Encode(w)).Race;
    static void Skip(World w,int months,int cash=2000000){for(int i=0;i<months;i++){w.Me.Cash=Math.Max(w.Me.Cash,cash);w.Advance(Month(w.Period+1));}}
    // Played once per date, then loaded from its save.
    static readonly Dictionary<(int,int),string> reached=new();
    static World Reach(int year,int month){
        if(!reached.TryGetValue((year,month),out var save)){var s=Fresh();while(s.Now<At(year,month,1))Skip(s,1);reached[(year,month)]=save=Encode(s);}
        var w=Session.Decode(save).Race;w.Me.Cash=5000000;return w;
    }
    static void Measure(World w,params object[] made)=>typeof(World).GetMethod("Judge",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(w,made);
    // Knows everything, so that recipes can be compared freely.
    static World Wise(int year=2024,int month=6){var w=Reach(year,month);for(int i=0;i<Topics.All.Length;i++){w.Me.Lab.Done[i]=1;w.Me.Lab.Part[i]=1;}return w;}
    static Net Made(World w,NetPlan plan,double power,string name="Проба"){
        var net=new Net{Plan=plan,Era=w.Era(),Name=name,Made=w.Period,Power=Enumerable.Range(0,6).Select(s=>(plan.Skills>>s&1)!=0?power:0).ToArray()};w.Me.Nets.Add(net);return net;
    }

    public static void Run(){
        failed=0;
        Check("35 studies in five branches, each explained",()=>Topics.All.Length==35&&Topics.Branches.Length==5&&Topics.All.All(t=>t.Name!=""&&t.Gives.Length>10&&t.Story.Length>10&&t.Work>0)&&Topics.All.Select(t=>t.Name).Distinct().Count()==35);
        Check("every study can be reached and needs come first in time",()=>{
            var known=new HashSet<int>();while(true){int before=known.Count;for(int i=0;i<Topics.All.Length;i++)if(Topics.All[i].Needs.All(known.Contains))known.Add(i);if(known.Count==before)break;}
            return known.Count==35&&Enumerable.Range(0,35).All(i=>Topics.All[i].Needs.All(n=>Topics.All[n].Paper<=Topics.All[i].Paper+400*Day));});
        Check("every part of a recipe that asks for a study names an existing one",()=>new[]{Recipes.Layers,Recipes.Focus,Recipes.Memory,Recipes.Length,Recipes.Press}.All(l=>l.All(v=>v.Topic<Topics.All.Length))&&Recipes.Polish.All(v=>v.Topic is >=0 and <35));

        Check("a study never takes longer or costs more than promised",()=>{
            var w=Fresh();int id=Topics.Stable,months=w.MonthsLeft(w.Me,id),cost=w.StudyCost(w.Me,id),before=w.Me.Lab.Spent;
            if(!w.Research(w.Me,id,true))return false;
            Skip(w,months);return w.Me.Lab.Knows(id)&&w.Me.Lab.Spent-before<=cost*1.01&&w.Me.Lab.Spent-before>cost*.5;});
        Check("a rush is faster and dearer, a calm pace is slower and cheaper",()=>{
            var w=Fresh();int id=Topics.Cards;w.SetPace(w.Me,0);int slow=w.MonthsLeft(w.Me,id),cheap=w.StudyCost(w.Me,id);w.SetPace(w.Me,2);
            return w.MonthsLeft(w.Me,id)<slow&&w.StudyCost(w.Me,id)>cheap;});
        Check("work done is kept when the lab switches",()=>{
            var w=Fresh();w.Research(w.Me,Topics.Cards,true);Skip(w,2);double part=w.Me.Lab.Part[Topics.Cards];w.Research(w.Me,Topics.People,true);Skip(w,1);
            return part>0&&w.Me.Lab.Part[Topics.Cards]>=part-.001&&w.Me.Lab.Plan[0]==Topics.People;});
        Check("the queue holds four and drops what lost its base",()=>{
            var w=Reach(2020,6);int[] line={Topics.Clean,Topics.Laws,Topics.Cards,Topics.People,Topics.Pupil};
            foreach(int id in line)w.Me.Lab.Part[id]=w.Me.Lab.Done[id]=0;w.Me.Lab.Plan.Clear();
            bool four=line.Take(4).All(id=>w.Research(w.Me,id))&&!w.Research(w.Me,line[4]);w.Drop(w.Me,Topics.Clean);
            return four&&w.Me.Lab.Plan.SequenceEqual([Topics.Cards,Topics.People]);});
        Check("closed and unripe studies are refused with a reason",()=>{
            var w=Fresh();return w.StudyBlock(w.Me,Topics.Experts)!=""&&!w.Research(w.Me,Topics.Experts,true)&&w.StudyBlock(w.Me,Topics.Orders)!=""&&w.StudyBlock(w.Me,99)!="";});
        Check("without money the lab waits and the studio lives on",()=>{
            var w=Fresh();w.Research(w.Me,Topics.Cards,true);w.Me.Cash=w.Me.Commitments()+100;int cash=w.Me.Cash;w.Advance(Month(1));return !w.Me.Closed&&w.Me.Lab.Part[Topics.Cards]<.1;});
        Check("a method costs less work once everybody uses it",()=>{var w=Fresh();double ahead=w.Effort(Topics.Cards);w.Now=At(2019,12,1);double fresh=w.Effort(Topics.Cards);w.Now=At(2023,1,1);return ahead>fresh&&fresh>w.Effort(Topics.Cards);});
        Check("specialists speed up their own branch most",()=>{
            var w=Fresh();var p=w.Applicants.First(x=>x.Role==1);return w.Hands(p,2)>w.Hands(p,0)&&w.Hands(p,0)>0;});

        Check("the first discovery is a secret until the paper",()=>{
            var w=Fresh();w.Me.Lab.Part[Topics.Pupil]=.97;w.Research(w.Me,Topics.Pupil,true);Skip(w,1);
            double fame=w.Me.Lab.Fame;bool secret=w.First(Topics.Pupil)?.Firm==w.Me.Name&&w.CanReveal(w.Me,Topics.Pupil);int open=w.OpenSince(Topics.Pupil);
            return secret&&open==Topics.All[Topics.Pupil].Paper&&w.Reveal(w.Me,Topics.Pupil)&&w.Me.Lab.Fame>fame+9&&w.OpenSince(Topics.Pupil)==w.Now&&!w.Reveal(w.Me,Topics.Pupil);});
        Check("late studios start with what is public",()=>{var w=Reach(2023,6);var late=w.Firms.Find(f=>f.Name=="Google"||f.Name=="Mistral AI"||f.Name=="Anthropic");return late==null||late.Lab.Knows(Topics.Clean)&&late.Lab.Knows(Topics.Cards);});
        Check("rivals study on their own",()=>Reach(2022,1).Firms.Skip(1).Any(f=>f.Lab.Done.Count(d=>d>0)>8));

        Check("a recipe needs its studies",()=>{
            var w=Fresh();var p=new NetPlan(1,Reading);
            return w.RecipeBlock(w.Me,p)==""&&w.RecipeBlock(w.Me,p with{Recipe=new(Layers:1)})!=""&&w.RecipeBlock(w.Me,p with{Recipe=new(Polish:1)})!=""&&w.RecipeBlock(w.Me,new(2,Reading))!=""&&w.RecipeBlock(w.Me,p with{Recipe=new(Mix:123)})!="";});
        Check("polish takes places, small models take no experts",()=>{
            var w=Wise();return w.PolishSlots(w.Me)==3&&w.RecipeBlock(w.Me,new(1,Talk){Recipe=new(Polish:7)})==""&&w.RecipeBlock(w.Me,new(1,Talk){Recipe=new(Polish:15)})!=""&&w.RecipeBlock(w.Me,new(0,Talk){Recipe=new(Layers:2)})!="";});
        Check("the even mix has ten parts and feeds every skill alike",()=>Enumerable.Range(1,63).All(s=>Recipes.Unpack(Recipes.Even(s)).Sum()==10&&Recipes.Whole(Recipes.Even(s,3))&&Recipes.Share(Recipes.Even(s,3),Recipes.Made)==3));
        Check("leaning towards code helps code and harms talk",()=>{
            var w=Wise();int both=Code|Talk,mix=Recipes.Pack([1,0,1,8,0,0]);var even=new NetPlan(1,both);var lean=even with{Recipe=new(Mix:mix)};
            return w.Strength(w.Me,lean,4)>w.Strength(w.Me,even,4)&&w.Strength(w.Me,lean,2)<w.Strength(w.Me,even,2);});
        Check("too much made data hurts",()=>{var w=Wise();double At3(int n)=>w.Strength(w.Me,new(1,Code){Recipe=new(Mix:Recipes.Even(Code,n))},4);return At3(3)>At3(0)&&At3(5)<At3(3);});
        Check("advice obeys the rules and its goals differ",()=>{
            foreach(var w in new[]{Fresh(),Reach(2021,6),Wise()})for(int skills=1;skills<64;skills++)for(int size=0;size<4;size++)for(int goal=0;goal<3;goal++){
                var p=w.Advise(w.Me,new(size,skills),goal);string block=w.RecipeBlock(w.Me,p);
                if(block!=""&&!(size>=2&&block.Contains("Сначала")))return false;
            }
            var wise=Wise();var cheap=wise.Predict(wise.Me,wise.Advise(wise.Me,new(1,Code),0));var top=wise.Predict(wise.Me,wise.Advise(wise.Me,new(1,Code),2));
            return top.Power[4]>cheap.Power[4]+3&&top.Cost>cheap.Cost;});
        Check("the breakdown adds up to the promise",()=>{var w=Wise();var p=w.Advise(w.Me,new(2,Code|Talk),2);return Math.Abs(w.Anatomy(w.Me,p,4).Sum(x=>x.Value)-w.Predict(w.Me,p).Power[4])<.001;});
        Check("three answers for every purpose, and the record one is the strongest",()=>{
            foreach(var w in new[]{Fresh(),Reach(2021,6),Reach(2023,6)})for(int n=-1;n<All.Length;n++){
                if(n>=0&&All[n].Era>w.Era())continue;int skills=n<0?Reading:All[n].Skills;
                var v=w.Variants(w.Me,skills,0,n);if(v.Length!=3||v.Any(p=>p.Skills!=skills||w.RecipeBlock(w.Me,p)!=""))return false;
                double Mean(NetPlan p)=>Enumerable.Range(0,6).Sum(s=>w.Strength(w.Me,p,s));
                if(Mean(v[2])<Mean(v[0])-.001||Mean(v[2])<Mean(v[1])-.001||w.TrainingCost(v[0],w.Me)>w.TrainingCost(v[2],w.Me))return false;
            }
            return true;});
        Check("every fix an engineer offers is allowed and makes the model stronger or cheaper",()=>{
            var w=Wise();foreach(int skills in new[]{Reading,Code,Talk|Teaching,Writing|Code|Acting}){
                var p=new NetPlan(1,skills){Recipe=new()};
                foreach(var tip in w.Tips(w.Me,p))if(tip.Fix!=null&&(w.RecipeBlock(w.Me,tip.Fix)!=""||Enumerable.Range(0,6).Sum(s=>w.Strength(w.Me,tip.Fix,s))<=Enumerable.Range(0,6).Sum(s=>w.Strength(w.Me,p,s))&&w.TrainingCost(tip.Fix,w.Me)>=w.TrainingCost(p,w.Me)))return false;
                if(w.Tips(w.Me,p).Count==0)return false;
            }
            return true;});
        Check("the result stays close to the promise",()=>{
            var w=Wise(2023,6);w.Me.Cash=3000000;var p=w.Advise(w.Me,new(1,Talk|Writing));var said=w.Predict(w.Me,p);if(!w.Train(w.Me,p,"Искра"))return false;
            Skip(w,said.Months);var net=w.Me.Nets[^1];return net.Name=="Искра"&&w.Me.Fresh==w.Me.Nets.Count-1&&Math.Abs(net.Power[2]-said.Power[2])<=said.Spread+Recipes.Combos.Sum(c=>c.Gain[2])&&net.Power[4]==0&&w.Review(w.Me,net).Count>0;});
        Check("a lucky pairing is remembered",()=>{
            var w=Wise(2023,6);w.Me.Cash=3000000;w.Me.Lab.Combos=0;var p=new NetPlan(1,Code){Recipe=new(Polish:4,Mix:Recipes.Pack([1,1,0,8,0,0]))};
            if((World.Pairings(p)&4)==0||!w.Train(w.Me,p))return false;Skip(w,w.Predict(w.Me,p).Months);return (w.Me.Lab.Combos&4)!=0&&w.Me.Nets[^1].Power[4]>w.Me.Nets[^1].Promise[4]-.5;});
        Check("each riddle has a recipe that solves it",()=>{
            // A light copy needs a teacher, so it is checked by its own rule.
            for(int i=0;i<Recipes.Combos.Length;i++){bool any=false;
                foreach(int size in new[]{0,1,2})foreach(int kind in new[]{0,1})for(int s=1;s<64&&!any;s++)foreach(int polish in new[]{0,1,4,8,16,33,32})foreach(int mix in new[]{0,Recipes.Pack([1,8,1,0,0,0]),Recipes.Pack([1,1,8,0,0,0]),Recipes.Pack([1,1,0,8,0,0]),Recipes.Pack([1,0,1,4,4,0]),Recipes.Pack([2,8,0,0,0,0])})
                    if(Recipes.Combos[i].Fits(new(size,s,0,kind),new(2,1,2,2,polish,1,mix)))any=true;
                if(!any)return false;}
            return true;});

        Check("the strongest model holds the record and brings fame",()=>{
            var w=Wise(2023,6);w.Me.Cash=9000000;double fame=w.Me.Lab.Fame;var p=w.Advise(w.Me,new(3,Code|Teaching),2);
            if(!w.Train(w.Me,p,"Гора"))return false;while(w.Me.Run!=null){if(w.Me.Run.Rest>0&&w.Period>=w.Me.Run.Check)w.Decide(w.Me,true);Skip(w,1,9000000);}
            return w.Crowns[4]?.Model=="Гора"&&w.Crowns[4].Firm==w.Me.Name&&w.Me.Lab.Fame>fame&&w.Records(w.Me)>=1;});
        Check("three records are a way to win",()=>{
            var w=Reach(2024,9);Made(w,new(3,Talk|Code|Writing),140);w.Me.Cash=900000;Measure(w,null,null);
            return w.Records(w.Me)==3&&w.ModelLead;});
        Check("overtaking the arch-rival takes a part of its trust",()=>{
            var w=Reach(2022,6);if(!w.Challenge("OpenAI")||w.Challenge("OpenAI"))return false;var foe=w.Foe();int n=Array.FindIndex(All,x=>x.Skills==Writing);
            foe.Trust[n]=.6;w.Me.Trust[n]=.3;Made(w,new(1,Writing),150);Measure(w,w.Me.Nets[^1],w.Me);
            return foe.Trust[n]<.55&&w.Me.Trust[n]>.35&&w.NemesisBlock(w.Firms.Last(f=>!f.Closed).Name)!="";});

        Check("a studio can be renamed and keeps its results",()=>{
            var w=Fresh(300000);w.Submit(w.Me,new(0,Presets[1],0,9000));w.Advance(12*Day);string old=w.Me.Name;int wins=w.Me.Wins;
            return World.NameBlock("OpenAI")!=""&&World.NameBlock(" ")!=""&&World.NameBlock(new string('я',30))!=""&&!w.Rename("OpenAI")&&w.Rename("Хуавей")&&w.Me.Name=="Хуавей"&&w.Me.Wins==wins&&w.Results.All(r=>r.Winner!=old&&r.Bids.All(b=>b.Name!=old));});
        Check("model names never repeat",()=>{var w=Reach(2024,6);return w.Firms.All(f=>f.Nets.Where(n=>n.Name!=null).GroupBy(n=>n.Name).All(g=>g.Count()==1));});
        Check("a reading model serves orders and products",()=>{
            var w=Fresh();var p=w.Advise(w.Me,new(1,Reading));w.Train(w.Me,p,"Чтец");Skip(w,w.Predict(w.Me,p).Months);
            var model=w.Me.Models.FirstOrDefault(m=>w.NetOf(w.Me,m.Spec)!=null);return model!=null&&w.NetOf(w.Me,model.Spec).Name=="Чтец"&&w.Market.Any(o=>w.Price(w.Me,new(o.Id,model.Spec,0,9000)) is {Reuse:true});});
        Check("an own model is accepted in an order, survives a save and gets an answer",()=>{
            var w=Fresh();if(!w.Train(w.Me,new(1,Reading),"Чтец"))return false;Skip(w,w.Predict(w.Me,new(1,Reading)).Months+1);
            var model=w.Me.Models.First(m=>w.NetOf(w.Me,m.Spec)!=null);
            var bid=w.Market.SelectMany(o=>Enumerable.Range(0,6).Select(n=>new Proposal(o.Id,model.Spec,n,(int)(o.Limit*.7)))).FirstOrDefault(b=>w.Price(w.Me,b).Block=="");
            if(bid==null||!w.Submit(w.Me,bid))return false;
            w=Copy(w);if(w.Me.Jobs.Single().Plan!=bid)return false;
            w.Advance(w.Tender(bid.RequestId).Due);return w.Results.Any(r=>r.Id==bid.RequestId&&r.Bids.Any(b=>b.Name==w.Me.Name));});
        Check("a made-up shape is still refused",()=>{
            var w=Fresh();return w.Price(w.Me,new(w.Market.First().Id,Presets[1] with{Tokens=100},0,9000)).Block=="Недопустимая схема";});

        Check("old campaigns keep their rules",()=>{
            var w=World.Start(73);w.Eras=true;while(w.Now<At(2021,1,1)){w.Me.Cash=Math.Max(w.Me.Cash,200000);w.Advance(Month(w.Period+1));}
            return !w.Labs&&w.Firms.All(f=>f.Lab.Done.All(d=>d==0)&&f.Nets.All(n=>n.Power==null))&&!w.Research(w.Me,0,true)&&w.Crowns.All(c=>c==null)&&!Copy(w).Labs;});
        Check("a save continues exactly like the game",()=>{
            var w=Reach(2021,3);w.Research(w.Me,w.SuggestTopic(w.Me),true);w.Train(w.Me,w.Advise(w.Me,new(1,Talk)),"Эхо");var copy=Copy(w);Skip(w,6);Skip(copy,6);return Encode(w)==Encode(copy);});
        Check("the engineer always has something to suggest",()=>{var w=Fresh();return w.SuggestTopic(w.Me)>=0&&Reach(2023,6) is var late&&late.SuggestTopic(late.Me)>=0;});
        if(failed>0)throw new Exception(failed+" laboratory checks failed");
        Console.WriteLine("Laboratory, recipes, records and names: passed");
    }
}
