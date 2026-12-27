using Singularity;
// The other campaigns: what is forbidden in each of them, what is known from the first day and who is already there.
static partial class CampaignTests {
    static World Other(Mode mode,long cash=2_500_000,int seed=5){var w=World.Create(seed,World.NoName,cash,"CA",mode);Quiet(w);return w;}
    static void Entries(){
        Expect(Starts.All.Select(b=>b.Mode).SequenceEqual(Enum.GetValues<Mode>()),"every start has its line, in the order of the saves");
        foreach(var b in Starts.All){
            Expect(b.About.EndsWith('.')&&b.Rule.EndsWith('.')&&b.Name.Length<=24,"words of "+b.Name);
            Expect(b.Purses.Length==3&&b.Purses.SequenceEqual(b.Purses.Order())&&b.Purses.Distinct().Count()==3&&b.Purses[0]>=1_000_000,"purses of "+b.Name);
        }
        // The usual campaign is the one it was, and a save without a start is a usual campaign.
        var w=World.Create(9);Expect(w.Mode==Mode.Usual&&w.Month==0&&Starts.Of(w.Mode).Purses.Contains(2_500_000),"the usual start");
        var json=System.Text.Json.Nodes.JsonNode.Parse(w.Encode()).AsObject();Expect(json.Remove("Mode")&&World.Decode(json.ToJsonString()).Mode==Mode.Usual,"a save from before the other starts");
        foreach(var b in Starts.All){var x=World.Create(9,"Маяк",b.Purses[0],"TX",b.Mode);Expect(x.Mode==b.Mode&&World.Decode(x.Encode()).Mode==b.Mode&&x.Me.Human&&x.Me.Name=="Маяк"&&x.Me.Sites[0].State=="TX","a world for "+b.Name);}
    }
    // Without investors the founders keep everything and have to earn everything.
    static void Alone_(){
        var w=Other(Mode.Alone);var s=w.Me;Sell(w,s,Design.Basic());Pass(w,12);
        Expect(w.RoundBlock(s).Contains("нет инвесторов")&&!w.Raise(s,.1)&&s.Owned==1,"nobody sells a part of the studio");
        var usual=Other(Mode.Usual);Sell(usual,usual.Me,Design.Basic());Pass(usual,12);Expect(usual.RoundBlock(usual.Me)=="","the usual studio may");
        // Rivals live as before.
        w=World.Create(3,World.NoName,1_600_000,"CA",Mode.Alone);while(w.Month<40){Bot.Play(w,w.Me);w.Step();}Expect(!w.Me.Closed&&w.Me.Owned==1&&w.Studios.Skip(1).Any(x=>x.Owned<1),"rivals still find investors");
        // The price of a studio is explained by its parts.
        var one=w.Studios.Skip(1).First(x=>!x.Closed&&x.Sales()>0);one.Fame=5;foreach(var o in new[]{w.Me,one}){var parts=w.Merits(o);Expect(parts.Length==World.MeritNames.Length&&World.MeritSays.Length==parts.Length&&parts.All(v=>v>=0)&&Math.Abs(parts.Sum()-w.Valuation(o))<=2,"parts of the price of "+o.Name);}Expect(w.Luster(one)>1&&w.Luster(new())==1,"fame raises the price");
        // Founders who keep everything would win by that alone, so whole studios are compared.
        var x=w.Studios.Skip(1).First(x=>x.Owned<1);Expect(w.Stake(x)==w.Valuation(x)&&usual.Stake(usual.Me)==usual.Valuation(usual.Me)*usual.Me.Owned,"places by the worth of the whole studio");
    }
    // The rivals have lived for almost four years when the player comes with people, a hall and servers.
    static void Afterwards(){
        var w=World.Create(5,"Маяк",5_000_000_000,"TN",Mode.Late);var s=w.Me;var others=w.Studios.Skip(1).ToArray();
        Expect(w.Month==Dates.At(2022,11)&&s.Name=="Маяк"&&s.Human&&!s.Closed&&!w.Over,"the campaign begins in "+Dates.Name(w.Month));
        Expect(others.Count(x=>!x.Closed)>=4&&others.Any(x=>x.Clients(6)>0||x.Sales()>1_000_000)&&others.All(x=>!x.Human),"rivals already have buyers");
        Expect(w.Papers.Count>15&&w.Papers.Keys.All(s.Has),"the studio has read everything that is published");
        Expect(s.Crew.Engineers>=15&&s.Crew.Researchers>=10&&s.Sites.Count==2&&s.Sites.All(x=>x.State=="TN")&&s.OwnPF()>20,$"people {s.Crew.Engineers}+{s.Crew.Researchers}, a hall and {s.OwnPF():F0} PF");
        Expect(s.Cash is >4_500_000_000 and <5_000_000_000&&s.Skilled>1&&s.Owned==1,"most of the money is still there "+s.Cash);
        // The world before the player does not depend on the player.
        var x=World.Create(5,"Другая студия",2_000_000_000,"CA",Mode.Late);string All(World v)=>string.Join("",v.Studios.Skip(1).Select(o=>System.Text.Json.JsonSerializer.Serialize(o)));Expect(All(w)==All(x),"the same rivals for everybody");
        Expect(World.Create(6,"Маяк",5_000_000_000,"TN",Mode.Late).Studios[1].Cash!=w.Studios[1].Cash,"another world has other rivals");
        // The first model is ready on the first day: it only has to be released. Its price is in the books, and the next generation goes the whole way.
        var first=s.Made.Single();Expect(first.Fresh&&first.Name=="Маяк"&&first.Kind==Origin.New&&first.Gen==1&&first.Scores.Max()>400&&first.Scores.Max()<others.Max(o=>o.Made.Where(m=>m.Out>=0).Max(m=>m.Scores.Max()))&&first.Book.Made>0&&first.Book.Took>5,$"a model to release: {first.Name} {first.Scores.Max():F0}, {first.Book.Made:F0}");
        Expect(World.Create(5,cash:5_000_000_000,mode:Mode.Late).Me.Made.Single().Name!=World.NoName,"a studio without a name still names its model");
        w.Charge(s,first,w.Prices(s,first,World.Usual(s,0)),true);Expect(w.Launch(s,first)&&w.Forecast(s)>0,"it is on sale from the first month");
        // There are people enough for the second one.
        var d=Engineer.ForNiche(w,s,Design.Basic(),6,w.Reads(s,w.Target(s)),null,null,Engineer.Others,w.Target(s));var way=w.Stages(s,Origin.New,d,w.Guess(s));
        Expect(way[0].Kind==Phase.Prepare&&way.All(t=>t.Labour/t.Months<=s.Crew.Engineers*1.35)&&way.Sum(t=>t.Months)<18,$"the second model takes {way.Sum(t=>t.Months):F1} months: "+string.Join(" ",way.Select(t=>$"{t.Kind} {t.Labour/t.Months:F0}")));
        for(int i=0;i<20;i++){Bot.Play(w,s);w.Step();}
        Expect(s.Made.Count(m=>m.Out>=0)>=2,"the second generation is out in less than two years");
        Expect(s.Crew.Researchers>=10,"researchers stay while there is money "+s.Crew.Researchers);
        Expect(!s.Closed&&s.Track["pf"].Count==20&&s.History(Measures.Find("pf"))[0].Month==Dates.At(2022,11),"the studio sells its first model and has a history of its own");
        var y=World.Decode(w.Encode());for(int i=0;i<4;i++){w.Step();y.Step();}Expect(w.Encode()==y.Encode(),"a loaded campaign goes the same way");
    }
    // Two more rivals come in 2023: one gives its models away, the other builds power before anything else.
    static void Newcomers(){
        Expect(Bot.All.Select(p=>p.Name).SequenceEqual(["OpenAI","Google","AI21","Cohere","Anthropic","Mistral AI","DeepSeek","Meta","xAI"])&&World.NameBlock("xai")!="","the rivals, new ones at the end");
        var w=World.Create(4);while(w.Month<Dates.At(2025,6)){Bot.Play(w,w.Me);w.Step();if(w.Month==Dates.At(2023,8)){
            Expect(w.Studios.Any(s=>s.Name=="Meta")&&w.Studios.Any(s=>s.Name=="xAI")&&w.Notes.Any(n=>n.Month==Dates.At(2023,2)&&n.Text.Contains("На рынок выходит Meta")),"they come in time");}}
        var meta=w.Studios.Find(s=>s.Name=="Meta");var x=w.Studios.Find(s=>s.Name=="xAI");
        Expect(meta.Made.First(m=>m.Kind==Origin.New).Name.StartsWith("Llama 2")&&meta.Made.Where(m=>m.Out>=0&&m.Out<w.Month-4).All(m=>m.Open>=Licence.Terms),"Meta opens what it makes: "+string.Join(", ",meta.Made.Select(m=>m.Name+" "+m.Open)));
        Expect(w.Commons.Count(m=>m.Owner=="Meta")==1&&w.Commons.Any(m=>m.Name=="LLaMA"),"its later models are its own work and no gifts");
        Expect(x.Sites.Any(s=>s.State=="TN"&&s.MW>0)&&x.Made.First(m=>m.Kind==Origin.New).Name.StartsWith("Grok"),"xAI works in Tennessee");
        // Ten studios have more buyers than eight.
        double all=w.Size(6,w.Month);var ten=w.Studios.ToArray();w.Studios.RemoveRange(8,2);double less=w.Size(6,w.Month);w.Studios.Clear();w.Studios.AddRange(ten);Expect(all>1.15*less&&all<1.3*less,$"buyers of ten studios next to those of eight {all/less:F2}");
        double Hoard(Studio s)=>s.PF()/Math.Max(1,s.Sales());var piles=w.Studios.Where(s=>!s.Closed&&s!=x).Select(Hoard).Order().ToArray();Expect(Hoard(x)>1.2*piles[piles.Length/2],"xAI builds much more power for its sales than others: "+string.Join(" ",w.Studios.Select(s=>$"{s.Name} {Hoard(s)*1e6:F0}")));
        // A campaign that is already past their month goes on without them, and a player who bears such a name keeps it.
        var old=World.Create(4,"Маяк");old.Month=Dates.At(2023,3);for(int i=0;i<6;i++){Bot.Play(old,old.Me);old.Step();}Expect(old.Studios.All(s=>s.Name!="Meta")&&old.Commons.Any(m=>m.Name=="Llama 2"),"an older campaign keeps the gifts");
        old=World.Create(4,"xAI");old.Month=Dates.At(2023,6);old.Me.Cash=900_000_000;old.Step();Expect(old.Studios.Count(s=>s.Name=="xAI")==1,"nobody comes twice");
    }
    // A rival sees how its fresh flagship sells before it chooses the size of the next one.
    static void Reflection(){
        var w=World.Create(4);var s=w.Studios.Find(s=>s.Name=="OpenAI");while(s.Made.All(m=>m.Out<0)&&w.Month<20)w.Step();
        var first=s.Made.First();Expect(first.Out==w.Month&&s.Project==null,"the main team waits for the first sales");w.Step();Expect(s.Project==null&&s.Sales()>0,"they are only beginning");
        w.Step();Expect(s.Project?.Design.Size>=3*first.Design.Size,$"the second model is a real step: {s.Project?.Design.Size:F1} after {first.Design.Size:F1}");
    }
    // Whatever the open laboratory makes belongs to everybody. It lives on those who ask it for help.
    static void OpenLab(){
        var w=Other(Mode.Open);var s=w.Me;var m=Sell(w,s,Design.Basic());Expect(m.Open==Licence.Terms&&s.Applause==w.Month,"a release opens the model");
        var usual=Other(Mode.Usual);var same=Sell(usual,usual.Me,Design.Basic());Expect(same.Open==Licence.Closed,"other studios decide themselves");Expect(usual.Release(usual.Me,same,Licence.Terms),"the same licence");
        Pass(w,8);Pass(usual,8);Expect(w.Royalty(s)>3*usual.Royalty(usual.Me)&&usual.Royalty(usual.Me)>0,$"companies pay the laboratory for help: {w.Royalty(s):F0} and {usual.Royalty(usual.Me):F0}");
        // Developers who build their own business on the models pay as well.
        double had=w.Royalty(s);m.Fans+=1_000_000;Expect(w.Royalty(s)-had>5_000_000,$"a million developers bring {w.Royalty(s)-had:F0} a month");m.Fans-=1_000_000;double other=usual.Royalty(usual.Me);same.Fans+=1_000_000;Expect(usual.Royalty(usual.Me)==other,"nobody pays an ordinary studio for that");
        // The free licence brings more people and less money from companies.
        var x=Other(Mode.Open);var free=Ready(Design.Basic());free.Wish=Licence.Free;x.Me.Models.Add(free);free.Price=(double[])m.Price.Clone();Expect(x.Launch(x.Me,free)&&free.Open==Licence.Free,"a free licence");
        Pass(x,8);m.Fans=free.Fans;free.Fans+=1;Expect(x.Royalty(x.Me)>0&&x.Royalty(x.Me)<w.Royalty(s)&&Commons.Deals[3].Crowd>Commons.Deals[2].Crowd,$"two licences: {x.Royalty(x.Me):F0} and {w.Royalty(s):F0}, {free.Fans:F0} and {m.Fans:F0} developers");
        // Investors pay for the people who build on the models, more every year.
        long poor=w.Valuation(s);m.Fans+=10_000;long rich=w.Valuation(s);int month=w.Month;w.Month=Dates.At(2028,1);m.Fans-=10_000;long then=w.Valuation(s);m.Fans+=10_000;Expect(rich>poor&&w.Valuation(s)-then>5*(rich-poor),"a developer is worth more in 2028");w.Month=month;
        // Rivals open what they like.
        Expect(w.Bound(s,Mode.Open)&&!w.Bound(new Studio{Name="OpenAI"},Mode.Open),"the rule binds only the player");
    }
    // The device studio sells nothing from the cloud: its large models only teach the small ones.
    static void Gadgets(){
        var w=Other(Mode.Devices,30_000_000);var s=w.Me;int[] all=Enumerable.Range(0,Market.Niches.Length).ToArray();
        Expect(new[]{"distil","llama","pocket"}.All(s.Has)&&Enumerable.Range(0,5).All(h=>s.Can(Knobs.Home,h))&&!s.Ship,"the studio works without a cloud from the first day, and the player releases its models");
        // Buyers of devices that other campaigns do not have.
        int[] own=all.Where(i=>Market.Niches[i].Only!=null).ToArray();var usual=Other(Mode.Usual);
        Expect(own.Length==7&&own.All(i=>Market.Niches[i].Only==Mode.Devices&&Market.Niches[i].Home>0&&w.Exists(i)&&w.Dawn(i)==Market.Niches[i].From)&&own.Count(i=>w.Dawn(i)==0)==2,"niches of its own");
        Expect(own.All(i=>!usual.Exists(i)&&!usual.Near(usual.Me,i)&&usual.Size(i,Dates.Last)==0)&&all.Except(own).All(usual.Exists),"nobody else has them");
        // Everybody who would buy a model for a device buys it more readily here, the more so the later it is.
        Expect(w.Size(21,Dates.At(2024,6))<1.3*usual.Size(21,Dates.At(2024,6))&&w.Size(21,Dates.At(2030,1))>2*usual.Size(21,Dates.At(2030,1))&&w.Size(6,Dates.At(2030,1))==usual.Size(6,Dates.At(2030,1)),"phones and clouds");
        var json=System.Text.Json.Nodes.JsonNode.Parse(usual.Encode()).AsObject();foreach(var (list,left) in new[]{("Dawns",31),("FreePart",93)}){var row=json[list].AsArray();while(row.Count>left)row.RemoveAt(left);}
        var past=World.Decode(json.ToJsonString());past.Step();Expect(past.Dawns.Length==all.Length&&own.All(i=>!past.Exists(i))&&past.FreePart.Length==all.Length*3,"a save with fewer niches");
        // A large model is a teacher. The small ones are made of it as soon as it has read its texts, and they do not wait for it.
        var d=Engineer.Teacher(w,s,Design.Basic(),6);Expect(d.Set[Knobs.Home]==0&&w.TrainBlock(s,d)=="","a teacher lives in the cloud: "+w.TrainBlock(s,d));
        Expect(w.Options(s,d).Count>=3&&w.Options(s,d).All(f=>f.Kind is Origin.Student or Origin.Tuned&&Tiers.Of(f.Tier).Home>0),"only models for devices: "+string.Join(", ",w.Options(s,d)));
        var plan=w.Foresee(s,d,"Компас",[new(Tier.Phone),new(Tier.Server)]);Expect(plan.Berths[0] is {Income:0,Cost:>0}&&plan.Berths[1].Income>0&&plan.Berths[1].Wait<plan.Berths[0].Wait+2.5,$"the forecast: the teacher costs {plan.Berths[0].Cost:F0}, the phone brings {plan.Berths[1].Income:F0} after {plan.Berths[1].Wait:F1} months of {plan.Berths[0].Wait:F1}");
        w.Start(s,d,"Компас",null,[new(Tier.Phone),new(Tier.Server)]);s.Project.Stages[^1].Months=8;while(s.Models.Count==0&&w.Month<30&&!w.Over)w.Step();
        var phone=s.Models[0];Expect(phone.Home==4&&s.Project!=null&&phone.Fresh&&!World.Waits(s,phone)&&w.LaunchBlock(s,phone,0,0)=="","the phone comes first "+phone.Name);
        w.Launch(s,phone);w.Step();Expect(s.Offers.Count>0&&s.Offers.All(o=>Market.Niches[o.Niche].Home==4)&&s.Sales()>0,"phones bring money while the teacher still learns");
        while(s.Project!=null&&w.Month<30&&!w.Over)w.Step();var teacher=s.Models.Find(m=>m.Kind==Origin.New);
        Expect(teacher.Mentor&&!teacher.Live&&!teacher.Fresh&&w.LaunchBlock(s,teacher,0,0).Contains("учит")&&!w.Launch(s,teacher)&&!w.Withdraw(s,teacher,false),"nobody can buy the teacher");
        Expect(w.TrainBlock(s,d)==""&&w.MakeBlock(s,teacher,new(Tier.Laptop))=="","the main team is free, and the teacher goes on teaching: "+w.MakeBlock(s,teacher,new(Tier.Laptop)));
        // The price of the teacher belongs to its generation.
        var gen=w.Generations(s).Single();Expect(gen.Models.Contains(teacher)&&gen.Made>teacher.Book.Made&&gen.From==phone.Out&&gen.Front==phone&&w.Judge(s,gen).Score>0&&gen.Sum().Income.Count==phone.Book.Income.Count,"the generation");
        // A model may also be made for a device at once, and an open model of a stranger teaches too.
        var direct=Engineer.ForNiche(w,s,Design.Basic(),own[0],4);Expect(direct.Set[Knobs.Home]==Market.Niches[own[0]].Home&&w.Start(s,direct,"Искра")&&!s.Project.Mentor,"a model of the main team for a device");
        var gift=World.Create(5);while(gift.Month<Dates.At(2021,7)){Bot.Play(gift,gift.Me);gift.Step();}var x=gift.Library().First(m=>m.Model.Name=="GPT-J");Expect(w.Take(s,x)&&s.Models[^1].Mentor,"a model of a stranger teaches");
        // Rivals are not bound.
        Expect(w.Studios.Skip(1).All(r=>!r.Has("pocket")),"rivals learn it in their own time");
    }
    // Every device also gets a version for the trade its buyers pay for most. It is made of the model for that device.
    static void Specials(){
        var w=Other(Mode.Devices,30_000_000);var s=w.Me;var d=Engineer.Teacher(w,s,Design.Basic(),6);var ways=w.Options(s,d);var extra=ways.Where(f=>f.Kind==Origin.Tuned).ToArray();
        Expect(extra.Length>=3&&extra.All(f=>ways.Any(x=>x.Kind==Origin.Student&&x.Tier==f.Tier))&&extra.First(f=>f.Tier==Tier.Laptop).Skill==Skills.Code&&extra.First(f=>f.Tier==Tier.Phone).Skill==Skills.Text,"versions for a trade: "+string.Join(", ",extra.Select(f=>f.Tier+" "+Skills.Names[f.Skill])));
        Follow code=new(Tier.Laptop,Origin.Tuned,Skills.Code);var plan=w.Foresee(s,d,"Компас",[new(Tier.Laptop),code]).Berths;
        Expect(plan.Count==3&&plan[2].Name=="Компас Лайт Код"&&plan[2].Design.Set[Knobs.Home]==3&&plan[2].Scores[Skills.Code]>plan[1].Scores[Skills.Code]+20&&plan[2].Wait>plan[1].Wait,"the forecast of a version: "+string.Join(", ",plan.Select(b=>$"{b.Name} {b.Scores[Skills.Code]:F0} {b.Wait:F1}")));
        Expect(w.Foresee(s,d,"Компас",[code]).Berths.Count==1,"without the model itself there is nothing to teach");
        w.Start(s,d,"Компас",null,[code,new(Tier.Laptop)]);while(w.Month<40&&s.Models.Count<3&&!w.Over)w.Step();
        var teacher=s.Models.Find(m=>m.Mentor);var own=s.Models.Find(m=>m.Kind==Origin.Student);var best=s.Models.Find(m=>m.Kind==Origin.Tuned);
        Expect(best is {Tier:Tier.Laptop,Home:3,Fresh:true,Name:"Компас Лайт Код"}&&best.Trade==Skills.Code&&best.Parent==own.Name&&best.Scores[Skills.Code]>own.Scores[Skills.Code]+20&&s.Line.Count==0,"the version itself "+best?.Name);
        // The queue puts the model before its version and forgets a version of nothing.
        Follow text=new(Tier.Phone,Origin.Tuned,Skills.Text,teacher.Name);Expect(w.MakeBlock(s,teacher,text)!=""&&w.MakeBlock(s,teacher,code)=="","blocks: "+w.MakeBlock(s,teacher,text));
        s.Line.AddRange([text,new(Tier.Phone,Origin.Student,0,teacher.Name)]);w.Step();Expect(s.Side is {Kind:Origin.Student,Tier:Tier.Phone}&&s.Line.SequenceEqual([text]),"the model comes first");
        s.Side=null;w.Step();Expect(s.Side==null&&s.Line.Count==0,"a version of nothing");
        // Other studios keep the short names of what they make of a flagship.
        var usual=Other(Mode.Usual);var m=Sell(usual,usual.Me,Design.Basic(),"Север");m.Family="Север";usual.Tune(usual.Me,m,Skills.Code);Expect(usual.Me.Side.Name=="Север Код","the name of a version "+usual.Me.Side.Name);
    }
    // Advice for the studio whose large models only teach: the engineer hears the buyers of devices, and a generation is measured by their money.
    static void Tutoring(){
        var w=Other(Mode.Devices,60_000_000);var s=w.Me;var bend=w.Guess(s);int code=Array.FindIndex(Market.Niches,n=>n.Name=="Подсказки кода на ноутбуке");
        var wide=Engineer.Teacher(w,s,Design.Basic(),6);var one=Engineer.Teacher(w,s,Design.Basic(),6,niche:code);double Code(Design d)=>w.Scores(s,d,bend)[Skills.Code];
        Expect(Code(one)>Code(wide)&&Engineer.Lesson(w,s,w.Scores(s,wide,bend),6)>=Engineer.Lesson(w,s,w.Scores(s,one,bend),6)&&Engineer.Lesson(w,s,w.Scores(s,one,bend),6,code)>=Engineer.Lesson(w,s,w.Scores(s,wide,bend),6,code),$"a teacher for those who write code {Code(one):F0} and for everybody {Code(wide):F0}");
        var pupil=w.Pupil(s,wide,Tier.Phone);var hope=w.Foresee(s,wide,"Компас",[new(Tier.Phone)]).Berths[1];Expect(pupil.Home==4&&pupil.Scores.SequenceEqual(hope.Scores)&&pupil.Design.Size<wide.Size,"the pupil that this teacher would make");
        w.Start(s,wide,"Компас",null,[new(Tier.Phone)]);s.Project.Stages[^1].Months=2;while((s.Project!=null||s.Models.Count<2)&&w.Month<30&&!w.Over)w.Step();
        var phone=s.Models.Find(m=>m.Home==4);w.Launch(s,phone);for(int i=0;i<4;i++)w.Step();
        var places=w.Improve(s,phone).Where(t=>t.Place!=null).Select(t=>t.Place.Value).ToArray();Expect(places.Length>0&&places.All(t=>Tiers.Of(t).Home>0&&t!=Tier.Phone),"devices that this generation does not reach yet: "+string.Join(", ",places));
        // A rival that lives in the cloud does not take the buyers of devices.
        var gen=w.Generations(s).Single();var had=w.Judge(s,gen).Bars[1];var cloud=new Studio{Name="Облако"};foreach(var p in s.Pages){var sums=new long[p.Sums.Length];sums[(int)Costs.Clients]=1_000_000_000_000;cloud.Pages.Add(new(p.Month,0,sums));}w.Studios.Add(cloud);
        Expect(had.Value>=45&&w.Judge(s,gen).Bars[1]==had,$"the demand for devices {had.Value} and {w.Judge(s,gen).Bars[1].Value}: {had.Why}");
    }
    // Years of the device studio.
    static void Pocketful(){
        var w=World.Create(2,World.NoName,2_500_000,"CA",Mode.Devices);var s=w.Me;while(w.Month<72&&!w.Over){Bot.Play(w,s);w.Step();}
        Expect(!s.Closed&&s.Offers.Count>0&&s.Offers.All(o=>Market.Niches[o.Niche].Home>0)&&s.Offers.Select(o=>Market.Niches[o.Niche].Home).Distinct().Count()>=3,"it lives on devices alone");
        Expect(s.Made.Count(m=>m.Mentor)>=3&&s.Made.All(m=>m.Home>0||m.Out<0)&&s.Made.Count(m=>m.Home>0&&m.Out>=0)>=8,$"{s.Made.Count(m=>m.Mentor)} teachers and {s.Made.Count(m=>m.Home>0)} models for devices");
        Expect(s.Busy<1e-6&&s.Sales()>1_000_000,$"answers take no servers, sales {s.Sales()}");
        var y=World.Decode(w.Encode());for(int i=0;i<3;i++){w.Step();y.Step();}Expect(w.Encode()==y.Encode(),"a loaded campaign goes the same way");
    }
    // Two friends play one world on their own computers: luck does not ask for the name of a studio or of its models.
    static void Duel(){
        int setbacks=0,finds=0;
        string Play(int seed,string name,string family){
            var w=World.Create(seed,name,6_000_000);var s=w.Me;s.Crew.Auto=false;s.Policy.On=false;var d=Design.Basic(25).With(Knobs.Pace,Knobs.All[Knobs.Pace].Levels.Length-1);
            Expect(w.Start(s,d,family),"a training for a duel "+w.TrainBlock(s,d));for(int i=0;i<16;i++){w.Step();if(s.Models.Count==1&&s.Models[0].Out<0){setbacks+=s.Models[0].Book.Took;w.Launch(s,s.Models[0]);w.Release(s,s.Models[0],Licence.Free);}}
            finds+=s.Models[0].Finds;return w.Encode().Replace(name,"?").Replace(family,"!");
        }
        for(int seed=1;seed<=5;seed++)Expect(Play(seed,"Alpha","North")==Play(seed,"Zebra","Comet"),"one world for two names, seed "+seed);
        Expect(finds>0,"strangers improve the open models: "+finds);
    }
    // Eight signs name a world: the start, the purse and the seed.
    static void Codes_(){
        var all=new HashSet<string>();
        foreach(var b in Starts.All)for(int purse=0;purse<3;purse++)foreach(int seed in new[]{1,2,3,777_777,999_999}){
            var key=new Codes.Key(b.Mode,purse,seed);string code=Codes.Write(key);
            Expect(code.Length==9&&code[4]=='-'&&all.Add(code)&&Codes.Read(code)==key&&Codes.Fault(code)=="","a code "+code);
        }
        Expect(all.Count==75,"every world has a code of its own");string one=Codes.Write(new(Mode.Late,2,123_456));var same=Codes.Read(one);
        // People type as they like: small letters, spaces and letters of the other keyboard that look the same.
        Expect(Codes.Read(" "+one.ToLower().Replace("-"," ")+" ")==same&&Codes.Read(string.Concat(one.Select(c=>"ABCEHKMPTXY".IndexOf(c) is >=0 and var i?"АВСЕНКМРТХУ"[i]:c)))==same,"a code typed by hand");
        int passed=0,tried=0;for(int i=0;i<9;i++)if(i!=4)foreach(char c in "23456789ABCDEFGHJKLMNPQRSTUVWXYZ")if(c!=one[i]){tried++;if(Codes.Fault(one[..i]+c+one[(i+1)..])=="")passed++;}
        Expect(tried==248&&passed<=2,$"one wrong sign is noticed: {passed} of {tried} pass");
        Expect(Codes.Fault("")!=""&&Codes.Fault("ABCD")!=""&&Codes.Fault("ABCD-EFG0").Contains("букв")&&Codes.Read("ABCD-EFG0")==null&&Codes.Fault(one[..8]+(one[8]=='2'?'3':'2')).Contains("опечатка"),"words for a wrong code");
        // A world remembers what it was made of.
        var w=World.Create(123_456,"Маяк",Starts.Of(Mode.Alone).Purses[1],"TX",Mode.Alone);Expect(w.Purse==1&&Codes.Read(Codes.Of(w))==new Codes.Key(Mode.Alone,1,123_456)&&World.Decode(w.Encode()).Purse==1,"the code of a world");
        var twin=World.Create(Codes.Read(Codes.Of(w)),"Маяк","TX");Expect(twin.Encode()==w.Encode(),"the same world from its code");
        Expect(Codes.Of(World.Create(5,"Маяк",777))==""&&Codes.Of(World.Create(1<<21))=="","a world of its own kind has no code");
    }
    // The end of a campaign fits into a line that can be sent to a friend.
    static void Epilogues(){
        var w=World.Create(77,"Маяк & Co «Ю»",2_500_000,"CA");var s=w.Me;while(!w.Over&&w.Month<50){Bot.Play(w,s);w.Step();}
        var e=Epilogue.Of(w);Expect(e.Name==s.Name&&e.Seed==77&&e.Mode==Mode.Usual&&e.Purse==1&&e.Place==w.Place(s)&&e.Among==w.Studios.Count&&e.Month==50&&!e.Closed&&e.Models==s.Made.Count(m=>m.Out>=0),"the end of a campaign");
        Expect(e.Path.Length==16&&Near(e.Path[^1],s.Track["share"][47])&&Near(e.Stake,w.Standing(s))&&e.Sales>0&&e.Best>0,"its path by quarters: "+string.Join(" ",e.Path.Select(v=>Dates.Short(v))));
        string line=e.Encode();var back=Epilogue.Read(line);
        Expect(line.Length<330&&line.All(c=>c<128&&c>32),$"a line of {line.Length} signs");
        Expect(back!=null&&back.Name==e.Name&&(back.Seed,back.Mode,back.Purse,back.Place,back.Among,back.Month,back.Closed,back.Models,back.Firsts)==(e.Seed,e.Mode,e.Purse,e.Place,e.Among,e.Month,e.Closed,e.Models,e.Firsts)&&back.Path.Length==e.Path.Length&&back.Path.Zip(e.Path).All(p=>Near(p.First,p.Second))&&Near(back.Stake,e.Stake)&&Near(back.Sales,e.Sales)&&Near(back.Best,e.Best),"a friend reads the same");
        Expect(Epilogue.Read(line.Insert(40,"\n ").Insert(90," "))?.Seed==77&&Epilogue.Read("Смотри [вот]: "+line+"\n")!=null,"a messenger may break the line");
        Expect(Epilogue.Read(line[..^3])==null&&Epilogue.Read("")==null&&Epilogue.Read("привет")==null&&Epilogue.Read(line[..50]+(line[50]=='A'?'B':'A')+line[51..])==null,"a broken line is not read");
        Expect(back.Same(e)&&!back.Same(e with{Seed=78})&&!back.Same(e with{Mode=Mode.Alone}),"friends compare one world");
        bool Near(double a,double b)=>Math.Abs(a-b)<=.004*Math.Max(1,Math.Abs(b));
    }
    // The world talks about the next model of every studio. The talk is vague at first and gets exact at the end.
    static void Rumours(){
        Expect(Bot.All.All(p=>p.About.Length is >40 and <150&&p.About.EndsWith('.')),"a line about every rival");
        var w=World.Create(3);var said=new List<(Studio Who,int Month,int From,int To,int Gen)>();
        while(w.Month<72){
            Bot.Play(w,w.Me);w.Step();
            foreach(var s in w.Studios.Skip(1).Where(s=>s.Project is {Kind:Origin.New})){var r=w.Rumour(s);Expect(r!=null&&r.Value.From>=w.Month&&r.Value.To>=r.Value.From&&w.Rumour(s)==r,"a rumour about "+s.Name);said.Add((s,w.Month,r.Value.From,r.Value.To,s.Project.Gen));}
        }
        var came=said.Select(r=>(r.Month,r.From,r.To,Out:r.Who.Made.Where(m=>m.Kind==Origin.New&&m.Gen==r.Gen&&m.Out>=0).Select(m=>m.Out).DefaultIfEmpty(-1).First())).Where(r=>r.Out>=0).ToArray();
        double hit=came.Average(r=>r.Out>=r.From&&r.Out<=r.To?1.0:0),late=came.Where(r=>r.Out-r.Month<=2).Average(r=>r.To-r.From),early=came.Where(r=>r.Out-r.Month>=9).Average(r=>r.To-r.From);
        Expect(came.Length>150&&hit>.7&&late<=2&&early>=3&&early<9,$"{came.Length} rumours, {hit:P0} are right, {early:F1} months wide at first and {late:F1} at the end");
        var gone=w.Studios[1];gone.Closed=true;Expect(w.Rumour(gone)==null,"nobody waits for a closed studio");
    }
    // The people for the second model come right after the first release, and the purse lives through it.
    static void Hiring(){
        foreach(long cash in Starts.Of(Mode.Usual).Purses){
            var all=Enumerable.Range(1,4).AsParallel().AsOrdered().Select(seed=>{
                var w=World.Create(seed,World.NoName,cash);var s=w.Me;int first=99;double least=1e9;
                while(w.Month<Math.Min(24,first+6)){Bot.Play(w,s);if(first==99&&s.Made.Any(m=>m.Out>=0))first=w.Month;w.Step();if(w.Month>first)least=Math.Min(least,w.Lasts(s));}
                return (Part:s.Crew.Engineers/Rules.Team(w.Target(s)),Least:least,s.Closed);}).ToArray();
            Expect(all.Average(a=>a.Part)>(cash<2_000_000?.7:1)&&all.All(a=>a.Least>4&&!a.Closed),$"{cash}: half a year after the first release a studio has {string.Join(" ",all.Select(a=>$"{a.Part:P0}"))} of the people that the second model needs, months of money {string.Join(" ",all.Select(a=>$"{a.Least:F0}"))}");
        }
    }
}
