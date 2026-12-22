using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class Main {
    static readonly Color ink=new("edf5ff"),dim=new("a3b8cf"),cyan=new("59e2bc"),gold=new("ffbc6b"),navy=new("0c1018"),panel=new("171e2b"),edge=new("303c51"),
        coal=new("121824"),cream=new("edf5ff"),peach=new("ffbc6b"),mint=new("59e2bc");
    readonly Dictionary<(Color,Color,int),StyleBoxFlat> styles=new();
    void Box(float x,float y,float width,float height,Color fill,Color border,int radius=9){
        var key=(fill,border,radius);
        if(!styles.TryGetValue(key,out var style)){
            style=new(){BgColor=fill,BorderColor=border,AntiAliasing=true};
            style.SetCornerRadiusAll(radius);style.SetBorderWidthAll(border==fill?0:1);styles[key]=style;
        }
        DrawStyleBox(style,new Rect2(x,y,width,height));
    }
    void Panel(int x,int y,int width,int height,bool dark=false){
        Box(x,y+3,width,height,new("070c14"),new("070c14"),10);
        Box(x,y,width,height,dark?coal:panel,dark?coal:edge,10);
    }
    void R(float x,float y,float width,float height,Color c){
        if(c==panel&&height>70){Panel((int)x,(int)y,(int)width,(int)height);return;}
        DrawRect(new Rect2(x,y,width,height),c);
    }
    bool overlay;
    bool Dark(int x,int y)=>!overlay&&y>=151&&y<=697&&
        ((page==0||page==4)&&x>=535||page==5&&!history&&!help&&x>=754||page==6&&x>=887||page==7&&x>=851||(page==8||page==10)&&x>=822);
    void T(string text,int x,int y,int size,Color color){
        if(Dark(x,y))color=color==ink?cream:color==dim?new("a8bcd1"):color==cyan?mint:color==gold?peach:color;
        DrawString(f,new(x,y),text,HorizontalAlignment.Left,-1,size,color);
    }
    void Button(string s,int x,int y,int w,int h,Action a,bool on=false,bool enabled=true){
        Rect2 box=new(x,y,w,h);
        bool hover=enabled&&box.HasPoint(pointer);
        Color fill=!enabled?navy:on?cyan:hover?new("334766"):new("222e42");
        Box(x,y,w,h,fill,hover?gold:on?fill:edge,7);
        Hint(box,s);
        int size=h>=45?17:15;
        float width=f.GetStringSize(s,HorizontalAlignment.Left,-1,size).X;
        while(size>11&&width>w-12)width=f.GetStringSize(s,HorizontalAlignment.Left,-1,--size).X;
        Color text=!enabled?new("778aa2"):on?navy:ink;
        DrawString(f,new(x+(w-width)/2,y+h/2+size*.36f),s,HorizontalAlignment.Left,-1,size,text);
        if(enabled)hit.Add((box,a));
    }
    void Go(int tab){
        if(tab==7)feed=0;
        if(tab==5&&page!=5)step=Selected!=null?4:0;
        page=tab;scroll=0;expert=library=help=history=false;confirm="";picker=null;moving=wire=-1;
        if(page==11)SyncApp();
        if(page==9)archiveIndex=0;
        if(page==10){yearView=Math.Min(w.LastYear,Origin.AddMinutes(w.Now).Year);techNode=H.Routes(w.Now).First();if(w.Me.Build!=null)tech=w.Me.Build.Id;}
        if(page==8){scienceTab=w.Me.Active()!=null?2:0;personIndex=reportIndex=0;plus=0;}
        if(page==4)Choose(segment,channel);
        if(page==6)selectedServer=H.Bays[bay]?.Model??H.Orders.Find(d=>d.Slot==bay)?.Model??selectedServer;
        if(page==0){
            slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),Open));
            if(H.Get(node,w.Now).Block!="")node=H.Routes(w.Now).First();
        }
    }
    Fleet H=>w.Me.Hardware;
    bool Open(Request o)=>o.Due>w.Now&&!w.Me.Jobs.Any(j=>j.Plan.RequestId==o.Id);
    void Brief(){
        Panel(32,151,482,546);
        string title=page switch{0=>"Условия сделки",1=>"Сводка по компании",2=>"Итоги вашей работы",_=>"Положение студии"};
        T(title,57,202,26,ink);
        if(page==0&&w.Market.Any()){
            var o=w.Market.ElementAt(Math.Min(slot,w.Market.Count()-1));
            if(o.Due<=w.Now){
                var r=w.Results.First(x=>x.Id==o.Id);
                var own=r.Bids.FirstOrDefault(b=>b.Name==w.Me.Name);
                T(o.Name+"   /   "+Date(o.Due),57,265,20,ink);
                Fit("Победитель · "+r.Winner,57,316,421,21,cyan);
                T(own==null?"Вы не подавали заявку.":"Цена с потерями клиента   "+Cash(own.Total),57,370,17,ink);
                Fit(r.Winner==w.Me.Name?"Срок выплаты   "+Date(o.Pay):own?.Status=="допуск"?"Клиент нашёл более выгодное предложение.":own==null?"Откройте другие доступные тендеры.":"Причина отказа · "+own.Status,57,422,426,17,gold);
                Button("Все итоги торгов",57,625,430,48,()=>Go(2));return;
            }
            var job=w.Me.Jobs.Find(j=>j.Plan.RequestId==o.Id);
            var q=job?.Quote??w.Price(w.Me,new(o.Id,spec,node,price));
            int bid=job?.Plan.Price??price;
            int loss=(int)Math.Round((100-q.Forecast)*o.ErrorCost);
            void Row(int y,string name,string value,Color color){T(name,57,y,16,dim);Fit(value,315,y,173,19,color);}
            Row(251,"Цена заявки",Cash(bid),ink);Row(290,"Потери из-за ошибок",Cash(loss),gold);
            R(57,313,430,1,edge);Row(353,"Итого для клиента",Cash(loss+bid),loss+bid>o.Limit?gold:cyan);
            R(57,376,430,9,edge);R(57,376,430*Math.Clamp((loss+bid)/(float)o.Limit,0,1),9,loss+bid>o.Limit?gold:cyan);
            T("Бюджет клиента   "+Cash(o.Limit),57,417,16,dim);
            if(o.Limit<Order(o.Id,w.Seed).Limit){
                Fit("Бюджет снижен по итогам похожих торгов",57,443,431,15,gold);
                Tip(54,395,438,53,"Заказчик учёл стоимость ошибок и цены прошлых победителей. Лимит зафиксирован.");
            }
            Row(472,"Ваши затраты",Cash(q.Cost),ink);
            Row(511,"Прибыль от заказа",Cash(bid-q.Cost),bid>q.Cost?cyan:gold);
            T(job==null?"Затраты спишутся сразу. В случае проигрыша":"Обучение оплачено. Даже если вы проиграете,",57,565,16,dim);
            T("модель останется в вашей библиотеке.",57,591,16,dim);
            if(job==null&&o.Due>w.Now)
                Button("Сравнить свои серверы и облако",57,625,430,48,()=>Pick(spec,q.Reuse?.15:spec.Public?.6:spec.Tokens,node,i=>node=i));
            else Button("Вернуться в студию",57,625,430,48,()=>Go(7));return;
        }
        string[] labels={"Деньги на счёте","Продажи с начала игры","Аренда для обучения","Энергия на обучение","Победы в торгах"};
        string[] vals={Cash(w.Me.Cash),Cash(w.Me.Revenue),Cash(H.CloudSpend),$"{H.Kwh:N0} кВт·ч",w.Me.Wins+" / 18"};
        for(int i=0;i<5;i++){int y=262+i*64;R(57,y+20,430,1,edge);T(labels[i],57,y,16,dim);Fit(vals[i],305,y,180,19,ink);}
        Fit("Офис и команда   −"+Cash(12000+w.Me.Payroll())+" в месяц",57,591,426,17,gold);
        if(page==1){
            Button("Кредиты и инвестиции",57,625,430,48,()=>OpenBusiness(0));
        }else if(page==3){
            Button("Журнал решений",57,625,233,48,()=>Go(9),true);
            Button("Сравнить доходы",298,625,189,48,()=>OpenBusiness(4));
        }
        else Button("Вернуться в студию",57,625,430,48,()=>Go(7));
    }
}
