using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

public class Cell {
    // 0 absent, 1 identity, 2 conv1, 3 conv3, 4 avg3. Edge 6 is optional.
    public static readonly int[][] Routes = {new[]{3},new[]{0,4},new[]{1,5},new[]{0,2,5},new[]{6}};
    public int[] F = new int[14];
    public string Key;
    public long Macs=0;
    public Cell(string code) {
        if(code.Length!=7 || code.Any(c=>c<'0'||c>'4'))throw new ArgumentException();
        var paths=new List<string>();
        var used=new HashSet<int>();
        foreach(var route in Routes) {
            if(route.Any(i=>code[i]=='0')) continue;
            string path="";
            foreach(int i in route){used.Add(i); if(code[i]!='1')path+=code[i];}
            paths.Add(path);
            F[0]++; if(path=="")F[1]++;
            int spatial=path.Count(c=>c=='3');
            F[2]=Math.Max(F[2],spatial);
            F[3]=Math.Max(F[3],path.Length);
            if(path.Contains("4"))F[4]++;
            if(spatial>0)F[5]++;
            if(path.Contains("2")||spatial>0)F[6]++;
            if(path.StartsWith("4"))F[7]++;
            if(path.EndsWith("4"))F[8]++;
        }
        foreach(int i in used)if(code[i]!='1')F[7+code[i]-'0']++;
        F[12]=F[10]>0?1:0; F[13]=F[9]+F[10]>0?1:0;
        Key=string.Join("/",paths.OrderBy(x=>x,StringComparer.Ordinal).Select(x=>"p"+x));
        // Dense convolution MACs only. Fixed stem, two residual transitions and head.
        Macs=32*32*3*16*9+2*(16*16*16*32*10+16*16*32*32*9)+640;
        foreach(char c in code)Macs+=15L*32*32*16*16*(c=='3'?9:c=='2'?1:0);
    }
}
public class Row {
    public int[] F;
    public double Y;
    public Row(int[] f,double y){F=f;Y=y;}
}
public class Estimate {
    public double Mean,Distance,Spread;
}
public class Library {
    public Row[] Rows;
    public double Radius;
    static readonly double[] Weights={1,3,3,1,1,2,2,1,1,1,2,1,15,20};
    public Estimate Predict(Cell c){
        double[] d=new double[12], y=new double[12];
        for(int j=0;j<12;j++)d[j]=1e9;
        foreach(var r in Rows){
            double a=0;
            for(int i=13;i>=0 && a<d[11];i--) a+=Math.Abs(c.F[i]-r.F[i])*Weights[i];
            if(a>=d[11])continue;
            int k=11;
            while(k>0&&a<d[k-1]){d[k]=d[k-1];y[k]=y[k-1];k--;}
            d[k]=a;y[k]=r.Y;
        }
        double sum=0,sq=0,w=0;
        for(int j=0;j<12;j++){
            double v=1/Math.Pow(1+d[j],2);
            w+=v;sum+=v*y[j];sq+=v*y[j]*y[j];
        }
        return new Estimate{Mean=sum/w,Distance=d[0],Spread=Math.Sqrt(Math.Max(0,sq/w-sum*sum/w/w))};
    }
    public void Save(string file){
        using(var b=new BinaryWriter(File.Create(file))){
            b.Write(Radius);b.Write(Rows.Length);
            foreach(var r in Rows){foreach(int x in r.F)b.Write((byte)x);b.Write(r.Y);}
        }
    }
    public static Library Load(string file){
        return Read(File.OpenRead(file));}
    public static Library Default()=>Read(typeof(Library).Assembly.GetManifestResourceStream("Domain.reference.bin"));
    static Library Read(Stream input){
        using(var b=new BinaryReader(input)){
            var lib=new Library{Radius=b.ReadDouble(),Rows=new Row[b.ReadInt32()]};
            for(int i=0;i<lib.Rows.Length;i++)lib.Rows[i]=new Row(b.ReadBytes(14).Select(x=>(int)x).ToArray(),b.ReadDouble());
            return lib;
        }
    }
}

