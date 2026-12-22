namespace Singularity.Race;

// A repeated, pre-normalized decoder cell. Active ports carry [sequence,width].
// Incoming tensors are summed. Each bit denotes one forward edge.
public static class CellGraph {
    public static readonly (int A,int B)[] Edges =
        (from a in Enumerable.Range(0,5) from b in Enumerable.Range(a+1,5-a) select (a,b)).ToArray();
    public static readonly string[] Titles={"Пусто","Внимание","Окно 64","FFN ×4","Свёртка 3","GQA 4:1"};
    public const string Ops="-ALFCG";
    public static readonly string Standard=Make("AF--",1,2,5,12,15,25);
    public static readonly string Grouped=Make("GF--",1,2,5,12,15,25);
    public static readonly string Local=Make("LF--",1,2,5,12,15,25);
    public static readonly string Hybrid=Make("ACF-",1,2,3,5,13,23,35);
    public static readonly string Parallel=Make("AF--",1,2,5,15,25);
    public static string Make(string ops,params int[] links){
        int bits=0;foreach(int e in links)bits|=Bit(e/10,e%10);
        return ops+bits.ToString("X4");
    }
    public static int Bit(int a,int b)=>a>=0&&b<=5&&a<b?1<<Array.IndexOf(Edges,(a,b)):0;
    public static bool Has(string code,int a,int b)=>(Convert.ToInt32(code[4..],16)&Bit(a,b))!=0;
    public static string Toggle(string code,int a,int b)=>code[..4]+(Convert.ToInt32(code[4..],16)^Bit(a,b)).ToString("X4");
    public static string Change(string code,int id,char op){
        var s=code.ToCharArray();s[id-1]=op;
        string next=new(s);
        if(op=='-')foreach(var (a,b) in Edges)if((a==id||b==id)&&Has(next,a,b))next=Toggle(next,a,b);
        return next;
    }
    // Ignore slot numbers and the order of independent workers. Enumerate at most
    // 24 topological labelings. Preserve shared branches and exact connectivity.
    public static string Normal(string code){
        if(code==null||code==Standard)return null;
        if(Check(code)!="")return code;
        var active=Enumerable.Range(1,4).Where(i=>code[i-1]!='-').ToArray();
        int[] mapping={0,-1,-1,-1,-1,5};
        string best=null;
        void Visit(int pos){
            if(pos<=active.Length){
                foreach(int i in active){
                    if(mapping[i]!=-1||active.Any(k=>mapping[k]<0&&Has(code,k,i)))continue;
                    mapping[i]=pos;Visit(pos+1);mapping[i]=-1;
                }
                return;
            }
            char[] ops="----".ToCharArray();
            foreach(int i in active)ops[mapping[i]-1]=code[i-1];
            int mask=0;
            foreach(var (a,b) in Edges)if(Has(code,a,b))mask|=Bit(mapping[a],mapping[b]);
            string key=new string(ops)+mask.ToString("X4");
            if(best==null||string.CompareOrdinal(key,best)<0)best=key;
        }
        Visit(1);return best==Standard?null:best;
    }
    public static string Check(string code){
        if(code==null)return "";
        if(code.Length!=8||code[..4].Any(c=>!Ops.Contains(c))||!int.TryParse(code[4..],System.Globalization.NumberStyles.HexNumber,null,out int mask)||mask>=32768)return "Повреждённая схема";
        bool[] reachable={true,false,false,false,false,false},used={false,false,false,false,false,true};
        foreach(var (a,b) in Edges)if(Has(code,a,b)){
            if(a>0&&code[a-1]=='-'||b<5&&code[b-1]=='-')return "Связь с пустым блоком";
            reachable[b]|=reachable[a];
        }
        foreach(var (a,b) in Edges.Reverse())if(Has(code,a,b))used[a]|=used[b];
        if(!reachable[5])return "Нет пути от входа к выходу";
        for(int i=1;i<5;i++)if(code[i-1]!='-'&&(!reachable[i]||!used[i]))return $"Блок {i} не участвует в расчёте";
        if(!code[..4].Any(c=>"ALCG".Contains(c)))return "Нет обмена информацией между токенами";
        return "";
    }
    public static int Parameters(Spec s){
        double d=s.Width;
        var ops=(s.Graph??Standard)[..4];
        double scale=ops.Sum(c=>c switch{'G'=>2.5,'A' or 'L'=>4,'F'=>8,'C'=>3,_=>0});
        return (int)Math.Round(((50257+s.Context)*d+scale*s.Layers*d*d)/1e6);
    }
    public static int Span(Spec s){
        string code=s.Graph??Standard;
        int[] span=new int[6];
        for(int b=1;b<6;b++){
            span[b]=Enumerable.Range(0,b).Where(a=>Has(code,a,b)).Select(a=>span[a]).DefaultIfEmpty().Max();
            if(b<5)span[b]+=code[b-1] switch{'A' or 'G'=>s.Context-1,'L'=>63,'C'=>2,_=>0};
        }
        return Math.Min(s.Context,1+s.Layers*span[5]);
    }
    public static double Work(Spec s,int length){
        double w=(s.Graph??Standard)[..4].Sum(c=>c is 'A' or 'G'?(length+1)/2d:c=='L'?Math.Min(64,(length+1)/2d):0);
        return s.Size*1e6+2*w*s.Width*s.Layers;
    }
    public static int Minutes(Spec s,double billions)=>
        (int)Math.Ceiling(6*Work(s,s.Context)*billions*1e9/75e12/60);
    public static double Memory(Spec s,bool flash=false,bool adapter=false){
        double state=adapter?2*s.Size/1000d+16*4d*s.Width*8*s.Layers/1e9:16*s.Size/1000d;
        double activations=(double)s.Width*s.Context*s.Layers*12/1e9;
        // Increment above the 1k baseline for materialized FP16 attention scores.
        int global=(s.Graph??Standard)[..4].Count(c=>c is 'A' or 'G');
        double scores=flash?0:global*2d*(s.Width/64)*s.Layers*(s.Context*(double)s.Context-1024d*1024)/1e9;
        return state+activations+scores+1;
    }
    public static int Depth(Spec s){
        var depth=new int[6];
        foreach(var (a,b) in Edges)if(Has(s.Graph??Standard,a,b))depth[b]=Math.Max(depth[b],depth[a]+1);
        return depth[5]-1;
    }
    public static bool Novel(Spec s)=>s.Graph!=null&&s.Graph!=Standard;
    public static int Mixers(Spec s)=>(s.Graph??Standard)[..4].Count(c=>c is 'A' or 'L' or 'C' or 'G');
    public static bool Residual(Spec s)=>Has(s.Graph??Standard,0,5);
    public static bool Shape(Spec s)=>s.Public?Calendar.Weights.Any(x=>x.Model==s):
        (s.Corpus?.Valid()??true)&&s.Layers is >=8 and <=36&&s.Width is 768 or 1024 or 1280&&s.Tokens is >=5 and <=40&&
        s.Context is 1024 or 4096 or 8192&&Check(s.Graph)=="";
    public static bool Valid(Spec s,int gb=16)=>Shape(s)&&Memory(s)<=gb;
}
