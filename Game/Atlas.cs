using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class Main {
    int layer,company,unitIndex,facilityTab;
    bool managing;
    static readonly string[] Coast={"VT","NH","MA","RI","CT","NJ","DE","MD","DC"};
    sealed class StateShape {
        public Vector2 Pin,Label;
        public ImageTexture Fill;
        public Vector2 Origin;
        public Vector2[][] Lines;
    }
    readonly List<StateShape> shapes=new();
    const int MapW=1320,MapH=770;
    readonly byte[] stateAt=new byte[MapW*MapH];
    const float MapX=-46,MapY=203,MapK=.555f;
    static Vector2 ScreenPoint(float x,float y)=>new(MapX+x*MapK,MapY+y*MapK);
    // Rasterize once. The same coverage mask drives selection, labels and color layers.
    void PrepareMap(){
        if(shapes.Count>0)return;
        using var atlas=typeof(Main).Assembly.GetManifestResourceStream("Singularity.Atlas.txt");
        var data=System.Text.Json.JsonSerializer.Deserialize<int[][][][]>(atlas);
        foreach(var polygons in data){
            int index=shapes.Count;
            var paths=polygons.Select(poly=>poly.Select(p=>new Vector2((p[0]+580)*.129f,(p[1]-120)*.129f)).ToArray()).ToArray();
            int left=MapW,right=0,top=MapH,bottom=0;
            foreach(var ring in paths){
                var cross=new List<float>();
                for(int y=(int)ring.Min(v=>v.Y);y<=ring.Max(v=>v.Y);y++){
                    cross.Clear();
                    for(int i=0;i<ring.Length;i++){
                        var a=ring[i];var b=ring[(i+1)%ring.Length];
                        if((a.Y>y)==(b.Y>y))continue;
                        cross.Add(a.X+(b.X-a.X)*(y-a.Y)/(b.Y-a.Y));
                    }
                    cross.Sort();
                    for(int i=1;i<cross.Count;i+=2)
                    for(int x=(int)Math.Ceiling(cross[i-1]);x<cross[i];x++){
                        stateAt[y*MapW+x]=(byte)(index+1);
                        left=Math.Min(x,left);right=Math.Max(x,right);top=Math.Min(y,top);bottom=Math.Max(y,bottom);
                    }
                }
            }
            int width=right-left+1,height=bottom-top+1;
            var img=new byte[width*height*4];int best=0;Vector2 pin=default;
            for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
                if(stateAt[y*MapW+x]!=index+1)continue;
                int off=((y-top)*width+x-left)*4;
                img[off]=img[off+1]=img[off+2]=img[off+3]=255;
                if((x+y)%3!=0&&best>0)continue;
                int r=1;
                while(x-r>=left&&x+r<=right&&y-r>=top&&y+r<=bottom&&
                    stateAt[y*MapW+x-r]==index+1&&stateAt[y*MapW+x+r]==index+1&&
                    stateAt[(y-r)*MapW+x]==index+1&&stateAt[(y+r)*MapW+x]==index+1)r++;
                if(r>best){best=r;pin=ScreenPoint(x,y);}
            }
            int call=Array.IndexOf(Coast,World.Zones[index].Code);
            shapes.Add(new StateShape{Pin=pin,Label=call<0?pin:ScreenPoint(1402,84+call*64),
                Fill=ImageTexture.CreateFromImage(Image.CreateFromData(width,height,false,Image.Format.Rgba8,img)),
                Origin=ScreenPoint(left,top),Lines=paths.Select(p=>p.Append(p[0]).Select(v=>ScreenPoint(v.X,v.Y)).ToArray()).ToArray()});
        }
    }
    int MapIndex(Vector2 point){
        for(int i=0;i<shapes.Count;i++)if(new Rect2(shapes[i].Label-new Vector2(19,12),new(38,24)).HasPoint(point))return i;
        int x=(int)((point.X-MapX)/MapK),y=(int)((point.Y-MapY)/MapK);
        return x<0||x>=MapW||y<0||y>=MapH?-1:stateAt[y*MapW+x]-1;
    }
    void SelectState(int i){region=i;confirm="";unitIndex=facilityTab=0;managing=false;}
    bool locations;
    static readonly string[] Layers={"Цена тока","У соперников","Спрос"};
    // The map or the table of states, with the chosen state on the right.
    void Atlas(){
        var a=w.Me;var site=a.Sites.Find(s=>s.Region==region);
        if(managing&&site?.Ready()==true){Hall(site);return;}
        managing=false;PrepareMap();layer=Math.Clamp(layer,0,2);
        if(locations)StateTable();else StateMap();
        StatePanel(site);
    }
    void StateMap(){
        var a=w.Me;Mid("Где строить дата-центр",layer switch{1=>"Чем гуще цвет штата, тем больше залов у соперников.",2=>"Чем гуще цвет штата, тем больше клиентов ещё не нашли серверы в аренду.",_=>"Чем гуще цвет штата, тем дороже электричество. Зелёным отмечены ваши залы."},true);
        for(int i=0;i<3;i++){int j=i;Button(Layers[i],midX+midW-3*122+i*122,Top+20,114,36,()=>{layer=j;confirm="";},layer==j);}
        Color[] ramp=[coolest,Of(Hex(0xb9774c),Hex(0x8f5633))];
        int hover=MapIndex(pointer);
        float Weight(int i)=>layer switch{1=>w.Firms.Skip(1).Count(v=>!v.Closed&&v.Sites.Any(s=>s.Region==i))/3f,2=>(w.Demand(i)-w.Booked(i))/10000f,_=>(float)(World.Zones[i].Rate(w.Period)-5)/9};
        var fill=new Color[shapes.Count];
        for(int i=0;i<shapes.Count;i++){
            var sh=shapes[i];var mine=a.Sites.Find(s=>s.Region==i);
            var color=fill[i]=mine!=null?mine.Ready()?moss:wheat:ramp[0].Lerp(ramp[1],Math.Clamp(Weight(i),0,1));
            DrawTextureRect(sh.Fill,new(sh.Origin,sh.Fill.GetSize()*MapK),false,hover==i?color.Darkened(.08f):color);
        }
        foreach(var sh in shapes)foreach(var line in sh.Lines)DrawPolyline(line,panel,1.3f,true);
        foreach(var line in shapes[region].Lines)DrawPolyline(line,deep,2.6f,true);
        for(int i=0;i<shapes.Count;i++){
            var sh=shapes[i];var q=sh.Label;string code=World.Zones[i].Code;
            if(q!=sh.Pin){
                DrawLine(sh.Pin,q-new Vector2(19,0),sand,1,true);DrawCircle(sh.Pin,2,dim,true,-1,true);
                Box(q.X-19,q.Y-13,38,26,i==region?copper:hover==i?over:panel,i==region?copper:edge,7);
            }
            Put(i==region?bold:sans,code,q.X-Len(sans,code,13)/2,q.Y+5,13,q!=sh.Pin?i==region?white:ink:Contrast(ink,fill[i])>=Contrast(white,fill[i])?ink:white);
            if(a.Sites.Any(s=>s.Region==i)){DrawCircle(q+new Vector2(13,-10),6,panel,true,-1,true);DrawCircle(q+new Vector2(13,-10),4,cyan,true,-1,true);}
        }
        if(hover>=0)hint=$"{World.Zones[hover].Name}. Ток {One(World.Zones[hover].Rate(w.Period))} цента, свободный спрос {Num(w.Demand(hover)-w.Booked(hover))} ч.";
        hit.Add((new(MapX,MapY,1430*MapK,MapH*MapK),()=>{int i=MapIndex(pointer);if(i>=0)SelectState(i);}));
        int x=midX+midW-152,y=Top+104;
        Put(bold,"Ваши залы",x,y,16,ink);y+=12;
        if(a.Sites.Count==0)Para("Пока ни одного. Выберите штат на карте.",x,y+14,150,14,dim);
        foreach(var s in a.Sites.Take(6)){int id=s.Region;Button(s.Zone().Name,x,y,152,36,()=>SelectState(id),region==id);y+=42;}
        if(a.Sites.Count>6)Put(sans,"и ещё "+(a.Sites.Count-6),x,y+16,14,dim);
        for(int i=0;i<60;i++)DrawRect(new Rect2(x+i*2.5f,Top+High-100,3,12),ramp[0].Lerp(ramp[1],i/59f));
        Put(sans,layer==0?"дешевле":"меньше",x,Top+High-70,13,dim);string end=layer==0?"дороже":"больше";Put(sans,end,x+152-Len(sans,end,13),Top+High-70,13,dim);
        Button("Таблица штатов",x,Top+High-54,152,36,()=>{locations=true;scroll=0;});
    }
    // How a first hall would do in every state, best first.
    void StateTable(){
        Mid("Все штаты по порядку выгоды","Расчёт для одного зала с самым простым сервером при сегодняшнем спросе.",true);
        Button("Вернуться к карте",midX+midW-170,Top+20,170,38,()=>locations=false);
        var options=World.Zones.Select((z,i)=>(z,i)).Where(x=>!w.Me.Sites.Any(s=>s.Region==x.i))
            .Select(x=>(x.z,x.i,plan:w.FirstHall(x.i,0),cost:x.z.BuildCost+Hardware.Price(0,w.Now)))
            .OrderByDescending(x=>x.plan.Net*Math.Max(0,w.Months-w.Period-x.z.Months-1)-x.cost).ToArray();
        Heads(Top+112,("Штат",0,false),("Зал и сервер",360,true),("Стройка",480,true),("Ток",590,true),("Аренда часа",720,true),("Доход в месяц",860,true),("Окупится",midW,true));
        int from=Turn(options.Length,9,midX,Top+High-48),y=Top+122;
        foreach(var x in options.Skip(from).Take(9)){
            int id=x.i,net=x.plan.Net;if(id==region)Box(midX-10,y,midW+20,42,pick,copper,10);else RowBox(y,42,x.z.Name,()=>SelectState(id));
            Cell(x.z.Name,0,y+27,false,null,true,240);Cell(Cash(x.cost),360,y+27,true,x.cost>w.Me.Cash?gold:null);Cell(x.z.Months+" мес.",480,y+27,true);Cell($"{One(x.z.Rate(w.Period))} ¢",590,y+27,true);
            Cell(x.plan.Cents+" ¢",720,y+27,true);Cell(DeltaCash(net),860,y+27,true,Tone(net));Cell(net<=0?"никогда":"за "+Math.Ceiling(x.cost/(double)net)+" мес.",midW,y+27,true,net<=0?gold:null);y+=44;
        }
    }
    void StatePanel(Site site){
        var a=w.Me;var z=World.Zones[region];Live(z.Name);int free=w.Demand(region)-w.Booked(region);
        void Around(){
            Rows("Штат",("Электричество",$"{One(z.Rate(w.Period))} ¢ за кВт·ч",null),("Свободный спрос",Num(free)+" ч",free<=0?gold:null),("Строить",Count(z.Months,"месяц","месяца","месяцев"),null));
            var there=w.Firms.Skip(1).Where(v=>!v.Closed&&v.Sites.Any(s=>s.Region==region)).ToArray();
            if(there.Length>0)Rows("Соперники здесь",there.Take(4).Select(v=>{var s=v.Sites.Find(x=>x.Region==region);return (v.Name,s.Ready()?s.PublicBid+" ¢ за час":"строится",(Color?)null);}).ToArray());
            else Say("Соперников в этом штате нет.");
        }
        if(site==null){
            int draw=z.BuildCost/(z.Months+1),server=Hardware.Price(0,w.Now),left=a.Cash-z.BuildCost-server;var plan=w.FirstHall(region,0);
            Stats(("Зал",Cash(z.BuildCost),null),("Сервер от",Cash(server),null),("Доход в месяц",DeltaCash(plan.Net),Tone(plan.Net)),("Окупится",plan.Net<=0?"никогда":"за "+Math.Ceiling((z.BuildCost+server)/(double)plan.Net)+" мес.",plan.Net<=0?gold:null));
            Around();Say($"Платить нужно частями: сейчас {Cash(draw)} и потом ещё {Often(z.Months)}. После зала и сервера останется {Cash(left)}.",left<a.Commitments()*3?gold:null);
            bool late=w.Period+z.Months+1>=w.Months;
            Foot(late?"Стройка не успеет закончиться до финала":a.Cash<draw?"Не хватает денег на первый платёж":left<a.Commitments()*3?"После стройки денег хватит меньше чем на три месяца":"Можно начинать стройку",!late&&a.Cash>=draw&&left>=a.Commitments()*3,
                Sure("site","Строить за "+Cash(z.BuildCost),()=>w.Construct(a,region),!late&&a.Cash>=draw));
        }else if(!site.Ready()){
            int all=z.Months+1;Stats(("Готово",$"{100*site.Paid/all} %",null),("Осталось",Often(all-site.Paid),null),("Оплачено",Cash(site.Invested),null),("Платёж",Cash(site.Draw()),null));
            Meter(LiveX+18,liveY-2,LiveW-36,site.Paid,all,gold);liveY+=18;Around();
            Say(site.Closing?"Участок освободится 1-го числа.":site.Paused?"Стройка стоит. Платежей пока нет.":"Если денег не хватит, стройка сама встанет на паузу.",site.Paused||site.Closing?gold:null);
            Foot(site.Paused?"Стройка на паузе":"Зал строится",!site.Paused,(site.Paused?"Продолжить стройку":"Поставить на паузу",()=>site.Paused=!site.Paused,!site.Closing&&!w.Over),Sure("cancel","Бросить без возврата денег",()=>w.ExitSite(a,site),!site.Closing));
        }else{
            var bill=site.Bill??site.Last;int profit=(bill?.Sales??0)-(bill?.Cost??0);
            Stats(("Доход",Cash(bill?.Sales??0),null),("Расходы",Cash(bill?.Cost??0),null),("Итог месяца",DeltaCash(profit),Tone(profit)),("Серверы",$"{site.Servers.Count} из {site.Slots()}",null));
            Around();Say(site.Closing?"Зал закроется после расчёта за месяц.":site.Servers.Count==0?"Зал пустой и приносит убыток. Купите для него сервер.":"Сначала часы получают ваши модели, остальное уходит в аренду.",site.Servers.Count==0||site.Closing?gold:null);
            Foot(site.Servers.Count==0?"В зале нет серверов":profit<0?"Зал работает в убыток":"Зал приносит деньги",site.Servers.Count>0&&profit>=0,("Управлять залом",()=>{managing=true;facilityTab=site.Servers.Count==0?1:0;confirm="";},true));
        }
    }
    // One data centre: its rent, its servers and its growth.
    void Hall(Site s){
        var a=w.Me;var z=s.Zone();var b=s.Bill??s.Last;int cap=b?.Capacity??0,own=b?.Own??0,rent=b?.Rented??0;bool active=!w.Over&&!s.Closing&&w.Period<w.Months-1;
        List("Ваши залы");
        foreach(var v in a.Sites.Take(5)){int id=v.Region;var bill=v.Bill??v.Last;int net=(bill?.Sales??0)-(bill?.Cost??0);bool ready=v.Ready();Item(v.Zone().Name,ready?DeltaCash(net):"",ready?$"Серверов {v.Servers.Count}, мощность {v.Limit()} кВт":"Ещё строится",region==id,()=>{int tab=facilityTab;SelectState(id);managing=ready;facilityTab=tab;},Tone(net));}
        double load=Math.Max(s.Reserved(),s.Planned());Facts("Этот зал",("Залов",s.Halls+" из 4"),("Питание",$"{One(load)} из {s.Limit()} кВт"),("Занято часов",cap==0?"0 %":$"{100L*(own+rent)/cap} %"));
        Mid(z.Name,facilityTab switch{1=>"Нажмите на стойку, чтобы выбрать сервер.",2=>"Новый зал добавит два места и 16 кВт. Старые продолжат работать.",_=>"Выберите цену часа. Высота столбика показывает доход за месяц после расходов."});
        string[] labels={"Цена","Стойки","Расширение"};for(int i=0;i<3;i++){int j=i;Button(labels[i],midX+midW-3*116+i*116,Top+18,110,36,()=>{facilityTab=j;confirm="";},facilityTab==i);}
        if(facilityTab==0&&s.Servers.Count>0)RateChart(s,active);else Plant(s);
        if(s.Closing){Live("Зал закрывается");Say("Он закроется 1-го числа, после расчёта за месяц.",gold);Foot("Зал закрывается",false,("Вернуться к карте",()=>managing=false,true));return;}
        (string,Action,bool) back=("Вернуться к карте",()=>managing=false,true);
        if(facilityTab==0){
            Live("Живой расчёт");int profit=(b?.Sales??0)-(b?.Cost??0);
            Stats(("Доход",Cash(b?.Sales??0),null),("Расходы",Cash(b?.Cost??0),null),("Сдано часов",Num(rent),null),("Простой",Num(cap-own-rent)+" ч",cap>0&&cap-own-rent>cap/3?gold:null));
            SlideCard("Цена часа",s.Bid+" ¢",5,300,5,s.Bid,v=>s.Bid=v,active);
            int rival=w.Firms.Where(v=>v!=a&&!v.Closed).SelectMany(v=>v.Sites).Where(v=>v.Region==region&&v.Bill?.Capacity>0).Select(v=>v.PublicBid).DefaultIfEmpty(0).Min();
            Rows("",("Клиенты платят до",w.MaxBid()+" ¢",s.Bid>w.MaxBid()?gold:null),("Соперники просят",rival>0?"от "+rival+" ¢":"никого нет",null),("Часы ваших моделей",Num(own),null),("Итог месяца",DeltaCash(profit),Tone(profit)));
            Say("Новая цена начнёт действовать 1-го числа.");
            var best=s.Servers.Count>0?w.RentCurve(s).MaxBy(p=>p.Net):default;
            Foot(s.Servers.Count==0?"В зале нет серверов":profit<0?"Прошлый месяц закончился убытком":"Зал приносит деньги",s.Servers.Count>0&&profit>=0,s.Servers.Count==0?("Купить первый сервер",()=>facilityTab=1,true):best.Hours==0?("Клиентов пока нет",()=>{},false):s.Bid==best.Cents?("Это лучшая цена",()=>{},false):($"Поставить лучшую цену {best.Cents} ¢",()=>s.Bid=best.Cents,active),back);
        }else if(facilityTab==1){
            int kinds=Hardware.Catalog.Length;var hw=Hardware.Catalog[sku];int cost=Hardware.Price(sku,w.Now),due=w.Now+Hardware.Lead(sku,w.Now)*Day;
            Live("Купить сервер");Picker("Модель",hw.Name,kinds,d=>{sku=(sku+d+kinds)%kinds;confirm="";});
            Stats(("Цена",Cash(cost),cost>a.Cash?gold:null),("Привезут",DayOf(due),null),("Питание",One(hw.KW)+" кВт",null),("Часов в месяц",Num(Site.Hours(sku)),null));
            string block=hw.Release>w.Now?"Этот сервер появится "+LongDate(hw.Release)+" года":a.Cash<cost?"Не хватает денег":due>Month(w.Months-1)?"Сервер не успеют привезти до финала":"";
            bool fits=s.Servers.Count<s.Slots()&&load+hw.KW<=s.Limit();
            if(s.Servers.Count>0){
                unitIndex=Math.Clamp(unitIndex,0,s.Servers.Count-1);var d=s.Servers[unitIndex];var old=Hardware.Catalog[d.Model];bool room=s.Reserved()-old.KW+hw.KW<=s.Limit();
                Rows($"Стойка {unitIndex+1}: {old.Name}",("Состояние",d.Due>w.Now?"привезут "+DayOf(d.Due):"работает",null),("Можно продать за",Cash(s.Value(d,Month(w.Period+1))),null));
                if(s.Retiring>=0)Say($"Стойка {s.Retiring+1}: "+(s.Replacement==null?"сервер продадут 1-го числа.":"замену привезут "+DayOf(s.Replacement.Due)+"."),gold);
                else{
                    LiveButton(Sure("sell","Продать этот сервер",()=>w.Refit(a,s,unitIndex,-1),active&&d.Due<=w.Now));
                    LiveButton(Sure("swap","Заменить на "+hw.Name,()=>w.Refit(a,s,unitIndex,sku),active&&d.Due<=w.Now&&sku!=d.Model&&room&&block==""));liveY+=4;
                }
            }
            Foot(block!=""?block:!fits?"Нет места или питания. Постройте ещё один зал.":"Место для сервера есть",block==""&&fits,Sure("order","Купить за "+Cash(cost),()=>w.Equip(a,s,sku),active&&fits&&block==""),back);
        }else{
            Live("Расширение");bool most=s.Halls==4,late=w.Period+4>=w.Months;
            Stats(("Новый зал",most?"все 4 есть":Cash(s.Extension()*3),null),("Платежей",s.Stages==0?"3":s.Stages.ToString(),null),("Мест станет",Math.Min(8,s.Slots()+2).ToString(),null),("Питание",Math.Min(64,s.Limit()+16)+" кВт",null));
            int save=(int)((b?.Kwh??0)/s.Pue()*.16*z.Rate(w.Period)/100);
            Rows("Охлаждение",("Состояние",s.Cooling?"экономичное":"обычное",s.Cooling?cyan:null),("Экономия в месяц",s.Cooling?"уже есть":Cash(save),null));
            if(!s.Cooling){LiveButton(Sure("cool","Улучшить за "+Cash(4500*s.Halls),()=>w.Cool(a,s),active&&s.Stages==0&&a.Cash>=4500*s.Halls));liveY+=6;}
            bool busy=s.Retiring>=0||s.Servers.Any(d=>d.Due>w.Now);var exit=Sure("exit","Закрыть, вернуть "+Cash(s.Salvage(Month(w.Period+1))),()=>w.ExitSite(a,s),active&&!busy);
            Say(busy?"Закрыть зал можно после поставки или продажи серверов.":"При закрытии вернётся только цена подержанных серверов.");liveY+=6;LiveButton(exit);
            Foot(s.Stages>0?s.Paused?"Стройка на паузе":$"Осталось {Often(s.Stages)}":most?"Все залы построены":late?"Новый зал не успеет до финала":"Можно строить",!s.Paused,
                s.Stages>0?(s.Paused?"Продолжить стройку":"Поставить на паузу",()=>s.Paused=!s.Paused,active):Sure("expand","Добавить зал за "+Cash(s.Extension()*3),()=>w.Expand(a,s),active&&!most&&!late&&a.Cash>=s.Extension()),back);
        }
    }
    void RateChart(Site s,bool active){
        var curve=w.RentCurve(s);var best=curve.MaxBy(p=>p.Net);var now=curve[Math.Clamp(s.Bid/5-1,0,curve.Length-1)];
        int hi=Math.Max(0,best.Net),lo=Math.Min(0,curve.Min(p=>p.Net)),top=Top+150,h=280;float zero=top+h*(float)hi/Math.Max(1,hi-lo),step=midW/(float)curve.Length;
        for(int i=1;i<=3;i++)R(midX,top+h*(i-1)/3f,midW,1,rule);
        for(int i=0;i<curve.Length;i++){
            var p=curve[i];float len=h*Math.Abs(p.Net)/(float)Math.Max(1,hi-lo),x=midX+i*step;bool on=p==now;var tint=on?copper:p.Net<0?blush:p==best?moss:sand;
            DrawRect(new Rect2(x+1,p.Net>=0?zero-len:zero,step-2,Math.Max(2,len)),tint);var area=new Rect2(x,top,step,h);
            if(area.HasPoint(pointer))hint=$"Цена {p.Cents} ¢: сдадите {Num(p.Hours)} ч, останется {Cash(p.Net)} в месяц.";if(active)hit.Add((area,()=>s.Bid=p.Cents));
        }
        R(midX,zero,midW,1,mark);
        foreach(int c in new[]{5,100,200,300}){string v=c+" ¢";Put(sans,v,Math.Clamp(midX+(c/5-.5f)*step-Len(sans,v,14)/2,midX,midX+midW-Len(sans,v,14)),top+h+24,14,dim);}
        Strip(("Ваша цена",now.Cents+" ¢ за час",null),("Сдадите",Num(now.Hours)+" ч",null),("Останется",DeltaCash(now.Net),Tone(now.Net)),("Лучшая цена",best.Hours==0?"спроса нет":best.Cents+" ¢ за час",null));
    }
    // The hall from above: racks stand where servers are or could be.
    void Plant(Site s){
        float left=midX+midW/2f;Vector2 Iso(float i,float j,float h=0)=>new(left+(i-j)*62,Top+190+(i+j)*30-h);
        DrawColoredPolygon([Iso(-.3f,-.3f),Iso(5.3f,-.3f),Iso(5.3f,5.3f),Iso(-.3f,5.3f)],floor);
        for(int i=0;i<5;i++)for(int j=0;j<5;j++){
            var a=Iso(i,j);var b=Iso(i+1,j);var c=Iso(i+1,j+1);var d=Iso(i,j+1);
            DrawColoredPolygon([a,b,c,d],(i+j)%2==0?tileA:tileB);
            if(i!=1&&i!=3)continue;
            a=Iso(i+.1f,j+.12f);b=Iso(i+.9f,j+.12f);c=Iso(i+.9f,j+.88f);d=Iso(i+.1f,j+.88f);
            int n=(i-1)/2+2*(4-j),count=s.Servers.Count;if(n>=Math.Max(s.Slots(),count))continue;
            if(n>=count){DrawPolyline([a,b,c,d,a],copper,1.8f,true);var mid=(a+c)/2;DrawLine(mid-new Vector2(8,0),mid+new Vector2(8,0),copper,2,true);DrawLine(mid-new Vector2(0,8),mid+new Vector2(0,8),copper,2,true);
                var spot=new Rect2(d.X,a.Y,b.X-d.X,c.Y-a.Y);if(spot.HasPoint(pointer))hint="Свободное место для сервера.";hit.Add((spot,()=>{facilityTab=1;confirm="";}));continue;}
            bool live=s.Servers[n].Due<=w.Now,on=facilityTab==1&&unitIndex==n;int pos=n,h=92;var u=new Vector2(0,h);
            DrawColoredPolygon([d,c,c-u,d-u],new Color("3a2d27"));DrawColoredPolygon([b,c,c-u,b-u],new Color("2a201c"));DrawColoredPolygon([a-u,b-u,c-u,d-u],on?copper:live?new Color("8a7566"):new Color("b7a594"));
            for(int k=9;k<h-6;k+=10){var side=c-d;DrawLine(d+side*.1f-new Vector2(0,k),d+side*.72f-new Vector2(0,k),live?glow:new Color("7a675a"),2.4f,true);DrawCircle(d+side*.86f-new Vector2(0,k),2,live&&Math.Sin(t*4+k)>.1?mint:live?new Color("5d8a6b"):new Color("7a675a"),true,-1,true);}
            if(on)DrawPolyline([a-u,b-u,c-u,d-u,a-u],panel,1.6f,true);
            var area=new Rect2(d.X,a.Y-h,b.X-d.X,c.Y-a.Y+h);if(area.HasPoint(pointer))hint=$"Стойка {n+1}. {Hardware.Catalog[s.Servers[n].Model].Name}.";hit.Add((area,()=>{unitIndex=pos;facilityTab=1;confirm="";}));
        }
        var bill=s.Bill??s.Last;Strip(("Серверы",$"{s.Servers.Count} из {s.Slots()}",null),("Питание",$"{One(Math.Max(s.Reserved(),s.Planned()))} из {s.Limit()} кВт",null),("Сдано часов",Num(bill?.Rented??0),null),("Ваши модели",Num(bill?.Own??0)+" ч",null));
    }
}
