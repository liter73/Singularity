using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
namespace Singularity;

// What a player does, as data: the name of a command of the world and everything given to it.
// The same order does the same on every computer, so a match sends orders and not worlds.
public sealed record Order(string Do,JsonElement[] With);
public static class Orders {
    // Commands that a player may send. The first argument is always the studio of the sender.
    static readonly string[] names=[
        nameof(World.Hire),nameof(World.Start),nameof(World.Hurryup),nameof(World.Make),nameof(World.Tune),nameof(World.Recast),nameof(World.Update),nameof(World.Try),nameof(World.Launch),nameof(World.Charge),nameof(World.Withdraw),nameof(World.Release),nameof(World.Take),
        nameof(World.Pursue),nameof(World.Drop),nameof(World.Publish),nameof(World.Raise),nameof(World.Rename),
        nameof(World.Found),nameof(World.Expand),nameof(World.Refit),nameof(World.Abandon),nameof(World.Leave),nameof(World.Fill),nameof(World.Swap),nameof(World.Rent),nameof(World.Lend),nameof(World.Sign),nameof(World.Give),nameof(World.Divide),
        nameof(World.Offer),nameof(World.Agree),nameof(World.Decline),nameof(World.Undo),nameof(World.Shield),nameof(World.Poach),nameof(World.Distil),nameof(World.Push),nameof(World.Halt),nameof(World.Accuse),
        nameof(World.Equip),nameof(World.Direct),nameof(World.Fund),nameof(World.Lab),nameof(World.Second),nameof(World.Queue),nameof(World.Wish),nameof(World.Sell)];
    static readonly Dictionary<string,MethodInfo> all=typeof(World).GetMethods(BindingFlags.Public|BindingFlags.Instance).
        Where(m=>names.Contains(m.Name)&&m.ReturnType==typeof(bool)&&m.GetParameters() is {Length:>0} p&&p[0].ParameterType==typeof(Studio)&&(m.Name!=nameof(World.Leave)||p[1].ParameterType==typeof(Site))).ToDictionary(m=>m.Name);
    public static IEnumerable<string> Names=>names;
    public static bool Known(string name)=>name!=null&&all.ContainsKey(name);

    // A call written in the code of a screen, such as g.Hire(Us,4,5,true), becomes an order.
    public static Order From(World w,Expression<Func<bool>> call){
        if(call.Body is not MethodCallExpression {Object:not null} c||!Known(c.Method.Name)||all[c.Method.Name]!=c.Method)throw new ArgumentException("Not a command: "+call.Body);
        var args=c.Arguments.Select(a=>a is ConstantExpression k?k.Value:Expression.Lambda(a).Compile(true).DynamicInvoke()).ToArray();
        return Pack(w,c.Method.Name,args);
    }
    public static Order Pack(World w,string name,params object[] args){
        var m=all[name];var p=m.GetParameters();var s=(Studio)args[0];Studio near=s;var with=new List<JsonElement>();
        for(int i=1;i<p.Length;i++){
            object v=args[i];if(v is Studio x)near=x;
            with.Add(v switch{
                null=>Tell<object>(null),Studio y=>Tell(w.Studios.IndexOf(y)),State t=>Tell(t.Code),
                Site y=>Tell(s.Sites.IndexOf(y)),Project y=>Tell(y==s.Side?1:0),World.Shared y=>Tell(new[]{y.Author,y.Model.Name}),
                Model y=>near.Models.Contains(y)||near==s&&s.Project?.Name==y.Name?Tell(y.Name):Tell(new[]{w.Library().First(l=>l.Model==y).Author,y.Name}),
                _=>JsonSerializer.SerializeToElement(v,p[i].ParameterType)});
        }
        return new(name,with.ToArray());
    }
    static JsonElement Tell<T>(T v)=>JsonSerializer.SerializeToElement(v);
    // Does the order in the name of a studio. A wrong order changes nothing and is the same nothing everywhere.
    public static bool Run(World w,int seat,Order o){
        if(o?.With==null||!Known(o.Do)||seat<0||seat>=w.Studios.Count)return false;
        var m=all[o.Do];var p=m.GetParameters();if(o.With.Length!=p.Length-1)return false;
        var s=w.Studios[seat];var near=s;var args=new object[p.Length];args[0]=s;
        try{
            for(int i=1;i<p.Length;i++){
                var e=o.With[i-1];var t=p[i].ParameterType;if(e.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined){if(t.IsValueType)return false;continue;}
                object v=t==typeof(Studio)?near=w.Studios[e.GetInt32()]:t==typeof(State)?States.Get(e.GetString()):t==typeof(Site)?s.Sites[e.GetInt32()]:t==typeof(Project)?e.GetInt32()==1?s.Side:s.Project:
                    t==typeof(World.Shared)?Find(w,e):t==typeof(Model)?e.ValueKind==JsonValueKind.Array?Find(w,e)?.Model:Mine(w,near,s,e.GetString()):e.Deserialize(t);
                if(v==null)return false;args[i]=v;
            }
            return (bool)m.Invoke(w,args);
        }catch(Exception e) when(e is JsonException or FormatException or InvalidOperationException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException or TargetInvocationException or OverflowException or NullReferenceException){return false;}
    }
    static World.Shared Find(World w,JsonElement e){string author=e[0].GetString(),name=e[1].GetString();return w.Library().FirstOrDefault(x=>x.Author==author&&x.Model.Name==name);}
    static Model Mine(World w,Studio near,Studio s,string name)=>near.Models.Find(m=>m.Name==name)??(near==s&&s.Project?.Name==name?w.Draft(s,s.Project):null);
}
public static class Rulebook {
    public static Policy Copy(this Policy p)=>JsonSerializer.Deserialize<Policy>(JsonSerializer.Serialize(p));
}
// Settings that the screens used to change directly. In a match every change has to be an order.
public sealed partial class World {
    public bool Equip(Studio s,Model m,string code,bool on)=>s.Models.Contains(m)&&Equip(m,code,on);
    public bool Direct(Studio s,Policy p){
        if(!Trading(s)||p==null||!(p.Spend is >=0 and <=1)||!(p.Aim is 0 or >=1 and <=100)||!(p.Bet is >=0 and <=1)||p.Reserve is <0 or >60||p.Renew is <0 or >2||p.Taste is <0 or >2||p.Avoid==null||p.Avoid.Count>60)return false;
        s.Policy=p;return true;
    }
    // The part of the sales that goes to science while the studio hires by itself.
    public bool Fund(Studio s,double part){if(!Trading(s)||!(part is >=0 and <=1))return false;s.Crew.Part=part;return true;}
    public bool Lab(Studio s,bool helper,bool hide){s.Helper=helper;s.Hide=hide;return true;}
    public bool Second(Studio s,int rescue,bool ship){if(rescue is <0 or >2)return false;s.Rescue=rescue;s.Ship=ship;return true;}
    public bool Queue(Studio s,List<Follow> main,List<Follow> line){
        if(!Trading(s)||line==null||line.Count>40||main?.Count>40||line.Concat(main??[]).Any(f=>f==null||!Enum.IsDefined(f.Tier)||!Enum.IsDefined(f.Kind)||f.Skill<0||f.Skill>=Skills.Count))return false;
        s.Line=line.ToList();if(main!=null&&s.Project!=null)s.Project.Line=main.ToList();return true;
    }
    public bool Wish(Studio s,Model m,Licence open){if(!s.Models.Contains(m)||!Enum.IsDefined(open))return false;m.Wish=open;return true;}
    // How the model that is still in training will be sold.
    public bool Sell(Studio s,Project p,double[] price,bool auto,Licence open,List<string> barred){
        if(p==null||p!=s.Project&&p!=s.Side||price?.Length!=4||price.Any(v=>!(v>=0)||v>1e6)||barred==null||!Enum.IsDefined(open))return false;
        p.Price=(double[])price.Clone();p.Auto=auto;p.Open=open;p.Barred=barred.ToList();return true;
    }
}
