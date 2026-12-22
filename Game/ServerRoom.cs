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
        overlay=true;hit.Clear();R(0,0,1280,768,new(0,0,0,.54f));Panel(136,106,1008,564);
        T("Где обучать модель?",165,158,28,ink);
        Button("Вернуться",982,126,133,40,()=>picker=null);
        Fit($"Полный цикл · {workload.Size} млн весов · {tokens:F2} млрд токенов · контекст {workload.Context}",165,199,932,17,dim);
        T("Узел",166,244,15,dim);T("Начало",452,244,15,dim);T("Готовность",612,244,15,dim);T("Вычисления",785,244,15,dim);
        int y=256;
        foreach(int n in H.Routes(w.Now)){
            var c=H.Get(n,w.Now);
            int minutes=c.Minutes(workload,tokens)+180;
            int start=w.Me.StartFor(n,w.Now,minutes);
            Box(158,y,958,50,n==route?new("163e3c"):navy,edge);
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
            T("Покупка второго сервера откроет ещё одну очередь. Два одинаковых узла можно объединить.",166,y+60,16,cyan);
        }
        T("Сравнение учитывает очередь и подготовку. Данные и внедрение оплачиваются отдельно.",164,601,16,dim);
        T("При продолжении опыта оплачивается только оставшаяся часть работы.",164,633,16,dim);
    }
    void Rack(int slot,int x,int y){
        var h=H.Bays[slot];int n=slot*2;
        var d=H.Orders.Find(x=>x.Slot==slot);
        var c=H.Get(n,w.Now);int free=w.Me.Available(n,w.Now);
        var s=h==null?null:Hardware.Catalog[h.Model];
        bool active=free>w.Now,chosen=bay==slot;
        Box(x,y,223,277,chosen?new("393241"):panel,chosen?gold:edge,12);
        T(slot==0?"УЗЕЛ   A":"УЗЕЛ   B",x+16,y+29,14,chosen?gold:dim);
        DrawCircle(new(x+198,y+23),5,h==null?dim:active?gold:cyan);
        if(h!=null){
            int rows=s.Cards/2,top=y+55+(4-rows)*14;
            Box(x+23,top,177,rows*27+13,new("25354a"),coal,6);
            for(int i=0;i<rows;i++){
                int yy=top+i*27+7;
                R(x+29,yy,165,24,new("364961"));
                for(int j=0;j<2;j++){
                    int xx=x+34+70*j;
                    R(xx,yy+3,66,18,new("101a27"));
                    for(int k=0;k<12;k++)R(xx+4+5*k,yy+6,2,12,new("344660"));
                    R(xx+1,yy+3,3,18,s.Gpu=="V100"?mint:peach);
                }
                DrawCircle(new(x+184,yy+10),3,active&&((int)(t*3)+i)%3==0?peach:mint);
                R(x+180,yy+16,8,2,coal);
            }
            Fit(s.Name,x+16,y+204,190,20,ink);Fit(s.Label,x+16,y+231,191,15,dim);
            Fit(active?"Занят до "+Stamp(free):"Свободен",x+16,y+257,191,15,active?gold:cyan);
        }else{
            for(int j=0;j<7;j++)for(int i=0;i<12;i++)R(x+33+i*14,y+60+j*16,2,2,edge);
            Box(x+83,y+81,56,56,navy,edge);
            R(x+97,y+107,28,3,gold);R(x+109,y+95,3,27,gold);
            T(d==null?"Свободное место":"В пути",x+15,y+202,18,ink);
            Fit(d==null?"Выберите модель":Hardware.Catalog[d.Model].Name,x+15,y+230,192,16,dim);
            Fit(d==null?"в каталоге слева":"До "+Date(d.Due),x+15,y+256,192,16,gold);
        }
        hit.Add((new Rect2(x,y,223,277),()=>{bay=slot;confirm="";if(h!=null)selectedServer=h.Model;else if(d!=null)selectedServer=d.Model;}));
    }
    bool compareCompute;
    void ComputeCosts(){
        var m=CellGraph.Shape(Blueprint)?Blueprint:Presets[1];
        Panel(32,151,1216,546);
        T("Где обучить модель",56,199,26,ink);
        Button("‹  К стойкам",1010,167,210,43,()=>compareCompute=false);
        Fit($"Черновик   •   {m.Size} млн параметров   •   {m.Tokens} млрд токенов   •   контекст {m.Context}",56,237,1120,18,cyan);
        T("Сервер",56,285,16,dim);T("Память на карту",330,285,16,dim);T("Свободен",555,285,16,dim);
        T("Время работы",743,285,16,dim);T("Полный цикл",948,285,16,dim);
        int y=303;
        var routes=H.Routes(w.Now).Select(n=>(n,c:H.Get(n,w.Now),q:w.PlanStage(w.Me,m,D.Field,n))).OrderBy(x=>x.q.Block!="").ThenBy(x=>x.q.Total);
        foreach(var x in routes){
            var c=x.c;var q=x.q;
            Box(51,y,1175,46,coal,edge);
            Fit(c.Name,63,y+30,250,17,ink);
            T($"{c.Memory(m):F1} / {c.GB} ГБ",330,y+30,17,dim);
            Meter(330,y+37,166,c.Memory(m),c.GB,c.Memory(m)>c.GB?gold:cyan);
            if(q.Block==""){
                T(q.Start==w.Now?"Сейчас":Stamp(q.Start),555,y+30,16,ink);
                T($"{(c.Minutes(m,m.Tokens)+180)/1440d:F1} д.",743,y+30,17,ink);
                T(Cash(q.Total),948,y+30,17,cyan);
                Button("Выбрать",1100,y+4,116,38,()=>{D.Node=x.n;compareCompute=false;Go(5);step=4;});
            }else Fit(q.Block,555,y+30,652,16,gold);
            y+=52;
        }
        Fit("Сравнение включает подготовку и все этапы. Для своих узлов учтена энергия, для облака — аренда. Покупка сервера оплачивается отдельно.",55,658,1160,16,dim);
    }
    void ServerRoom(){
        if(compareCompute){ComputeCosts();return;}
        Panel(32,151,284,546);Panel(330,151,542,546);Panel(887,151,361,546,true);
        T("Оборудование",52,193,23,ink);
        T("Цена и срок поставки",52,222,15,dim);
        for(int i=0;i<Hardware.Catalog.Length;i++){
            int y=234+82*i,id=i;var item=Hardware.Catalog[i];bool ready=w.Now>=item.Release;
            bool selected=i==selectedServer;
            Rect2 rect=new(48,y,251,78);
            Box(48,y,251,78,selected?new("22374c"):rect.HasPoint(pointer)?navy:panel,selected?gold:edge);
            T(item.Name,61,y+25,17,ready?ink:dim);
            T(item.Label,61,y+48,14,dim);
            T(ready?Cash(Hardware.Price(i,w.Now))+"   /   "+Lead(i,w.Now)+" д.":"С "+Date(item.Release),61,y+70,15,ready?cyan:dim);
            hit.Add((rect,()=>{selectedServer=id;confirm="";if(H.Bays[bay]!=null&&H.Bays[1-bay]==null&&!H.Orders.Any(o=>o.Slot==1-bay))bay=1-bay;}));
        }
        Button("Сравнить с облаком ›",48,648,251,39,()=>{compareCompute=true;confirm="";});
        T("Загрузка сети питания",354,192,24,ink);
        T($"{H.Reserved():F1} / {H.Limit()} кВт",689,190,17,dim);
        R(355,211,492,6,edge);R(355,211,492*(float)H.Reserved()/H.Limit(),6,cyan);
        Rack(0,355,238);Rack(1,624,238);
        R(578,378,46,3,cyan);Box(592,370,18,18,cyan,cyan,4);
        var cluster=H.Get(3,w.Now);
        string scaling=cluster.Block;
        if(cluster.Block==""){
            var a=H.Get(0,w.Now);
            var upgraded=new Fleet{Bays=H.Bays,Fabric=true}.Get(3,w.Now);
            scaling=$"Кластер  {cluster.Speed:F0} TFLOPS"+(upgraded.Speed>cluster.Speed?$"   →   {upgraded.Speed:F0} на 100 Гбит/с":a.Speed<100&&Hardware.Catalog[H.Bays[0].Model].Cards==4?"   ·   Station ограничена 10 Гбит/с":$"   /   один узел {a.Speed:F0}");
        }
        Fit(scaling,355,550,492,16,cluster.Block==""?cyan:dim);
        T($"Питание    {H.Limit()} кВт",355,601,17,ink);
        T($"Сеть    {(H.Fabric?100:10)} Гбит/с",355,658,17,ink);
        Button(H.Power?"Питание подключено":"Подключить 14 кВт ·  "+Cash(PowerCost),591,572,256,42,()=>confirm="power",false,!H.Power&&w.Me.Cash>=PowerCost&&!w.Over&&w.Period<w.Months);
        Button(H.Fabric?"Сеть улучшена":"Подключить 100 Гбит/с ·  "+Cash(LinkCost),591,629,256,42,()=>confirm="link",false,!H.Fabric&&w.Me.Cash>=LinkCost&&!w.Over&&w.Period<w.Months);
        var s=Hardware.Catalog[selectedServer];
        int price=Hardware.Price(selectedServer,w.Now);
        var installed=H.Bays[bay];var shipment=H.Orders.Find(x=>x.Slot==bay);
        var problem=w.PurchaseBlock(w.Me,bay,selectedServer);
        int sale=H.Resale(bay,w.Now);
        bool busy=w.Me.Available(bay*2,w.Now)>w.Now;
        string label=bay==0?"A":"B";
        T("ВЫБРАН СЛОТ "+label,909,191,14,gold);
        T(s.Name,909,232,26,ink);
        if(confirm!=""){
            int amount=confirm switch{"sale"=>-sale,"power"=>PowerCost,"link"=>LinkCost,_=>price};
            string question=confirm switch{"sale"=>"Продажа · "+Hardware.Catalog[installed.Model].Name,"power"=>"Питание до 14 кВт","link"=>"Сеть до 100 Гбит/с",_=>"Заказ на место "+label};
            Fit(question,909,287,316,20,ink);
            Fit((amount<0?"Поступит  ":"К оплате  ")+Cash(Math.Abs(amount)),909,331,315,18,gold);
            Fit("Остаток  "+Cash(w.Me.Cash-amount),909,369,315,18,ink);
            string[] details=confirm switch{
                "sale"=>new[]{"Продажа сразу освободит место.","Обученные модели сохранятся."},
                "power"=>new[]{"Два мощных сервера смогут","работать одновременно."},
                "link"=>new[]{"Ускоряет обмен данными","между двумя DGX-1 или A100.","Для Station предел 10 Гбит/с."},
                _=>new[]{"Установка "+Date(w.Now+Lead(selectedServer,w.Now)*Day),"Заказ нельзя отменить."}};
            for(int i=0;i<details.Length;i++)T(details[i],909,427+i*26,16,dim);
            if(w.Me.Cash-amount<2*(12000+w.Me.Payroll()))T("Меньше двух месяцев расходов",909,525,16,gold);
            Button("Подтвердить",909,553,316,51,()=>{
                bool ok=confirm switch{"sale"=>w.Sell(w.Me,bay),"power"=>w.Upgrade(w.Me,true),"link"=>w.Upgrade(w.Me,false),_=>w.Buy(w.Me,bay,selectedServer)};
                note=ok?"Операция проведена. Запись добавлена в финансы.":"Условия изменились. Проверьте узел.";confirm="";
            },true);
            Button("Отмена",909,616,316,48,()=>confirm="");return;
        }
        T(s.Label,909,265,17,dim);
        Meter(909,285,316,price,w.Me.Cash,price>w.Me.Cash?gold:cyan);
        var m=Blueprint;
        if(!CellGraph.Shape(m))m=Presets[1];
        var demo=new Compute(s.Name,s.GB,s.Speed,s.KW*Load*Pue*Kwh,s.KW){Tools=H.Tools};
        int min=demo.Minutes(m,m.Tokens)+180;
        Fit($"Мощность    {s.KW:F1} кВт   /   {demo.Hourly:F2} $/ч",909,323,314,16,ink);
        Fit($"FP16  {s.Peak:F0}  /  в игре ≈ {s.Speed:F1} TFLOPS",909,357,314,16,ink);
        Fit($"Ваша модель    {m.Size}M  ·  {m.Tokens} млрд токенов",909,406,315,16,dim);
        Fit(demo.Problem(m)!=""?demo.Problem(m):$"{min/1440d:F1} дня   /   энергия {Cash((int)Math.Ceiling(min*demo.Hourly/60))}",909,440,315,18,cyan);
        double equiv=price/((s.Gpu=="H100"&&w.Now>=P5?98.32/593.7:s.Gpu!="V100"&&w.Now>=P4?32.77/187.2:24.48/75)*s.Speed-demo.Hourly);
        Fit($"Вместо облака  ≈ {equiv/24:F0} суток до окупаемости",909,474,315,16,dim);
        Fit("После покупки   "+Cash(w.Me.Cash-price),909,503,315,16,w.Me.Cash-price<2*w.Me.Commitments()?gold:cyan);
        Fit(shipment!=null?"В пути до "+Date(shipment.Due):installed!=null?"На месте "+label+" · "+Hardware.Catalog[installed.Model].Name:problem==""?"Поставка "+Date(w.Now+Day*Lead(selectedServer,w.Now)):problem,909,534,315,17,gold);
        Button(s.Release>w.Now?"Пока нет в продаже":"Купить сервер ·  "+Cash(price),909,554,316,48,()=>confirm="buy",true,problem=="");
        if(installed!=null)Button(busy?"Сервер занят":"Продать "+label+"  ·  "+Cash(sale),909,614,316,48,()=>confirm="sale",false,!busy&&!w.Over);
        else Button("Открыть лабораторию",909,614,316,48,()=>Go(5));
    }
}
