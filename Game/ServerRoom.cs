using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using static Singularity.Race.Hardware;
using System;
using System.Linq;

public partial class Main {
    int bay=1,selectedServer,route;
    string confirm="";
    Action<int> picker;
    Spec workload;
    double tokens;
    void Pick(Spec s,double amount,int current,Action<int> accept){
        workload=s;tokens=amount;route=current;picker=accept;
    }
    void RouteButton(int x,int y,int width,int current,Spec s,double amount,Action<int> accept,bool enabled=true){
        var c=H.Get(current,w.Now);
        Button(c.Name+"   /   "+c.Hourly.ToString("F2")+" $/ч      "+(enabled?"Сравнить серверы  ›":"Нельзя сменить"),x,y,width,37,()=>Pick(s,amount,current,accept),false,enabled);
    }
    void Routes(){
        overlay=true;hit.Clear();named.Clear();R(-192,0,1472,768,new(.13f,.09f,.07f,.62f));Panel(136,106,1008,564);
        T("Где обучать модель?",165,158,28,ink);
        Button("Вернуться",982,126,133,40,()=>picker=null);
        Fit($"Полный цикл · {workload.Size} млн параметров · {tokens:F2} млрд токенов · контекст {workload.Context}",165,199,932,17,dim);
        T("Сервер",166,244,15,dim);T("Начало",452,244,15,dim);T("Готовность",612,244,15,dim);T("Вычисления",785,244,15,dim);
        int y=256;
        foreach(int n in H.Routes(w.Now)){
            var c=H.Get(n,w.Now);
            int minutes=c.Minutes(workload,tokens)+180;
            int start=w.Me.StartFor(n,w.Now,minutes);
            Box(158,y,958,50,n==route?pick:navy,edge);
            Fit(c.Name+$" · {c.Memory(workload):F1}/{c.GB} ГБ",173,y+31,265,15,ink);string why=c.Problem(workload);
            if(page==0&&Hardware.Private(w.Period*3+slot,w.Seed)&&n is 1 or 4 or 5)why="Закрытые данные клиента";
            if(why==""){
                T(start==w.Now?"Сейчас":Stamp(start),452,y+34,16,dim);
                T(Stamp(start+minutes),612,y+34,16,cyan);
                T(Cash((int)Math.Ceiling(c.Hourly*minutes/60)),785,y+34,16,ink);
            }else T(why,452,y+34,16,gold);
            Button(n==route?"Выбран":"Выбрать",957,y+4,146,41,()=>{picker(n);picker=null;},n==route,why=="");
            y+=54;
        }
        if(y<496){
            R(166,y+21,936,1,edge);
            T("Покупка второго сервера откроет ещё одну очередь. Два одинаковых сервера можно объединить.",166,y+60,16,cyan);
        }
        T("Сравнение учитывает очередь и подготовку. Данные и внедрение оплачиваются отдельно.",164,601,16,dim);
        T("При продолжении опыта оплачивается только оставшаяся часть работы.",164,633,16,dim);
    }
    bool compareCompute;
}
