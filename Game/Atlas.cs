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
    static Vector2 ScreenPoint(float x,float y)=>new(52+x/2,261+y/2);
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
            shapes.Add(new StateShape{Pin=pin,Label=call<0?pin:new Vector2(753,303+call*32),
                Fill=ImageTexture.CreateFromImage(Image.CreateFromData(width,height,false,Image.Format.Rgba8,img)),
                Origin=ScreenPoint(left,top),Lines=paths.Select(p=>p.Append(p[0]).Select(v=>ScreenPoint(v.X,v.Y)).ToArray()).ToArray()});
        }
    }
    int MapIndex(Vector2 point){
        for(int i=0;i<shapes.Count;i++)if(new Rect2(shapes[i].Label-new Vector2(13,10),new(26,20)).HasPoint(point))return i;
        int x=(int)((point.X-52)*2),y=(int)((point.Y-261)*2);
        return x<0||x>=MapW||y<0||y>=MapH?-1:stateAt[y*MapW+x]-1;
    }
    void SelectState(int i){region=i;confirm="";unitIndex=facilityTab=0;managing=false;}
    bool locations;
    int locationPage;
    void Locations(){
        Panel(32,207,1216,490);
        T("Где открыть первый зал",54,249,24,ink);
        Button("‹  Карта США",1011,220,210,39,()=>locations=false);
        Fit("Рейтинг по доходу от аренды за оставшиеся месяцы после стройки и покупки DGX Station. Спрос и цены конкурентов фиксированы.",55,285,1160,16,dim);
        var options=World.Zones.Select((z,i)=>(z,i)).Where(x=>!w.Me.Sites.Any(s=>s.Region==x.i))
            .Select(x=>(x.z,x.i,plan:w.FirstHall(x.i,0),cost:x.z.BuildCost+Hardware.Price(0,w.Now)))
            .OrderByDescending(x=>x.plan.Net*Math.Max(0,w.Months-w.Period-x.z.Months-1)-x.cost).ToArray();
        locationPage=Math.Clamp(locationPage,0,Math.Max(0,(options.Length-1)/6));
        string[] labels={"Штат","Зал + сервер","Стройка","Ставка","Загрузка","В месяц","Возврат затрат"};
        int[] columns={56,294,463,582,694,833,973};
        for(int i=0;i<labels.Length;i++)T(labels[i],columns[i],328,15,dim);
        int y=343;
        foreach(var x in options.Skip(locationPage*6).Take(6)){
            var p=x.plan;
            Box(49,y,1182,44,coal,edge);
            Fit(x.z.Name,56,y+28,230,17,ink);Fit(Cash(x.cost),294,y+28,160,17,x.cost>w.Me.Cash?gold:ink);
            T(x.z.Months+" мес.",463,y+28,16,ink);T(p.Cents+" ¢/ч",582,y+28,16,dim);
            Meter(694,y+20,113,p.Hours,Site.Hours(0),cyan);
            Fit(DeltaCash(p.Net),833,y+28,126,17,p.Net<=0?gold:cyan);
            T(p.Net<=0?"Нет":Math.Ceiling(x.cost/(double)p.Net)+" мес.",973,y+28,16,dim);
            Button("На карте ›",1105,y+4,118,36,()=>{SelectState(x.i);layer=0;locations=false;});y+=48;
        }
        Button("‹",52,641,58,37,()=>locationPage--,false,locationPage>0);
        T($"{locationPage+1} / {Math.Max(1,(options.Length+5)/6)}",135,665,16,ink);
        Button("›",212,641,58,37,()=>locationPage++,false,(locationPage+1)*6<options.Length);
        Fit("Вычтены электричество и содержание. Общие расходы компании и проценты по кредитам оплачиваются отдельно.",308,666,906,15,dim);
    }
    void Atlas(){
        if(locations){Locations();return;}
        PrepareMap();
        var a=w.Me;var z=World.Zones[region];var site=a.Sites.Find(s=>s.Region==region);
        if(managing&&site?.Ready()==true){Facility(site);return;}
        managing=false;
        Panel(32,207,763,490);Panel(809,207,439,490,true);
        string[] labels={"Мои ЦОД","Соперники","Спрос на GPU","Цена энергии"};
        for(int i=0;i<4;i++){int j=i;Button(labels[i],48+151*i,219,145,35,()=>{layer=j;confirm="";},layer==j);}
        var owners=w.Firms.Skip(1).Where(v=>!v.Closed).ToList();
        company=Math.Min(company,owners.Count);
        var rivals=owners.Where((v,i)=>company==0||company==i+1).ToArray();
        Button("К моим • "+a.Sites.Count,656,219,122,35,()=>{
            int next=a.Sites.FindIndex(v=>v.Region==region)+1;SelectState(a.Sites[next%a.Sites.Count].Region);layer=0;
        },false,a.Sites.Count>0);
        int hover=MapIndex(pointer);
        for(int i=0;i<shapes.Count;i++){
            var sh=shapes[i];var state=World.Zones[i];
            var mine=a.Sites.Find(s=>s.Region==i);
            int count=rivals.Count(v=>v.Sites.Any(s=>s.Region==i));
            var color=layer switch{
                1=>count==0?new Color("20374c"):new Color("a06030"),
                2=>new Color("20374c").Lerp(new Color("158478"),Math.Clamp((w.Demand(i)-w.Booked(i))/10000f,0,1)),
                3=>new Color("166b69").Lerp(new Color("954833"),Math.Clamp((float)(state.Rate(w.Period)-5)/10,0,1)),
                _=>mine==null?new Color("213a53"):mine.Ready()?new Color("137163"):new Color("8c582a")};
            DrawTextureRect(sh.Fill,new(sh.Origin,sh.Fill.GetSize()/2),false,i==region?new Color("3966ae"):hover==i?color.Lightened(.19f):color);
        }
        foreach(var sh in shapes)foreach(var line in sh.Lines)DrawPolyline(line,new Color("0d192a"),1.15f,true);
        foreach(var line in shapes[region].Lines)DrawPolyline(line,new Color("95caff"),1.8f,true);
        for(int i=0;i<shapes.Count;i++){
            var sh=shapes[i];var q=sh.Label;int j=i;
            bool marked=layer==1?rivals.Any(v=>v.Sites.Any(s=>s.Region==i)):a.Sites.Any(s=>s.Region==i);
            if(q!=sh.Pin){
                DrawLine(sh.Pin,q,new Color("718299"),1,true);DrawCircle(sh.Pin,2,ink);
                Box(q.X-19,q.Y-12,38,24,i==region?new Color("3966ae"):coal,edge,5);
            }
            string code=World.Zones[i].Code;
            T(code,(int)(q.X-f.GetStringSize(code,HorizontalAlignment.Left,-1,13).X/2),(int)q.Y+5,13,hover==j?gold:ink);
            if(marked){DrawCircle(q+new Vector2(12,-8),6,navy);DrawCircle(q+new Vector2(12,-8),4,layer==1?gold:cyan);}
        }
        if(hover>=0){
            var v=World.Zones[hover];hint=$"{v.Name}   •   {v.Rate(w.Period):F2} ¢/кВт·ч   •   Не занято {w.Demand(hover)-w.Booked(hover)} ч";
        }
        hit.Add((new(45,257,735,390),()=>{int i=MapIndex(pointer);if(i>=0)SelectState(i);}));
        Button("Сравнить штаты",607,649,171,38,()=>locations=true);
        Fit(layer switch{1=>"Оранжевая точка — есть площадка выбранного соперника. Выберите штат для сравнения.",
            2=>"Чем ярче зелёный, тем больше часов клиенты готовы арендовать сверх текущих продаж.",
            3=>"Зелёный — дешёвая энергия. Красный — дорогая. Тариф меняется каждый год.",
            _=>"Бирюзовая точка — ваш ЦОД. Контур — выбранный штат."},50,677,537,15,dim);
        Fit(z.Name,830,247,302,23,ink);
        Button("‹",1140,219,39,36,()=>SelectState((region+50)%51));
        Button("›",1187,219,39,36,()=>SelectState((region+1)%51));
        int available=w.Demand(region)-w.Booked(region);
        Fit($"Энергия {z.Rate(w.Period):F2} ¢/кВт·ч     •     PUE {z.Pue:F2}",831,280,390,16,dim);
        Fit($"Не продано   {available:N0} из {w.Demand(region):N0} ч",831,315,390,18,cyan);
        Meter(831,326,391,available,w.Demand(region),cyan);
        if(layer==1){
            Button("‹",830,354,44,37,()=>company=(company+owners.Count)%(owners.Count+1));
            Fit(company==0?"Все компании":rivals[0].Name,901,380,260,18,gold);
            Button("›",1181,354,44,37,()=>company=(company+1)%(owners.Count+1));
            int y=426;
            foreach(var rival in rivals){
                var s=rival.Sites.Find(x=>x.Region==region);if(s==null)continue;
                Fit(rival.Name+"  •  "+(s.Ready()?$"{s.Limit()} кВт  •  узлов {s.Servers.Count}  •  {s.PublicBid} ¢/ч":s.Paused?"стройка на паузе":"строится"),831,y,392,16,ink);y+=32;
            }
            if(y==426)Fit("Здесь нет площадок выбранных компаний.",831,436,391,16,dim);
            Button(site==null?"Рассчитать свой проект":"Показать мой ЦОД",831,631,392,43,()=>layer=0,true);return;
        }
        if(site==null){
            int draw=z.BuildCost/(z.Months+1),server=Hardware.Price(0,w.Now);
            T("Первый зал  •  2 места, 16 кВт",831,373,20,ink);
            T("Стоимость работ   "+Cash(z.BuildCost),831,407,17,ink);
            Fit($"Сейчас {Cash(draw)}, затем {z.Months} платежей по {Cash(draw)}.",831,435,391,16,dim);
            Fit("После монтажа купите сервер от "+Cash(server)+".",831,466,391,16,dim);
            Fit($"Содержание от {Cash(650+z.BuildCost/600)} в месяц плюс энергия.",831,493,391,16,dim);
            int left=a.Cash-z.BuildCost-server;
            Fit("После стройки и сервера   "+Cash(left),831,536,391,17,left<a.Commitments()*3?gold:cyan);
            var forecast=w.FirstHall(region,0);
            int net=forecast.Net;
            int payback=net<=0?int.MaxValue:(int)Math.Ceiling((z.BuildCost+server)/(double)net);
            Fit(left<a.Commitments()*3?"На три месяца текущих расходов не хватит.":net<=0?"Аренда не покроет расходов.":$"При {forecast.Cents} ¢/ч · {Cash(net)}/мес. · окупится за {payback} мес.",831,564,391,15,payback>=w.Months-z.Months-w.Period?gold:dim);
            Tip(828,510,400,58,"Оценка для DGX Station по текущему спросу без роста и новых конкурентов. Офис и долг отдельно.");
            bool late=w.Period+z.Months+1>=w.Months;
            Commit("site",late?"Не успеете до финала":a.Cash<draw?"Не хватает денег на аванс":"Внести аванс "+Cash(draw),831,588,391,()=>w.Construct(a,region),!late&&a.Cash>=draw);
            Button("Сравнить кредит и инвестиции",831,641,391,36,()=>{section=0;confirm="";});return;
        }
        if(!site.Ready()){
            T(site.Paused?"Строительство на паузе":"Строительство зала",831,382,20,gold);
            Meter(831,407,391,site.Paid,z.Months+1,gold);
            T("Оплачено   "+Cash(site.Invested)+" / "+Cash(z.BuildCost),831,453,16,ink);
            Fit($"Осталось {z.Months+1-site.Paid} платежей по {Cash(site.Draw())}",831,487,390,16,dim);
            Fit("При нехватке средств монтаж встанет на паузу.",831,519,391,15,dim);
            Button(site.Paused?"Продолжить строительство":"Приостановить платежи",831,541,391,42,()=>site.Paused=!site.Paused,true,!site.Closing&&!w.Over);
            Commit("cancel","Отменить без возврата",831,609,391,()=>w.ExitSite(a,site),!site.Closing);
            if(site.Closing)T("Участок освободится 1-го числа.",831,676,15,gold);return;
        }
        var bill=site.Bill??site.Last;
        T($"Ваш ЦОД   •   {site.Limit()} кВт",831,382,21,ink);
        T($"Залы  {site.Halls}   •   Серверы и заказы  {site.Servers.Count}",831,418,16,dim);
        T($"В аренде {bill?.Rented??0} ч   •   Ставка {site.PublicBid} ¢/ч",831,457,16,cyan);
        T("Выручка   "+Cash(bill?.Sales??0),831,495,17,ink);
        int profit=(bill?.Sales??0)-(bill?.Cost??0);
        Fit(DeltaCash(profit)+" / мес.",1040,495,186,17,profit<0?gold:cyan);
        Meter(831,539,391,(bill?.Rented??0)+(bill?.Own??0),bill?.Capacity??0,cyan);
        T("Расходы   "+Cash(bill?.Cost??0),831,527,17,gold);
        Fit(site.Servers.Count==0?"Закажите сервер, иначе площадка убыточна.":"Собственные продукты получают часы первыми.",831,575,395,16,dim);
        Button("Управлять площадкой",831,610,391,53,()=>{managing=true;confirm="";},true);
    }
    void RateChart(Site s,bool active){
        var curve=w.RentCurve(s);var best=curve.MaxBy(p=>p.Net);
        var price=curve[Math.Clamp(s.Bid/5-1,0,curve.Length-1)];
        int hi=Math.Max(0,best.Net),lo=Math.Min(0,curve.Min(p=>p.Net));
        float Y(int n)=>538+69f*(hi-n)/Math.Max(1,hi-lo);
        Fit($"По текущему спросу   •   в аренде {price.Hours:N0} ч   •   после затрат {Cash(price.Net)}",669,524,550,16,price.Net<0?gold:ink);
        R(671,Y(0),540,1,dim);
        for(int i=0;i<curve.Length;i++){
            var p=curve[i];int x=671+i*9;
            float top=Math.Min(Y(0),Y(p.Net)),height=Math.Abs(Y(0)-Y(p.Net));
            R(x,top,7,Math.Max(1,height),p==price?ink:p.Net>=0?cyan:gold);
            if(p==price)R(x,534,7,3,ink);
            Tip(x,532,9,80,$"{p.Cents} ¢/ч   •   {p.Hours:N0} ч   •   после затрат {Cash(p.Net)}. Нажмите для выбора.");
            if(active)hit.Add((new Rect2(x,532,9,80),()=>s.Bid=p.Cents));
        }
        T("5 ¢",670,628,13,dim);T("300 ¢/ч",1160,628,13,dim);
        Fit("Прогноз при ставках соперников этого месяца",669,662,329,15,dim);
        Button(best.Hours==0?"Нет спроса":$"Выбрать {best.Cents} ¢/ч",1005,637,213,38,()=>s.Bid=best.Cents,false,active&&best.Hours>0);
    }
    void Facility(Site s){
        var a=w.Me;var b=s.Bill??s.Last;var z=s.Zone();int cap=b?.Capacity??0,own=b?.Own??0,rent=b?.Rented??0;
        bool active=!w.Over&&!s.Closing&&w.Period<w.Months-1;
        Panel(32,207,596,490);Panel(644,207,604,490,true);
        Button("‹  Карта США",53,223,148,37,()=>SelectState(region));
        Fit(z.Name+"   /   Залов "+s.Halls+"   •   "+s.Limit()+" кВт",220,248,386,19,ink);
        Fit($"Серверы и заказы   {s.Servers.Count} из {Math.Max(s.Slots(),s.Servers.Count)}    •    "+(s.Servers.Count>0?"Нажмите на стойку, чтобы выбрать сервер":"Закажите сервер во вкладке справа"),55,288,547,16,dim);
        Plant(s);
        Fit($"Питание с учётом заказов   {Math.Max(s.Reserved(),s.Planned()):F1} из {s.Limit()} кВт",56,583,532,16,ink);
        Meter(56,596,546,Math.Max(s.Reserved(),s.Planned()),s.Limit(),gold);
        Fit($"Свои задачи   {own} ч     •     Аренда   {rent} ч     •     Простой   {cap-own-rent} ч",56,634,540,16,ink);
        Meter(56,650,546,rent+own,cap,cyan);R(56,650,546f*own/Math.Max(1,cap),6,gold);
        string[] labels={"Аренда","Серверы","Расширение"};
        for(int i=0;i<3;i++){int j=i;Button(labels[i],667+i*187,222,180,40,()=>{facilityTab=j;confirm="";},facilityTab==i);}
        if(s.Closing){T("ЦОД закроется после расчёта за месяц.",669,332,20,gold);return;}
        if(facilityTab==0){
            T("Аренда в этом месяце",669,306,21,ink);
            T("Выручка   "+Cash(b?.Sales??0),669,347,17,cyan);T("Затраты   "+Cash(b?.Cost??0),950,347,17,gold);
            Fit($"Энергия {b?.Kwh??0:N0} кВт·ч   •   Сэкономлено на облаке ≈ {Cash((int)(own*3.06))}",669,380,550,16,dim);
            T("Ставка со следующего месяца",669,441,17,ink);
            Button("−",991,412,47,40,()=>s.Bid-=5,false,active&&s.Bid>5);
            T(s.Bid+" ¢/ч",1052,439,17,s.Bid>w.MaxBid()?gold:cyan);
            Button("+",1172,412,47,40,()=>s.Bid+=5,false,active&&s.Bid<300);
            int rival=w.Firms.Where(v=>v!=a&&!v.Closed).SelectMany(v=>v.Sites).Where(v=>v.Region==region&&v.Bill?.Capacity>0).Select(v=>v.PublicBid).DefaultIfEmpty(0).Min();
            Fit($"Предел спроса {w.MaxBid()} ¢/ч    •    "+(rival>0?$"Конкурент от {rival} ¢/ч":"Соперников нет"),669,490,548,16,dim);
            if(s.Servers.Count==0)Button("Заказать первый сервер",669,611,546,50,()=>facilityTab=1,true);
            else RateChart(s,active);
        }else if(facilityTab==1){
            var hw=Hardware.Catalog[sku];int cost=Hardware.Price(sku,w.Now),due=w.Now+Hardware.Lead(sku,w.Now)*Day;
            Button("‹",669,281,47,38,()=>{sku=(sku+4)%5;confirm="";});Button("›",1170,281,47,38,()=>{sku=(sku+1)%5;confirm="";});
            Fit(hw.Name+"   •   "+Cash(cost),742,308,418,21,ink);
            Fit($"{hw.Label}   •   {hw.KW:F1} кВт   •   {Site.Hours(sku)} ч/мес.   •   Поставка {Date(due)}",669,348,547,16,dim);
            string block=hw.Release>w.Now?"Продажи с "+Date(hw.Release):a.Cash<cost?"Не хватает денег":due>Month(w.Months-1)?"Не успеет до финала":"";
            bool fits=s.Servers.Count<s.Slots()&&Math.Max(s.Reserved(),s.Planned())+hw.KW<=s.Limit();
            Commit("order",block!=""?block:!fits?"Нужен новый зал или замена":"Купить "+hw.Name+" • "+Cash(cost),669,365,548,()=>w.Equip(a,s,sku),active&&fits&&block=="");
            R(669,429,550,1,edge);
            if(s.Servers.Count==0){T("На площадке пока нет серверов.",669,493,18,dim);return;}
            unitIndex=Math.Clamp(unitIndex,0,s.Servers.Count-1);var d=s.Servers[unitIndex];var old=Hardware.Catalog[d.Model];
            Button("‹",669,448,47,38,()=>{unitIndex=(unitIndex+s.Servers.Count-1)%s.Servers.Count;confirm="";});
            Button("›",1170,448,47,38,()=>{unitIndex=(unitIndex+1)%s.Servers.Count;confirm="";});
            Fit($"Ваш сервер {unitIndex+1} из {s.Servers.Count}   •   {old.Name}",743,475,415,19,ink);
            Fit(d.Due>w.Now?"В пути до "+Date(d.Due):$"{old.KW:F1} кВт   •   Продажа 1-го числа за {Cash(s.Value(d,Month(w.Period+1)))}",669,518,546,16,dim);
            if(s.Retiring>=0){
                Fit($"Сервер №{s.Retiring+1}   •   "+(s.Replacement==null?"продажа 1-го числа":"замена после поставки "+Date(s.Replacement.Due)),669,580,545,17,gold);return;
            }
            bool room=s.Reserved()-old.KW+hw.KW<=s.Limit();
            Commit("sell","Продать",669,543,156,()=>w.Refit(a,s,unitIndex,-1),active&&d.Due<=w.Now);
            Commit("swap",sku==d.Model?"Выберите другую модель выше":!room?"Не хватает мощности":"Заменить на "+hw.Name,837,543,380,()=>w.Refit(a,s,unitIndex,sku),active&&d.Due<=w.Now&&sku!=d.Model&&room&&block=="");
            Fit("Новый сервер оплачивается сразу. Старый продолжает работать",669,624,550,16,dim);
            Fit("до начала месяца после поставки. Тогда же вы получите деньги за него.",669,652,550,16,dim);
        }else{
            T("Новый зал   •   ещё 2 места и 16 кВт",669,305,21,ink);
            Fit(s.Stages==0?$"Три платежа по {Cash(s.Extension())}. Старые залы продолжат работу.":$"Осталось платежей   {s.Stages} по {Cash(s.Extension())}",669,341,553,16,dim);
            if(s.Stages>0)Button(s.Paused?"Возобновить работы":"Поставить расширение на паузу",669,360,550,43,()=>s.Paused=!s.Paused,true,active);
            else Commit("expand",s.Halls==4?"Все 4 зала построены":w.Period+4>=w.Months?"Не успеете до финала":"Добавить зал за "+Cash(s.Extension()*3),669,360,548,()=>w.Expand(a,s),active&&s.Halls<4&&w.Period+4<w.Months&&a.Cash>=s.Extension());
            T($"Охлаждение   •   PUE {s.Pue():F2}",669,448,20,ink);
            Fit(s.Cooling?"Экономичная система уже работает.":$"При текущей нагрузке экономия ≈ {Cash((int)((b?.Kwh??0)/s.Pue()*.16*z.Rate(w.Period)/100))} за месяц.",669,479,550,16,dim);
            Commit("cool",s.Cooling?"Установлено":s.Stages>0?"Сначала завершите стройку":"Улучшить охлаждение за "+Cash(4500*s.Halls),669,493,548,()=>w.Cool(a,s),active&&!s.Cooling&&s.Stages==0&&a.Cash>=4500*s.Halls);
            Fit("При закрытии вернётся только цена подержанных серверов.",669,591,548,16,gold);
            bool busy=s.Retiring>=0||s.Servers.Any(d=>d.Due>w.Now);
            Commit("exit",busy?"Дождитесь поставки или продажи":"Закрыть ЦОД • возврат "+Cash(s.Salvage(Month(w.Period+1))),669,611,548,()=>w.ExitSite(a,s),active&&!busy);
        }
    }
}
