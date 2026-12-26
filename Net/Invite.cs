using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
namespace Singularity;

// The way to a room as a short line that can be sent to a friend or read aloud: addresses of the host, the port and the number of the room.
public sealed record Invite(IPAddress[] At,int Port=Wire.Door,int Room=-1,string Name=""){
    const string Letters="0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    // Letters that look alike mean the same, also those of the Russian keyboard.
    const string Like="OОILUАВЕЗКМНРСТХУ",Means="0011VABE3KMHPCTXY";
    sealed class Bits{
        readonly List<bool> all=new();int at;
        public int Count=>all.Count;
        public void Put(uint v,int n){for(int i=n-1;i>=0;i--)all.Add((v>>i&1)==1);}
        public uint Take(int n){uint v=0;for(int i=0;i<n;i++)v=v<<1|(at<all.Count&&all[at++]?1u:0);return v;}
    }
    static string Sum(string body){var h=SHA256.HashData(Encoding.ASCII.GetBytes("Singularity"+body));return ""+Letters[h[0]&31]+Letters[h[1]&31];}
    static uint Number(IPAddress a){var b=a.GetAddressBytes();return (uint)(b[0]<<24|b[1]<<16|b[2]<<8|b[3]);}
    static IPAddress Address(uint n)=>new(new[]{(byte)(n>>24),(byte)(n>>16),(byte)(n>>8),(byte)n});
    // Addresses of home networks begin the same way, so the beginning is left out.
    static readonly (uint Start,int Free)[] homes=[(0xC0A80000,16),(0x0A000000,24),(0xAC100000,20),(0,32)];
    public string Code(){
        var bits=new Bits();bits.Put(1,2);bits.Put(Port==Wire.Door?0u:1,1);if(Port!=Wire.Door)bits.Put((uint)Port,16);bits.Put((uint)Math.Max(0,Room),20);
        var four=At.Where(a=>a.AddressFamily==AddressFamily.InterNetwork).Take(3).ToArray();var six=At.FirstOrDefault(a=>a.AddressFamily==AddressFamily.InterNetworkV6);
        bits.Put((uint)four.Length,2);
        foreach(var a in four){uint n=Number(a);int form=Array.FindIndex(homes,h=>h.Free==32||n>>h.Free==h.Start>>h.Free);bits.Put((uint)form,2);int free=homes[form].Free;bits.Put(free==32?n:n&(1u<<free)-1,free);}
        bits.Put(six==null?0u:1,1);if(six!=null)foreach(byte b in six.GetAddressBytes())bits.Put(b,8);
        while(bits.Count%5!=0)bits.Put(0,1);
        var body=new StringBuilder();for(int i=bits.Count/5;i>0;i--)body.Append(Letters[(int)bits.Take(5)]);
        string all=body+Sum(body.ToString());return string.Join("-",all.Chunk(4).Select(c=>new string(c)));
    }
    // What brings a guest back to the same room: a code, or the address that was typed instead of one.
    public string Text=>Room>=0?Code():Name!=""?$"{Name}:{Port}":At.Length>0?new IPEndPoint(At[0],Port).ToString():"";
    // Reads a code, an address or a name of a computer. Nothing means that it is none of them.
    public static Invite Read(string text){
        text=(text??"").Trim();if(text=="")return null;
        return Decode(text)??Plain(text);
    }
    static Invite Decode(string text){
        var clean=new StringBuilder();
        foreach(char c in text.ToUpperInvariant()){if(c is '-' or ' ' or '–' or '—')continue;int like=Like.IndexOf(c);char d=like>=0?Means[like]:c;if(Letters.IndexOf(d)<0)return null;clean.Append(d);}
        string all=clean.ToString();if(all.Length<8||Sum(all[..^2])!=all[^2..])return null;
        var bits=new Bits();foreach(char c in all[..^2])bits.Put((uint)Letters.IndexOf(c),5);
        if(bits.Take(2)!=1)return null;
        int port=bits.Take(1)==1?(int)bits.Take(16):Wire.Door,room=(int)bits.Take(20),four=(int)bits.Take(2);var at=new List<IPAddress>();
        for(int i=0;i<four;i++){var (start,rest)=homes[bits.Take(2)];at.Add(Address(start|bits.Take(rest)));}
        if(bits.Take(1)==1)at.Add(new(Enumerable.Range(0,16).Select(_=>(byte)bits.Take(8)).ToArray()));
        return at.Count==0||port<1?null:new(at.ToArray(),port,room);
    }
    static Invite Plain(string text){
        if(IPEndPoint.TryParse(text,out var end)&&(end.AddressFamily==AddressFamily.InterNetwork?text.Count(c=>c=='.')==3:true))return new([end.Address],end.Port==0?Wire.Door:end.Port);
        string name=text;int port=Wire.Door,colon=text.LastIndexOf(':');
        if(colon>0){name=text[..colon];if(!int.TryParse(text[(colon+1)..],out port)||port is <1 or >65535)return null;}
        return name.Contains('.')&&Uri.CheckHostName(name)==UriHostNameType.Dns&&!name.All(c=>char.IsDigit(c)||c=='.')?new([],port,-1,name):null;
    }
}
// Addresses of this computer.
public static class Addresses {
    public enum Kind{Home,Carrier,World,Six}
    public static Kind Of(IPAddress a){
        if(a.AddressFamily==AddressFamily.InterNetworkV6)return Kind.Six;
        var b=a.GetAddressBytes();
        return b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1] is >=16 and <32||b[0]==169&&b[1]==254||b[0]==127?Kind.Home:b[0]==100&&b[1] is >=64 and <128?Kind.Carrier:Kind.World;
    }
    public sealed record Own(IPAddress Address,IPAddress Mask,bool Way); // Way: there is a road to the internet through it
    public static Own[] Mine(){
        var all=new List<Own>();
        try{
            foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
                if(n.OperationalStatus!=OperationalStatus.Up||n.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                var p=n.GetIPProperties();bool way=p.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork&&!g.Address.Equals(IPAddress.Any));
                foreach(var u in p.UnicastAddresses){
                    var a=u.Address;var b=a.GetAddressBytes();
                    if(a.AddressFamily==AddressFamily.InterNetwork){if(b[0]!=169&&b[0]!=127)all.Add(new(a,u.IPv4Mask,way));}
                    else if((b[0]&0xE0)==0x20)all.Add(new(a,null,way)); // only addresses that the whole world can reach
                }
            }
        }catch(NetworkInformationException){}
        return all.OrderByDescending(o=>o.Way).ThenBy(o=>o.Address.AddressFamily==AddressFamily.InterNetworkV6).ToArray();
    }
    // What goes into an invitation: the address in the world if it is known, the home network and one more network, for example of a virtual cable between friends.
    public static IPAddress[] Tell(IPAddress outside,Own[] mine=null){
        mine??=Mine();var four=mine.Where(o=>o.Mask!=null).Select(o=>o.Address).ToList();var all=new List<IPAddress>();
        if(outside!=null&&Of(outside)==Kind.World)all.Add(outside);
        foreach(var a in four)if(!all.Contains(a)&&all.Count<3)all.Add(a);
        if(all.Count==0)all.Add(IPAddress.Loopback);
        // Long addresses make long codes, they are used only when there is no short way from outside.
        if(!all.Any(a=>Of(a)==Kind.World)&&mine.FirstOrDefault(o=>o.Mask==null) is {} six)all.Add(six.Address);
        return all.ToArray();
    }
}
