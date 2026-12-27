using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// One model in figures: how good its release was, what it has cost and brought, who buys it and what would bring more.
public partial class Main {
    int modelView; // the page of a model
    bool byMonths; // the chart shows single months, not the sum
    static readonly string[] ModelViews={"Итог","Что улучшить","Покупатели","Тесты","Задачи","Способности","Устройство"};
    const int Released=3; // the first pages are about sales
    void ModelPages(Model m,List<Part> parts){
        int x=midX,y=Top+94,view=m.Out<0&&modelView<Released?Released:modelView;
        for(int i=0;i<ModelViews.Length;i++){int k=i,w=(int)Len(sans,ModelViews[i],14)+24;if(x+w>midX+midW+2){x=midX;y+=36;}Button(ModelViews[i],x,y,w,30,()=>{modelView=k;scroll=0;},k==view,i>=Released||m.Out>=0);if(i<Released&&m.Out<0)Tip(x,y,w,30,m.Mentor?"Эту модель не продают, поэтому покупателей и итога у неё нет.":"Откроется после выпуска.");x+=w+5;}
        y+=64;int bottom=Top+High-24;
        if(view==0)BookPage(m,y-10,bottom);
        else if(view==1)TipsPage(m,y-6,bottom);
        else if(view==2)BuyersPage(m,y-6,bottom);
        else if(view==3){Put(sans,"Черта отмечает лучшую модель в мире.",midX,y-8,14,dim);int many=m.Scores.Count(v=>v>0);ScoreBars(m.Scores,y+24,Math.Min(38,(bottom-y-10)/Math.Max(1,many)));}
        else if(view==4)ExamPage(m.Scores,m.Minds,y,bottom);
        else if(view==5)MindPage(m.Minds,parts,y,bottom);
        else Inside(m.Design,y+6);
    }
    string OneKey(Model m)=>$"{BooksKey()}|{Us.Models.IndexOf(m)}|{string.Join(",",m.Price)}|{m.Auto}|{m.Barred.Count}";
    Grade GradeOf(Model m)=>Memo("grade"+Us.Models.IndexOf(m),OneKey(m),()=>g.Judge(Us,m));
    List<Tip> TipsOf(Model m)=>Memo("tips"+Us.Models.IndexOf(m),OneKey(m)+$"|{Us.Learned.Count}|{Us.Side?.Name}|{Us.Project?.Name}",()=>g.Improve(Us,m));

    // The grade with its reasons, then the money.
    void BookPage(Model m,int y,int bottom){
        var grade=GradeOf(m);float cx=midX+60,cy=y+66,r=50;var tint=GradeTint(grade.Score);DrawArc(new(cx,cy),r,0,Mathf.Tau,72,track,12,true);DrawArc(new(cx,cy),r,-Mathf.Pi/2,-Mathf.Pi/2+Mathf.Tau*grade.Score/100f,72,tint==ink?copper:tint,12,true);
        string score=grade.Score.ToString();Put(bold,score,cx-Len(bold,score,34)/2,cy+(grade.Early?7:12),34,ink);Put(bold,grade.Word,cx-Len(bold,grade.Word,16)/2,cy+r+30,16,tint);if(grade.Early){Put(sans,"пока так",cx-Len(sans,"пока так",12)/2,cy+26,12,dim);Tip(midX,y,130,170,"Через три месяца после выхода оценка уточнится: прогноз сверится с тем, что вышло.");}
        int x=midX+148,w=midW-148,by=y+12;const int name=98,room=122;
        foreach(var b in grade.Bars){
            bool none=b.Name=="Ожидания"&&b.Value==0&&grade.Early;var c=none?track:b.Value>=62?leaf:b.Value>=45?mark:brick;Put(bold,b.Name,x,by+4,15,ink);Box(x+name,by-6,room,10,track,track,4);if(b.Value>0)Box(x+name,by-6,Math.Max(5,room*b.Value/100f),10,c,c,4);
            string v=none?"—":b.Value.ToString();Put(mono,v,x+name+room+34-Len(mono,v,15),by+4,15,none?dim:ink);int tx=x+name+room+48,tw=w-name-room-48;int size=Lines(b.Why,tw,13)>2?12:13;Para(b.Why,tx,by-4,tw,size,dim);by+=41;
        }
        y+=186;Put(bold,"Деньги",midX,y,17,ink);int bx=midX+(int)Len(bold,"Деньги",17)+16;
        foreach(var (text,on) in new[]{("Всего с начала",false),("По месяцам",true)}){int bw=(int)Len(sans,text,14)+24;Button(text,bx,y-21,bw,30,()=>byMonths=on,byMonths==on);bx+=bw+5;}
        if(byMonths){float lx=bx+14;foreach(var (text,c) in new[]{("ответы и поддержка",mark),("остаётся студии",leaf)}){Box(lx,y-11,11,11,c,c,3);Put(sans,text,lx+16,y,13,dim);lx+=Len(sans,text,13)+32;}}
        MoneyChart(m.Book,m.Out,y+24,bottom-24,byMonths);
    }
    // The sum since the first day starts below nothing, by the price of the creation, and crosses the line when everything has come back. Single months show what the answers eat.
    void MoneyChart(Book b,int from,int y,int bottom,bool months){
        int n=b.Income.Count;if(n==0){Para("Первые числа появятся в конце месяца.",midX,y+30,midW,16,dim);return;}
        const int side=70;float left=midX+side,width=midW-side-10,h=bottom-y;
        if(months){
            int lately=Math.Max(0,n-36),count=n-lately;double most=Math.Max(1,Enumerable.Range(lately,count).Max(i=>Math.Max(b.Income[i],b.Costs[i]))),each=Nice(most/4);most=Math.Ceiling(most/each-1e-9)*each;float step=width/Math.Max(12,count),wide=Math.Min(34,step*.72f);
            for(double v=0;v<=most+each/2;v+=each){float at=bottom-(float)(h*v/most);R(left,at,width,1,v==0?sand:rule);string s=v==0?"0":Usd(v);Put(sans,s,left-8-Len(sans,s,13),at+5,13,dim);}
            for(int k=0;k<count;k++){
                int i=lately+k;float x=left+step*k+(step-wide)/2,whole=(float)(h*b.Income[i]/most),eat=(float)(h*Math.Min(b.Costs[i],b.Income[i])/most),over_=(float)(h*Math.Max(0,b.Costs[i]-b.Income[i])/most);
                if(eat>=1)Box(x,bottom-eat,wide,eat,mark,mark,3);if(whole-eat>=1)Box(x,bottom-whole,wide,whole-eat-(eat>=1?2:0),leaf,leaf,3);if(over_>=1)Box(x,bottom-whole-over_,wide,over_-1,blush,blush,3);
                if(new Rect2(left+step*k,y-4,step,h+8).HasPoint(pointer))hint=$"{Capital(Dates.Name(from+i+1))}: доход {Usd(b.Income[i])}, ответы и поддержка {Usd(b.Costs[i])}, остаётся {Usd(b.Income[i]-b.Costs[i])}. Клиентов {Dates.Short(b.Clients[i])}.";
            }
            Ticks(from+lately+1,from+lately+count,m=>left+(m-from-lately-1)*step,left+width,bottom+19);return;
        }
        var path=new double[n+1];path[0]=-b.Made;for(int i=0;i<n;i++)path[i+1]=path[i]+b.Income[i]-b.Costs[i];int last=Math.Max(6,n);double top=Math.Max(b.Made*.25,path.Max()),low=Math.Min(0,path.Min()),gap=Nice((top-low)/4);top=Math.Ceiling(top/gap-1e-9)*gap;low=Math.Floor(low/gap+1e-9)*gap;
        float X(double i)=>left+(float)(width*i/last);float Y(double v)=>bottom-(float)(h*(v-low)/(top-low));
        for(double v=low;v<=top+gap/2;v+=gap){bool zero=Math.Abs(v)<gap/100;R(left,Y(v),width,zero?2:1,zero?sand:rule);string s=zero?"0":Usd(v);Put(sans,s,left-8-Len(sans,s,13),Y(v)+5,13,dim);}
        DrawPolyline(path.Select((v,i)=>new Vector2(X(i),Y(v))).ToArray(),copper,3.2f,true);Dot(X(n),Y(path[^1]),5,copper);Ticks(from,from+last,m=>X(m-from),left+width,bottom+19);
        void Mark_(float x,float at,string text,bool above){float len=Len(bold,text,14),tx=Math.Clamp(x-len/2,left+6,left+width-len);float ty=above?at-14:at+24;Box(tx-5,ty-15,len+10,21,new Color(panel,.9f),new Color(panel,.9f),4);Put(bold,text,tx,ty,14,ink);}
        if(b.Back>0){DrawCircle(new(X(b.Back),Y(0)),7,panel,true,-1,true);DrawArc(new(X(b.Back),Y(0)),7,0,Mathf.Tau,24,cyan,3,true);Mark_(X(b.Back),Y(0),"окупилась, "+When(from+b.Back),false);}
        string end=(path[^1]>0?"+":"")+Usd(path[^1]);if(n>=3)Mark_(X(n),Y(path[^1]),end,Y(path[^1])>y+22);
        if(!new Rect2(left-4,y-6,width+8,h+12).HasPoint(pointer))return;int now=Math.Clamp((int)Math.Round((pointer.X-left)/width*last),0,n);R(X(now),y,1,h,copper);
        hint=now==0?$"Создание обошлось в {Usd(b.Made)}. С этого модель начинает.":$"{Capital(Dates.Name(from+now))}: с начала {(path[now]<0?"не хватает "+Usd(-path[now]):"заработано "+Usd(path[now]))}. За месяц осталось {Usd(b.Income[now-1]-b.Costs[now-1])}.";
    }

    // One change after another on the same market: what every one of them would bring.
    void TipsPage(Model m,int y,int bottom){
        if(!m.Live){Para("Модель снята с продажи, улучшать нечего. Верните её в продажу или соберите новую.",midX,y+20,midW,16,dim);return;}
        var tips=TipsOf(m);y=Para("Инженер проверил на сегодняшнем рынке каждое изменение отдельно. Сверху то, что прибавит больше всего. Складывать строки нельзя: покупатели одни и те же.",midX,y+6,midW,14,dim)+10;
        if(tips.Count==0){Para("Заметных улучшений не видно: эта модель уже берёт почти всё, что может.",midX,y+20,midW,16,ink);return;}
        double most=tips[0].Gain;int h=Math.Min(52,(bottom-y)/tips.Count);
        foreach(var tip in tips){
            var one=tip;var box=new Rect2(midX-8,y,midW+16,h);bool hover=box.HasPoint(pointer);if(hover)Box(midX-8,y+1,midW+16,h-2,over,over,8);R(midX,y+h-1,midW,1,rule);
            string gain="+"+Usd(tip.Gain);const int side=150;Put(bold,Cut(bold,tip.What,midW-side-16,15),midX,y+h/2f-3,15,ink);Put(sans,Cut(sans,tip.How,midW-side-16,13),midX,y+h/2f+15,13,dim);
            Put(mono,gain,midX+midW-Len(mono,gain,16),y+h/2f-2,16,cyan);Box(midX+midW-side,y+h/2f+7,side,6,track,track,3);float part=(float)Math.Max(5,side*tip.Gain/most);Box(midX+midW-part,y+h/2f+7,part,6,leaf,leaf,3);
            Tip(midX-8,y,midW+16,h,$"{tip.What}. {tip.How} Доход после расходов на ответы вырастет на {Usd(tip.Gain)} в месяц.");Link(box,"Совет: "+tip.What,()=>FollowTip(m,one));y+=h;
        }
    }
    void FollowTip(Model m,Tip tip){
        if(tip.Price){saleAt=0;kin=4;return;}
        if(tip.Place!=null||tip.What.StartsWith("Обновление")){ShowGen(m.Family,m.Gen,1);return;}
        if(tip.Tool!=null&&m.Barred.Contains(tip.Tool)){saleAt=1;scroll=0;kin=4;return;}
        if(tip.Tool!=null){int at=Array.FindIndex(Tools.All,t=>t.Code==tip.Tool);OpenHall(2,3);toolAt=at;return;}
        if(tip.What.StartsWith("Клиенты ждут")){OpenHall(3,3);return;}
        if(tip.What.StartsWith("Доверие")){OpenHall(StatsHall);statCode="trust";litFirm=-1;return;}
        // The rest can only be done by the next model: it opens with the test on the drawing.
        plan=m.Home==0&&m.Kind==Origin.New?m.Design:plan;mentor=null;GoStep(0);gauge=tip.Skill>=0?tip.Skill:tip.What.StartsWith("Ответы")?Price:-1;note="Следующая модель: "+tip.How;
    }

    // Three sorts of buyers in every niche of this model.
    void BuyersPage(Model m,int y,int bottom){
        int self=Us.Models.IndexOf(m);var rows=Enumerable.Range(0,Market.Niches.Length).Where(i=>Market.Niches[i].Home==m.Home&&g.Dawn(i)<=g.Month).Select(i=>(Id:i,Cells:Enumerable.Range(0,3).Select(k=>Us.Offers.Find(o=>o.Niche==i&&o.Sort==k&&o.Model==self&&o.Clients>0)??Us.At(i,k)).ToArray())).Select(r=>(r.Id,r.Cells,Income:r.Cells.Where(o=>o?.Model==self).Sum(o=>o.Income))).OrderByDescending(r=>r.Income).ThenByDescending(r=>g.Size(r.Id,g.Month)*Market.Niches[r.Id].Budget).ToArray();
        int[] at=[midW-338,midW-244,midW-104];Heads(y+8,[("Ниша",0,false),..Enumerable.Range(0,3).Select(k=>(Market.Sorts[k].Name,at[k],true)),("Доход",midW,true)]);y+=22;const int h=40;int per=Math.Max(1,(bottom-y-40)/h),from=Turn(rows.Length,per,midX,Top+High-46);
        foreach(var r in rows.Skip(from).Take(per)){
            int id=r.Id;RowBox(y,h,Market.Niches[id].Name,()=>ShowNiche(id));Cell(Market.Niches[id].Name,0,y+25,false,r.Income>0?null:dim,false,at[0]-80);
            for(int k=0;k<3;k++){
                var o=r.Cells[k];string text,sub;Color tint=dim;string tip;
                if(o?.Model==self&&o.Clients>0){text=Dates.Short(o.Clients);sub=Pct(o.Share)+" от всех";tint=ink;tip=$"{Market.Sorts[k].Name}: {Paid[(int)o.Way]}, {Tag(o.Price)} в месяц, доход {Usd(o.Income)}.";}
                else{
                    double lack=g.Floor(id,k,g.Month)-Market.Points(Market.Niches[id],m.Scores);bool blind=Market.Niches[id].Needs.Where((v,i)=>v>0&&m.Scores[i]<=0).Any();
                    if(o!=null&&o.Model!=self){text="другая ваша";sub="«"+Cut(sans,Us.Models[o.Model].Name,74,12)+"»";tip=$"Этим покупателям больше подходит «{Us.Models[o.Model].Name}».";}
                    else if(blind||lack>=0){text="слабо";sub=blind?"не умеет":$"ещё {Math.Max(1,Math.Ceiling(lack)):0} б.";tip=blind?"Модель не умеет того, что здесь нужно.":$"Чтобы модель вообще заметили, ей не хватает {Math.Max(1,Math.Ceiling(lack)):0} баллов.";}
                    else{text="нет";sub="берут чужие";tip="Модель подходит, но соперники выгоднее или сильнее.";}
                }
                int size=o?.Model==self?15:13;Put(o?.Model==self?bold:sans,text,midX+at[k]-Len(o?.Model==self?bold:sans,text,size),y+18,size,tint);Put(sans,sub,midX+at[k]-Len(sans,sub,12),y+33,12,dim);Tip(midX+at[k]-90,y,94,h,tip);
            }
            Cell(r.Income>0?Usd(r.Income):"—",midW,y+25,true,r.Income>0?null:dim,r.Income>0);y+=h;
        }
        if(rows.Length==0)Para("Для моделей, которые работают "+Market.Where[m.Home]+", ещё нет ни одной ниши.",midX,y+20,midW,16,dim);
    }
    // The money of a model next to the one that held its place in the last generation.
    Model Forerunner(Model m)=>Us.Models.Where(x=>x!=m&&x.Own&&x.Kind==m.Kind&&x.Tier==m.Tier&&x.Trade==m.Trade&&x.Made<m.Made&&x.Book.Made>0).MaxBy(x=>x.Made);
    void ModelMoney(Model m){
        var b=m.Book;var old=Forerunner(m);Live(m.Out<0?"Создание":"Деньги модели");
        var parts=Enumerable.Range(0,4).Select(i=>(Name:new[]{"Мощность","Инженеры","Права","Реклама"}[i],Now:b.Spent[i],Was:old?.Book.Spent[i]??0)).ToArray();
        if(old!=null){string was=old.Family==m.Family&&old.Gen!=m.Gen?World.Label(old.Family,old.Gen):old.Name;Pair("доллары",78,was,"эта",[..parts.Select(p=>(p.Name,Dates.Short(p.Was),Dates.Short(p.Now),(Color?)null,(Color?)null)),("Всего",Dates.Short(old.Book.Made),Dates.Short(b.Made),null,null),("Месяцев",old.Book.Took==0?"—":old.Book.Took.ToString(),b.Took==0?"—":b.Took.ToString(),null,null)]);}
        else Rows("Создание",[..parts.Select(p=>(p.Name,Usd(p.Now),(Color?)null)),("Всего",Usd(b.Made),null),("Месяцев",b.Took==0?"—":b.Took.ToString(),null)]);
        if(m.Mentor){
            if(g.Generations(Us).Find(x=>x.Models.Contains(m)) is {} gen)Rows("Её поколение",("Создание",Usd(gen.Made),null),("Доход",Usd(gen.Income),null),("Ответы и поддержка",Usd(gen.Costs),null),("Итог",Usd(gen.Profit),gen.Profit<0?peach:mint));
            Say("Свою цену она возвращает через модели, которые из неё сделали.");return;
        }
        if(m.Out<0){Say("Модель готова. Выпустите её, и она сама выйдет на все рынки, где подходит.");return;}
        Rows("",("Доход за всё время",Usd(b.Income.Sum()),null),("Ответы и поддержка",Usd(b.Costs.Sum()),null),("Итог",Usd(b.Profit),b.Profit<0?peach:mint),("Окупилась",BackSay(b),b.Back>0?mint:null),("Место в день выхода",b.Place==0?"—":$"{b.Place}-е из {b.Rivals+1}",null),(m.Home==0&&m.Tier==Tier.Flagship?"Сильнейшая в мире":"Клиентов сейчас",m.Home==0&&m.Tier==Tier.Flagship?b.Reign==0?"не была":b.Reign+" мес.":Dates.Short(b.Clients.LastOrDefault()),null));
        string say=m.Verdict??(m.Off?"Вы сняли её с продажи.":m.Hoped!=null?m.Hoped[1]<1?$"Прогноз не ждал от неё своих покупателей. Итог будет в {In(m.Out+World.Check)}.":$"Прогноз обещал {Usd(m.Hoped[1])} в месяц. Итог будет в {In(m.Out+World.Check)}.":"");if(say!=""&&Top+High-10-liveY>=Lines(say,LiveW-36,14)*21)Say(say);
    }
}
