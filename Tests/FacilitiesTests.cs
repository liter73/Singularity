using Singularity.Race;
using static Singularity.Race.Calendar;

static class FacilitiesTests {
    public static void Run(){
        void Verify(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("OK "+label);}
        Verify(World.Zones.Length==51&&World.Zones.Select(z=>z.Code).Distinct().Count()==51&&World.Zones.All(z=>z.Power.Length==6&&z.Power.Min()>0),"50 states and DC, 306 annual rates");
        Verify(World.Zones[0].Rate(0)==6.85&&World.Zones[1].Rate(60)==6.12&&World.Zones[2].Rate(60)==8.05,"rates by year, legacy region order");
        var w=World.FreePlay(61);var f=w.Me;
        Verify(w.Buyers(0,180)>w.Buyers(0,255)&&w.Buyers(0,261)==0,"demand curve");
        Verify(!w.Construct(f,-1)&&!w.Construct(f,51)&&w.Construct(f,1),"valid map location");
        w.Advance(Month(5));var s=f.Sites.Single();
        Verify(w.Equip(f,s,0)&&w.Equip(f,s,0)&&!w.Equip(f,s,0),"two slots per hall");
        int cash=f.Cash;
        Verify(!w.Expand(w.Firms[1],s)&&w.Expand(f,s)&&!w.Expand(f,s),"ownership, no duplicate construction");
        s.Paused=true;w.Advance(Month(6));
        Verify(s.Stages==2&&s.Bill.Capacity==4608&&s.Halls==1,"pause retains installed capacity");
        s.Paused=false;var forecast=f.Forecast(w.Period);w.Advance(Month(7));
        Verify(f.Cash==forecast&&s.Stages==1,"cash forecast with works");
        string Save(World race)=>new Session(10,race,0,Presets[1],0,9000,"").Encode();
        w.Advance(Month(8));
        Verify(s.Halls==2&&s.Limit()==32&&s.Invested==84000+138000+3*s.Extension(),"expansion cost and power");
        var oldPue=s.Pue();Verify(w.Cool(f,s)&&!w.Cool(f,s)&&s.Pue()<oldPue,"cooling upgrade");
        Verify(!w.Refit(f,s,0,4)&&w.Refit(f,s,0,1)&&!w.ExitSite(f,s)&&s.Servers[0].Model==0,"refit reservation and release gate");
        var copy=Session.Decode(Save(w)).Race;
        w.Advance(Month(9));copy.Advance(Month(9));
        Verify(Save(copy)==Save(w)&&s.Servers[0].Model==1&&s.Bill.Capacity==6912,"refit continuation and cutover");
        Verify(w.Refit(f,s,0,-1)&&s.Bill.Capacity==6912,"month contract preserved");
        w.Advance(Month(10));Verify(s.Servers.Count==1&&s.Bill.Capacity==2304&&f.Books.Last().Capex<0,"sale and capacity release");
        var legacy=System.Text.Json.Nodes.JsonNode.Parse(Save(w));legacy["Version"]=8;
        var old=legacy["Race"]["Firms"][0]["Sites"][0].AsObject();
        foreach(var key in new[]{"Halls","Cooling","Retiring","Replacement","Stages"})old.Remove(key);
        var migrated=Session.Decode(legacy.ToJsonString());
        Verify(migrated.Version==10&&migrated.Race.Me.Sites.Single() is {Halls:1,Retiring:-1,Region:1},"0.9 migration");
        for(int i=0;i<51;i++){
            var test=new World{Firms=new(){new Firm(),new Firm()}};
            VerifySite(test,i);
        }
        Console.WriteLine("OK build on all 51 map locations");
    }
    static void VerifySite(World w,int i){
        if(!w.Construct(w.Me,i)||w.Me.Sites.Single().Draw()*(World.Zones[i].Months+1)!=World.Zones[i].BuildCost)throw new Exception("cost "+i);
    }
}
