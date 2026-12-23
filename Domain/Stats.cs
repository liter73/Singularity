using System.Text.Json.Serialization;
using static Singularity.Race.Calendar;
namespace Singularity.Race;

// Everything the statistics screens show is listed here. One line adds a figure to the lists, the charts and the monthly history.
// Unit: "$" money, "" a plain number, "%" a share from 0 to 100, "б" points of a test.
public record Gauge(string Code,string Group,string Name,string Unit,string About,Func<World,Firm,double> Read){
    public Func<CashMonth,double> Book {get;init;} // money of past months is already in the books
    public Func<World,bool> When {get;init;}
    public bool Plain {get;init;} // a large value is no merit, so no place is given for it
}
// The same for one model. NaN means the model has no such figure. Text replaces the number where a word says more.
public record Trait(string Code,string Group,string Name,string Unit,string About,Func<World,Firm,Net,double> Read){
    public Func<double,string> Text {get;init;}
    public Func<World,bool> When {get;init;}
}
public record Made(Firm Firm,int Id,Net Net);
public static class Figures {
    public static readonly string[] Groups={"Деньги","Рынок","Модели","Умения","Наука и люди","Мощность"};
    static readonly System.Globalization.CultureInfo Ru=System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
    static bool Lab(World w)=>w.Labs;
    static bool Market(World w)=>w.Era()>0;
    static IEnumerable<NicheBill> Bills(Firm f)=>f.Listings.Select(l=>l.Bill??l.Last).Where(b=>b!=null);
    public static readonly Gauge[] Firms=[
        new("value","Деньги","Стоимость студии","$","Во сколько рынок оценил бы всю студию.",(w,f)=>f.Ownership>0?f.FounderValue()/f.Ownership:0),
        new("share","Деньги","Доля основателей","$","Сколько из стоимости студии принадлежит основателям.",(w,f)=>f.FounderValue()),
        new("income","Деньги","Доход за месяц","$","Все поступления от клиентов.",(w,f)=>f.Books.Count>0?f.Books[^1].Income:0){Book=b=>b.Income},
        new("expenses","Деньги","Расходы за месяц","$","Люди, серверы, обучение моделей и реклама.",(w,f)=>f.Books.Count>0?f.Books[^1].Expenses:0){Book=b=>b.Expenses,Plain=true},
        new("profit","Деньги","Прибыль за месяц","$","Доход минус расходы.",(w,f)=>f.Books.Count>0?f.Books[^1].Operating:0){Book=b=>b.Operating},
        new("cash","Деньги","Деньги на счёте","$","Сколько студия может потратить.",(w,f)=>f.Cash){Book=b=>b.Cash},
        new("sales","Деньги","Всего продаж","$","Сколько заработано с начала партии.",(w,f)=>f.Revenue),
        new("loan","Деньги","Долг банку","$","Остаток кредита.",(w,f)=>f.Loan){Plain=true},
        new("clients","Рынок","Всего клиентов","","Сколько покупателей платит студии.",(w,f)=>Bills(f).Sum(b=>b.Clients)){When=Market},
        new("niches","Рынок","Ниш с клиентами","","В скольких нишах студия нашла клиентов.",(w,f)=>Bills(f).Count(b=>b.Clients>0)){When=Market},
        new("first","Рынок","Первых мест","","Где у студии больше клиентов, чем у остальных.",(w,f)=>Enumerable.Range(0,Niches.All.Length).Count(i=>w.Leader(i)==f)){When=Market},
        new("trust","Рынок","Доверие клиентов","%","В среднем по нишам, где студия продаёт.",(w,f)=>100*(f.Listings.Count>0?f.Listings.Average(l=>f.Trust[l.Niche]):f.Trust.Average())){When=Market},
        ..Niches.All.Select((n,i)=>new Gauge("niche"+i,"Рынок",n.Name,"","Клиенты студии в этой нише.",(w,f)=>f.Listings.Find(l=>l.Niche==i) is {} l?(l.Bill??l.Last)?.Clients??0:0){When=w=>w.Era()>=n.Era}),
        new("models","Модели","Моделей обучено","","Сколько своих моделей у студии.",(w,f)=>f.Nets.Count),
        new("records","Модели","Мировые рекорды","","В скольких умениях модель студии сильнее всех.",(w,f)=>w.Records(f)){When=Lab},
        new("best","Модели","Лучшая модель","б","Средняя сила лучшей модели по её умениям.",(w,f)=>f.Nets.Where(n=>n.Power!=null).Select(n=>Strength(n)).DefaultIfEmpty(0).Max()){When=Lab},
        ..Niches.Skills.Select((name,s)=>new Gauge("skill"+s,"Умения",name,"б","Лучший результат моделей студии в этом умении.",(w,f)=>World.Points(w.Best(f,s))){When=w=>w.Labs&&Niches.SkillEra[s]<=w.Era()}),
        new("topics","Наука и люди","Изучено методов","","Сколько исследований закончено.",(w,f)=>f.Lab.Done.Count(d=>d>0)){When=Lab},
        new("ahead","Наука и люди","Первые открытия","","Исследования, законченные раньше всех в мире.",(w,f)=>w.Found.Count(d=>d.Firm==f.Name)){When=Lab},
        new("fame","Наука и люди","Слава","%","Со славой клиенты доверяют быстрее, а людей проще нанять.",(w,f)=>f.Lab.Fame){When=Lab},
        new("staff","Наука и люди","Зарплаты за месяц","$","Сколько студия платит людям.",(w,f)=>f==w.Me?f.Payroll()+10000:f.Overhead+10000){Plain=true},
        new("servers","Мощность","Серверов","","Свои серверы в студии и в дата-центрах.",(w,f)=>f.Hardware.Bays.Count(b=>b!=null)+f.Sites.Sum(s=>s.Servers.Count(d=>d.Due<=w.Now))),
        new("halls","Мощность","Дата-центров","","Сколько залов построено.",(w,f)=>f.Sites.Count(s=>s.Ready())),
        new("power","Мощность","Питание залов","кВт","Сколько электричества могут получить серверы.",(w,f)=>f.Sites.Where(s=>s.Ready()).Sum(s=>s.Limit()))];
    public static readonly Trait[] Models=[
        new("made","Выпуск","Выпуск","дата","Когда закончилось обучение.",(w,f,n)=>n.Made>0?n.Made:double.NaN),
        new("size","Устройство","Размер","","Чем больше модель, тем она сильнее и дороже.",(w,f,n)=>n.Plan.Size){Text=v=>Niches.Sizes[(int)v].Name.ToLower()},
        new("skills","Устройство","Умений","","Сколько разных дел модель делает.",(w,f,n)=>Niches.Count(n.Plan.Skills)),
        new("kind","Устройство","Основа","","Своя модель, лёгкая копия большой или открытая основа.",(w,f,n)=>n.Plan.Kind){Text=v=>v==1?"копия большой":v==2?"открытая":"своя"},
        new("strength","Сила","Сила","б","Среднее по умениям модели.",(w,f,n)=>n.Power==null?double.NaN:Strength(n)){When=Lab},
        ..Niches.Skills.Select((name,s)=>new Trait("skill"+s,"Сила",name,"б","Сила в этом умении.",(w,f,n)=>n.Power==null||(n.Plan.Skills>>s&1)==0?double.NaN:World.Points(n.Power[s])){When=w=>w.Labs&&Niches.SkillEra[s]<=w.Era()}),
        new("crowns","Сила","Рекордов","","В скольких умениях модель сильнее всех в мире.",(w,f,n)=>w.Crowns.Count(c=>c!=null&&c.Firm==f.Name&&c.Model==n.Name)){When=Lab},
        new("slow","Работа","Задержка ответа","","Быстрые модели ценят там, где ответов много.",(w,f,n)=>w.Slowness(f,n)){Text=v=>v<=.1?"маленькая":v<=.5?"средняя":"большая"},
        new("cost","Работа","Обучение","$","Цена обучения по сегодняшним ценам.",(w,f,n)=>w.TrainingCost(n.Plan,f)),
        new("niches","Рынок","Продаётся в нишах","","В скольких нишах студия продаёт модель.",(w,f,n)=>f.Listings.Count(l=>f.Nets[l.Net]==n)){When=Market},
        new("clients","Рынок","Клиенты","","Сколько покупателей пользуется моделью.",(w,f,n)=>Sold(f,n).Sum(b=>b.Clients)){When=Market},
        new("sales","Рынок","Доход","$","Сколько модель приносит до расходов.",(w,f,n)=>Sold(f,n).Sum(b=>b.Sales)){When=Market}];
    static IEnumerable<NicheBill> Sold(Firm f,Net n)=>f.Listings.Where(l=>f.Nets[l.Net]==n).Select(l=>l.Bill??l.Last).Where(b=>b!=null);
    static double Strength(Net n)=>Enumerable.Range(0,n.Power.Length).Where(s=>(n.Plan.Skills>>s&1)!=0).Select(s=>(double)World.Points(n.Power[s])).DefaultIfEmpty(0).Average();
    public static Gauge Find(string code)=>Array.Find(Firms,g=>g.Code==code);
    public static Trait Of(string code)=>Array.Find(Models,g=>g.Code==code);
    public static bool Shown(this World w,Gauge g)=>g.When?.Invoke(w)!=false;
    public static bool Shown(this World w,Trait g)=>g.When?.Invoke(w)!=false;
    // Short numbers: 940 $, 12 400 $, 1,25 млн $, 3,4 млрд $.
    public static string Short(double v){
        double a=Math.Abs(v);string s=a>=1e12?(v/1e12).ToString("0.##",Ru)+" трлн":a>=1e9?(v/1e9).ToString("0.##",Ru)+" млрд":a>=1e6?(v/1e6).ToString("0.##",Ru)+" млн":a>=100000?Math.Round(v/1000).ToString("N0",Ru)+" тыс.":Math.Round(v).ToString("N0",Ru);
        return s;
    }
    public static string Say(string unit,double v)=>double.IsNaN(v)?"—":unit switch{"$"=>Short(v)+" $","%"=>Math.Round(v)+" %","б"=>Math.Round(v).ToString("N0",Ru),"дата"=>Origin.AddMonths((int)v).ToString("MM.yyyy"),""=>Short(v),_=>Short(v)+" "+unit};
    public static string Say(Trait t,double v)=>double.IsNaN(v)?"—":t.Text?.Invoke(v)??Say(t.Unit,v);
    // Months with a value, oldest first. The last one is the month closed most recently.
    public static (int Month,double Value)[] History(this Firm f,Gauge g){
        if(g.Book!=null)return f.Books.Select(b=>(b.Month,g.Book(b))).ToArray();
        if(!f.Track.TryGetValue(g.Code,out var list))return [];
        int first=f.Tracked-list.Count+1;return list.Select((v,i)=>(first+i,v)).ToArray();
    }
    public static double At(this Firm f,Gauge g,int month){foreach(var p in f.History(g))if(p.Month==month)return p.Value;return double.NaN;}
    // Every model in the world. Studios that closed keep theirs in the archive.
    public static Made[] AllModels(this World w)=>w.Firms.SelectMany(f=>f.Nets.Select((n,i)=>new Made(f,i,n))).ToArray();
}
public sealed partial class Firm {
    // Monthly history of the figures that the books do not hold. Each list ends with the month Tracked.
    public Dictionary<string,List<double>> Track {get;set;}=new();
    public int Tracked {get;set;}=-1;
}
public sealed partial class World {
    void Remember(Firm f,int month){
        // A gap appears only in a save from a version without this history. It starts anew then.
        if(f.Tracked>=0&&f.Tracked!=month-1)f.Track.Clear();
        foreach(var g in Figures.Firms.Where(g=>g.Book==null)){
            double v=Math.Round(g.Read(this,f),1);
            if(!f.Track.TryGetValue(g.Code,out var list)){if(v==0)continue;f.Track[g.Code]=list=new();}
            list.Add(v);
        }
        f.Tracked=month;
    }
}
