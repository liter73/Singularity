using System.Text.Json.Serialization;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

// The race for the best model: records in six skills, a chosen arch-rival and fame.
public record Crown(string Firm,string Model,double Power,int Since);
public record Place(Firm Firm,Net Net,double Power);
public record Tip(string Text,NetPlan Fix=null);
public sealed partial class Firm {
    public string Series {get;set;}
    // Index of a finished model whose report the player has not read yet.
    public int Fresh {get;set;}=-1;
}
public sealed partial class World {
    public Crown[] Crowns {get;set;}=new Crown[Niches.Skills.Length];
    public string Nemesis {get;set;}
    public int NemesisSince {get;set;}
    public int Beaten {get;set;} // skills in which the player is ahead of the arch-rival
    static readonly Dictionary<string,(string Series,int First)> Series=new(){["OpenAI"]=("GPT",2),["AI21"]=("Jurassic",1),["Cohere"]=("Command",1),["Anthropic"]=("Claude",1),["Mistral AI"]=("Mistral",1),["Google"]=("Gemini",1)};
    string NewName(Firm f,NetPlan p,string wish=null){
        wish=wish?.Trim();
        string name=string.IsNullOrEmpty(wish)?NextName(f,p):wish.Length>22?wish[..22]:wish;
        if(f.Nets.All(n=>n.Name!=name))return name;
        int k=2;while(f.Nets.Any(n=>n.Name==name+" v"+k))k++;return name+" v"+k;
    }
    public string NextName(Firm f,NetPlan p){
        if(p.Kind==1&&Teacher(f,p)?.Name is {} big)return big+(p.Size==0?" mini":" lite");
        var (series,first)=Series.TryGetValue(f.Name,out var own)&&f!=Me?own:(f.Series??"Модель",1);
        if(f!=Me){
            // Rivals number their flagships and add a point for everything between them.
            var main=f.Nets.Where(n=>n.Name!=null&&n.Name.StartsWith(series+"-")&&!n.Name.Contains('.')&&!n.Name.Contains(' ')).ToArray();
            if(main.Length==0||p.Size>main.Max(n=>n.Plan.Size)||p.Size==main.Max(n=>n.Plan.Size)&&Era()>main.Max(n=>n.Era))return series+"-"+(first+main.Length);
            int k=1;while(f.Nets.Any(n=>n.Name==main[^1].Name+"."+k))k++;return main[^1].Name+"."+k;
        }
        int number=first+f.Nets.Count(n=>n.Plan.Kind!=1);
        while(f.Nets.Any(n=>n.Name==series+"-"+number))number++;
        return series+"-"+number;
    }
    public static string NameBlock(string name)=>string.IsNullOrWhiteSpace(name)?"Введите название":name.Trim().Length>20?"Не длиннее 20 букв":Rivals.All.Any(p=>p.Name.Equals(name.Trim(),StringComparison.OrdinalIgnoreCase))||name.Trim()=="Нет победителя"?"Так зовут соперника":"";
    // Results and papers keep studios by name, so a new name is written there as well.
    public bool Rename(string name){
        if(NameBlock(name)!="")return false;
        string old=Me.Name;name=name.Trim();
        for(int i=0;i<Results.Count;i++){
            var r=Results[i];
            Results[i]=r with{Winner=r.Winner==old?name:r.Winner,Bids=r.Bids.Select(b=>b.Name==old?b with{Name=name}:b).ToArray()};
        }
        foreach(var p in Me.Studies)p.Author=name;
        for(int i=0;i<Found.Count;i++)if(Found[i].Firm==old)Found[i]=Found[i] with{Firm=name};
        for(int i=0;i<Crowns.Length;i++)if(Crowns[i]?.Firm==old)Crowns[i]=Crowns[i] with{Firm=name};
        Me.Name=name;return true;
    }

    // A finished model is measured in public. Small surprises and lucky pairings show up here.
    void Unveil(Firm f,Training r){
        var rng=new Random(unchecked(Seed*1237+Firms.IndexOf(f)*3571+Period*173+r.Plan.Skills*7+r.Plan.Size));
        double spread=Spread(f);int hits=Pairings(r.Plan);
        var power=r.Power.Select((x,s)=>{
            double noise=(rng.NextDouble()*2-1)*spread;
            return x<=0?0:Math.Round(x+r.Luck+noise+Recipes.Combos.Where((_,i)=>(hits>>i&1)!=0).Sum(c=>c.Gain[s]),2);}).ToArray();
        var net=new Net{Plan=r.Plan,Era=r.Era,Luck=r.Luck,Power=power,Promise=r.Power,Name=r.Name,Made=Period};
        f.Nets.Add(net);f.Run=null;
        int fresh=hits&~f.Lab.Combos;f.Lab.Combos|=hits;
        if(f.Lab.Plan.Count>0)f.Lab.Part[f.Lab.Plan[0]]=Math.Min(.98,f.Lab.Part[f.Lab.Plan[0]]+(2+r.Plan.Size)/Effort(f.Lab.Plan[0]));
        Employ(f,net);
        if(f==Me)f.Fresh=f.Nets.Count-1;
        Record(f,$"Модель готова · {net.Name}"+(fresh>0?" · находка: "+string.Join(", ",Recipes.Combos.Where((_,i)=>(fresh>>i&1)!=0).Select(c=>"«"+c.Name+"»")):""),r.Plan.Size>=2);
        Judge(net,f);
    }
    // Reading skills also serve the orders and products of the first market.
    void Employ(Firm f,Net net){
        if(!Labs||net.Power==null||net.Power[0]<=0)return;
        int id=f.Nets.IndexOf(net);
        var shape=Presets[Math.Min(2,net.Plan.Size)] with{Tokens=100+id,Context=(net.Plan.Recipe?.Memory??0) switch{0=>1024,1=>4096,_=>8192}};
        for(int field=0;field<3;field++)f.Models.Add(new(shape,field,Math.Clamp(76+(net.Power[0]-70)*.55,60,96.5),Period));
    }
    public Net NetOf(Firm f,Spec s)=>Labs&&s.Tokens>=100&&s.Tokens-100<f.Nets.Count?f.Nets[s.Tokens-100]:null;
    public Place[] Ranking(int skill)=>Firms.Where(f=>!f.Closed).Select(f=>(f,Net:f.Nets.Where(n=>n.Power!=null).MaxBy(n=>n.Power[skill])))
        .Where(x=>x.Net?.Power[skill]>0).Select(x=>new Place(x.f,x.Net,x.Net.Power[skill])).OrderByDescending(x=>x.Power).ToArray();
    public double Best(Firm f,int skill)=>f.Nets.Where(n=>n.Power!=null).Select(n=>n.Power[skill]).DefaultIfEmpty(0).Max();
    public int Records(Firm f)=>Labs?Crowns.Count(c=>c?.Firm==f.Name):0;
    [JsonIgnore] public bool ModelLead=>Labs&&Records(Me)>=3;
    // Hands the records over after a new model or a closed studio.
    void Judge(Net fresh=null,Firm maker=null){
        if(!Labs)return;
        var taken=new List<int>();var lost=new List<(int Skill,string By)>();
        for(int s=0;s<Crowns.Length;s++){
            var top=Ranking(s).FirstOrDefault();var old=Crowns[s];
            if(top==null){Crowns[s]=null;continue;}
            if(old!=null&&old.Firm==top.Firm.Name){if(old.Model!=top.Net.Name)Crowns[s]=old with{Model=top.Net.Name,Power=top.Power};continue;}
            Crowns[s]=new(top.Firm.Name,top.Net.Name,top.Power,Now);
            if(top.Net!=fresh)continue;
            taken.Add(s);
            if(old?.Firm==Me.Name&&maker!=Me)lost.Add((s,maker.Name));
            for(int i=0;i<Niches.All.Length;i++)if((Niches.All[i].Skills>>s&1)!=0)maker.Trust[i]=Math.Min(1,maker.Trust[i]+.04);
        }
        if(taken.Count>0){
            maker.Lab.Fame=Math.Min(100,maker.Lab.Fame+Math.Min(12,5*taken.Count));
            string list=string.Join(", ",taken.Select(s=>Niches.Skills[s].ToLower()));
            Announce(lost.Count>0?$"{maker.Name} обошла вас: {fresh.Name} сильнее всех в умениях: {list}.":$"Рекорд · {fresh.Name} ({maker.Name}) сильнее всех в умениях: {list}.");
        }
        Duel();
    }
    // Overtaking the arch-rival wins over a part of its reputation.
    void Duel(){
        var foe=Foe();if(foe==null)return;
        int ahead=0;
        for(int s=0;s<Niches.Skills.Length;s++){
            double mine=Best(Me,s),theirs=Best(foe,s);
            if(mine<=0||mine<=theirs)continue;
            ahead|=1<<s;
            if((Beaten>>s&1)!=0||theirs<=0)continue;
            for(int i=0;i<Niches.All.Length;i++)if((Niches.All[i].Skills>>s&1)!=0){Me.Trust[i]=Math.Min(1,Me.Trust[i]+.08);foe.Trust[i]=Math.Max(0,foe.Trust[i]-.08);}
            Announce($"Реванш! Вы обошли {foe.Name} в умении «{Niches.Skills[s]}». Часть их репутации теперь ваша.");
        }
        foreach(int s in Enumerable.Range(0,Niches.Skills.Length))if((Beaten>>s&1)!=0&&(ahead>>s&1)==0)Announce($"{foe.Name} снова впереди в умении «{Niches.Skills[s]}».");
        Beaten=ahead;
    }
    public Firm Foe()=>Nemesis==null?null:Firms.Find(f=>f!=Me&&f.Name==Nemesis&&!f.Closed);
    public string NemesisBlock(string name)=>!Labs||Over?"Партия завершена":Nemesis==name?"Уже ваш главный соперник":!Firms.Any(f=>f!=Me&&!f.Closed&&f.Name==name)?"Этой студии нет на рынке":
        Foe()!=null&&MonthsBetween(NemesisSince,Now)<6?"Сменить можно через полгода после выбора":"";
    public bool Challenge(string name){
        if(NemesisBlock(name)!="")return false;
        Nemesis=name;NemesisSince=Now;Beaten=0;
        for(int s=0;s<Niches.Skills.Length;s++)if(Best(Me,s)>Best(Foe(),s))Beaten|=1<<s;
        Announce($"Главный соперник: {name}. Обгоните его модели.");return true;
    }

    // Rivals build for money first. A record is worth something on its own, more so against an arch-rival.
    double Pride(Firm f,NetPlan p){
        if(!Labs||Character(f) is not {} habit)return 0;
        double sum=0;
        foreach(int skill in Niches.Bits(p.Skills)){
            int s=System.Numerics.BitOperations.Log2((uint)skill);
            if(Crowns[s]==null||Crowns[s].Firm!=f.Name&&Strength(f,p,s)>Crowns[s].Power+1)sum+=80000*habit.Large*habit.Likes.Max()/1.8*(Nemesis==f.Name&&Crowns[s]?.Firm==Me.Name?2:1);
        }
        return sum;
    }
    bool Thrifty(Firm f)=>Character(f) is {Margin:<.9};
    // The first studios practise on documents before the era of texts.
    void Rehearse(Firm f){
        if(!Labs||Era()>0||!Trading(f)||f.Run!=null||f.Nets.Count>0||Period<2)return;
        var p=Advise(f,new NetPlan(1,Niches.Reading));
        if(f.Cash-TrainingCost(p,f)>9*f.Commitments())Train(f,p);
    }
    public void Hire(Firm f){
        if(!Trading(f))return;
        int due=f.Commitments();
        if(f.Cash<4*due){foreach(var c in f.Team.Where(c=>!c.Leaving).ToArray())Notice(f,c.Person.Id);return;}
        if(f.Team.Count>=2||f.Bids.Count>0||Months-Period<12||f.Cash<14*due||f.Lab.Plan.Count==0)return;
        int branch=f.Lab.Plan[0]/Topics.Row;
        var person=Applicants.OrderByDescending(p=>Hands(p,branch)/p.Ask).FirstOrDefault();
        if(person!=null)OfferJob(f,person.Id,person.Ask+200);
    }

    // Three ready answers for a purpose: save, sensible, record.
    public NetPlan[] Variants(Firm f,int skills,int tone,int niche=-1){
        var all=(from size in new[]{0,1,2,3} from kind in new[]{0,1,2} select new NetPlan(size,skills,tone,kind)).Where(p=>TrainingBlock(f,Advise(f,p)) is ""or"Не хватает средств").ToArray();
        if(all.Length==0)return [];
        double Profit(NetPlan p)=>niche<0||Era()<Niches.All[niche].Era?0:BestPrice(f,Probe(f,p),niche,Survey(f,niche,false)).Profit;
        double Mean(NetPlan p)=>Niches.Bits(skills).Average(s=>Strength(f,p,System.Numerics.BitOperations.Log2((uint)s)));
        var cheap=all.Select(p=>Advise(f,p,0)).ToArray();var good=all.Select(p=>Advise(f,p,1)).ToArray();var top=all.Select(p=>Advise(f,p,2)).ToArray();
        int horizon=Math.Clamp(Months-Period-3,1,18);
        var saving=cheap.Where(p=>niche<0||Profit(p)>0).OrderBy(p=>TrainingCost(p,f)).FirstOrDefault()??cheap.MinBy(p=>TrainingCost(p,f));
        var sensible=niche>=0?good.Concat(cheap).OrderByDescending(p=>Profit(p)*horizon*.7-TrainingCost(p,f)).First():good.Where(p=>p.Size==1&&p.Kind==0).Append(good[0]).First();
        var record=top.OrderByDescending(p=>TrainingCost(p,f)<=f.Cash).ThenByDescending(Mean).First();
        // The cheapest answer is often the best earner too. Then the middle one is the next size, which stays useful longer.
        if(saving==sensible)sensible=good.Where(p=>p.Size>saving.Size).OrderByDescending(p=>TrainingCost(p,f)<=f.Cash).ThenByDescending(p=>Profit(p)*horizon*.7-TrainingCost(p,f)).FirstOrDefault()??sensible;
        return [saving,sensible,record];
    }
    // The posted price an adviser would name and what it would bring.
    public (int Price,double Profit) Earns(Firm f,NetPlan p,int niche)=>Era()<Niches.All[niche].Era?(0,0):BestPrice(f,Probe(f,p),niche,Survey(f,niche,false));
    // What an engineer would say about a draft, most useful first. A fix can be applied at once.
    public List<Tip> Tips(Firm f,NetPlan p){
        var r=p.Recipe??new();var lab=f.Lab;var list=new List<(double Weight,Tip Tip)>();
        int mix=r.Mix==0?Recipes.Even(p.Skills):r.Mix;var ids=Enumerable.Range(0,Niches.Skills.Length).Where(s=>(p.Skills>>s&1)!=0).ToArray();
        double Total(NetPlan x)=>ids.Average(s=>Strength(f,x,s));
        double now=Total(p);int cost=TrainingCost(p,f);
        void Add(string text,Recipe better){
            var fix=p with{Recipe=better};if(RecipeBlock(f,fix)!="")return;
            double gain=Total(fix)-now;if(gain>.25)list.Add((gain,new(text+$" Сила +{Points(gain)}.",fix)));
        }
        foreach(int s in ids){
            int k=Recipes.Hunger(p.Skills,mix,s);
            if(k<0||Recipes.Feed(p.Skills,mix,s)>-1.2)continue;
            Add($"Умению «{Niches.Skills[s]}» не хватает данных «{Recipes.Sources[k]}».",r with{Mix=Recipes.Even(p.Skills,Recipes.Share(mix,Recipes.Made))});break;
        }
        if(Recipes.Share(mix,Recipes.Made)>3)Add("Синтетики больше трёх частей: модель повторяет чужие ошибки.",r with{Mix=Recipes.Even(p.Skills,3)});
        if(r.Layers==0&&lab.Knows(Topics.Gated))Add("Вы изучили слои SwiGLU, но не включили их.",r with{Layers=1});
        int free=PolishSlots(f)-Recipes.Count(r.Polish);
        if(free>0){
            int best=Enumerable.Range(0,Recipes.Polish.Length).Where(i=>(r.Polish>>i&1)==0&&lab.Knows(Recipes.Polish[i].Topic)).OrderByDescending(i=>Total(p with{Recipe=r with{Polish=r.Polish|1<<i}})).FirstOrDefault(-1);
            if(best>=0)Add($"Есть свободное место для доводки. Лучше всего подойдёт «{Recipes.Polish[best].Name}».",r with{Polish=r.Polish|1<<best});
        }
        if(r.Length==0)Add("Короткое обучение сильно ослабляет модель.",r with{Length=1});
        if(r.Focus==0&&lab.Knows(Topics.Flash))list.Add((.8,new("Быстрое внимание сделает обучение на 15 % дешевле без потерь.",p with{Recipe=r with{Focus=1}})));
        if(r.Memory>=2&&ids.All(s=>Recipes.MemoryGain[s]<.7))list.Add((.7,new("Этим умениям длинная память почти не помогает, а стоит дорого.",p with{Recipe=r with{Memory=Math.Min(1,r.Memory)}})));
        if(p.Size>=2&&Risk(f,p)>.15)list.Add((.6,new($"Обучение сорвётся с вероятностью {Risk(f,p):P0}. Риск снижают «{Topics.All[Topics.Stable].Name}» и «{Topics.All[Topics.Transfer].Name}».")));
        if(ids.Length>=3&&(r.Polish&2)==0&&p.Size<2)list.Add((.5,new("Много умений ослабляют небольшую модель. Уберите лишние или возьмите размер больше.")));
        if(cost>f.Cash*.7&&cost<=f.Cash)list.Add((2,new("Обучение заберёт почти все деньги. Оставьте запас хотя бы на три месяца.")));
        return list.OrderByDescending(x=>x.Weight).Select(x=>x.Tip).ToList();
    }
    // The report on a finished model: how it differs from the promise and what would have helped most.
    public List<string> Review(Firm f,Net n){
        var list=new List<string>();
        if(n.Power==null)return list;
        var ids=Enumerable.Range(0,Niches.Skills.Length).Where(s=>(n.Plan.Skills>>s&1)!=0).ToArray();
        var gaps=ids.Select(s=>(Skill:s,Top:Ranking(s).FirstOrDefault(r=>r.Firm!=f))).Where(x=>x.Top!=null&&x.Top.Power>n.Power[x.Skill]).Select(x=>(x.Skill,x.Top,Gap:x.Top.Power-n.Power[x.Skill])).OrderBy(x=>x.Gap).ToArray();
        if(gaps.Length==0)list.Add(Firms.Skip(1).Any(x=>!x.Closed&&x.Nets.Any(m=>m.Power!=null&&(m.Plan.Skills&n.Plan.Skills)!=0))?"Во всех своих умениях модель сильнее чужих. Соперники начнут догонять.":"Таких моделей у соперников ещё нет.");
        else list.Add($"Ближе всего к рекорду умение «{Niches.Skills[gaps[0].Skill]}»: у {gaps[0].Top.Firm.Name} на {Math.Max(1,Points(gaps[0].Top.Power)-Points(n.Power[gaps[0].Skill]))} больше.");
        if(n.Luck<=-3)list.Add("Обучение несколько раз сбивалось, поэтому модель вышла слабее обычной.");
        else if(n.Luck>=2)list.Add("Удачный запуск: модель вышла сильнее обычной.");
        foreach(int i in Enumerable.Range(0,Recipes.Combos.Length).Where(i=>(Pairings(n.Plan)>>i&1)!=0))list.Add($"Сработало сочетание «{Recipes.Combos[i].Name}». {Recipes.Combos[i].Exact}.");
        if(n.Promise!=null&&n.Luck==0){
            var (gap,at)=ids.Select(s=>(n.Power[s]-n.Promise[s],s)).MaxBy(x=>Math.Abs(x.Item1));
            if(Math.Abs(gap)>=.8)list.Add($"{Niches.Skills[at]}: на {Math.Abs(Points(n.Power[at])-Points(n.Promise[at]))} {(gap>0?"больше":"меньше")}, чем в прогнозе.");
            else list.Add("Модель вышла точно по прогнозу.");
        }
        var best=Advise(f,n.Plan with{Kind=n.Plan.Kind},2);
        var more=ids.SelectMany(s=>Anatomy(f,best,s).Select(x=>(x.Name,x.Value)).Concat(Anatomy(f,n.Plan,s).Select(x=>(x.Name,Value:-x.Value)))).GroupBy(x=>x.Name).Select(g=>(g.Key,Value:g.Sum(x=>x.Value)/ids.Length)).Where(x=>x.Value>.6).OrderByDescending(x=>x.Value).ToArray();
        if(more.Length>0)list.Add($"Что усилит следующую модель: {string.Join(", ",more.Take(2).Select(x=>$"{x.Key.ToLower()} (+{Points(x.Value)})"))}.");
        else if(n.Plan.Size<2)list.Add("Настройки почти идеальны. Дальше помогут размер побольше и новые исследования.");
        return list;
    }
    // A study worth starting now, judged by the skills the player already sells.
    public int SuggestTopic(Firm f){
        int skills=f.Nets.TakeLast(3).Aggregate(0,(a,n)=>a|n.Plan.Skills);
        double Wish(int id){
            double pull=Topics.All[id].Pull;int row=id/Topics.Row;
            if(id==Topics.CodeBase&&(skills&Niches.Code)==0&&Era()<2)pull*=.6;
            if(id is Topics.Corpus or Topics.Search&&(skills&Niches.Reading)!=0)pull*=1.2;
            if(row==4&&f.Listings.Count==0)pull*=.8;
            return pull/Effort(id)*(Now<OpenSince(id)?.85:1);
        }
        return Enumerable.Range(0,Topics.All.Length).Where(i=>StudyBlock(f,i)==""&&!f.Lab.Plan.Contains(i)&&Topics.All[i].Needs.All(f.Lab.Knows)).OrderByDescending(Wish).FirstOrDefault(-1);
    }
}
