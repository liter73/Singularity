using Singularity.Race;
using static Singularity.Race.Calendar;
// The list of figures, their monthly history and the table of models.
public static class StatsTests {
    static int failed;
    static void Check(string name,Func<bool> test){
        bool ok;string why="";
        try{ok=test();}catch(Exception e){ok=false;why=" ("+e.GetType().Name+": "+e.Message+")";}
        if(!ok){failed++;Console.WriteLine("FAIL "+name+why);}
    }
    static string Encode(World w)=>new Session(11,w,0,Presets[1],0,9000,"").Encode();
    static World Play(World w,int until){while(!w.Over&&w.Period<until){Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));}return w;}
    public static void Run(){
        failed=0;var w=Play(Session.New(73).Race,60);var save=Encode(w);
        Check("codes are unique and every group is known",()=>Figures.Firms.Select(g=>g.Code).Distinct().Count()==Figures.Firms.Length&&Figures.Models.Select(g=>g.Code).Distinct().Count()==Figures.Models.Length&&Figures.Firms.All(g=>Figures.Groups.Contains(g.Group)));
        Check("every figure is a number for every studio",()=>w.Firms.All(f=>Figures.Firms.All(g=>double.IsFinite(g.Read(w,f)))));
        Check("history has one point a month and ends with today's figure",()=>w.Firms.Where(f=>!f.Closed).All(f=>Figures.Firms.All(g=>{
            var h=f.History(g);return h.Length==0?g.Book!=null||g.Read(w,f)==0||g.Read(w,f)<.05:h[^1].Month==w.Period-1&&h.Zip(h.Skip(1)).All(p=>p.Second.Month==p.First.Month+1);})));
        Check("the value of the studio in the history is the one shown at that time",()=>{
            var x=Play(Session.New(74).Race,20);double then=Figures.Find("sales").Read(x,x.Me);int month=x.Period-1;Play(x,26);return Math.Abs(x.Me.At(Figures.Find("sales"),month)-then)<1;});
        Check("a closed studio keeps its history and stops there",()=>{
            var x=Session.Decode(save).Race;var f=x.Firms.Skip(1).First(f=>!f.Closed);f.Cash=-90000000;int end=x.Period;Play(x,end+3);var h=f.History(Figures.Find("sales"));return f.Closed&&h.Length>3&&h[^1].Month<=end;});
        Check("a save keeps the history",()=>{var x=Session.Decode(save).Race;return Encode(x)==save&&x.Me.History(Figures.Find("clients")).SequenceEqual(w.Me.History(Figures.Find("clients")));});
        Check("an older save starts its history where it is loaded",()=>{
            var x=Session.Decode(save).Race;foreach(var f in x.Firms){f.Track=new();f.Tracked=-1;}
            Play(x,63);var h=x.Me.History(Figures.Find("sales"));return h.Length==3&&h[0].Month==60&&x.Me.History(Figures.Find("profit")).Length>50;});
        Check("the history stays small",()=>{int size=save.Length;var x=Session.Decode(save).Race;foreach(var f in x.Firms)f.Track=new();int bare=Encode(x).Length;Console.WriteLine($"  save {size/1024} KB, history {(size-bare)/1024} KB");return size-bare<120*1024;});
        Check("models of every studio are listed with their figures",()=>{
            var all=w.AllModels();return all.Length>20&&all.Select(m=>m.Firm).Distinct().Count()>=4&&all.All(m=>Figures.Models.Where(w.Shown).All(t=>Figures.Say(t,t.Read(w,m.Firm,m.Net)).Length>0))
                &&all.Where(m=>m.Net.Power!=null).All(m=>Figures.Of("strength").Read(w,m.Firm,m.Net)>0);});
        Check("records of models add up to records of studios",()=>w.Firms.All(f=>f.Nets.Sum(n=>Figures.Of("crowns").Read(w,f,n))==Figures.Find("records").Read(w,f)));
        Check("short numbers",()=>Figures.Say("$",940)=="940 $"&&Figures.Say("$",1250000)=="1,25 млн $"&&Figures.Say("$",3.4e9)=="3,4 млрд $"&&Figures.Say("$",-250000)=="-250 тыс. $"&&Figures.Say("%",61.6)=="62 %"&&Figures.Say("",double.NaN)=="—");
        Check("a campaign without the laboratory hides what it does not have",()=>{var x=Session.New(73).Race;x.Labs=x.Eras=false;return Figures.Firms.Where(x.Shown).All(g=>g.Group is not ("Умения"))&&Figures.Firms.Count(x.Shown)>8;});
        if(failed>0)throw new Exception(failed+" statistics checks failed");
        Console.WriteLine("Figures, history and models: passed");
    }
}
