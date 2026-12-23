using static Singularity.Race.Calendar;
namespace Singularity.Race;

public record Specialist(int Id,string Name,int Role,int Years,int Ask,int Interest){
    public static readonly string[] Roles={"Исследователь","Инженер ML","Аналитик данных"};
    public string Title=>Roles[Role];
}
public record Application(int Id,int Salary);
public record Contract(Specialist Person,int Salary,int Since,bool Leaving=false);
public sealed partial class Firm {
    public List<Application> Bids {get;set;}=new();
    public List<Contract> Team {get;set;}=new();
    public List<Line> Diary {get;set;}=new();
    public List<Project> Studies {get;set;}=new();
    public int Payroll()=>Team.Sum(x=>x.Salary);
    public int Committed()=>Team.Where(x=>!x.Leaving).Sum(x=>x.Salary)+Bids.Sum(x=>x.Salary);
    public int Experience(int role)=>Team.Where(x=>!x.Leaving&&x.Person.Role==role).Select(x=>x.Person.Years).DefaultIfEmpty().Max();
    public Project Active()=>Studies.LastOrDefault(x=>x.Data==null);
}

public sealed partial class World {
    public List<Specialist> Applicants {get;set;}=new();
    public List<Specialist> Alumni {get;set;}=new();
    public void RefreshMarket(){
        if(Applicants.Count>0||Period>=Months-1)return;
        string[] names={"Анна","Майя","Дэвид","Самир","Илья","Алиса","Нина","Марк","София","Ли","Ян","Кира","Эрик","Лена","Кай","Мира","Лука","Алекс"};
        string[] family={"Ким","Ли","Чен","Форд","Пак","Мур","Сато","Миллер","Коэн","Вонг","Рид","Брукс","Грин","Чжан","Сингх","Мартин","Лопес","Кларк"};
        Applicants.AddRange(Alumni.Take(2));Alumni.RemoveRange(0,Applicants.Count);
        for(int i=0;i<4;i++){
            int id=Period*4+i+1;
            var rng=new Random(unchecked(Seed*31+id*197));
            int role=i==3?rng.Next(3):i,years=rng.Next(1,10);
            int index=(int)(((uint)Seed+id*73)%324);
            int median=new[]{122840,126830,131490,136620,145080,140910}[Period/12];
            int ask=100*(int)Math.Round(median/1200d*(.66+.069*years)*(role==0?1:role==1?.96:.85));
            Applicants.Add(new(id,names[index%18]+" "+family[index/18],role,years,ask,rng.Next(3)));
        }
    }
    internal void Record(Firm f,string msg,bool visible=false){
        f.Diary.Add(new(Now,0,msg));
        if(visible||f==Me)Announce(f.Name+" · "+msg);
    }
    public bool OfferJob(Firm f,int id,int salary){
        var person=Applicants.Find(a=>a.Id==id);
        if(!Firms.Contains(f)||f.Closed||Over||Period>=Months-1||person==null||salary<person.Ask||salary>2*person.Ask)return false;
        int previous=f.Bids.Find(x=>x.Id==id)?.Salary??0;
        if(f.Cash<12000+f.Committed()-previous+salary)return false;
        f.Bids.RemoveAll(x=>x.Id==id);f.Bids.Add(new(id,salary));
        f.Diary.Add(new(Now,0,$"Предложение · {person.Name} · {salary} $/мес."));return true;
    }
    public bool CancelOffer(Firm f,int id)=>Firms.Contains(f)&&!f.Closed&&!Over&&f.Bids.RemoveAll(x=>x.Id==id)>0;
    public bool Notice(Firm f,int id){
        var c=f.Team.Find(x=>x.Person.Id==id);
        if(!Firms.Contains(f)||Over||f.Closed||c==null||f.Active()?.Crew.Contains(id)==true||f.Build?.Crew.Contains(id)==true)return false;
        f.Team[f.Team.IndexOf(c)]=c with{Leaving=!c.Leaving};
        Record(f,c.Person.Name+(c.Leaving?" · контракт продлён":" · уходит в конце месяца"));return true;
    }
    void PayTeam(Firm f){
        foreach(var c in f.Team.ToArray()){
            Book(f,-c.Salary,"Оклад · "+c.Person.Name);
            if(c.Leaving){f.Team.Remove(c);Alumni.Add(c.Person);}
        }
    }
    void Recruit(){
        foreach(var person in Applicants){
            var choices=Firms.Where(f=>!f.Closed&&f.Bids.Any(x=>x.Id==person.Id)).Select(f=>{
                int pay=f.Bids.Single(x=>x.Id==person.Id).Salary;
                bool topic=f.Studies.Any(p=>p.Field==person.Interest);
                int open=f.Studies.Count(p=>p.Released>0);
                double utility=pay/(double)person.Ask+(topic?.05:0)+Math.Min(3,open)*.025+(Labs?f.Lab.Fame*.002:0);
                int tie=new Random(Seed+person.Id*7+Firms.IndexOf(f)*121).Next();
                return (Company:f,Pay:pay,Score:utility,Tie:tie);
            }).OrderByDescending(x=>x.Score).ThenBy(x=>x.Tie).ToArray();
            Firm winner=null;
            foreach(var x in choices){
                var f=x.Company;
                if(f.Cash<12000+f.Payroll()+x.Pay){Record(f,"Отзыв из-за нехватки денег · "+person.Name);continue;}
                winner=f;
                f.Team.Add(new(person,x.Pay,Now));
                Record(f,$"Найм · {person.Name} · {person.Title} · {x.Pay} $/мес.");
                break;
            }
            if(winner!=null)foreach(var x in choices.Where(x=>x.Company!=winner&&x.Company.Cash>=12000+x.Company.Payroll()+x.Pay)){
                var hired=choices.Single(c=>c.Company==winner);
                string why=hired.Pay>x.Pay?"выше оклад":hired.Score>x.Score?"тематика и публикации":"равные условия";
                Record(x.Company,person.Name+" выбирает "+winner.Name+" · "+why);
            }
        }
        foreach(var f in Firms)f.Bids.Clear();
        Applicants.Clear();RefreshMarket();
    }
}
