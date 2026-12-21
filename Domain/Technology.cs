using static Singularity.Race.Calendar;
namespace Singularity.Race;

public record Method(string Name,int Earliest,int Paper,int Library,string Benefit,string Constraint);
public record Integration(int Id,int Node,int Start,int End,int Cost,int[] Crew,bool Prototype);
public static class Methods {
    public const int Lora=0,Flash=1,Gqa=2;
    public static readonly Method[] All={
        new("LoRA",At(2020,7,1),At(2021,6,17),At(2021,6,17),
            "Замораживает исходные веса. Обучаются адаптеры ранга 8.",
            "Только адаптация открытых весов. Работает на V100 и новее."),
        new("FlashAttention",At(2021,12,10),At(2022,5,27),At(2023,3,15),
            "Блочное внимание не хранит всю матрицу оценок для длинного текста.",
            "Нужны A100 или H100. До PyTorch 2.0 требуется свой инженер."),
        new("GQA",At(2022,1,1),At(2023,5,22),At(2023,5,22),
            "Четыре головы делят ключи и значения. Проекции занимают меньше места.",
            "Новый блок конструктора. Собственную схему нужно обучить с нуля.")
    };
}
public sealed partial class Firm {
    public Integration Build {get;set;}
    public int[] Installed {get;set;}=new int[3];
}
public sealed partial class World {
    public (Integration Job,string Block) PlanTool(Firm f,int id,int node){
        if(!Firms.Contains(f)||f.Closed||Over||Period>=Months||id is <0 or >2)return (null,"Работа недоступна");
        if(f.Installed[id]>0)return (null,"Метод уже внедрён");
        if(f.Build!=null||f.Active()!=null)return (null,"Дождитесь завершения работы группы");
        var m=Methods.All[id];var c=f.Hardware.Get(node,Now);
        if(Now<m.Earliest)return (null,"Пока нет научных предпосылок");
        bool early=Now<m.Paper;
        if(early&&f.Experience(0)==0)return (null,"Для своего прототипа нужен исследователь");
        if(Now<m.Library&&f.Experience(1)==0)return (null,"Наймите инженера ML для реализации");
        if(c.Block!="")return (null,c.Block);
        if(id==Methods.Flash&&!c.Ampere)return (null,"Нужен узел A100 или H100");
        int days=early?54:Now<m.Library?21:8;
        int prep=Math.Max(2,days-f.Experience(1)/2-(early?f.Experience(0):0));
        int start=Math.Max(Now+prep*Day,f.Available(node,Now));
        var test=id==Methods.Gqa?Presets[1] with{Graph=CellGraph.Grouped}:id==Methods.Flash?Presets[1] with{Context=4096}:Presets[1] with{Public=true};
        var experimental=c with{Tools=c.Tools|(1<<id)};
        if(experimental.Problem(test)!="")return (null,experimental.Problem(test));
        int minutes=180+experimental.Minutes(test,early?4:1);
        int cost=(early?14500:Now<m.Library?6000:2500)+(int)Math.Ceiling(minutes*c.Hourly/60);
        var crew=f.Team.Where(x=>!x.Leaving&&(x.Person.Role==1||early&&x.Person.Role==0))
            .GroupBy(x=>x.Person.Role).Select(g=>g.MaxBy(x=>x.Person.Years).Person.Id).ToArray();
        var job=new Integration(id,node,start,start+minutes,cost,crew,early);
        return (job,job.End>=Month(Months)?"До финала не хватит времени":f.Cash<cost?"Не хватает средств":"");
    }
    public bool Implement(Firm f,int id,int node){
        var (p,block)=PlanTool(f,id,node);
        if(block!="")return false;
        f.Build=p;f.Hardware.Meter(node,Now,p.End-p.Start);
        Book(f,-p.Cost,"Внедрение · "+Methods.All[id].Name);
        Record(f,$"{(p.Prototype?"Прототип":"Интеграция")} {Methods.All[id].Name} · {f.Hardware.Get(node,Now).Name} до {Date(p.End)}");
        return true;
    }
    void CompleteTool(Firm f){
        var p=f.Build;if(p==null||p.End!=Now)return;
        f.Build=null;f.Installed[p.Id]=Now;f.Hardware.Tools|=1<<p.Id;
        Record(f,"Внедрено · "+Methods.All[p.Id].Name+(Now<Methods.All[p.Id].Paper?" до публикации":""));
    }
}
