using System.Text;
using System.Text.Json;
namespace Singularity;

// A copy of a match on this computer: a line about it and the packed world.
public sealed record Kept(string Tag,string Title,int Month,int Last,string[] Nicks,string[] Studios,int Seat,bool Over,DateTime When,string Way=""){ // Way leads a guest back to the host
    public string File=>$"{Tag}-{Seat}.match";
}
public static class Archive {
    public static Kept HeadOf(World w,int seat,string way="")=>new(w.Match.Tag,w.Match.Title,w.Month,w.Last,w.Match.Nicks,w.Players.Select(s=>s.Name).ToArray(),seat,w.Over,DateTime.Now,way);
    static bool Fine(string tag)=>tag is {Length:>0 and <=64}&&tag.All(char.IsAsciiLetterOrDigit);
    public static void Save(string folder,Kept head,byte[] world){
        if(!Fine(head.Tag))return;
        try{
            Directory.CreateDirectory(folder);string path=Path.Combine(folder,head.File),fresh=path+".tmp";
            using(var f=new FileStream(fresh,FileMode.Create,FileAccess.Write)){f.Write(JsonSerializer.SerializeToUtf8Bytes(head));f.WriteByte((byte)'\n');f.Write(Wire.Squeeze(world));}
            File.Move(fresh,path,true);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
    static Kept Head(string path){
        try{using var f=new StreamReader(path,Encoding.UTF8);return JsonSerializer.Deserialize<Kept>(f.ReadLine()??"") is {} k&&Fine(k.Tag)?k:null;}
        catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException){return null;}
    }
    public static Kept[] List(string folder){
        try{return Directory.Exists(folder)?Directory.GetFiles(folder,"*.match").Select(Head).Where(k=>k!=null).OrderByDescending(k=>k.When).ToArray():[];}catch(IOException){return [];}
    }
    // Nothing means that the copy is broken or belongs to other rules.
    public static World Load(string folder,Kept k){
        try{
            var all=File.ReadAllBytes(Path.Combine(folder,k.File));int line=Array.IndexOf(all,(byte)'\n');
            var w=World.Read(Wire.Expand(all[(line+1)..]));if(w.Match==null||k.Seat<0||k.Seat>=w.Match.Players)return null;w.Seat=k.Seat;return w;
        }catch(Exception e) when(e is IOException or JsonException or InvalidDataException or InvalidOperationException or FormatException or UnauthorizedAccessException){return null;}
    }
    public static void Delete(string folder,Kept k){try{File.Delete(Path.Combine(folder,k.File));}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}}
}
