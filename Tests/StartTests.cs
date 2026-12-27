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
    }
    // The rivals have lived for almost four years when the player comes with people, a hall and servers.
    static void Afterwards(){
        var w=World.Create(5,"Маяк",120_000_000,"TN",Mode.Late);var s=w.Me;var others=w.Studios.Skip(1).ToArray();
        Expect(w.Month==Dates.At(2022,11)&&s.Name=="Маяк"&&s.Human&&!s.Closed&&!w.Over,"the campaign begins in "+Dates.Name(w.Month));
        Expect(others.Count(x=>!x.Closed)>=4&&others.Any(x=>x.Clients(6)>0||x.Sales()>1_000_000)&&others.All(x=>!x.Human),"rivals already have buyers");
        Expect(w.Papers.Count>15&&w.Papers.Keys.All(s.Has),"the studio has read everything that is published");
        Expect(s.Crew.Engineers>=15&&s.Crew.Researchers>=10&&s.Sites.Count==2&&s.Sites.All(x=>x.State=="TN")&&s.OwnPF()>20,$"people {s.Crew.Engineers}+{s.Crew.Researchers}, a hall and {s.OwnPF():F0} PF");
        Expect(s.Cash is >60_000_000 and <120_000_000&&s.Skilled>1&&s.Owned==1,"most of the money is still there "+s.Cash);
        // The world before the player does not depend on the player.
        var x=World.Create(5,"Другая студия",60_000_000,"CA",Mode.Late);string All(World v)=>string.Join("",v.Studios.Skip(1).Select(o=>System.Text.Json.JsonSerializer.Serialize(o)));Expect(All(w)==All(x),"the same rivals for everybody");
        Expect(World.Create(6,"Маяк",120_000_000,"TN",Mode.Late).Studios[1].Cash!=w.Studios[1].Cash,"another world has other rivals");
        // The texts for the first model are ready, and there are people enough to train it. The second one goes the whole way.
        var d=Engineer.ForNiche(w,s,Design.Basic(),6,w.Reads(s,w.Target(s)),null,null,Engineer.Others,w.Target(s));var way=w.Stages(s,Origin.New,d,w.Guess(s));
        Expect(way.All(t=>t.Kind!=Phase.Prepare)&&way.All(t=>t.Labour/t.Months<=s.Crew.Engineers+1)&&way.Sum(t=>t.Months)<14.5,$"the first model takes {way.Sum(t=>t.Months):F1} months: "+string.Join(" ",way.Select(t=>$"{t.Kind} {t.Labour/t.Months:F0}")));
        for(int i=0;i<20;i++){Bot.Play(w,s);w.Step();}
        Expect(w.Stages(s,Origin.New,d,w.Guess(s))[0].Kind==Phase.Prepare&&s.Made.Any(m=>m.Out>=0),"the second model needs texts of its own");
        Expect(s.Crew.Researchers>=10,"researchers stay while there is money "+s.Crew.Researchers);
        Expect(!s.Closed&&s.Track["pf"].Count==20&&s.History(Measures.Find("pf"))[0].Month==Dates.At(2022,11),"the studio sells its first model and has a history of its own");
        var y=World.Decode(w.Encode());for(int i=0;i<4;i++){w.Step();y.Step();}Expect(w.Encode()==y.Encode(),"a loaded campaign goes the same way");
    }
}
