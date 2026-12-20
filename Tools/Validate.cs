using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
class Validate {
    static uint Hash(string s){uint h=2166136261;foreach(char c in s)h=unchecked((h^c)*16777619);return h;}
    static void Main(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var ops=new[]{"none","skip_connect","nor_conv_1x1","nor_conv_3x3","avg_pool_3x3"};
        var all=File.ReadLines(args[0]).Skip(1).Select(l=>{
            var p=l.Split(',');
            var c=new Cell(string.Concat(p.Skip(2).Take(6).Select(x=>Array.IndexOf(ops,x).ToString()))+"0");
            return new {C=c,Y=double.Parse(p[13])};
        }).Where(x=>x.C.F[0]>0).ToArray();
        var groups=all.GroupBy(x=>x.C.Key).Select(g=>new {K=g.Key,C=g.First().C,Y=g.Average(x=>x.Y),Split=Hash(g.Key)%10}).ToArray();
        Console.WriteLine("Connected rows {0}, path groups {1}",all.Length,groups.Length);
        foreach(bool stress in new[]{false,true}){
            var pool=groups.Where(g=>!stress||g.C.F[12]>0).ToArray();
            var train=pool.Where(g=>g.Split<6).ToArray();
            var lib=new Library{Rows=train.Select(g=>new Row(g.C.F,g.Y)).ToArray()};
            var cal=pool.Where(g=>g.Split==6||g.Split==7).Select(g=>Math.Abs(lib.Predict(g.C).Mean-g.Y)).OrderBy(x=>x).ToArray();
            lib.Radius=cal[(int)Math.Ceiling(.9*(cal.Length+1))-1];
            var test=groups.Where(g=>stress?g.C.F[12]==0:g.Split>=8).ToArray();
            double median=train.Select(g=>g.Y).OrderBy(x=>x).ElementAt(train.Length/2);
            var errors=test.Select(g=>Math.Abs(lib.Predict(g.C).Mean-g.Y)).ToArray();
            Console.WriteLine("{0}: train {1}, cal {2}, test {3}, MAE {4:F3} pp, median baseline {5:F3}, radius {6:F3}, coverage {7:P2}, max error {8:F2}",stress?"All non-conv3 held out":"Grouped",train.Length,cal.Length,test.Length,errors.Average(),test.Average(g=>Math.Abs(g.Y-median)),lib.Radius,errors.Count(e=>e<=lib.Radius)/(double)test.Length,errors.Max());
            var keys=new HashSet<string>(test.Select(g=>g.K));
            var raw=all.Where(x=>keys.Contains(x.C.Key)).Select(x=>Math.Abs(lib.Predict(x.C).Mean-x.Y)).ToArray();
            Console.WriteLine("Individual rows n={0}, MAE {1:F3}, coverage {2:P2}, max error {3:F2}",raw.Length,raw.Average(),raw.Count(e=>e<=lib.Radius)/(double)raw.Length,raw.Max());
            if(!stress)lib.Save("reference.bin");
        }
    }
}


