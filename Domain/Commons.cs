namespace Singularity;

// What strangers may do with a published model.
public enum Licence{Closed,Study,Terms,Free}
public record Deal(string Name,string About,string Real,double Crowd);
// An open model of a laboratory that is no rival in the game. Dream marks the ones nobody has made yet.
public record Gift(string Author,string Name,int From,Licence Licence,double Size,int Home,string Real,bool Dream=false,params (int Knob,int Level)[] Set);
public static class Commons {
    public static readonly Deal[] Deals={
        new("Закрытая","Модель есть только у вас.","",0),
        new("Для учёных","Модель можно изучать, но нельзя продавать. Соперникам она не поможет, разработчиков придёт мало.","Так вышла первая LLaMA в феврале 2023 года.",.25),
        new("С условиями","На модели можно строить свои. Учить по её ответам чужие модели нельзя, а крупные компании платят вам.","Так вышла Llama 2: компании, у которых больше 700 млн пользователей, спрашивают разрешения.",.8),
        new("Свободная","Можно всё: продавать, переделывать и учить по ней другие модели.","Так выпускают свои модели Mistral AI, DeepSeek и Alibaba.",1)};
    static (int,int)[] Chat(int memory,int raters,int attention=0)=>[(Knobs.Context,memory),(Knobs.Raters,raters),(Knobs.Attention,attention),(Knobs.Optimizer,1),(Knobs.Digits,2),(Knobs.Clean,6)];
    static (int,int)[] Mind(int memory,int experts,params (int,int)[] more)=>[(Knobs.Context,memory),(Knobs.Raters,5),(Knobs.Attention,3),(Knobs.Optimizer,1),(Knobs.Digits,2),(Knobs.Clean,7),(Knobs.Experts,experts),(Knobs.Tasks,5),(Knobs.Thinking,4),(Knobs.Volume,6),..more];
    // Names, dates, sizes and licences are real until the end of 2026.
    public static readonly Gift[] Gifts=[
        new("EleutherAI","GPT-J",Dates.At(2021,6),Licence.Free,6,0,"6 млрд параметров, лицензия Apache 2.0.",false,(Knobs.Context,2),(Knobs.Clean,5)),
        new("BigScience","BLOOM",Dates.At(2022,7),Licence.Terms,176,0,"Её делали больше тысячи учёных. Лицензия запрещает вредное применение.",false,(Knobs.Context,2),(Knobs.Words,5),(Knobs.Clean,5)),
        new("Meta","LLaMA",Dates.At(2023,2),Licence.Study,65,0,"Только для учёных. Через неделю копии разошлись по сети.",false,(Knobs.Context,2),(Knobs.Volume,6),(Knobs.Clean,6),(Knobs.Digits,2)),
        new("Meta","Llama 2",Dates.At(2023,7),Licence.Terms,70,0,"Первая сильная модель, на которой разрешили зарабатывать.",false,Chat(3,5,3)),
        new("Meta","Llama 3",Dates.At(2024,4),Licence.Terms,70,0,"70 млрд параметров и в семь раз больше текстов, чем у прошлой.",false,[..Chat(4,6,3),(Knobs.Volume,8)]),
        new("Microsoft","Phi-3 mini",Dates.At(2024,4),Licence.Free,3.8,3,"Маленькая модель, выученная на учебниках. Лицензия MIT.",false,[..Chat(3,4),(Knobs.Synthetic,4),(Knobs.Squeeze,2)]),
        new("Meta","Llama 3.1",Dates.At(2024,7),Licence.Terms,405,0,"Самая большая открытая модель своего времени.",false,[..Chat(8,6,3),(Knobs.Volume,7)]),
        new("Meta","Llama 3.2 с картинками",Dates.At(2024,9),Licence.Terms,90,1,"Видит фотографии и читает графики.",false,[..Chat(8,6,3),(Knobs.Images,2)]),
        new("Meta","Llama 3.2 для телефона",Dates.At(2024,9),Licence.Terms,3,4,"3 млрд параметров, работает без сети.",false,[..Chat(4,5,3),(Knobs.Squeeze,2)]),
        new("Alibaba","Qwen3",Dates.At(2025,4),Licence.Free,235,0,"Сама решает, думать долго или отвечать сразу. Лицензия Apache 2.0.",false,Mind(8,4)),
        new("Alibaba","Qwen3.5",Dates.At(2026,2),Licence.Free,397,0,"Одна сеть для слов и картинок.",false,Mind(9,5,(Knobs.Images,2),(Knobs.Fusion,1),(Knobs.Act,1))),
        new("Alibaba","Qwen3.5 для телефона",Dates.At(2026,3),Licence.Free,4,4,"4 млрд параметров, лицензия Apache 2.0.",false,Mind(5,0,(Knobs.Squeeze,2),(Knobs.Voice,1))),
        new("Alibaba","Qwen3.8",Dates.At(2026,8),Licence.Terms,2_400,0,"2,4 трлн параметров, своя лицензия с условиями.",false,Mind(10,6,(Knobs.Act,2),(Knobs.Images,2))),
        new("Meta","Muse Glimmer",Dates.At(2026,8),Licence.Free,30,2,"30 млрд параметров, помещается в одну видеокарту.",false,Mind(7,0,(Knobs.Squeeze,2),(Knobs.Act,1))),
        new("Сообщество","Общая модель",Dates.At(2027,9),Licence.Free,6_000,0,"Догадка игры: тысяча лабораторий учит одну модель вместе.",true,Mind(10,6,(Knobs.Act,2),(Knobs.Images,2),(Knobs.Voice,2),(Knobs.Fusion,1))),
        new("Сообщество","Карманная модель",Dates.At(2028,5),Licence.Free,9,4,"Догадка игры: личный помощник без компаний и облаков.",true,Mind(7,0,(Knobs.Squeeze,2),(Knobs.Voice,2),(Knobs.Act,1))),
        new("Сообщество","Общая модель 2",Dates.At(2029,6),Licence.Free,22_000,0,"Догадка игры: открытые модели почти догнали закрытые.",true,Mind(11,7,(Knobs.Act,2),(Knobs.Images,3),(Knobs.Voice,2),(Knobs.Video,2),(Knobs.Fusion,1)))];
    public static Design Plan(Gift g){
        int size=(int)Math.Round(Knobs.SizeSteps*Math.Log(g.Size/Rules.Smallest)/Math.Log(Rules.Largest/Rules.Smallest));
        // The usual build for such a size, then what the model is known for.
        int Close(IEnumerable<double> all,double want)=>all.Select((v,i)=>(Off:Math.Abs(Math.Log2(v/want)),i)).Min().i;
        var d=Design.Basic(size).With(Knobs.Depth,Close(Knobs.Layers,Rules.BestDepth(g.Size))).With(Knobs.Words,Math.Clamp((int)Math.Round(1+.75*Rules.Rank(g.Size)),0,6)).With(Knobs.Home,g.Home);
        foreach(var (knob,level) in g.Set)d=d.With(knob,level);
        return d;
    }
    // People who try open models. Few in 2019, millions ten years later.
    public static double Makers(int month)=>20_000_000/(1+3_999*Math.Exp(-.95*month/12));
    // A copy at home costs a company its own work, on a device it is almost free.
    public const double Handy=.4,Ready=.5;
    public const double Fee=.1,Quiet=1_000_000; // the part an author takes from a studio with more clients than this
    public const int Finds=6;
    // An open laboratory sells help to those who run its models at home. Dues are what large companies owe any author.
    public const double Help=.2,Dues=.03;
    // Dollars a month from everybody who has built a business on the models of an open laboratory: hosting, lessons, urgent repairs.
    public static double Care(int month)=>5*Math.Exp(.3*month/12);
    // What investors pay for one developer who builds on the models of a studio. The whole field grows dearer.
    public static double Worth(int month)=>30*Math.Exp(.35*month/12);
}
public sealed partial class Model {
    public Licence Open {get;set;}
    public Licence Wish {get;set;} // the licence it will be released with
    public int Opened {get;set;}
    public double Fans {get;set;} // developers who use it
    public int Finds {get;set;} // improvements by strangers
    public string Owner {get;set;} // author, when the studio only took the model
    public double[] Fixes {get;set;} // points added after the release
    [System.Text.Json.Serialization.JsonIgnore] public bool Own=>Owner==null;
}
public sealed partial class Studio {
    public int Applause {get;set;}=-99;
    public double Fans()=>Models.Sum(m=>m.Fans);
    [System.Text.Json.Serialization.JsonIgnore] public IEnumerable<Model> Made=>Models.Where(m=>m.Own);
}
public sealed partial class World {
    public List<Model> Commons {get;set;}=new();
    public record Shared(Model Model,string Author,Studio Studio);
    // Every open model of the world, also of studios that have closed.
    public IEnumerable<Shared> Library()=>Commons.Select(m=>new Shared(m,m.Owner,null)).Concat(Studios.SelectMany(s=>s.Made.Where(m=>m.Open!=Licence.Closed).Select(m=>new Shared(m,s.Name,s))));
    public string OpenBlock(Studio s,Model m,Licence to)=>!Trading(s)?"Партия завершена":!m.Own?"Это чужая модель":m.Out<0?"Сначала выпустите модель":m.Open!=Licence.Closed?"Модель уже открыта, вернуть её нельзя":to==Licence.Closed?"Выберите, что будет можно":"";
    public bool Release(Studio s,Model m,Licence to){
        if(OpenBlock(s,m,to)!="")return false;
        bool best=Library().Where(x=>x.Model.Home==m.Home).All(x=>Appeal(x.Model)<Appeal(m));
        m.Open=to;m.Opened=Month;m.Fans=0;frees=null;
        // Fame comes once a year, however many models are opened.
        if(best&&to!=Licence.Study&&Month-s.Applause>=12){s.Applause=Month;s.Fame++;s.Trust=Math.Min(1,s.Trust+(to==Licence.Free?.015:.01));}
        Tell(s,$"{s.Name} открывает модель «{m.Name}»: {Singularity.Commons.Deals[(int)to].Name.ToLower()}."+(best?$" Это лучшая открытая модель {Market.Where[m.Home]}.":""),false,Topic.Release);
        return true;
    }
    // What a year with this licence does to the income of a studio: some of its buyers take the free copy.
    public (double Before,double After) OpenCost(Studio s,Model m,Licence to){
        double Year()=>Outlook(s,OnSale(s)).Sum(l=>l.Later*l.Pick.Pay);
        double before=Year();if(m.Open!=Licence.Closed)return (before,before);
        m.Open=to;int was=m.Opened;m.Opened=Month;frees=null;double after=Year();m.Open=Licence.Closed;m.Opened=was;frees=null;return (before,after);
    }
    // The strongest side of a model among the niches of its place.
    public static double Appeal(Model m){double best=0;foreach(var n in Market.Niches)if(n.Home==m.Home)best=Math.Max(best,Market.Points(n,m.Scores));return best;}

    // Taking a stranger's model as a base of one's own.
    public string TakeBlock(Studio s,Shared x)=>!Trading(s)?"Партия завершена":x.Studio==s?"Это ваша модель":x.Model.Open<Licence.Terms?"Лицензия разрешает только изучать":
        s.Models.Any(m=>m.Owner==x.Author&&m.Parent==x.Model.Name)?"Эта модель у вас уже есть":"";
    public bool Take(Studio s,Shared x){
        if(TakeBlock(s,x)!="")return false;
        var m=x.Model;var n=Needs(s,m.Design,Bends);
        s.Models.Add(new(){Name=$"{m.Name} · {s.Name}",Family=m.Family,Gen=m.Gen,Minds=(double[])m.Minds.Clone(),Design=m.Design,Made=Month,Done=m.Done,Scores=(double[])m.Scores.Clone(),Load=n.Load,Speed=Rules.SpeedOf(m.Design,n,Month),Kind=Origin.Recast,Parent=m.Name,Gift=m.Gift,Lift=m.Lift,Scars=m.Scars,Fixes=m.Fixes,Owner=x.Author,Off=m.Home==0&&Bound(s,Mode.Devices)});s.Models[^1].Price=Prices(s,s.Models[^1],Usual(s,m.Home));
        Tell(s,$"Вы взяли за основу модель «{m.Name}», автор {x.Author}.",true);return true;
    }
    // Anybody can sell an open model, so its author gets less for it. A stranger's model is worth less until the studio has taught it something.
    public static double Borrowed(Model m)=>m.Own?m.Open>=Licence.Terms?.86:1:.78+.07*Math.Min(3,m.Tunes);
    // What the author of the base takes from the income of this offer.
    public double FeeOf(Studio s,Offer o){
        var m=s.Models[o.Model];if(m.Own||o.Clients<=Singularity.Commons.Quiet)return 0;
        var from=Library().FirstOrDefault(x=>x.Author==m.Owner&&(x.Model.Name==m.Parent||m.Name.StartsWith(x.Model.Name)));
        return from?.Model.Open==Licence.Terms?o.Income*Singularity.Commons.Fee:0;
    }
    // A model that is still in its lessons can already teach the smaller ones.
    public bool Teaches(Studio s,Model m)=>m.Own&&s.Project?.Name==m.Name||s.Models.Contains(m)&&(m.Own||Library().Any(x=>x.Author==m.Owner&&x.Model.Name==m.Parent&&x.Model.Open==Licence.Free))||m.Open==Licence.Free;

    // The best free answer in every niche for every sort of buyers: what it is worth to them after the trouble of running it.
    (double Gain,Shared Who)[] frees;int freed=-1;
    public (double Gain,Shared Who) FreeAt(int niche,int sort){
        if(frees==null||freed!=Month){
            freed=Month;var all=Library().Where(x=>x.Model.Open>=Licence.Terms&&x.Model.Opened>Month-40).ToArray();double rent=RentPrice();
            frees=new (double,Shared)[Market.Niches.Length*Market.Sorts.Length];
            for(int i=0;i<Market.Niches.Length;i++)if(Dawns[i]<=Month)foreach(var x in all){
                var n=Market.Niches[i];if(x.Model.Home!=n.Home)continue;double ease=Market.Ease(n,x.Model.Speed,x.Model.Design.Set[Knobs.Care]);
                for(int k=0;k<Market.Sorts.Length;k++){
                    double gain=(n.Home>0?Singularity.Commons.Ready:Singularity.Commons.Handy)*Market.Budget(i,k)*Fit(i,k,x.Model.Scores,Month)*ease-x.Model.Load*Market.Usage(i,k,Month)/1000*rent*.8;
                    if(gain>frees[i*Market.Sorts.Length+k].Gain)frees[i*Market.Sorts.Length+k]=(gain,x);
                }
            }
        }
        return frees[niche*Market.Sorts.Length+sort];
    }
    // The free model that serves most of the niche.
    public (double Gain,Shared Who) FreeAt(int niche)=>Enumerable.Range(0,Market.Sorts.Length).Select(k=>FreeAt(niche,k)).MaxBy(f=>f.Gain);
    // Weight of those who buy nothing or do with a free model.
    static double Nothing(int sort)=>Math.Exp(.22/Market.Sorts[sort].Heat);
    public double Aside(int niche,int sort){double g=FreeAt(niche,sort).Gain;return Nothing(sort)+(g>0?Math.Exp(g/Heat(niche,sort)):0);}
    // Part of every sort of buyers that lives on the free model.
    public double[] FreePart {get;set;}=new double[Market.Niches.Length*Market.Sorts.Length];
    public double Free(int niche){double sum=0;for(int k=0;k<Market.Sorts.Length;k++)sum+=Market.Sorts[k].Heads*FreePart[niche*Market.Sorts.Length+k];return sum;}

    void RunCommons(){
        // A laboratory that has become a studio of this world makes its models itself.
        foreach(var g in Singularity.Commons.Gifts.Where(g=>g.From==Month&&Studios.All(s=>s.Name!=g.Author)))Arrive(g);
        var all=Library().ToArray();if(all.Length==0)return;
        double makers=Singularity.Commons.Makers(Month);
        var top=all.GroupBy(x=>x.Model.Home).ToDictionary(x=>x.Key,x=>x.Max(y=>Appeal(y.Model)));
        // Developers choose the best model for every place, they like fresh ones and simple licences.
        double Weight(Shared x)=>Math.Exp((Appeal(x.Model)-top[x.Model.Home])/22-(Month-x.Model.Opened)/20.0)*Singularity.Commons.Deals[(int)x.Model.Open].Crowd*(x.Model.Home==0?.7:1);
        double sum=.6+all.Sum(Weight);
        foreach(var x in all){
            var m=x.Model;m.Fans+=.15*(makers*Weight(x)/sum-m.Fans);
            if(x.Studio is not {Closed:false} s)continue;
            double part=m.Fans/makers;
            if(part>.05)s.Trust=Math.Min(1,s.Trust+.001);
            // Strangers find what the authors have missed.
            if(m.Finds<Singularity.Commons.Finds&&Dice(s,(s.Human?s.Models.IndexOf(m)*97:m.Name.Sum(c=>c))*3+m.Opened)<.3*Math.Sqrt(part)){
                m.Finds++;int pick=(int)(Dice(s,m.Finds*17+5)*Knobs.Count);
                if(m.Finds%2==1){Mend(m,Enumerable.Range(0,Skills.Count).Where(i=>m.Scores[i]>0).MaxBy(i=>Dice(s,i*13+m.Finds)),12);if(s.Human)Tell(s,$"Разработчики улучшили вашу открытую модель «{m.Name}».",true);}
                else{while(!Knobs.All[pick].Smooth||pick==Knobs.Size)pick=(pick+1)%Knobs.Count;s.Known[pick]+=.4*(1-s.Known[pick]);if(s.Human)Tell(s,$"Разработчики проверили на вашей открытой модели настройку «{Knobs.All[pick].Name}».",true);}
            }
        }
    }
    void Arrive(Gift g){
        var d=Singularity.Commons.Plan(g);var n=Rules.Needs(d,Bends);
        // The authors know everything that is published.
        var craft=new Craft(Papers.ContainsKey);
        var minds=Sum(d,Bends,1,craft.Points,null,Origin.New,0,null,null);double lag=Trails(d,minds);double[] fixes=lag>0?Enumerable.Repeat(-lag,Traits.Count).ToArray():null;if(lag>0)minds=minds.Select(v=>v-lag).ToArray();
        Commons.Add(new(){Name=g.Name,Family=g.Name,Owner=g.Author,Minds=minds,Fixes=fixes,Design=d,Made=g.From,Open=g.Licence,Opened=g.From,Out=g.From,Gift=craft.Points,Scores=Rules.Tests(d,minds),Load=n.Load*craft.Load,Speed=Rules.SpeedOf(d,n,g.From)});
        frees=null;
        Notes.Add(new(Month,"",$"{g.Author} открывает модель «{g.Name}». {g.Real}",g.Licence==Licence.Study,Topic.Release));
    }
    // Strangers have no closed texts and no paid raters. However large their model is, it is not stronger than the one of the second studio in the world.
    double Trails(Design d,double[] minds){
        double At(double less)=>Rules.Tests(d,minds.Select(v=>v-less).ToArray()).Take(Skills.Written).Average();
        double second=Studios.Select(s=>s.Made.Where(m=>m.Out>=0&&m.Home==d.Set[Knobs.Home]).Select(m=>Mark(m)).DefaultIfEmpty(0).Max()).OrderDescending().ElementAtOrDefault(1);
        if(second<=0||At(0)<=second)return 0;
        double low=0,high=1000;while(high-low>.5){double mid=(low+high)/2;if(At(mid)>second)low=mid;else high=mid;}
        return Math.Ceiling(high);
    }
    // Changes made after the release stay in the reasons of the marks.
    static void Mend(Model m,int skill,double points){
        if(m.Scores[skill]<=0)return;
        // The weakest link of the test gets better.
        var brakes=Rules.Brakes(skill,m.Minds);int trait=Rules.Asks[skill][Array.IndexOf(brakes,brakes.Max())].Trait;
        m.Fixes=m.Fixes==null?new double[Traits.Count]:(double[])m.Fixes.Clone();m.Fixes[trait]+=points;m.Minds=(double[])m.Minds.Clone();m.Minds[trait]+=points;m.Scores=Rules.Tests(m.Design,m.Minds);
    }
    // The author earns from large companies when the licence says so, and an open laboratory also from everybody who needs help.
    public Dictionary<Model,double> Royalties(Studio s){
        var list=new Dictionary<Model,double>();double help=Bound(s,Mode.Open)?Singularity.Commons.Help:0;
        for(int i=0;i<Market.Niches.Length;i++)for(int k=0;k<Market.Sorts.Length;k++)
            if(FreePart[i*Market.Sorts.Length+k] is >0 and var part&&FreeAt(i,k).Who is {} x&&x.Studio==s&&help+(x.Model.Open==Licence.Terms?Singularity.Commons.Dues:0) is >0 and var rate)
                list[x.Model]=list.GetValueOrDefault(x.Model)+part*Size(i,k,Month)*Market.Budget(i,k)*rate;
        if(help>0)foreach(var m in s.Made)if(m.Fans>0&&m.Open!=Licence.Closed)list[m]=list.GetValueOrDefault(m)+m.Fans*Singularity.Commons.Care(Month);
        return list;
    }
    public double Royalty(Studio s)=>Royalties(s).Values.Sum();

    // A small model on the device answers simple questions, the cloud gets the rest.
    public double Spared(Studio s,Offer o){
        if(o.Mate<0||o.Mate>=s.Models.Count)return 0;
        return Spare(o.Niche,s.Models[o.Model],s.Models[o.Mate]);
    }
    public static double Spare(int niche,Model big,Model small){
        if(big.Home!=0||small.Home<2)return 0;
        var n=Market.Niches[niche];if(n.Needs.Where((v,i)=>v>0&&small.Scores[i]<=0).Any())return 0;
        return .55*Math.Clamp((Market.Points(n,small.Scores)/Math.Max(1,Market.Points(n,big.Scores))-.45)/.4,0,1);
    }
    public int BestMate(Studio s,int niche,Model big){int best=-1;double most=.05;for(int i=0;i<s.Models.Count;i++)if(s.Models[i].Live){double v=Spare(niche,big,s.Models[i]);if(v>most){most=v;best=i;}}return best;}
}
