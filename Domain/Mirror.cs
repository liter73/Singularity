using System.Collections;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
namespace Singularity;

// The same world on several computers: who sits where, how two copies are compared and how one copy takes the state of another.
public sealed partial class Match {
    public string Tag {get;set;}="";   // the same for the whole life of a match, so that a saved copy finds its people
    public int Room {get;set;}         // the number in the invitation: an old code leads to a match that is opened again
    public string Title {get;set;}="";
    public string[] Nicks {get;set;}=[]; // people by their seats
    public string[] Keys {get;set;}=[];  // prints of their secrets: anybody may open the table again and recognise the others
}
public sealed partial class World {
    public byte[] Bytes()=>JsonSerializer.SerializeToUtf8Bytes(this);
    public static World Read(ReadOnlySpan<byte> json)=>JsonSerializer.Deserialize<World>(json) is {Studios.Count:>0,Edition:Now} w?Widen(w):throw new FormatException();
    public static string Print(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes),0,8);

    // Figures that have to be the same everywhere. Processors may differ in the last digit of a number, so they are compared with a little patience.
    public double[] Pulse()=>[Month,RentPrice(),..Studios.SelectMany(s=>new[]{s.Closed?1:0,s.Cash,Stake(s),s.Models.Count,s.Offers.Sum(o=>o.Clients),s.Trust,s.PF()})];
    public static bool Alike(double[] a,double[] b)=>a!=null&&b!=null&&a.Length==b.Length&&!a.Where((v,i)=>!(Math.Abs(v-b[i])<=1e-6*Math.Max(1,Math.Abs(b[i])))).Any();

    // Takes the state of another copy without replacing the objects, so that screens keep pointing at their studios, sites and models.
    public void Become(World fresh){int seat=Seat;Graft(this,fresh);Seat=seat;Watch();}
    static readonly Dictionary<Type,FieldInfo[]> fields=new();
    static bool Alive(Type t)=>t.IsClass&&t.Assembly==typeof(World).Assembly&&t.GetMethod("<Clone>$")==null; // records never change, a new one takes the place of the old
    static void Graft(object old,object fresh){
        FieldInfo[] all;lock(fields)if(!fields.TryGetValue(old.GetType(),out all))fields[old.GetType()]=all=old.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        foreach(var f in all){
            if(f.FieldType==typeof(Studio))continue; // only points at one of the list
            object now=f.GetValue(old),next=f.GetValue(fresh);
            if(now!=null&&next!=null&&Alive(f.FieldType)){Graft(now,next);continue;}
            if(now is IList list&&next is IList newer&&f.FieldType.IsGenericType&&Alive(f.FieldType.GetGenericArguments()[0])){
                var before=list.Cast<object>().ToList();list.Clear();
                for(int i=0;i<newer.Count;i++){
                    int at=before.FindIndex(i<before.Count&&newer[i] is Studio?i:0,x=>x!=null&&Same(x,newer[i]));
                    if(at<0){list.Add(newer[i]);continue;}
                    Graft(before[at],newer[i]);list.Add(before[at]);before[at]=null;
                }
                continue;
            }
            f.SetValue(old,next);
        }
    }
    // Studios keep their places, everything else is recognised by what never changes.
    static bool Same(object a,object b)=>(a,b) switch{
        (Studio,Studio)=>true,(Model x,Model y)=>x.Name==y.Name&&x.Owner==y.Owner,(Site x,Site y)=>x.State==y.State&&x.Since==y.Since,(Pact x,Pact y)=>x.Id==y.Id,
        (Offer x,Offer y)=>x.Niche==y.Niche&&x.Sort==y.Sort,(Family x,Family y)=>x.Name==y.Name,(Stage x,Stage y)=>x.Kind==y.Kind,(Trial x,Trial y)=>x.Knob==y.Knob,_=>false};
}
