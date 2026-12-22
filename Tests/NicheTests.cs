using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Niches;
public static class NicheTests {
    static int failed;
    static void Check(string name,Func<bool> test){
        bool ok;string why="";
        try{ok=test();}catch(Exception e){ok=false;why=" ("+e.GetType().Name+")";}
        if(!ok){failed++;Console.WriteLine("FAIL "+name+why);}
    }
    static Niche Get(string name)=>All.Single(n=>n.Name==name);
    static int Id(string name)=>Array.IndexOf(All,Get(name));
    // A studio that has reached the given date with money to spend. Played once per date, then loaded from its save.
    static readonly Dictionary<int,string> reached=new();
    static World At(int year,int month,int cash=900000){
        int goal=Calendar.At(year,month,1);
        if(!reached.TryGetValue(goal,out var save)){
            var start=World.Start(73);start.Eras=true;
            while(start.Now<goal){start.Me.Cash=Math.Max(start.Me.Cash,200000);start.Advance(Month(start.Period+1));}
            reached[goal]=save=Encode(start);
        }
        var w=Session.Decode(save).Race;w.Me.Cash=cash;return w;
    }
    static string Encode(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    static double Worth(string niche,int size,int skills,double level,double trust=.5,int tone=0)=>
        Niches.Worth(Get(niche),new NetPlan(size,skills),_=>level,trust,tone);
    static World Ready(int year,int month,NetPlan plan){
        var w=At(year,month);w.Me.Nets.Add(new Net{Plan=plan,Era=w.Era()});return w;
    }
    static void Skip(World w,int months){for(int i=0;i<months;i++)w.Advance(Month(w.Period+1));}

    public static void Run(){
        failed=0;
        // Every niche weighs the same factor in its own way.
        Check("automation punishes a slow model harder than study does",()=>
            Worth("Автоматизация работы",2,Reading|Code|Acting,90)/Worth("Автоматизация работы",0,Reading|Code|Acting,90)+.1<
            Worth("Учёба",2,Talk|Teaching,90)/Worth("Учёба",0,Talk|Teaching,90));
        Check("programmers forgive errors less than people who chat",()=>
            Worth("Программирование",1,Code,Get("Программирование").Enough-8)/Worth("Программирование",1,Code,Get("Программирование").Enough)<
            Worth("Общение",1,Talk,Get("Общение").Enough-8)/Worth("Общение",1,Talk,Get("Общение").Enough));
        Check("a known name matters more to support desks than to writers",()=>
            Worth("Поддержка клиентов",1,Reading|Talk,90,1)/Worth("Поддержка клиентов",1,Reading|Talk,90,0)>
            Worth("Тексты",1,Writing,90,1)/Worth("Тексты",1,Writing,90,0));
        Check("quality past enough adds almost nothing for chat",()=>
            Worth("Общение",1,Talk,95)<1.1*Worth("Общение",1,Talk,Get("Общение").Enough));
        Check("skills nobody asked for add nothing",()=>
            Worth("Общение",1,Talk|Code|Writing,80)==Worth("Общение",1,Talk,80));
        Check("one skill out of four is worth little to an all-in-one buyer",()=>
            Worth("Всё в одном",1,Talk,85)<.35*Worth("Всё в одном",1,Get("Всё в одном").Skills,85));

        // Costs.
        Check("each extra skill adds a quarter of the price",()=>{
            var w=At(2023,1);return w.TrainingCost(new(2,Talk))==300000&&w.TrainingCost(new(2,Reading|Writing|Talk|Teaching|Code))==600000;});
        Check("a light version costs half and needs an own large model",()=>{
            var w=At(2023,1);var light=new NetPlan(0,Talk,0,1);
            bool alone=w.TrainingBlock(w.Me,light)!="";
            w.Me.Nets.Add(new Net{Plan=new(2,Talk|Code),Era=w.Era()});
            return alone&&w.TrainingBlock(w.Me,light)==""&&w.TrainingCost(light)==12500;});
        Check("the same size spread over more skills is weaker in each",()=>{
            var w=At(2023,1);double q(int skills)=>w.Quality(new Net{Plan=new(1,skills),Era=2},Talk);
            return q(Talk)>q(Talk|Code)&&q(Talk|Code)>q(Talk|Code|Writing);});

        // Eras.
        Check("campaigns without eras keep the old rules",()=>{
            var w=World.Start();w.Advance(Month(24));return w.TrainingBlock(w.Me,new(0,Writing))!=""&&w.Fade()==1&&w.Firms.All(f=>f.Nets.Count==0&&f.Run==null);});
        Check("eras open on their historical dates",()=>{
            int E(int y,int m,int d)=>new World{Now=Calendar.At(y,m,d),Eras=true}.Era();
            return E(2020,6,10)==0&&E(2020,6,11)==1&&E(2022,11,29)==1&&E(2022,11,30)==2&&E(2023,11,6)==3;});
        Check("code cannot be trained in the era of texts",()=>{
            var w=At(2020,7);return w.TrainingBlock(w.Me,new(0,Code))!=""&&w.TrainingBlock(w.Me,new(0,Writing))=="";});
        Check("a hint appears three months before an era",()=>{
            var w=At(2022,8);bool early=w.Log.Any(l=>l.Text.Contains("новая эпоха"));int count=w.Log.Count(l=>l.Text.Contains("новая эпоха"));
            Skip(w,1);return early&&w.Log.Count(l=>l.Text.Contains("новая эпоха"))==count+1;});
        Check("an old model falls behind the new era",()=>{
            var w=At(2023,8);return w.Quality(new Net{Plan=new(1,Talk),Era=1},Talk)==w.Quality(new Net{Plan=new(1,Talk),Era=2},Talk)-6;});
        Check("the first market halves by the end",()=>{
            var w=At(2023,12);double late=w.Fade();return At(2020,5).Fade()==1&&late<.75&&late>=.5;});
        Check("open weights arrive nine months later at 40 % of the price",()=>{
            var w=At(2023,1);var open=new NetPlan(1,Talk,0,2);bool before=w.TrainingBlock(w.Me,open)!="";
            Skip(w,8);w.Me.Cash=900000;return before&&w.TrainingBlock(w.Me,open)==""&&w.TrainingCost(open)==36000;});

        // A large model is paid in two parts and waits for a decision.
        var big=new NetPlan(2,Talk);
        Check("a large model takes 30 % first",()=>{
            var w=At(2023,1);return w.Train(w.Me,big)&&w.Me.Cash==900000-90000&&w.Me.Run.Rest==210000;});
        Check("training waits at the check until a decision",()=>{
            var w=At(2023,1);w.Train(w.Me,big);Skip(w,3);w.Me.Cash=900000;Skip(w,1);
            return w.Me.Nets.Count==0&&w.Me.Run?.Rest==210000;});
        Check("no decision is possible before the check",()=>{
            var w=At(2023,1);w.Train(w.Me,big);return !w.Decide(w.Me,true)&&!w.Decide(w.Me,false);});
        Check("stopping loses only the first part",()=>{
            var w=At(2023,1);w.Train(w.Me,big);Skip(w,1);int cash=w.Me.Cash;return w.Decide(w.Me,false)&&w.Me.Cash==cash&&w.Me.Run==null&&w.Me.Nets.Count==0;});
        Check("paying the rest finishes the model two months later",()=>{
            var w=At(2023,1);w.Train(w.Me,big);Skip(w,1);int cash=w.Me.Cash;
            if(!w.Decide(w.Me,true)||w.Me.Cash!=cash-210000)return false;
            Skip(w,1);if(w.Me.Nets.Count!=0)return false;Skip(w,1);return w.Me.Nets.Count==1&&w.Me.Run==null;});
        Check("a small model has no surprises",()=>{
            var w=At(2023,1);return w.Train(w.Me,new(0,Talk))&&w.Me.Cash==875000&&w.Me.Run.Rest==0&&!w.Train(w.Me,new(0,Code));});
        Check("training needs the full price in cash",()=>{
            var w=At(2023,1,200000);return w.TrainingBlock(w.Me,big)!=""&&!w.Train(w.Me,big)&&w.Me.Cash==200000;});

        // Sales.
        int chat=Id("Общение");
        Check("sales start next month and are paid after it",()=>{
            var w=Ready(2023,1,new(0,Talk));if(!w.Offer(w.Me,chat,0,6))return false;
            Skip(w,1);var bill=w.Me.Listings[0].Bill;int before=w.Me.Ledger.Where(l=>l.Text.Contains("Общение")).Sum(l=>l.Sum);
            Skip(w,1);return bill.Clients>0&&before==0&&w.Me.Ledger.Where(l=>l.Text.Contains("Общение")).Sum(l=>l.Sum)==bill.Profit&&bill.Sales==bill.Clients*6;});
        Check("a dearer model loses buyers, though not at once",()=>{
            int[] Path(int raise){
                var w=Ready(2023,1,new(0,Talk));foreach(var f in w.Firms.Skip(1))f.Closed=true;
                w.Offer(w.Me,chat,0,5);Skip(w,6);w.Offer(w.Me,chat,0,5+raise);
                return Enumerable.Range(0,6).Select(_=>{Skip(w,1);return w.Me.Listings[0].Bill.Clients;}).ToArray();
            }
            var same=Path(0);var up=Path(5);return up[0]<same[0]&&up[5]<up[0]&&up[0]>same[0]/2;});
        Check("a model without the right skill cannot be offered",()=>{
            var w=Ready(2023,1,new(0,Code));return !w.Offer(w.Me,chat,0,6);});
        Check("a niche of a future era is closed",()=>{
            var w=Ready(2023,1,new(1,Reading|Code|Acting));return !w.Offer(w.Me,Id("Автоматизация работы"),0,60);});
        Check("leaving frees the niche",()=>{
            var w=Ready(2023,1,new(0,Talk));w.Offer(w.Me,chat,0,6);Skip(w,2);return w.Leave(w.Me,chat)&&w.Me.Listings.Count==0&&!w.Leave(w.Me,chat);});
        Check("trust grows faster for a studio known for one niche",()=>{
            double Trust(bool wide){
                var w=Ready(2023,1,new(2,Reading|Writing|Talk|Teaching|Code));w.Offer(w.Me,chat,0,9);
                if(wide)foreach(string n in new[]{"Учёба","Тексты","Всё в одном"})w.Offer(w.Me,Id(n),0,14);
                Skip(w,6);return w.Me.Trust[chat];
            }
            return Trust(false)>Trust(true)&&Trust(true)>.3;});
        Check("the third niche and every next one need a dearer department",()=>{
            var w=Ready(2023,1,new(2,Reading|Writing|Talk|Teaching|Code));
            foreach(string n in new[]{"Общение","Учёба","Тексты","Всё в одном"})w.Offer(w.Me,Id(n),0,14);
            Skip(w,1);return w.Me.Listings.Select(l=>l.Bill.Desk).SequenceEqual(new[]{4000,4000,7000,10000});});
        Check("a studio in many niches never earns full trust",()=>{
            var w=Ready(2023,1,new(2,Reading|Writing|Talk|Teaching|Code));w.Offer(w.Me,chat,0,9);
            foreach(string n in new[]{"Учёба","Тексты","Всё в одном"})w.Offer(w.Me,Id(n),0,14);
            w.Me.Trust[chat]=.95;Skip(w,1);bool falls=w.Me.Trust[chat]<.95;Skip(w,14);return falls&&Math.Abs(w.Me.Trust[chat]-.7)<.001;});
        Check("investors do not pay for sales eaten by servers",()=>{
            var w=Ready(2023,1,new(0,Talk));w.Offer(w.Me,chat,0,6);Skip(w,4);
            return w.Me.NetSales()==w.Me.MonthlySales()-w.Me.Listings[0].Last.Serving&&w.Me.NetSales()<w.Me.MonthlySales();});
        Check("the character splits chat buyers",()=>{
            double Clients(int mine,int rival){
                var w=Ready(2023,1,new(0,Talk,mine));foreach(var f in w.Firms.Skip(2))f.Closed=true;
                var o=w.Firms[1];o.Nets.Clear();o.Listings.Clear();o.Run=null;o.Nets.Add(new Net{Plan=new(0,Talk,rival),Era=2});
                w.Offer(w.Me,chat,0,6);w.Offer(o,chat,0,6);Skip(w,1);return w.Me.Listings[0].Bill.Clients;
            }
            return new[]{1,2}.Any(t=>Clients(t,0)!=Clients(0,0));});

        // Whole campaigns.
        World full=null;
        Check("every dollar is in the ledger",()=>(full=Season(73)).Firms.All(f=>f.Cash==300000+f.Ledger.Sum(l=>l.Sum)));
        Check("rivals use the new market",()=>full.Firms.Skip(1).Count(f=>f.Listings.Count>0||f.Nets.Count>0)>=4);
        Check("a niche never sells to more people than it has",()=>{
            var w=World.Start(74);w.Eras=true;bool ok=true;
            while(!w.Over){Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));w.Me.Cash=Math.Max(w.Me.Cash,100000);
                for(int i=0;i<All.Length;i++)ok&=w.Firms.Sum(f=>f.Listings.Where(l=>l.Niche==i).Sum(l=>l.Bill?.Clients??0))<=w.NicheSize(i,w.Period);}
            return ok;});
        Check("a save in the middle plays out the same",()=>{
            var a=World.Start(75);a.Eras=true;a.Advance(Month(50));
            var b=Session.Decode(Encode(a)).Race;a.Advance(Month(60));b.Advance(Month(55)+77);b.Advance(Month(60));return Encode(a)==Encode(b);});
        if(failed>0)throw new Exception(failed+" niche checks failed");
        Console.WriteLine("Niches: weights, costs, eras, training and sales passed");
    }
    static World Season(int seed){
        var w=World.Start(seed);w.Eras=true;Bot.Act(w,w.Me);
        while(!w.Over){w.Advance(Month(w.Period+1));if(w.Period<w.Months)Bot.Act(w,w.Me);}
        return w;
    }
}
