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
}
