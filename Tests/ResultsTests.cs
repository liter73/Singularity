using System.Text.Json.Nodes;
using Singularity.Race;
using static Singularity.Race.Calendar;
// The end of a campaign and saves from the time when the game had events with a choice.
public static class ResultsTests {
    static int failed;
    static void Check(string name,Func<bool> test){
        bool ok;string why="";
        try{ok=test();}catch(Exception e){ok=false;why=" ("+e.GetType().Name+": "+e.Message+")";}
        if(!ok){failed++;Console.WriteLine("FAIL "+name+why);}
    }
    static string Encode(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    static World Play(int seed,int until){
        var w=Session.New(seed).Race;
        while(!w.Over&&w.Period<until){Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));}
        return w;
    }
    // The same save with the fields that events used to write.
    static World Old(World w,string sold="0"){
        var json=JsonNode.Parse(Encode(w));var race=json["Race"];
        race["Eventful"]=true;race["Case"]=JsonNode.Parse("""{"Kind":7,"Month":20,"Sum":900000,"Niche":-1,"Id":-1,"Who":""}""");race["SoldFor"]=int.Parse(sold);
        race["Story"]=JsonNode.Parse("""[{"Kind":0,"Month":9,"Way":1,"Title":"а","Took":"б","After":"в","Weight":3,"Honest":1,"Late":false}]""");
        race["Shut"]=JsonNode.Parse("""{"0":90}""");race["Duelling"]=JsonNode.Parse("""{"Who":"OpenAI","Niche":0,"Price":1,"Until":90}""");
        race["Firms"][0]["Flows"]=new JsonArray(Flow(w.Period-2,w.Period+3,1000),Flow(w.Period+2,w.Period+2,5000,"OpenAI"),Flow(w.Period-1,w.Period+4,-700));
        return Session.Decode(json.ToJsonString()).Race;
        static JsonNode Flow(int from,int until,int sum,string who=null)=>new JsonObject{["From"]=from,["Until"]=until,["Sum"]=sum,["Reason"]="р",["Who"]=who};
    }
    public static void Run(){
        var w=Play(73,20);
        Check("an older save opens, gets the promised money and goes on",()=>{
            var old=Old(w);bool paid=old.Me.Cash==w.Me.Cash+3*1000+5000&&old.Me.Flows==null&&!Encode(old).Contains("\"Flows\"")&&!Encode(old).Contains("\"Case\"");
            old.Advance(Month(old.Period+3));return paid&&old.Period==w.Period+3&&!old.Over;});
        Check("a studio sold in an older version may be played further",()=>!Old(w,"900000").Over);
        Check("money is paid once",()=>{var old=Old(w);return Session.Decode(Encode(old)).Race.Me.Cash==old.Me.Cash;});
        Check("a broke studio knows its best month",()=>{
            var x=Session.Decode(Encode(w)).Race;x.Me.Cash=-90000000;x.Advance(Month(x.Period+1));return x.Me.Closed&&x.Over&&!x.Victory&&x.Trail[x.Peak()]==x.Trail.Max();});
        Check("the whole campaign has a value for every month",()=>{var x=Play(74,72);return x.Trail.Count==x.Months&&x.Field.Count==x.Months;});
        if(failed>0)throw new Exception(failed+" checks of the results failed");
        Console.WriteLine("Results and older saves: passed");
    }
}
