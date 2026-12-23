using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// The map of the country: where servers stand, what electricity costs there and where a data center can be built.
public partial class Main {
    string land="CA";
    int layer,siteAt,job,plot=1,pipe,megaAt=30;
    static readonly string[] MapLayers={"Тариф","Климат","Свободная сеть","Студии"},Pipes={"Воздух","Вода","Тёплая вода"};
    // Two amounts of one kind share a unit: 20 из 30 кВт.
    static string MegaOf(double part,double all)=>all<1?$"{Dates.Short(Math.Round(part*1000))} из {Mega(all)}":$"{Dates.Short(part)} из {Mega(all)}";
    static string Mega(double mw)=>mw<1?Dates.Short(Math.Round(mw*1000))+" кВт":Dates.Short(mw)+" МВт";
    static string Cents(double v)=>v.ToString("0.0",Ru)+" ¢";
    static string Heat(double pue)=>pue.ToString("0.00",Ru);
    static string PlotName(Site x)=>x.Kind switch{Plot.Office=>"офис",Plot.Hall=>"зал",_=>"датацентр"};
    // Sliders of power run on a stretched scale and stop at round figures.
    static double Stretch(int at,double low,double high){
        if(high<=low)return high;double v=low*Math.Pow(high/low,at/60d);if(at>=60)return high;
        double step=v<.1?.01:v<1?.05:v<20?1:v<100?5:10;return Math.Clamp(Math.Round(v/step)*step,low,high);
    }
    static int Unstretch(double v,double low,double high)=>high<=low?60:(int)Math.Round(60*Math.Log(Math.Clamp(v,low,high)/low)/Math.Log(high/low));
    void ShowLand(string code,Site site=null){land=code;siteAt=site==null?0:Math.Max(0,Here(code).IndexOf(site));job=0;confirm="";batchCount=1;OpenHall(3);}
    List<Site> Here(string code)=>Us.Sites.Where(x=>x.State==code).OrderByDescending(x=>x.Kind).ThenByDescending(x=>x.MW).ToList();

    void StudioMap(){
        var t=States.Get(land);var here=Here(land);
        Mid("Датацентры","",true);SiteList();
        int left=midX+258,x=left;foreach(string name in MapLayers){int k=Array.IndexOf(MapLayers,name),w=(int)Len(sans,name,14)+26;Button(name,x,Top+18,w,30,()=>layer=k,k==layer);x+=w+6;}
        DrawMap(left,Top+58,(midX+midW-left)/UsaMap.Sheet.X);
        double free=g.Vacant(t);
        Strip((t.Name,Cents(t.Tariff)+" за кВт·ч",null),("Средняя температура",t.Mean.ToString("0.#",Ru)+" °C",null),("Свободно в сети",Mega(free),free<World.OwnLeast?gold:null),("Подключение к сети",Count(States.Wait(t,g.Month),"месяц","месяца","месяцев"),null),("Цена стройки",t.Build==1?"обычная":(t.Build-1).ToString("+0 %;−0 %",Ru)+" к обычной",null));
        Live(t.Name);
        var options=here.Select(s=>Capital(PlotName(s))).ToList();bool more=!(here.Any(s=>s.Kind==Plot.Own)&&here.Any(s=>s.Kind==Plot.Hall));if(more)options.Add("Новая");
        siteAt=Math.Clamp(siteAt,0,options.Count-1);if(options.Count>1)Choice("Площадка",options.ToArray(),siteAt,i=>{siteAt=i;job=0;confirm="";});
        if(siteAt<here.Count)SitePanel(here[siteAt]);else BuildPanel(t);
    }
    void SiteList(){
        var sites=Us.Sites.OrderByDescending(s=>s.MW+(s.Work?.MW??0)).ToArray();int first=Turn(sites.Length,8,midX,Top+468),y=Top+66;const int w=238;
        foreach(var s in sites.Skip(first).Take(8)){
            var one=s;bool on=s.State==land&&Here(land).IndexOf(s)==siteAt;var box=new Rect2(midX,y,w,46);bool hover=box.HasPoint(pointer);Box(midX,y,w,46,on?pick:hover?over:panel,on||hover?copper:edge,8);
            string size=s.MW>0?Mega(s.MW):"стройка";float side=Len(bold,size,14);Put(bold,Cut(bold,s.Land.Name,w-34-side,14),midX+12,y+19,14,ink);Put(bold,size,midX+w-12-side,y+19,14,s.Work!=null?copper:ink);
            string sub=s.Work is {} job_?$"{Works_(job_)}: до {From(job_.Due)}":$"{Capital(PlotName(s))}, занято {Pct(s.MW<=0?0:s.Draw()/s.MW)}";Put(sans,Cut(sans,sub,w-24,13),midX+12,y+36,13,dim);
            double part=s.Work is {} k?(double)(g.Month-k.Since)/Math.Max(1,k.Due-k.Since):s.MW<=0?0:s.Draw()/s.MW;R(midX+1,y+43,w-2,2,track);if(part>0)R(midX+1,y+43,(float)((w-2)*Math.Clamp(part,0,1)),2,s.Work!=null?copper:leaf);
            Link(box,s.Land.Name+": "+PlotName(s),()=>ShowLand(one.State,one));y+=51;
        }
    }
    static string Works_(Works w)=>w.Job switch{Job.Found=>"Строится",Job.Expand=>"Расширяется",_=>"Переоборудуется"};

    // The sheet, coloured by what the player compares.
    (double Low,double High,string From,string To) LayerSpan()=>layer switch{0=>(6,16,"6 ¢","16 ¢ и дороже"),1=>(5,21,"5 °C","21 °C"),2=>(0,400,"0 МВт","400 МВт"),_=>(0,1,"","")};
    double LayerValue(State t)=>layer switch{0=>t.Tariff,1=>t.Mean,2=>g.Vacant(t),_=>0};
    readonly Dictionary<string,Vector2[][]> outlines=new();
    float outlined;
    void DrawMap(int x,int y,float k){
        if(outlined!=k){outlines.Clear();foreach(var s in UsaMap.Shapes)outlines[s.Code]=s.Rings.Select(r=>r.Select(p=>p*k).ToArray()).ToArray();outlined=k;}
        var (low,high,from,to)=LayerSpan();var sheet=new Rect2(x,y,UsaMap.Sheet*k);string near=sheet.HasPoint(pointer)?UsaMap.At((pointer-sheet.Position)/k):null;
        Vector2 Q(Vector2 p)=>p+sheet.Position;
        void Shape_(string code,Color fill,Color line,float width){foreach(var ring in outlines[code]){var p=ring.Select(Q).ToArray();if(fill.A>0)DrawColoredPolygon(p,fill);DrawPolyline([..p,p[0]],line,width,true);}}
        foreach(var s in UsaMap.Shapes){
            var t=States.Get(s.Code);double part=layer==2?Math.Sqrt(Math.Clamp(LayerValue(t)/high,0,1)):Math.Clamp((LayerValue(t)-low)/(high-low),0,1);bool barred=Us.Policy.Avoid.Contains(s.Code);
            Shape_(s.Code,layer==3?track:coolest.Lerp(warmest,(float)part),panel,1.2f);
            if(barred){var c=s.Label*k+sheet.Position;DrawLine(c+new Vector2(-6,-16),c+new Vector2(6,-4),gold,2,true);DrawLine(c+new Vector2(6,-16),c+new Vector2(-6,-4),gold,2,true);}
        }
        if(near!=null&&near!=land)Shape_(near,new(0,0,0,0),mark,2);
        Shape_(land,new(0,0,0,0),ink,2.4f);
        foreach(var s in UsaMap.Shapes){
            var c=s.Label*k+sheet.Position;named.Add((Seen(new Rect2(c.X-3,c.Y-3,6,6)),"Штат: "+States.Get(s.Code).Name));
            if(s.Box.Size.X*k>30&&s.Box.Size.Y*k>22)Put(s.Code==land?bold:sans,s.Code,c.X-Len(sans,s.Code,12)/2,c.Y+4,12,s.Code==land?ink:dim);
        }
        if(layer==3)foreach(var s in UsaMap.Shapes){
            var all=g.Studios.Select((q,i)=>(Id:i,MW:q.Closed?0:q.Sites.Where(z=>z.State==s.Code).Sum(z=>z.MW))).Where(q=>q.MW>0).OrderByDescending(q=>q.MW).ToArray();if(all.Length==0)continue;
            var c=s.Label*k+sheet.Position+new Vector2(-(all.Length-1)*5.5f,12);foreach(var (id,mw) in all){float r=(float)Math.Clamp(3+Math.Sqrt(mw)*.6,3.5,12);DrawCircle(c,r+1.2f,panel,true,-1,true);DrawCircle(c,r,FirmTint(id),true,-1,true);c.X+=11;}
        }else foreach(var site in Us.Sites.GroupBy(z=>z.State)){
            var c=UsaMap.Shapes.First(s=>s.Code==site.Key).Label*k+sheet.Position+new Vector2(0,13);double mw=site.Sum(z=>z.MW);float r=(float)Math.Clamp(4+Math.Sqrt(mw)*.8,5,15);bool ready=mw>0;
            DrawCircle(c,r+1.6f,panel,true,-1,true);DrawCircle(c,r,ready?copper:panel,true,-1,true);if(site.FirstOrDefault(z=>z.Work!=null)?.Work is {} w)DrawArc(c,r+3.4f,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*(float)Math.Clamp((g.Month-w.Since+.3)/Math.Max(1,w.Due-w.Since),.05,1),28,copper,2.4f,true);
        }
        // The scale stands on the ocean below California.
        float ly=y+sheet.Size.Y-16;
        if(layer<3){for(int i=0;i<24;i++)R(x+i*5,ly,5,8,coolest.Lerp(warmest,i/23f));Put(sans,from,x,ly-7,12,dim);Put(sans,to,x+128,ly+8,12,dim);}
        else Put(sans,"Размер круга показывает мощность площадок.",x,ly+6,12,dim);
        if(near!=null){
            var t=States.Get(near);var mine=Us.Sites.Where(z=>z.State==near).Sum(z=>z.MW);string who=string.Join(", ",g.Studios.Skip(1).Where(q=>!q.Closed&&q.Sites.Any(z=>z.State==near&&z.MW>0)).Select(q=>q.Name));
            hint=$"{t.Name}. {Cents(t.Tariff)} за кВт·ч, {t.Mean.ToString("0.#",Ru)} °C, свободно {Mega(g.Vacant(t))}."+(mine>0?$" Ваши площадки: {Mega(mine)}.":"")+(who!=""?" Здесь работают: "+who+".":"");
        }
        float zoom0=zoom;var at0=shift;hit.Add((sheet,()=>{if(UsaMap.At(((mouse-at0)/zoom0-sheet.Position)/k) is {} code)ShowLand(code);}));
    }
    // Scenarios press a state by its label.

    void SitePanel(Site x){
        var std=Power.Standards[x.Cooling];int best=g.Best(x);var m=Power.Machines[best];double load=x.Racks.Sum(b=>b.Count*Power.Machines[b.Machine].KW)/1000;
        Rows("",("Электричество",MegaOf(x.Draw(),x.MW),x.Free()<=0&&x.MW>0?peach:null),("Охлаждение",$"{Pipes[x.Cooling].ToLower()}, PUE {Heat(x.Pue())}",null),("Мощность",Petas(x.PF()),null),("Свет и аренда",Usd(World.Bill(x)+World.Fee(x)),null));
        if(x.Racks.Count>0)Tip(LiveX+18,liveY-140,LiveW-36,128,string.Join(", ",x.Racks.GroupBy(b=>b.Machine).OrderByDescending(b=>b.Key).Select(b=>$"{Power.Machines[b.Key].Name}: {Num(b.Sum(z=>z.Count))}"))+(x.Coming.Count>0?". В пути: "+string.Join(", ",x.Coming.Select(c=>$"{c.Count} × {Power.Machines[c.Machine].Name}, {Dates.Name(c.Due)}")):"")+".");
        if(x.Work is {} w){
            Rows(Works_(w),w.Job==Job.Refit?("Станет",Pipes[w.Cooling].ToLower()+$", PUE {Heat(Power.Pue(x.Land,w.Cooling))}",null):("Добавится",Mega(w.MW),null),("Готово",Dates.Name(w.Due),null),("Платить в месяц",Usd(w.Monthly),null));
            if(w.Job==Job.Refit)Say("Пока идут работы, действует половина серверов.");
            if(x.MW>0)Swapping(x);
            Foot(Status(),true,Firm("abandon","Отменить работы",()=>g.Abandon(Us,x),""));return;
        }
        string[] jobs=x.Kind==Plot.Own?["Серверы","Расширить","Оснастить"]:x.Kind==Plot.Hall?["Серверы","Расширить"]:["Серверы"];job=Math.Min(job,jobs.Length-1);
        if(jobs.Length>1)Choice("Что сделать",jobs,job,i=>{job=i;confirm="";});
        (string,Action,bool) leave=x.Kind==Plot.Office?(null,null,false):Firm("leave",x.Kind==Plot.Hall?"Сдать зал":"Продать за "+Usd(g.Worth(x)),()=>g.Leave(Us,x),Us.Sites.Count>1&&Us.PF()-x.PF()>0?"":"последняя");
        if(job==0){
            int fits=g.Fits(Us,x,Us.Cash);batchCount=Math.Clamp(batchCount,1,Math.Max(1,fits));Func<int,int> At=k=>fits<=60?k:(int)Math.Round(Math.Pow(fits,k/60d));int steps=Math.Min(60,Math.Max(2,fits)),now=fits<=60?batchCount:(int)Math.Round(Math.Log(batchCount)/Math.Log(fits)*60);
            SlideCard(m.Name,Num(batchCount)+" шт.",fits<=60?1:0,steps,1,now,v=>{batchCount=Math.Clamp(At(v),1,Math.Max(1,fits));confirm="";},fits>1);
            Rows("",("Цена",Usd((double)g.Price(best)*batchCount),null),("Добавит",Petas(m.PF*batchCount),mint),("Придут",Wait(Power.Lead(batchCount)),null));
            string block=g.FillBlock(Us,x,batchCount);Swapping(x);
            int newest=Power.Newest(g.Month);if(best<newest&&x.Kind==Plot.Own&&liveY<Top+High-60)Say($"{Power.Machines[newest].Name} сюда не поставить: нужно охлаждение «{Pipes[Power.Machines[newest].Cooling].ToLower()}».",peach);
            Foot(block==""?Status():block+".",block=="",Firm("fill","Купить за "+Usd((double)g.Price(best)*batchCount),()=>g.Fill(Us,x,batchCount),block),leave);return;
        }
        if(job==1){
            bool hall_=x.Kind==Plot.Hall;double most=hall_?World.HallMost-x.MW:g.Vacant(x.Land),low=Math.Min(hall_?.05:1,Math.Max(.01,most)),mw=Stretch(megaAt,low,Math.Max(low,most));string block=g.ExpandBlock(Us,x,mw);
            SlideCard("Прибавить",Mega(mw),0,60,1,megaAt,v=>{megaAt=v;confirm="";},most>low);
            if(hall_)Rows("",("Аренда вырастет на",Usd(mw*1000*World.HallFee),null),("Готово",Wait(1),null),("Больше зала не бывает",Mega(World.HallMost),null));
            else{int months=g.BuildMonths(x.Land,mw,Job.Expand);long cost=g.BuildCost(x.Land,mw,x.Cooling);Rows("",("Стройка",Usd(cost),null),("Платить в месяц",Usd(cost/months),null),("Готово",Dates.Name(g.Month+months),null));}
            Foot(block==""?Status():block+".",block=="",Firm("expand",hall_?"Расширить зал":"Расширить",()=>g.Expand(Us,x,mw),block),leave);return;
        }
        pipe=Math.Max(pipe,Math.Min(2,x.Cooling+1));int next=pipe;string why=g.RefitBlock(Us,x,next);
        Choice("Новое охлаждение",Pipes.Skip(1).ToArray(),next-1,i=>{pipe=i+1;confirm="";});
        if(next>x.Cooling){int months=g.BuildMonths(x.Land,x.MW,Job.Refit);long cost=g.RefitCost(x,next);var s=Power.Standards[next];
            Rows("",("Работы",Usd(cost),null),("Займут",Count(months,"месяц","месяца","месяцев"),null),("PUE",Heat(x.Pue())+" → "+Heat(Power.Pue(x.Land,next)),mint),("Стойка до",s.Rack.ToString("0",Ru)+" кВт",null));}
        else Say("Здесь уже такое охлаждение.");
        Foot(why==""?"На время работ половина серверов остановится.":why+".",why=="",Firm("refit","Переоборудовать",()=>g.Refit(Us,x,next),why),leave);
    }
    // Old servers of a site against the newest that fits it.
    void Swapping(Site x){
        var (gone,count,cost)=g.SwapPlan(Us,x,1,Us.Cash);if(count<1||gone<1||liveY>Top+High-50)return;
        string text=$"Заменить старые: {Usd(cost)}";var (label,act,on)=Firm("swap",text,()=>g.Swap(Us,x,1,Us.Cash),cost>Us.Cash?"деньги":"");
        int top=liveY;LiveButton((label,act,on));Tip(LiveX+18,top,LiveW-36,38,$"Уедут старые серверы, {Num(gone)} шт. Вместо них придут {Num(count)} × {Power.Machines[g.Best(x)].Name}.");
    }
    void BuildPanel(State t){
        bool taken=Us.Sites.Any(x=>x.State==t.Code&&x.Kind==Plot.Own),hallTaken=Us.Sites.Any(x=>x.State==t.Code&&x.Kind==Plot.Hall);if(taken)plot=0;else if(hallTaken)plot=1;
        Choice("Новая площадка",["Зал в аренду","Датацентр"],plot,i=>{plot=i;confirm="";},!taken&&!hallTaken);
        bool hall_=plot==0;var kind=hall_?Plot.Hall:Plot.Own;double low=hall_?.05:World.OwnLeast,most=hall_?World.HallMost:Math.Max(low,g.Vacant(t)),mw=Stretch(megaAt,low,most);int newest=Array.FindLastIndex(Power.Standards,s=>s.From<=g.Month);if(hall_)newest=Math.Min(1,newest);int cool=Math.Min(pipe,newest);
        SlideCard("Мощность",Mega(mw),0,60,1,megaAt,v=>{megaAt=v;confirm="";},most>low);
        Choice("Охлаждение",Pipes.Take(newest+1).ToArray(),cool,i=>{pipe=i;confirm="";});
        if(hall_)Rows("",("Аренда в месяц",Usd(mw*1000*World.HallFee),null),("Готово",Wait(2),null),("PUE",Heat(Power.Pue(t,cool)),null),("Свет в месяц",Usd(mw*1000*World.Current(t,cool)),null));
        else{int months=g.BuildMonths(t,mw,Job.Found);long cost=g.BuildCost(t,mw,cool);Rows("",("Стройка",Usd(cost),null),("Платить в месяц",Usd(cost/months),null),("Готово",Dates.Name(g.Month+months),null),("PUE",Heat(Power.Pue(t,cool)),null),("Свет в месяц",Usd(mw*1000*World.Current(t,cool)),null));}
        bool barred=Us.Policy.Avoid.Contains(t.Code);LiveLink(barred?"Разрешить автоматике":"Запретить автоматике",()=>{if(!Us.Policy.Avoid.Remove(t.Code))Us.Policy.Avoid.Add(t.Code);});
        Tip(LiveX+14,liveY-36,LiveW-28,28,barred?"Сейчас автоматика не строит в этом штате.":"Автоматика не будет строить в этом штате.");string block=g.FoundBlock(Us,t,kind,mw,cool);
        Foot(block==""?hall_?"Зал чужой: за него платят каждый месяц, зато он готов быстро.":"Свой датацентр строят долго, зато он дешевле и растёт до размеров сети.":block+".",block=="",Firm("found",hall_?"Снять зал":"Начать стройку",()=>g.Found(Us,t,kind,mw,cool),block),(g.Advise(Us,mw,cool) is {} best&&best!=t&&!hall_?"Совет: "+best.Name:null,()=>{var a=g.Advise(Us,mw,cool);if(a!=null){int keep=megaAt;ShowLand(a.Code);siteAt=99;megaAt=keep;}},true));
    }

    // The rules that the people at the sites follow every month.
    void Switch(int x,int y,bool on,string name,Action act){
        var box=new Rect2(x,y,46,24);var c=on?leaf:track;Dot(x+12,y+12,12,c);Dot(x+34,y+12,12,c);R(x+12,y,22,24,c);Dot(on?x+34:x+12,y+12,8.5f,on?white:mark);Link(box,name,act);
    }
    void Segments(int x,int y,int w,string[] names,int now,Action<int> set,bool on=true){
        int part=(w-(names.Length-1)*6)/names.Length;for(int i=0;i<names.Length;i++){int k=i;Button(names[i],x+i*(part+6),y,part,32,()=>set(k),k==now,on);}
    }
    void StudioAuto(){
        var o=Us.Policy;List("Что уже сделано");
        if(Us.Done.Count==0)Para(o.On?"Здесь появятся покупки и стройки, которые сделала автоматика.":"Автоматика выключена. Покупать и строить нужно самому, на карте.",ListX+18,listY+20,ListW-36,15,dim);
        int ly=listY+14;foreach(var n in Enumerable.Reverse(Us.Done)){int need=Lines(n.Text,ListW-36,14)*21+24;if(ly+need>Top+High-8)break;Put(sans,Dates.Name(n.Month),ListX+18,ly,13,faint);ly=Para(n.Text,ListX+18,ly+19,ListW-36,14,ink)+6;}
        Mid("Автоматизация","Инженеры площадок каждый месяц закупают серверы, строят и обновляют охлаждение по этим правилам. Любую площадку можно вести и вручную, на карте.");
        Put(bold,o.On?"Включена":"Выключена",midX+midW-56-Len(bold,o.On?"Включена":"Выключена",15),Top+42,15,o.On?cyan:dim);Switch(midX+midW-46,Top+25,o.On,"Автоматизация",()=>o.On=!o.On);
        int y=Top+128;const int col=270;bool on=o.On;
        void Head(string title,string say){Put(bold,title,midX,y,15,on?ink:faint);Put(sans,Cut(sans,say,col-10,13),midX,y+18,13,on?dim:faint);}
        void Line(string title,string say,string value,int min,int max,int now,Action<int> set){
            Head(title,say);Put(mono,value,midX+midW-Len(mono,value,16),y+9,16,on?ink:faint);int sx=midX+col+10,sw=midW-col-120;if(on)Slider(sx,y+3,sw,min,max,1,now,set);else Box(sx,y,sw,6,edge,edge,3);y+=48;}
        Line("Тратить в месяц","доля свободных денег",Pct(o.Spend),0,100,(int)Math.Round(o.Spend*100),v=>o.Spend=v/100d);
        Line("Не трогать запас","столько месяцев расходов",Count(o.Reserve,"месяц","месяца","месяцев"),0,24,o.Reserve,v=>o.Reserve=v);
        Line("Готовиться к модели","во сколько раз больше прошлой","×"+o.Aim.ToString("0.#",Ru),15,50,(int)Math.Round(o.Aim*10),v=>o.Aim=v/10d);
        Head("Старые серверы","когда менять их на новые");Segments(midX+col,y-14,midW-col,["Не менять","Через поколение","Сразу"],o.Renew,i=>o.Renew=i,on);y+=48;
        Head("Где строить","что важнее при выборе штата");Segments(midX+col,y-14,midW-col,["Всё поровну","Дешёвый ток","Быстрая сеть"],o.Taste,i=>o.Taste=i,on);y+=44;
        R(midX,y-10,midW,1,edge);y+=6;int half=midW/2;
        (string Name,string Say,bool On,Action Act)[] marks=[("Закупать серверы","на свободное электричество",o.Fill,()=>o.Fill=!o.Fill),("Расширять площадки","когда на них кончается место",o.Expand,()=>o.Expand=!o.Expand),
            ("Строить в новых штатах","датацентры и залы",o.Found,()=>o.Found=!o.Found),("Менять охлаждение","под серверы нового стандарта",o.Refit,()=>o.Refit=!o.Refit),("Брать облако","если мощности не хватает сегодня",o.Cloud,()=>o.Cloud=!o.Cloud)];
        for(int i=0;i<marks.Length;i++){var m=marks[i];int x=midX+i%2*half,my=y+i/2*44;Put(bold,m.Name,x+58,my+8,15,on?ink:faint);Put(sans,m.Say,x+58,my+26,13,on?dim:faint);Switch(x,my,m.On,m.Name,on?m.Act:()=>{});}
        int ax=midX+half,ay=y+88;string ban=o.Avoid.Count==0?"нет":string.Join(", ",o.Avoid);Put(bold,"Запрещённые штаты",ax+2,ay+8,15,on?ink:faint);Put(sans,Cut(sans,ban,half-150,13),ax+2,ay+26,13,dim);var pickLand=new Rect2(ax+half-130,ay-4,130,32);Button("На карте",(int)pickLand.Position.X,(int)pickLand.Position.Y,130,30,()=>OpenHall(3));
        var (clients,training)=g.Wanted(Us);double coming=Us.Sites.Sum(x=>x.Coming.Sum(c=>c.Count*Power.Machines[c.Machine].PF)),room=Us.Sites.Sum(x=>x.Free()),build=Us.Sites.Sum(x=>x.Work is {Job:not Job.Refit} w?w.MW:0);
        Live("К чему готовимся");double have=Us.OwnPF()+Us.LeasedPF(),lack=clients+training-have-coming;
        Rows("Нужно мощности",("Клиентам",Petas(clients),null),("Следующей модели",Petas(training),null),("Есть своей",Petas(have),null),("В пути",Petas(coming),null),(lack>0?"Не хватает":"Запас",Petas(Math.Abs(lack)),lack>0?peach:mint));
        Rows("Место и деньги",("Свободно на площадках",Mega(room),null),("Строится",Mega(build),null),("Можно потратить сейчас",Usd(g.Spendable(Us)),null),("Расходы в месяц",Usd(g.Running(Us)),null));
        Say(!on?"Правила не действуют, пока автоматика выключена.":g.Spendable(Us)<=0?"Свободных денег нет: всё в запасе. Автоматика ждёт выручки или инвесторов.":"Правила сработают в конце месяца, после ваших решений.",!on||g.Spendable(Us)<=0?peach:null);
        Foot(Status(),true);
    }

    static double Scale(int at,double limit)=>at==0?0:Math.Round(limit*Math.Pow(at/100d,3),limit<1000?1:0);
    static int Unscale(double value,double limit)=>(int)Math.Round(Math.Pow(Math.Clamp(value/Math.Max(1e-9,limit),0,1),1/3d)*100);
    void StudioCloud(){
        double price=g.RentPrice(),lease=g.Vacant(Us),limit=lease+Us.Rented;int id=Power.Newest(g.Month);var m=Power.Machines[id];
        List("Договоры");
        if(Us.Leases.Count==0)Para("Договоров пока нет. Они дешевле аренды, но платить нужно два года.",ListX+18,listY+20,ListW-36,15,dim);
        foreach(var l in Us.Leases.TakeLast(8))Item(Petas(l.PF),"","до "+From(l.Until)+", "+Usd(l.Monthly)+" в месяц",false,()=>{});
        Mid("Облако","Аренду можно менять каждый месяц. Договор дешевле на 30 %, но действует два года. Облако одно на всех, поэтому студия получает не больше шестой его части.");
        double own=(g.Price(id)*.6+m.KW*World.Current(States.Get("TX"),m.Cooling)*24+m.KW/1000*World.Cost(g.Month)*.2)/m.PF;
        Bars([("Аренда на месяц",price*24,Usd(price*24),true),("Договор на два года",g.LeasePrice(1000)/1000d*24,Usd(g.LeasePrice(1000)/1000d*24),false),("Свой датацентр",own,Usd(own),false)],Top+176,58,210);
        Put(sans,"Сколько стоит один петафлопс за два года.",midX,Top+134,15,dim);
        Para("Для своего датацентра посчитаны новые серверы без цены перепродажи, электричество в Техасе и пятая часть здания.",midX,Top+352,midW,14,dim);
        if(g.Shortage()>1)Para("Серверов не хватает на всех, поэтому аренда сейчас дороже обычного.",midX,Top+420,midW,16,gold);
        Strip(("Петафлопс в месяц",Usd(price),null),("Ещё дадут вам",Petas(lease),null),("Занято у облаков",Pct(g.Crowding()),null),("Наценка на серверы",Pct(Power.Rise*g.Rush()),g.Rush()>.5?gold:null));
        Live("Аренда на месяц");bool auto=Us.Policy.On&&Us.Policy.Cloud;
        SlideCard("Мощность",Petas(Us.Rented),0,100,1,Unscale(Us.Rented,limit),v=>g.Rent(Us,Scale(v,limit)),!auto);
        Rows("",("Платить в месяц",Usd(Us.Rented*price),null));
        if(auto){Say("Аренду меняет автоматика.");LiveLink("Правила автоматики  ›",()=>OpenHall(3,1));}
        double pf=Math.Max(.1,Scale(leaseAt,lease));liveY+=8;Put(bold,"Договор на два года",LiveX+18,liveY+18,17,ink);liveY+=32;
        SlideCard("Мощность",Petas(pf),1,100,1,leaseAt,v=>{leaseAt=v;confirm="";});
        Rows("",("Платить в месяц",Usd(g.LeasePrice(pf)),null),("За два года",Usd(g.LeasePrice(pf)*24d),null));
        LiveButton(Firm("lease","Подписать",()=>g.Sign(Us,pf),lease<=0?"предел":""));
    }
    // How the pool is divided between the clients and the training.
    void StudioPool(){
        List("Из чего пул");slim=46;var racks=Us.Sites.Where(x=>x.MW>0).SelectMany(x=>x.Racks).GroupBy(b=>b.Machine).OrderByDescending(b=>b.Key).ToArray();
        foreach(var b in racks)Slim(Power.Machines[b.Key].Name,Petas(b.Sum(z=>z.Count)*Power.Machines[b.Key].PF),false,()=>OpenHall(3),ink,"Штук: "+Num(b.Sum(z=>z.Count)));
        if(Us.LeasedPF()>0)Slim("Договоры с облаком",Petas(Us.LeasedPF()),false,()=>OpenHall(3,2),ink);if(Us.Rented>0)Slim("Аренда на месяц",Petas(Us.Rented),false,()=>OpenHall(3,2),ink);slim=48;
        Facts("Всего",("Мощность",Petas(Us.PF())),("Видеопамять",Dates.Short(g.TB(Us))+" ТБ"),("Электричество",$"{Dates.Short(Us.Draw())} из {Mega(Us.Sites.Sum(x=>x.MW))}"));
        Mid("Общий пул: "+Petas(Us.PF()),"Все площадки и облако работают вместе. Клиенты приносят деньги, обучение готовит новые модели. Свободные часы достаются чужим заказчикам по низкой цене.");
        double pf=Math.Max(1e-9,Us.PF()),clients=Math.Min(Us.Busy/pf,1-Us.Train),spare=Math.Max(0,1-Us.Train-clients);float at=midX;int y=Top+142;
        foreach(var (name,share,color) in new[]{("Обучение",Us.Train,copper),("Клиенты",clients,leaf),("Свободно",spare,mark)}){
            float w=(float)(midW*share);if(w>6)Box(at,y,w-3,56,color,color,6);string text=name+" "+Pct(share);if(w>Len(bold,text,15)+20)Put(bold,text,at+12,y+34,15,white);else if(w>10)Tip((int)at,y,(int)w,56,text);at+=w;}
        double have=pf*Us.Serve,q=Queue();
        Level("Клиентам нужно",$"{Petas(Us.Busy)} из {Petas(have)}",Us.Busy/Math.Max(1e-9,have),y+104,q<=1,"Если мощности меньше, чем нужно, ответы замедляются и часть клиентов уходит.");
        Para(q>1?"Мощности не хватает: клиенты ждут ответов и уходят, доверие падает.":Us.Busy==0?"Клиентов пока нет.":q>.85?"Почти всё занято. Новым клиентам может не хватить.":"Запаса хватает.",midX,y+148,midW,15,q>1?gold:dim);
        int py=y+202;foreach(var p in new[]{Us.Project,Us.Side})if(p?.Now is {} s){double most=s.Work/s.Months;Level($"«{p.Name}»: {Project.Names[(int)s.Kind].ToLower()}",$"берёт до {Petas(most)}",p.Part(),py,true,"Полоса показывает, какая часть всего пути модели пройдена.");py+=54;}
        if(Us.Project==null&&Us.Side==null)Para("Сейчас ничего не учится.",midX,py,midW,15,dim);
        var last=Us.Pages.LastOrDefault();Strip(("Своя мощность",Petas(Us.OwnPF()),null),("Облако",Petas(Us.Rented+Us.LeasedPF()),null),("Свет, залы и облако",Usd(last==null?0:-(last.Sums[(int)Costs.Current]+last.Sums[(int)Costs.Rent])),null),("Выручка со свободных часов",Usd(last?.Sums[(int)Costs.Spare]??0),null));
        Live("Разделить пул");
        Choice("Кто делит",["Автоматика","Вы сами"],Us.Balance?0:1,i=>g.Divide(Us,Us.Keep,i==0),!g.Over);
        double share_=g.Share(Us);
        if(Us.Balance)Say("Клиенты получают столько, сколько просят, и небольшой запас на часы пик. Остальное идёт обучению.");
        else{SlideCard("Обучению",Pct(Us.Keep),0,100,1,(int)Math.Round(Us.Keep*100),v=>g.Divide(Us,v/100d,false));Say("Клиентам останется то, что вы не отдали обучению.");}
        liveY+=8;Rows("",("Обучение может взять",Petas(pf*share_),null),("Клиентам",Petas(have),q>1?peach:null),("Облако для обучения",Petas(Us.Boost),null));
        LiveLink("Карта датацентров  ›",()=>OpenHall(3));LiveLink("Арендовать мощность  ›",()=>OpenHall(3,2));
    }
}
