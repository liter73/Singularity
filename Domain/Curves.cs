using System.Globalization;
namespace Singularity.Race;
public record Probe(double Loss,double Completion,double Reasoning){
    public Probe Blend(Probe b,double t)=>new(Loss+(b.Loss-Loss)*t,Completion+(b.Completion-Completion)*t,Reasoning+(b.Reasoning-Reasoning)*t);
}
public record ReferencePoint(string Series,int Size,int Step,Probe Value);
public static class Curves {
    public static readonly ReferencePoint[] Data=Read();
    static ReferencePoint[] Read(){
        using var r=new StreamReader(typeof(Curves).Assembly.GetManifestResourceStream("Domain.curves.csv"));
        double D(string s)=>double.Parse(s,CultureInfo.InvariantCulture);
        return r.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(line=>{
            var p=line.Trim().Split(',');
            return new ReferencePoint(p[0],int.Parse(p[1]),int.Parse(p[2]),new(D(p[3]),D(p[4]),D(p[5])));
        }).ToArray();
    }
    static double Fraction(double x,double a,double b)=>a==b?0:Math.Log(x/a)/Math.Log(b/a);
    // Interpolate in log tokens and log size. Never use held-out families here.
    public static Probe At(int size,double tokens,int excluded=0){
        var rows=Data.Where(x=>x.Series=="base"&&x.Size!=excluded).ToArray();
        int lo=rows.Where(x=>x.Size<=size).Select(x=>x.Size).DefaultIfEmpty(rows.Min(x=>x.Size)).Max();
        int hi=rows.Where(x=>x.Size>=size).Select(x=>x.Size).DefaultIfEmpty(rows.Max(x=>x.Size)).Min();
        Probe Point(int n){
            var curve=rows.Where(x=>x.Size==n).OrderBy(x=>x.Step).ToArray();
            double step=Math.Clamp(tokens/2097152,curve.First().Step,curve.Last().Step);
            var a=curve.Last(x=>x.Step<=step);var b=curve.First(x=>x.Step>=step);
            return a.Value.Blend(b.Value,Fraction(step,a.Step,b.Step));
        }
        return Point(lo).Blend(Point(hi),Fraction(size,lo,hi));
    }
}
