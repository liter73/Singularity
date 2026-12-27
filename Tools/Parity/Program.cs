using System.Globalization;
using Singularity;

// What the rules of the PC game do, month by month. Roblox/tests/parity.luau plays the same with the translated rules, Roblox/build.py compares.
// Usage: Parity <folder>: writes solo_<mode>.txt, match.txt and texts.txt. Parity <folder> <mode> <seed> <months>: one campaign.
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
string folder=args[0];Directory.CreateDirectory(folder);
if(args.Length>3){Solo(int.Parse(args[1]),int.Parse(args[2]),int.Parse(args[3]),"one");return;}
Parallel.For(0,Starts.All.Length,mode=>Solo(mode,73+mode*11,60,"solo_"+mode));
Match();Texts();

void Play(World w,int months,string name,Action<int> before=null){
    using var o=new StreamWriter(Path.Combine(folder,name+".txt")){NewLine="\n"};int said=0;
    void Dump(){o.WriteLine("M "+string.Join(" ",w.Pulse().Select(v=>v.ToString("R"))));for(;said<w.Notes.Count;said++){var n=w.Notes[said];o.WriteLine($"N {n.Month}|{n.Studio}|{n.Text}|{(int)n.About}");}}
    Dump();for(int i=0;i<months&&!w.Over;i++){before?.Invoke(i);w.Step();Dump();}
}
void Solo(int mode,int seed,int months,string name){
    var w=World.Create(seed,mode:(Mode)mode,cash:Starts.Of((Mode)mode).Purses[1]);w.Studios[0].Away=true;Play(w,months,name);
}
// Three people: orders, a deal, attacks, somebody who leaves and comes back.
void Match(){
    var w=World.Gather(4242,new Charter{Peace=6,Rivals=["OpenAI","Google","Anthropic"]},[new("Север","CA"),new("Юг","TX",0,1.5),new("Запад","NV")]);
    var a=w.Studios[0];var b=w.Studios[1];var c=w.Studios[2];
    Play(w,60,"match",i=>{
        if(i==0)foreach(var s in new[]{a,b,c}){w.Hire(s,3,3,false);w.Rent(s,4);w.Start(s,Engineer.ForNiche(w,s,new Design(Knobs.All.Select(k=>k.Start).ToArray()),0,6),"Модель "+s.Name);}
        if(i==2)w.Offer(a,b,new(100000),new(50000,1000),6,true);
        if(i==3&&w.Match.Pacts.Count>0)w.Agree(b,w.Match.Numbers);
        if(i==5)w.Leave(c,true);
        if(i==9){w.Shield(b,true,true);w.Poach(b,a,false);w.Push(a,0);}
        if(i==14){w.Leave(a,true);w.Leave(b,true);}
        if(i==30){w.Leave(c,false);w.Rent(c,20);w.Rename(c,"Дальний запад");}
        if(i==36)w.Leave(c,true);
    });
}
void Texts(){
    using var o=new StreamWriter(Path.Combine(folder,"texts.txt")){NewLine="\n"};
    foreach(var (mode,purse,seed) in new[]{(0,1,73),(3,2,1048575),(4,0,1),(2,1,524287),(1,2,999)})o.WriteLine($"{mode} {purse} {seed} {Codes.Write(new((Mode)mode,purse,seed))}");
    o.WriteLine(new Epilogue("Орбита",Mode.Late,2,12345,3,10,false,144,1.234e12,5.5e10,17,812,4,[0,1e3,2.5e6,7e9,1.2e12]).Encode());
    o.WriteLine(new Epilogue("Моя студия",Mode.Usual,1,73,1,10,true,99,0,5,1,2,0,Enumerable.Range(0,48).Select(i=>i*1e8).ToArray()).Encode());
}
