using static Singularity.Race.Calendar;
namespace Singularity.Race;

public record Server(string Name,string Gpu,int Cards,int GB,double KW,int Price,int Release,int Days){
    public double Peak=>Cards*(Gpu=="V100"?125:Gpu=="A100"?312:989.5);
    public double Speed=>Peak*.075;
    public string Label=>$"{Cards} × {Gpu} · {GB} ГБ";
}
public record Installation(int Model,int Paid,int Since);
public record Delivery(int Slot,int Model,int Cost,int Due);
public record Compute(string Name,int GB,double Speed,double Hourly,double KW,string Block=""){
    public int Tools {get;init;}
    public bool Ampere=>GB>=40;
    public bool Flash=>Ampere&&(Tools&2)!=0;
    public bool Adapter(Spec s)=>s.Public&&(Tools&1)!=0;
    public double Memory(Spec s)=>CellGraph.Memory(s,Flash,Adapter(s));
    public int Minutes(Spec s,double billions){
        double seconds=(Adapter(s)?4.2:6)*CellGraph.Work(s,s.Context)*billions/Math.Max(1,Speed)/1000;
        return (int)Math.Ceiling(seconds/60);
    }
    public string Problem(Spec s)=>Block!=""?Block:s.Graph?.Contains('G')==true&&(Tools&4)==0?"Сначала внедрите GQA во вкладке «Эпоха»":Memory(s)>GB?$"Нужно {Memory(s):F1} ГБ на карту · доступно {GB} ГБ":"";
}
public static class Hardware {
    public static readonly Server[] Catalog={
        new("DGX Station","V100",4,16,1.5,69000,At(2017,10,1),10),
        new("DGX-1","V100",8,16,3.5,149000,At(2017,10,1),18),
        new("DGX A100","A100",8,40,6.5,199000,At(2020,5,14),35),
        new("Station A100","A100",4,40,1.5,99000,At(2021,4,12),21),
        new("DGX H100","H100",8,80,10.2,400000,At(2023,5,1),60)
    };
    public static readonly int P5=At(2023,7,26);
    public static readonly int P4=At(2020,11,2);
    public const double Kwh=.10,Pue=1.5,Load=6d/7;
    public const int PowerCost=14000,LinkCost=8500;
    public static bool Private(int id,int seed)=>id/3>=6&&id%3!=2&&new Random(unchecked(id*1193+seed)).Next(4)==0;
    public static bool Conflicts(int a,int b)=>a==b||a==3&&(b==0||b==2)||b==3&&(a==0||a==2);
    public static int Price(int model,int now){
        var s=Catalog[model];
        int years=Math.Max(0,(now-Math.Max(0,s.Release))/(365*Day));
        return (int)Math.Round(s.Price*Math.Pow(.88,years)/100)*100;
    }
    public static int Lead(int model,int now)=>Catalog[model].Days+(now-Catalog[model].Release<90*Day?14:0);
}
public sealed class Fleet {
    public Installation[] Bays {get;set;}={new(1,149000,0),null};
    public List<Delivery> Orders {get;set;}=new();
    public bool Power {get;set;}
    public bool Fabric {get;set;}
    public double Kwh {get;set;}
    public double CloudHours {get;set;}
    public double LocalHours {get;set;}
    public int CloudSpend {get;set;}
    public int Limit()=>Power?14:7;
    public double Reserved()=>Bays.Where(x=>x!=null).Sum(x=>Hardware.Catalog[x.Model].KW)+Orders.Sum(x=>Hardware.Catalog[x.Model].KW);
    public int Resale(int slot,int now){
        var unit=Bays[slot];
        return unit==null?0:(int)(Math.Min(unit.Paid,Hardware.Price(unit.Model,now))*.64*Math.Pow(.78,(now-unit.Since)/(365d*Day))/100)*100;
    }
    public int Tools {get;set;}
    public Compute Get(int node,int now)=>Raw(node,now) with{Tools=Tools};
    Compute Raw(int node,int now){
        if(node==5&&now>=Hardware.P5)return new("P5 · облако",80,593.7,98.32,0);
        if(node==1)return new("P3 · облако",16,75,24.48,0);
        if(node==4&&now>=Hardware.P4)return new("P4d · облако",40,187.2,32.77,0);
        Compute Fail(string why)=>new("Недоступно",0,1,0,0,why);
        if(node is not (0 or 2 or 3))return Fail("Узел пока недоступен");
        if(node==3){
            var a=Get(0,now);var b=Get(2,now);
            if(a.Block!=""||b.Block!="")return Fail("Установите два сервера");
            if(Bays[0].Model!=Bays[1].Model)return Fail("Для синхронного обучения нужны одинаковые узлы");
            // One gradient exchange per 262144 tokens, FP32 gradients, 75% useful link bandwidth.
            double bandwidth=(Fabric&&Hardware.Catalog[Bays[0].Model].Cards==8?100:10)*.75/8;
            double seconds=6*262144/((a.Speed+b.Speed)*1000);
            double efficiency=seconds/(seconds+4/bandwidth);
            return new("Кластер A + B",a.GB,(a.Speed+b.Speed)*efficiency,a.Hourly+b.Hourly,a.KW+b.KW);
        }
        int slot=node/2;var unit=Bays[slot];
        if(unit==null)return Fail(Orders.Any(x=>x.Slot==slot)?"Ожидается поставка":"Место пустует");
        var s=Hardware.Catalog[unit.Model];
        double kw=s.KW*Hardware.Load*Hardware.Pue;
        return new((slot==0?"A":"B")+" · "+s.Name,s.GB,s.Speed,Math.Round(kw*Hardware.Kwh,5),kw);
    }
    public IEnumerable<int> Routes(int now)=>new[]{0,2,3,1,4,5}.Where(i=>Get(i,now).Block=="");
    public void Meter(int node,int now,int minutes,int? billed=null){
        var c=Get(node,now);double hours=minutes/60d;
        if(c.KW>0){LocalHours+=hours;Kwh+=hours*c.KW;}
        else{CloudHours+=hours;CloudSpend+=billed??(int)Math.Ceiling(hours*c.Hourly);}
    }
}
public sealed partial class World {
    public string PurchaseBlock(Firm f,int slot,int model){
        if(!Firms.Contains(f)||Over||f.Closed||slot is <0 or >1||model<0||model>=Hardware.Catalog.Length)return "Заказ недоступен";
        var s=Hardware.Catalog[model];var h=f.Hardware;
        if(s.Release>Now)return "В продаже с "+Date(s.Release);
        if(h.Bays[slot]!=null||h.Orders.Any(x=>x.Slot==slot))return "Выберите свободное место";
        if(h.Reserved()+s.KW>h.Limit())return "Сначала увеличьте лимит питания";
        if(Now+Hardware.Lead(model,Now)*Day>=Month(Months))return "Поставка после конца сезона";
        return f.Cash<Hardware.Price(model,Now)?"Недостаточно денег":"";
    }
    public bool Buy(Firm f,int slot,int model){
        if(PurchaseBlock(f,slot,model)!="")return false;
        int cost=Hardware.Price(model,Now);
        f.Hardware.Orders.Add(new(slot,model,cost,Now+Hardware.Lead(model,Now)*Day));
        Book(f,-cost,"Поставка · "+Hardware.Catalog[model].Name,"capex");
        Record(f,$"Заказ {Hardware.Catalog[model].Name} · {cost} $ · место {(slot==0?"A":"B")}",true);return true;
    }
    // A new server instead of an old one: the old one is sold at once and helps to pay for the new one.
    public string SwapBlock(Firm f,int slot,int model){
        if(!Firms.Contains(f)||Over||f.Closed||slot is <0 or >1||f.Hardware.Bays[slot] is not {} old||model<0||model>=Hardware.Catalog.Length)return "Заменить нечего";
        if(f.Available(slot*2,Now)>Now)return "Сервер обучает модель, дождитесь конца";
        if(old.Model==model)return "Такой сервер здесь уже стоит";
        var s=Hardware.Catalog[model];
        if(s.Release>Now)return "В продаже с "+Date(s.Release);
        if(f.Hardware.Reserved()-Hardware.Catalog[old.Model].KW+s.KW>f.Hardware.Limit())return "Сначала увеличьте лимит питания";
        if(Now+Hardware.Lead(model,Now)*Day>=Month(Months))return "Поставка после конца сезона";
        return f.Cash+f.Hardware.Resale(slot,Now)<Hardware.Price(model,Now)?"Недостаточно денег":"";
    }
    public bool Swap(Firm f,int slot,int model)=>SwapBlock(f,slot,model)==""&&Sell(f,slot)&&Buy(f,slot,model);
    public bool Sell(Firm f,int slot){
        if(!Firms.Contains(f)||Over||f.Closed||slot is <0 or >1||f.Hardware.Bays[slot]==null||f.Available(slot*2,Now)>Now)return false;
        var h=f.Hardware;
        Book(f,h.Resale(slot,Now),"Продажа · "+Hardware.Catalog[h.Bays[slot].Model].Name,"capex");
        Record(f,$"Продажа {Hardware.Catalog[h.Bays[slot].Model].Name} · {h.Resale(slot,Now)} $",true);
        h.Bays[slot]=null;return true;
    }
    public bool Upgrade(Firm f,bool power){
        int cost=power?Hardware.PowerCost:Hardware.LinkCost;
        if(!Firms.Contains(f)||Over||f.Closed||Period>=Months||f.Cash<cost||(power?f.Hardware.Power:f.Hardware.Fabric))return false;
        Book(f,-cost,power?"Электропитание 14 кВт":"Межузловая сеть 100 Гбит/с","capex");
        Record(f,(power?"Расширение питания":"Сеть 100 Гбит/с")+" · "+cost+" $",true);
        if(power)f.Hardware.Power=true;else f.Hardware.Fabric=true;
        return true;
    }
    void Deliver(Firm f){
        foreach(var d in f.Hardware.Orders.Where(x=>x.Due==Now).ToArray()){
            f.Hardware.Bays[d.Slot]=new(d.Model,d.Cost,Now);
            f.Hardware.Orders.Remove(d);
            if(f==Me)Announce(Hardware.Catalog[d.Model].Name+" доставлен · узел "+(d.Slot==0?"A":"B")+" готов");
        }
    }
}
