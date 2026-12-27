using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// The exchange of computing power: one price for the whole world, contracts for a term and money for servers that stand idle.
public partial class Main {
    int dealSide,dealTerm,priceSpan; // buy or sell, the length of the contract, how much of the past the chart shows
    static readonly string[] Terms={"Помесячно","На полгода","На год","На два года"};
    static readonly (string Name,int Months)[] PriceSpans=[("Два года",24),("Пять лет",60),("С начала",999)];
    double[] Expected()=>Memo("quotes",$"{g.Seed}|{g.Month}|{Us.Rented:F2}|{Us.Boost:F2}|{Us.Leases.Count}|{Us.Policy.Sell}",()=>g.Quotes(24));
    // Sliders of amounts run on a stretched scale: small studios need parts of a petaflop, large ones thousands.
    static double Scale(int at,double limit)=>at==0?0:Math.Round(limit*Math.Pow(at/100d,3),limit<1000?1:0);
    static int Unscale(double value,double limit)=>(int)Math.Round(Math.Pow(Math.Clamp(value/Math.Max(1e-9,limit),0,1),1/3d)*100);

    void StudioBourse(){
        var b=g.Bourse;double price=g.RentPrice(),fair=g.Fair();var next=Expected();
        List("Ваши договоры");var deals=Us.Leases.OrderBy(l=>l.Until).ToArray();int from=Turn(deals.Length,5,ListX+16,Top+High-226);
        if(deals.Length==0)Para("Договоров пока нет. Договор держит сегодняшнюю цену, даже если рынок потом подорожает. Платить по нему нужно весь срок.",ListX+18,listY+20,ListW-36,15,dim);
        foreach(var l in deals.Skip(from).Take(5)){
            double saves=g.Saves(l);int top=listY;Item((l.Out?"Сдано ":"Взято ")+Petas(l.PF),(saves>0?"+":"")+Usd(saves),$"до {When(l.Until)}, {Usd(l.Monthly)} в месяц",false,()=>{},saves>=0?cyan:gold,true,$"Договор до {When(l.Until)}, {Petas(l.PF)}");
            Tip(ListX+14,top,ListW-28,62,saves>=0?$"Сейчас этот договор выгоднее рынка на {Usd(saves)} в месяц.":$"Рынок теперь выгоднее этого договора на {Usd(-saves)} в месяц. Подождите до конца срока.");
        }
        double paid=Us.Leases.Where(l=>!l.Out).Sum(l=>l.Monthly)+(Us.Rented+Us.Boost)*price,got=g.Aside(Us);
        listY=Top+High-182;Facts("Сейчас",("Взято для ответов",Petas(Us.Rented)),("Взято для обучения",Petas(Us.Boost)),("Платите в месяц",Usd(paid)),("Получаете за своё",Usd(got)));

        Mid("Биржа мощности","Облака, студии и остальной мир торгуют одной мощностью. Не хватает её на всех, и цена растёт. Облака достроили серверы, и цена падает.");
        int right=midX+midW;for(int i=PriceSpans.Length-1;i>=0;i--){int k=i,w=(int)Len(sans,PriceSpans[i].Name,14)+24;right-=w;Button(PriceSpans[i].Name,right,Top+113,w,30,()=>priceSpan=k,k==priceSpan);right-=5;}
        Put(bold,"Цена одного петафлопса в месяц",midX,Top+134,16,ink);PriceChart(Top+168,Top+372,next);
        // Who has taken the power that is for sale.
        double mine=Us.Rented+Us.Boost+Us.LeasedPF(),all=Math.Max(1e-9,g.Offered()),firms=Math.Max(0,g.Taken()-mine),others=Math.Clamp(b.Past.LastOrDefault()?.Others??all*.6,0,Math.Max(0,all-mine-firms)),free=Math.Max(0,all-mine-firms-others);
        int y=Top+418;Put(bold,"Кто занимает мощность",midX,y,16,ink);string sum="на рынке "+Petas(all);Put(sans,sum,midX+midW-Len(sans,sum,14),y,14,dim);
        float at=midX;foreach(var (name,part,color) in new[]{("Вы",mine/all,copper),("Другие студии",firms/all,second),("Остальной мир",others/all,mark),("Свободно",free/all,track)}){
            float w=(float)(midW*part);if(w>=2)Box(at,y+12,Math.Max(2,w-2),26,color,color,Math.Min(5,(int)w/2));string v=Pct(part);if(w>Len(bold,v,13)+14)Put(bold,v,at+8,y+30,13,Contrast(ink,color)>=Contrast(white,color)?ink:white);if(w>=2)Tip((int)at,y+10,(int)Math.Max(4,w),30,$"{name}: {Petas(part*all)}, {Pct(part)}.");at+=w;
        }
        float lx=midX;foreach(var (name,color) in new[]{("вы",copper),("другие студии",second),("остальной мир",mark),("свободно",track)}){Box(lx,y+48,11,11,color,color,3);Put(sans,name,lx+16,y+58,13,dim);lx+=Len(sans,name,13)+36;}
        double rise=Power.Rise*g.Rush(),soon=b.Coming.Sum(h=>h.PF);Strip(("1 ПФ в месяц",Usd(price),price>fair*1.3?gold:null),("Обычная цена",Usd(fair),null),("Через год ждут",Usd(next[11]),null),("Построят за год",Petas(soon),null),("Цена серверов",rise<.005?"обычная":"+"+Pct(rise),rise>.15?gold:null));

        Live("Договор");Choice("Что вы хотите",["Взять","Сдать своё"],dealSide,i=>{dealSide=i;confirm="";},!g.Over);if(dealSide==0)TakePower(price,next);else GivePower(price,next);
    }
    // The four lengths of a contract: one petaflop a month and how it compares with what the analysts expect.
    void TermList((double Price,string Say,bool Good)[] offers){
        const int h=41;int x=LiveX+18,w=LiveW-36;Box(x,liveY,w,h*offers.Length+8,coal,edge,12);int y=liveY+4;
        for(int i=0;i<offers.Length;i++){
            int k=i;var o=offers[i];bool on=k==dealTerm;var box=new Rect2(x+4,y,w-8,h-2);bool hover=box.HasPoint(pointer);if(on||hover)Box(x+4,y,w-8,h-2,panel,on?copper:edge,9,on?2:1);
            Put(bold,Terms[i],x+14,y+17,15,on?ink:dim);string v=o.Price<=0?"—":Usd(o.Price);if(o.Price>0&&Len(bold,Terms[i],15)+Len(mono,v+" за ПФ",15)<w-36)v+=" за ПФ";Put(mono,v,x+w-14-Len(mono,v,15),y+17,15,ink);Put(sans,Cut(sans,o.Say,w-28,13),x+14,y+33,13,o.Good?mint:peach);Link(box,"Срок: "+Terms[i],()=>{dealTerm=k;confirm="";});y+=h;
        }
        liveY+=h*offers.Length+20;
    }
    static string Against(double part,string less,string more)=>Math.Abs(part)<.01?"как по прогнозу":Pct(Math.Abs(part))+(part<0?less:more);
    void TakePower(double price,double[] next){
        double vacant=g.Vacant(Us),limit=vacant+Us.Rented;bool auto=Us.Policy.On&&Us.Policy.Cloud,month=dealTerm==0;double pf=Math.Max(.1,Scale(leaseAt,vacant));
        if(month)SlideCard("Мощность",Petas(Us.Rented),0,100,1,Unscale(Us.Rented,limit),v=>Go(()=>g.Rent(Us,Scale(v,limit))),!auto&&!g.Over);else SlideCard("Мощность",Petas(pf),1,100,1,leaseAt,v=>{leaseAt=v;confirm="";},vacant>0);
        TermList([(price,"цена меняется каждый месяц",true),..Bourse.Terms.Select(n=>{double part=g.Forward(n)/next.Take(n).Average()-1;return (g.Forward(n),Against(part," дешевле прогноза"," дороже прогноза"),part<=.01);})]);
        if(month){
            Rows("",("Платить в месяц",Usd(Us.Rented*price),null));
            if(auto){Say("Автоматика каждый месяц берёт столько, сколько не хватает клиентам и обучению.");LiveLink("Правила автоматики  ›",()=>OpenHall(3,1));}
            else Say($"Аренда действует сразу. Облака дадут вам ещё {Petas(vacant)}.");
            return;
        }
        int months=Bourse.Terms[dealTerm-1];double total=pf*g.Forward(months)*months,loose=pf*next.Take(months).Sum();Rows("",("Платить в месяц",Usd(pf*g.Forward(months)),null),("За весь срок",Usd(total),null),("А помесячно",Usd(loose),loose<total?peach:mint));
        LiveButton(Firm("lease","Подписать",()=>g.Sign(Us,pf,months),vacant<=0?"предел":g.SignBlock(Us,pf,months)));if(vacant<=0)Foot("Облака не продают одной студии больше десятой части своих серверов.",false);
    }
    void GivePower(double price,double[] next){
        double most=g.Lendable(Us);bool month=dealTerm==0;double pf=Math.Max(.1,Scale(leaseAt,most)),idle=g.Aside(Us)-Us.Leases.Where(l=>l.Out).Sum(l=>l.Monthly);
        if(!month)SlideCard("Мощность",most<=0?"0 ПФ":Petas(pf),1,100,1,leaseAt,v=>{leaseAt=v;confirm="";},most>0);
        TermList([(price*World.Hourly,Us.Policy.Sell?"чужие берут то, что свободно":"сейчас выключено",Us.Policy.Sell),..Bourse.Terms.Select(n=>{double part=g.Forward(n)*World.Private/(next.Take(n).Average()*World.Hourly)-1;return (g.Forward(n)*World.Private,Against(part," меньше, чем по часам"," больше, чем по часам"),part>=-.01);})]);
        if(month){Rows("",("Получаете в месяц",Usd(idle),mint));Say(Us.Policy.Sell?"Свободные часы продаются сами. Как только мощность понадобится вам, она вернётся.":"Свободные серверы сейчас просто стоят.");LiveButton((Us.Policy.Sell?"Не продавать свободное":"Продавать свободное",()=>Rule(p=>p.Sell=!p.Sell),!g.Over));return;}
        int months=Bourse.Terms[dealTerm-1];Rows("",("Получите в месяц",Usd(most<=0?0:pf*g.Forward(months)*World.Private),mint),("За весь срок",Usd(most<=0?0:pf*g.Forward(months)*World.Private*months),mint),("Свободно сейчас",Petas(most),most<=0?peach:null));
        LiveButton(Firm("give","Сдать",()=>g.Give(Us,pf,months),g.GiveBlock(Us,pf,months)));Foot("Вернуть сданную мощность раньше срока нельзя, подумайте о следующей модели.",true);
    }

    // The price so far, what the analysts expect and the prices the studio has fixed.
    void PriceChart(int y,int bottom,double[] next){
        var past=g.Bourse.Past;int ahead=12,span=Math.Min(PriceSpans[priceSpan].Months,past.Count),first=g.Month-span,last=g.Month+ahead;const int side=66;float left=midX+side,width=midW-side-6,h=bottom-y;
        var seen=past.Skip(past.Count-span).ToArray();double top=Math.Max(1,seen.Select(q=>Math.Max(q.Price,q.Fair)).Append(g.RentPrice()).Concat(next.Take(ahead)).Max()),step=Nice(top/4);top=Math.Ceiling(top/step-1e-9)*step;
        // The page of a month is written at its end, so the last known price is the price of today.
        float X(double m)=>left+(float)(width*(m-first)/(last-first));float Y(double v)=>bottom-(float)(h*Math.Clamp(v/top,0,1));int At(int i)=>first+i+1;
        for(double v=0;v<=top+step/2;v+=step){R(left,Y(v),width,1,v==0?sand:rule);string s=v==0?"0":Usd(v);Put(sans,s,left-8-Len(sans,s,13),Y(v)+5,13,dim);}
        R(X(g.Month),y,1,h,sand);Put(sans,"сегодня",X(g.Month)+6,y+11,12,faint);
        foreach(var l in Us.Leases.Where(l=>!l.Out&&l.PF>0)){float x0=Math.Max(left,X(l.Since)),x1=Math.Min(left+width,X(l.Until)),at=Y(l.Monthly/l.PF);if(x1-x0>1)DrawLine(new(x0,at),new(x1,at),leaf,3,true);}
        if(seen.Length>1){DrawPolyline(seen.Select((q,i)=>new Vector2(X(At(i)),Y(q.Fair))).ToArray(),mark,1.8f,true);DrawPolyline(seen.Select((q,i)=>new Vector2(X(At(i)),Y(q.Price))).ToArray(),copper,3,true);}
        Vector2 was=new(X(g.Month),Y(g.RentPrice()));for(int i=0;i<ahead;i++){var now=new Vector2(X(g.Month+i+1),Y(next[i]));DrawDashedLine(was,now,copper,2.4f,6,true,true);was=now;}
        Dot(X(g.Month),Y(g.RentPrice()),5,copper);Ticks(first,last,m=>X(m),left+width,bottom+18);
        float lx=left;foreach(var (name,c,dash) in new[]{("цена",copper,false),("прогноз",copper,true),("обычная цена",mark,false)}.Concat(Us.Leases.Any(l=>!l.Out)?[("ваши договоры",leaf,false)]:[])){if(dash)DrawDashedLine(new(lx,y-13),new(lx+18,y-13),c,2.4f,6);else R(lx,y-14,18,3,c);Put(sans,name,lx+24,y-8,13,dim);lx+=Len(sans,name,13)+44;}
        if(!new Rect2(left-4,y-4,width+8,h+8).HasPoint(pointer))return;int month=Math.Clamp((int)Math.Round(first+(pointer.X-left)/width*(last-first)),first+(span>0?1:0),last);R(X(month),y,1,h,copper);
        if(month>g.Month){hint=$"{Capital(Dates.Name(month))}: аналитики ждут {Usd(next[month-g.Month-1])}.";return;}
        if(month-first-1 is >=0 and var k&&k<seen.Length){var q=seen[k];hint=$"{Capital(Dates.Name(month))}: {Usd(q.Price)}, обычная цена {Usd(q.Fair)}. На рынке {Petas(q.Supply)}, студии занимали {Petas(q.Studios)}.";}
    }
}
