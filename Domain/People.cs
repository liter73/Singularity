namespace Singularity;

// Researchers read, invent and measure. Engineers build models. Everybody else grows with the sales.
public sealed class Crew {
    public double Researchers {get;set;}=4;
    public double Engineers {get;set;}=5;
    public double WantResearchers {get;set;}=4;
    public double WantEngineers {get;set;}=5;
    public bool Auto {get;set;}=true; // the studio hires by itself
    public double Part {get;set;}=.12; // the part of the sales that goes to researchers
}
public static class People {
    public const double Senior=1.4; // a researcher costs more than an engineer
    // Dollars a month for an engineer. The whole field hunts for the same people.
    public static double Wage(int month)=>11_000*Math.Exp(.11*month/12);
    // Researchers of an ordinary studio, the prices of studies grow with it.
    public static double Folk(int month)=>5*Math.Exp(.36*month/12);
    // A team grows by a tenth in a month, a small one by two people: new people have to learn.
    public const double Grow=.1,Least=2,Shrink=.2;
}
public sealed partial class Studio {
    public Crew Crew {get;set;}=new();
}
public sealed partial class World {
    public static double Wages(Studio s,int month)=>(s.Crew.Engineers+s.Crew.Researchers*People.Senior)*People.Wage(month)*(s.Loyal?Loyalty:1);
    // Sales, support and accounting grow with the business, people at the sites with the servers.
    public const double Support=.12;
    public long Payroll(Studio s)=>(long)(Wages(s,Month)+8_000+Support*s.Sales()+s.Draw()*1000*18);
    // Months until the money ends if sales and expenses stay as they are.
    public const double Calm=15,Tight=6;
    public double Runway(Studio s){double burn=Running(s)-s.Sales();return burn<=0?double.PositiveInfinity:s.Purse/burn;}
    // What the studio would hire by itself: enough engineers for the next model and researchers for a part of the sales.
    // Two teams work at once, and a model that comes out sooner pays for more people than the first team needs. Rivals save on them.
    const double Both=1.75;
    // Money of a month that new people can count on. The books are some months behind, and a new model will soon bring something: half of its forecast is taken for sure.
    // So the people for the second model start to come in the month of the first release. Rivals look only at the books.
    double Hope(Studio s)=>s.Human?Math.Max(Math.Max(s.Sales(),s.Sales(1)),.5*s.Models.Where(m=>m is {Out:>=0,Came:null,Hoped:not null}).Sum(m=>m.Hoped![1])):s.Sales();
    public (double Researchers,double Engineers) Advice(Studio s){
        double team=Rules.Team(Math.Max(Closing(s)?.4*Tried(s):Target(s),s.Project?.Design.Size??0))*(s.Human?Both:1.25),mind=Math.Max(4,s.Crew.Part*Income()/(People.Wage(Month)*People.Senior));
        // A studio lives on its sales or on its purse: three years of it count as sales. Science does not stop while there is money for it.
        double Income()=>s.Human?Math.Max(s.Sales(),s.Purse/36d):s.Made.Any(m=>m.Out>=0)?s.Sales():s.Purse/36d;
        // A studio that loses money looks at how long it will last: first it stops hiring, then it lets people go.
        double left=Runway(s),free=(.9*Hope(s)+Math.Max(0,s.Cash-Tight*Running(s))/Calm-Running(s))/People.Wage(Month);
        // Before the first release the purse has to last until the model is ready and some months more. People who wait for hands only lose this time.
        if(!s.Made.Any(m=>!m.Fresh))free=Math.Max(free,(s.Cash/((s.Project is {} p?Ahead(s,p).Sum():Engineer.Road(Target(s)))+Tight)-Running(s))/People.Wage(Month));
        team=Math.Min(team,s.Crew.Engineers+Math.Max(0,Math.Floor(free)));mind=Math.Min(mind,s.Crew.Researchers+Math.Max(0,Math.Floor(free/People.Senior)));
        if(left<Tight){team=Math.Min(team,Math.Max(4,s.Crew.Engineers*.8));mind=Math.Min(mind,Math.Max(2,s.Crew.Researchers*.7));}
        return Bound(s,Math.Ceiling(Math.Min(mind,5*People.Folk(Month))),Math.Ceiling(team),left<Tight);
    }
    public bool Hire(Studio s,double researchers,double engineers,bool auto){
        if(!Trading(s)||!(researchers>=0&&engineers>=1)||researchers>1e5||engineers>1e5)return false;
        s.Crew.WantResearchers=Math.Round(researchers);s.Crew.WantEngineers=Math.Round(engineers);s.Crew.Auto=auto;return true;
    }
    void RunCrew(Studio s){
        var c=s.Crew;if(c.Auto)(c.WantResearchers,c.WantEngineers)=Advice(s);
        double Next(double have,double want)=>want>have?Math.Min(want,have+Math.Max(People.Least,Math.Ceiling(have*People.Grow))):Math.Max(want,have-Math.Max(1,Math.Ceiling(have*People.Shrink)));
        double r=Next(c.Researchers,c.WantResearchers),e=Next(c.Engineers,c.WantEngineers);
        // Those who leave get one more month.
        double leave=Math.Max(0,c.Researchers-r)*People.Senior+Math.Max(0,c.Engineers-e);if(leave>0)Pay(s,-(long)(leave*People.Wage(Month)),Costs.People);
        c.Researchers=r;c.Engineers=e;
    }
}
