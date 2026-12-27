using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// How a model is sold: the ways to pay, the prices, the tools and the licence.
// The same desk serves the plan of a release and a finished model.
public partial class Main {
    double[] planPrice=new double[4];
    bool planAuto=true;
    Licence planDeal;
    List<string> planBarred=new();
    int saleAt; // 0 prices, 1 tools, 2 licence
    static string Tariff(int way,double v)=>way switch{0=>Tag(v)+" в месяц",1=>Tag(v)+" за млн слов",2=>Pct(v)+" выгоды",_=>Tag(v)+" за копию"};
    // Buyers that a table is about: all of them or one sort.
    int buyers=-1;
    static readonly string[] BuyerNames=["Все",..Market.Sorts.Select(s=>s.Name)];
    void BuyerChips(int right,int y){
        for(int i=BuyerNames.Length-1;i>=0;i--){int k=i-1,w=(int)Len(sans,BuyerNames[i],14)+24;right-=w;Button(BuyerNames[i],right,y,w,30,()=>buyers=k,buyers==k);Tip(right,y,w,30,k<0?"Все покупатели ниши вместе.":Market.Sorts[k].About);right-=5;}
    }
    static bool Fits(int way,int home)=>(way==(int)Way.Copy)==(home>0);
    static readonly string[] Paid={"подписка","API","договор","копия"};

    // The model as it will be, with the prices from the plan.
    Model Planned()=>Memo("planned",$"{PlanKey()}|{FamilyName()}|{string.Join(",",planPrice)}|{planAuto}|{string.Join(",",planBarred)}|{Us.Trust:F2}",()=>{
        var bend=g.Guess(Us);var n=g.Needs(Us,plan,bend,mentor);int home=plan.Set[Knobs.Home];
        var minds=g.Minds(Us,plan,bend,1,null,mentor);var m=new Model{Name="Новая модель",Design=plan,Made=g.Month,Minds=minds,Scores=Rules.Tests(plan,minds),Repute=Us.Kin(FamilyName())?.Repute??0,Load=n.Load,Speed=Rules.SpeedOf(plan,n,g.Month),Barred=planBarred,Auto=planAuto,Wish=planDeal};
        bool[] open=planPrice.Select((v,k)=>v>0&&Fits(k,home)).ToArray();if(!open.Any(v=>v))open=World.Usual(Us,home);
        m.Price=planAuto||planPrice.Where((v,k)=>open[k]&&v<=0).Any()?g.Prices(Us,m,open):planPrice.Select((v,k)=>open[k]?v:0).ToArray();return m;
    });
    static string SaleKey(Model m)=>$"{m.Name}|{string.Join(",",m.Price)}|{string.Join(",",m.Barred)}|{m.Scores.Sum()}|{m.Home}|{m.Buzz:F2}|{m.Star}|{m.Load:G4}";
    // Niches where the model would sell. Alone means that the other models of the studio are left out.
    // A model that is only a plan meets the market of the month when it is ready.
    int LeadOf(Model m)=>Us.Models.Contains(m)?0:(int)Math.Ceiling(Math.Min(36,PlanTerm()));
    List<World.Look> Sales(Model m,bool alone=false)=>Memo("sales"+alone+(m.Buzz>0),$"{g.Seed}|{g.Month}|{LeadOf(m)}|{SaleKey(m)}|{(alone?"":string.Join("/",g.OnSale(Us).Select(SaleKey)))}",()=>
        g.Outlook(Us,alone?[m]:g.OnSale(Us).Where(x=>x!=m).Append(m).ToArray(),LeadOf(m)).Where(l=>l.Pick.Model==m).ToList());

    void SaleDesk(Model m,bool draft){
        void Keep(double[] price,bool auto){
            if(draft){planPrice=price;planAuto=auto;return;}
            if(auto)price=g.Prices(Us,m,price.Select(v=>v>0).ToArray());
            string block=g.PriceBlock(Us,m,price);if(block!="")note=block+".";else{Go(()=>g.Charge(Us,m,price,auto));if(slide==null)note="Цены действуют со следующего месяца.";}
        }
        bool auto=draft?planAuto:m.Auto,fresh=m.Out<0;List("Продажа");
        Item("Способы и цены","",string.Join(", ",Enumerable.Range(0,4).Where(k=>m.Price[k]>0).Select(k=>Paid[k])),saleAt==0,()=>saleAt=0);
        int tools=Tools.All.Count(t=>Tools.Block(m.Design,t,g.Month)==""),off=m.Barred.Count(c=>Tools.Block(m.Design,Tools.Get(c),g.Month)=="");
        Item("Инструменты",$"{tools-off} из {tools}",tools==0?"Модель пока ими не владеет":"Что модель умеет у клиентов",saleAt==1,()=>{saleAt=1;scroll=0;});
        var deal=Deal(draft?planDeal:m.Wish);if(fresh)Item("Лицензия","",deal!=Licence.Closed?"Открыть: "+Commons.Deals[(int)deal].Name.ToLower():"Только для клиентов",saleAt==2,()=>saleAt=2);else if(saleAt==2)saleAt=0;
        Facts("Модель",("Размер",Params(m.Design.Size)),("Лучший тест",Talent.Names[Array.IndexOf(m.Scores,m.Scores.Max())]),("Скорость",m.Speed.ToString("0")+" слов/с"));
        var look=Sales(m);if(saleAt==0)SalePrices(m,auto,look,Keep);else if(saleAt==1)SaleTools(m,draft);else SaleDeal(m,draft);
        double soon=look.Sum(l=>l.Soon),later=look.Sum(l=>l.Later),need=look.Sum(l=>l.Later*g.Weight(l.Niche,l.Sort,l.Pick))/1000,now=look.Sum(l=>l.Soon*g.Weight(l.Niche,l.Sort,l.Pick))/1000,have=Us.PF()*Us.Serve;
        Live(draft?"Прогноз после выпуска":"Прогноз");
        Twin("через месяц","через год",("Ниши",Niches_(look.Where(l=>l.Soon>0)).Length.ToString(),Niches_(look.Where(l=>l.Later>0)).Length.ToString(),null,null),("Клиенты",Dates.Short(soon),Dates.Short(later),null,null),("Выручка",Usd(look.Sum(l=>l.Soon*l.Pick.Pay)),Usd(look.Sum(l=>l.Later*l.Pick.Pay)),null,null),("Займёт",m.Home>0?"0":Petas(now),m.Home>0?"0":Petas(need),now>have?peach:null,need>have?peach:null));
        if(m.Home>0)Say("Модель работает на устройствах покупателей и ваш пул не занимает.");
        else if(need>have)Say($"Клиентам сейчас отдано {Petas(have)}. Через год этого не хватит: добавьте мощность или поднимите цены.",peach);else Say($"Клиентам сейчас отдано {Petas(have)}, этого хватит.");
        double cost=need*g.UnitCost(Us)*World.Fair(g.Month+LeadOf(m)+6)/g.Fair(),money=look.Sum(l=>l.Later*l.Pick.Pay);if(cost>money&&money>0)Say("Ответы обойдутся дороже выручки. Поднимите цены или возьмите модель меньше.",peach);
        liveY+=8;Choice("Кто ставит цены",["Инженер","Вы сами"],auto?0:1,i=>Keep((double[])m.Price.Clone(),i==0),!g.Over);
        Say(auto?"Инженер ищет самые выгодные цены и обновляет их каждые три месяца.":"Цены останутся такими, пока вы их не измените.");
        if(draft)StepFoot();
        else if(fresh)Foot("Модель ещё не вышла. Цены начнут действовать после выпуска.",true,("Выпустить",()=>Present(m),!g.Over),("Назад",()=>kin=0,true));
        else Foot(m.Off?"Модель снята с продажи.":"Модель продаётся во всех нишах, где подходит покупателям.",!m.Off,("Готово",()=>kin=0,true),(m.Off?"Вернуть в продажу":"Снять с продажи",()=>{Go(()=>g.Withdraw(Us,m,!m.Off));note=m.Off?"Со следующего месяца модель не продаётся.":"Модель снова в продаже.";},!g.Over));
    }
    void SalePrices(Model m,bool auto,List<World.Look> look,Action<double[],bool> keep){
        Mid("Как продавать","Включите один способ или все. Покупатель выберет, что выгоднее.");
        int[] ways=m.Home>0?[3]:[0,1,2];int w=(midW-14*(3-1))/3,y=Top+98;
        for(int i=0;i<ways.Length;i++){
            int k=ways[i],x=midX+i*(w+14);double v=m.Price[k];bool on=v>0;Box(x,y,w,158,on?coal:navy,on?copper:edge,13);
            var top=new Rect2(x,y,w,40);bool hover=top.HasPoint(pointer);Box(x+14,y+13,18,18,on?copper:panel,on||hover?copper:mark,5,2);
            if(on){DrawLine(new(x+18,y+22),new(x+22,y+27),onAccent,2.2f,true);DrawLine(new(x+22,y+27),new(x+28,y+17),onAccent,2.2f,true);}
            Put(bold,Market.Ways[k].Name,x+42,y+28,16,on?ink:dim);
            Link(top,"Способ: "+Market.Ways[k].Name,()=>{
                var price=(double[])m.Price.Clone();if(on&&price.Count(p=>p>0)<2){note="Нужен хотя бы один способ продажи.";return;}
                if(on)price[k]=0;else{var open=price.Select(p=>p>0).ToArray();open[k]=true;price[k]=Math.Max(World.Steps[k][0],g.Prices(Us,m,open)[k]);}
                keep(price,auto);
            });
            if(on){
                string text=Tariff(k,v);int size=Snug(mono,text,w-28,18);Put(mono,text,x+14,y+68,size,ink);
                int at=Enumerable.Range(0,World.Steps[k].Length).MinBy(q=>Math.Abs(World.Steps[k][q]-v));
                Slider(x+24,y+92,w-48,0,World.Steps[k].Length-1,1,at,q=>{var price=(double[])m.Price.Clone();price[k]=World.Steps[k][q];keep(price,false);});
                double part=look.Where(l=>(int)l.Pick.Way==k).Sum(l=>l.Later);Para(part>0?"Выберут "+Dates.Short(part)+" клиентов через год.":"Этот способ пока никто не выберет.",x+14,y+126,w-28,14,part>0?cyan:dim);
            }else Para("Не продаётся так. Нажмите, чтобы включить.",x+14,y+66,w-28,14,dim);
            Tip(x,y,w,40,Market.Ways[k].About);
        }
        y+=190;Put(bold,"Кто купит",midX,y,17,ink);BuyerChips(midX+midW,y-22);
        Heads(y+28,("Ниша",0,false),("Как платят",midW-388,true),("В месяц",midW-302,true),("Через месяц",midW-186,true),("Через год",midW-100,true),("Доход",midW,true));y+=40;
        var rows=look.Where(l=>buyers<0||l.Sort==buyers).GroupBy(l=>l.Niche).Select(q=>(Id:q.Key,Soon:q.Sum(l=>l.Soon),Later:q.Sum(l=>l.Later),Money:q.Sum(l=>l.Later*l.Pick.Pay),Main:q.MaxBy(l=>l.Later*l.Pick.Pay).Pick,All:q.ToArray())).OrderByDescending(r=>r.Money).ToArray();const int per=7,h=29;int from=Turn(rows.Length,per,midX,Top+High-44);
        foreach(var r in rows.Skip(from).Take(per)){
            int id=r.Id;RowBox(y,h,Market.Niches[id].Name,()=>ShowNiche(id));Cell(Market.Niches[id].Name,0,y+20,false,null,false,midW-472);Cell(Paid[(int)r.Main.Way],midW-388,y+20,true,dim);Cell(Tag(r.Later>0?r.Money/r.Later:r.Main.Pay),midW-302,y+20,true);
            Cell(Dates.Short(r.Soon),midW-186,y+20,true,dim);Cell(Dates.Short(r.Later),midW-100,y+20,true);Cell(Usd(r.Money),midW,y+20,true,null,true);
            Tip(midX,y,midW,h,string.Join(" ",r.All.OrderBy(l=>l.Sort).Select(l=>$"{Market.Sorts[l.Sort].Name}: {Paid[(int)l.Pick.Way]}, {Tag(l.Pick.Pay)}, через год {Dates.Short(l.Later)}.")));y+=h;
        }
        if(rows.Length==0)Para("Пока никто: модель слабее, чем нужно покупателям, или у вас уже есть модель лучше.",midX,y+22,midW,16,gold);
    }
    // Tools the model can use. It takes the useful ones itself, the player can forbid any of them.
    void SaleTools(Model m,bool draft){
        Mid("Инструменты модели",$"Для каждой ниши модель сама берёт до {Tools.Room(m.Design)} самых полезных инструментов. Ненужный можно выключить.");
        var all=Tools.All.Where(t=>t.From<=g.Month+12).OrderBy(t=>Tools.Block(m.Design,t,g.Month)!="").ThenByDescending(t=>Tools.Skill(t,m.Scores)).ToArray();int y=Top+124;
        if(all.Length==0){Para("Первые инструменты появятся в "+In(Tools.All.Min(t=>t.From))+".",midX,y+20,midW,16,dim);return;}
        Heads(y,("Инструмент",32,false),("Владеет",midW-270,true),("Ниш берут",midW-130,true),("Мощность",midW-6,true));y+=16;const int per=11,h=37;int from=Turn(all.Length,per,midX,Top+High-46);var look=Sales(m,true);
        foreach(var t in all.Skip(from).Take(per)){
            var one=t;string block=Tools.Block(m.Design,t,g.Month);double skill=Tools.Skill(t,m.Scores);if(block==""&&skill<=0)block="Модель слаба в тесте «"+Talent.Names[t.Skill]+"»";bool on=block==""&&!m.Barred.Contains(t.Code);
            TickRow(y,h,t.Name,on,block,Pct(skill/1.2),look.Count(l=>l.Pick.Kit.Contains(t.Code)).ToString(),Plus(t.Load),t.About,()=>{if(!draft)Go(()=>g.Equip(Us,m,one.Code,!on));else if(on)planBarred.Add(one.Code);else planBarred.Remove(one.Code);});y+=h;
        }
    }
    void SaleDeal(Model m,bool draft){
        var now=Deal(draft?planDeal:m.Wish);int y=Mid("Лицензия",OpenLab?"В открытой лаборатории модель достаётся всем в день выхода. Студии платят компании, которым нужна помощь, и разработчики, которые строят на ней своё дело.":"Открытую модель может скачать каждый. Она приносит славу и разработчиков, но часть покупателей обойдётся бесплатной копией.")+10;
        for(int i=0;i<Commons.Deals.Length;i++){
            var to=(Licence)i;var deal=Commons.Deals[i];bool on=now==to,shut=Deal(to)!=to;var box=new Rect2(midX,y,midW,96);bool hover=!shut&&box.HasPoint(pointer);Box(midX,y,midW,96,on?pick:hover?over:panel,on||hover?copper:edge,13,on?2:1);
            Put(bold,i==0?"Не открывать":deal.Name,midX+18,y+29,17,shut?faint:ink);if(shut){string no="запрещено в этой партии";Put(sans,no,midX+midW-18-Len(sans,no,14),y+29,14,faint);}Para(i==0?"Моделью пользуются только те, кто платит. Открыть её можно будет и позже.":deal.About,midX+18,y+54,midW-36,14,shut?faint:dim);
            if(!shut)Link(box,"Лицензия: "+(i==0?"закрытая":deal.Name),()=>{if(draft)planDeal=to;else Go(()=>g.Wish(Us,m,to));});y+=106;
        }
    }
}
