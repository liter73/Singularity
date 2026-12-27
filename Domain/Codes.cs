using System.Text;
namespace Singularity;

// Two people who want to play the same world tell each other eight signs: the start, the purse and the seed.
public static class Codes {
    // It grows when the same seed begins to give another world.
    const int Rules=1;
    // Nothing here can be taken for something else: there is no zero, no one, no O and no I.
    const string Signs="23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    const long Body=(1L<<30)-1,Mix=0x2545F491;
    public const int Seeds=1<<20;
    public sealed record Key(Mode Mode,int Purse,int Seed);
    // Neighbouring seeds should not look alike, so the bits are mixed before they are written down.
    static long Stir(long x){x=x*Mix&Body;return x^x>>15;}
    static long Settle(long x){long back=Mix;for(int i=0;i<5;i++)back=back*(2-Mix*back)&Body;return (x^x>>15)*back&Body;}
    static long Check(long x)=>(long)((ulong)unchecked(x*(long)0x9E3779B97F4A7C15UL)>>54);
    public static string Write(Key key){
        if(key==null||key.Seed is <0 or >=Seeds||key.Purse is <0 or >7)return "";
        long body=Stir((long)Rules<<26|(long)key.Mode<<23|(long)key.Purse<<20|(uint)key.Seed),all=body<<10|Check(body);
        return string.Concat(Enumerable.Range(0,8).Select(i=>(i==4?"-":"")+Signs[(int)(all>>35-5*i&31)]));
    }
    // The world of a match belongs to its host, nobody can begin it again alone.
    public static string Of(World w)=>w.Match!=null?"":Write(new(w.Mode,w.Purse,w.Seed));
    // People type small letters, spaces and letters of the other keyboard that look the same.
    static string Clean(string text){
        const string other="АВСЕНКМРТХУ",same="ABCEHKMPTXY";
        return string.Concat((text??"").ToUpperInvariant().Where(c=>!char.IsWhiteSpace(c)&&c is not ('-' or '–' or '—')).Select(c=>other.IndexOf(c) is >=0 and var i?same[i]:c));
    }
    static (Key Key,string Fault) Parse(string text){
        string s=Clean(text);if(s.Length!=8||s.Any(c=>!Signs.Contains(c)))return (null,"Код мира состоит из 8 букв и цифр, в нём нет нуля, единицы, O и I");
        long all=0;foreach(char c in s)all=all<<5|(uint)Signs.IndexOf(c);long body=all>>10;if(Check(body)!=(all&1023))return (null,"В коде опечатка");
        long x=Settle(body);var key=new Key((Mode)(x>>23&7),(int)(x>>20&7),(int)(x&Seeds-1));
        return x>>26!=Rules||(int)key.Mode>=Starts.All.Length||key.Purse>=Starts.Of(key.Mode).Purses.Length?(null,"Этот код из другой версии игры"):(key,"");
    }
    public static string Fault(string text)=>Parse(text).Fault;
    public static Key Read(string text)=>Parse(text).Key;
}
// What is left of a campaign when it is over. It fits into a line of text, and a friend who has played the same world can put it next to his own.
// Path is the founders' share at the end of every quarter.
public sealed record Epilogue(string Name,Mode Mode,int Purse,int Seed,int Place,int Among,bool Closed,int Month,double Stake,double Sales,int Models,double Best,int Firsts,double[] Path){
    public static Epilogue Of(World w){
        var s=w.Me;var share=s.Track.GetValueOrDefault("share")??[];
        return new(s.Name,w.Mode,w.Purse,w.Seed,w.Place(s),w.Studios.Count,s.Closed,w.Month,w.Standing(s),s.Pages.Sum(p=>(double)p.Income),s.Made.Count(m=>m.Out>=0),
            Math.Round(s.Made.Where(m=>m.Out>=0).Select(World.Mark).DefaultIfEmpty(0).Max()),s.Firsts.Count,share.Where((_,i)=>i%3==2).ToArray());
    }
    public bool Same(Epilogue x)=>x!=null&&(x.Mode,x.Purse,x.Seed)==(Mode,Purse,Seed);
    // Money from nothing to trillions fits into two bytes when only its order matters.
    static ushort Pack(double v)=>(ushort)Math.Round(Math.Min(16,Math.Log10(1+Math.Max(0,v)))*4000);
    static double Open(ushort v)=>Math.Pow(10,v/4000.0)-1;
    static ushort Sum(ReadOnlySpan<byte> bytes){uint sum=0xFFFF;foreach(byte b in bytes){sum^=(uint)b<<8;for(int i=0;i<8;i++)sum=(sum&0x8000)!=0?sum<<1^0x1021:sum<<1;}return (ushort)sum;}
    public string Encode(){
        using var memory=new MemoryStream();var w=new BinaryWriter(memory,Encoding.UTF8);
        w.Write((byte)1);w.Write((byte)Mode);w.Write((sbyte)Purse);w.Write(Seed);w.Write((byte)Place);w.Write((byte)Among);w.Write(Closed);w.Write((byte)Month);
        w.Write(Pack(Stake));w.Write(Pack(Sales));w.Write((ushort)Models);w.Write((ushort)Best);w.Write((ushort)Firsts);w.Write((byte)Path.Length);foreach(double v in Path)w.Write(Pack(v));w.Write(Name);
        w.Write(Sum(memory.ToArray()));return "["+Convert.ToBase64String(memory.ToArray()).TrimEnd('=').Replace('+','-').Replace('/','_')+"]";
    }
    // A letter may have words around the line, and a messenger may have broken it.
    public static Epilogue Read(string text){
        text??="";for(int at=text.IndexOf('[');at>=0;at=text.IndexOf('[',at+1)){int end=text.IndexOf(']',at);if(end<0)break;if(Parse(string.Concat(text[(at+1)..end].Where(c=>!char.IsWhiteSpace(c)))) is {} e)return e;}
        return null;
    }
    static Epilogue Parse(string line){
        try{
            byte[] all=Convert.FromBase64String(line.Replace('-','+').Replace('_','/')+new string('=',(4-line.Length%4)%4));if(all.Length<24||Sum(all.AsSpan(0,all.Length-2))!=BitConverter.ToUInt16(all,all.Length-2))return null;
            using var r=new BinaryReader(new MemoryStream(all,0,all.Length-2),Encoding.UTF8);if(r.ReadByte()!=1)return null;
            var mode=(Mode)r.ReadByte();int purse=r.ReadSByte(),seed=r.ReadInt32(),place=r.ReadByte(),among=r.ReadByte();bool closed=r.ReadBoolean();int month=r.ReadByte();double stake=Open(r.ReadUInt16()),sales=Open(r.ReadUInt16());int models=r.ReadUInt16(),best=r.ReadUInt16(),firsts=r.ReadUInt16();
            var path=new double[r.ReadByte()];for(int i=0;i<path.Length;i++)path[i]=Open(r.ReadUInt16());string name=r.ReadString();
            return (int)mode>=Starts.All.Length||name.Length>World.NameLimit?null:new(name,mode,purse,seed,place,among,closed,month,stake,sales,models,best,firsts,path);
        }catch(Exception e) when(e is FormatException or EndOfStreamException or ArgumentException){return null;}
    }
}
