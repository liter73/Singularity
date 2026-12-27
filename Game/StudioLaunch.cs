using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// The day a model is ready: a quiet release or a show with advertising.
public partial class Main {
    Model launching;
    bool loud=true;
    int star,adAt;
    void Present(Model m){
        if(m==null||m.Out>=0||g.Over)return;
        launching=m;star=Enumerable.Range(0,Talent.Count).Where(i=>m.Scores[i]>0).MaxBy(i=>m.Scores[i]-g.Record(i,Us));
        loud=m.Scores[star]>g.Record(star,Us)-40&&Us.Cash>20_000;adAt=0;while(adAt<100&&Spend(adAt+1)<Math.Min(g.AdScale(Us),Us.Cash*.15))adAt++;
    }
    long AdLimit()=>(long)Math.Max(0,Math.Min(Us.Cash*.9,g.AdScale(Us)*8));
    long Spend(int at){double v=AdLimit()*Math.Pow(at/100d,2.4);if(v<1000)return (long)v/100*100;double step=Math.Pow(10,Math.Floor(Math.Log10(v))-1);return (long)(Math.Floor(v/step)*step);}
    // What this generation brings with so much talk about it. The prices are found once, the rest follows the slider.
    Debut Premiere(Model m,double buzz){
        string key=$"{g.Seed}|{g.Month}|{SaleKey(m)}|{Us.Models.Count}|{Us.Learned.Count}";var tags=Memo("tags",key,()=>g.Tags(Us,m));
        return Memo(buzz>0?"loud":"quiet",$"{key}|{buzz:F3}|{star}",()=>g.Debut(Us,m,buzz,star,tags));
    }
    void LaunchBox(){
        var m=launching;if(m.Out>=0||!Us.Models.Contains(m)||g.Over){launching=null;return;}
        overlay=true;hit.Clear();named.Clear();hint="";Veil();const int x=124,w=840,left=x+32,wide=w-64;Panel(x,96,w,640);
        Put(sans,"Модель готова к выпуску",left,138,15,copper);int size=30;while(size>20&&Len(bold,m.Name,size)>wide-180)size--;Put(bold,m.Name,left,174,size,ink);
        var crew=g.Crew(Us,m);string about=$"{Params(m.Design.Size)} параметров, {Market.Where[m.Home]}";
        if(crew.Length>0)about="Вместе с ней выйдут: "+string.Join(", ",crew.Select(x=>x.Name));about=Cut(sans,about,wide-Len(bold,m.Name,size)-40,15);Put(sans,about,left+wide-Len(sans,about,15),172,15,dim);
        // Two ways to come out.
        int half=(wide-16)/2;
        for(int i=0;i<2;i++){
            bool noisy=i==1,on=loud==noisy;int cx=left+i*(half+16);var box=new Rect2(cx,194,half,88);bool hover=box.HasPoint(pointer);Box(cx,194,half,88,on?pick:hover?over:panel,on||hover?copper:edge,14,on?2:1);
            Put(bold,noisy?"Громкий релиз":"Тихий релиз",cx+18,222,18,ink);Para(noisy?"О модели заговорят, и клиенты придут быстрее. Слабую модель осудят.":"Модель просто появится в продаже. Бесплатно и без риска.",cx+18,246,half-36,14,dim);
            Link(box,noisy?"Громкий релиз":"Тихий релиз",()=>loud=noisy);
        }
        long spend=loud?Spend(adAt):0;var (buzz,trust,gap)=g.Promise(Us,m,spend,star);int y=312;
        Put(bold,loud?"Что показать на презентации":"Оценки рядом с лучшими моделями мира",left,y,16,ink);y+=12;
        // Tests of the model against the best of the others.
        var tests=Enumerable.Range(0,Talent.Count).Where(i=>m.Scores[i]>0).OrderByDescending(i=>m.Scores[i]-g.Record(i,Us)).Take(6).ToArray();int col=(wide-16)/2,row=loud&&crew.Length>0?43:46;
        for(int i=0;i<tests.Length;i++){
            int k=tests[i],cx=left+i%2*(col+16),cy=y+i/2*row;double best=g.Record(k,Us),d=m.Scores[k]-best;bool on=loud&&k==star;var box=new Rect2(cx,cy,col,40);bool hover=loud&&box.HasPoint(pointer);
            Box(cx,cy,col,40,on?pick:hover?over:coal,on||hover?copper:edge,10);Put(on?bold:sans,Talent.Names[k],cx+14,cy+26,15,ink);string s=m.Scores[k].ToString("0");Put(mono,s,cx+col-130-Len(mono,s,16),cy+26,16,ink);
            string say=best<=0?"первая в мире":d>=0?"рекорд, +"+d.ToString("0"):"до рекорда "+(-d).ToString("0");Put(sans,say,cx+col-14-Len(sans,say,13),cy+25,13,d>=0?cyan:dim);if(loud)Link(box,"Показать: "+Talent.Names[k],()=>star=k);
        }
        y+=(tests.Length+1)/2*row+(row<46?20:24);
        if(loud){
            Put(bold,"Реклама и показ",left,y,16,ink);string cost=Usd(spend);Put(mono,cost,left+wide-Len(mono,cost,17),y,17,ink);Slider(left+10,y+26,wide-20,0,100,1,adAt,v=>adAt=v);
            y+=58;string word=gap>=0?"Модель побила рекорд, поэтому показ добавит доверия.":gap>-40?"До рекорда немного не хватает: о модели заговорят, но доверие не вырастет.":"Здесь есть модели намного сильнее. Показ разочарует, и доверие упадёт.";Put(sans,Cut(sans,word,wide,14),left,y,14,gap<=-40&&spend>0?gold:dim);y+=20;
        }else{Para("О тихом релизе узнают только те, кто ищет модель сам. Деньги и доверие не изменятся.",left,y,wide,15,dim);y+=30;}
        var quiet=Premiere(m,0);var will=loud?Premiere(m,buzz):quiet;double made=m.Book.Made+crew.Sum(x=>x.Book.Made)+spend,back=will.Profit>0?made/will.Profit:99;
        (string,string,Color)[] cells=[("Известность",Pct(buzz),ink),("Доверие",(100*trust).ToString("+0.#;−0.#;0",Ru)+" %",trust<0?gold:trust>0?cyan:ink),("Доход в месяц",Usd(will.Third),ink),("А без рекламы",Usd(quiet.Third),dim),("Окупится",back>60?"нескоро":"за "+Math.Max(1,Math.Ceiling(back)).ToString("0")+" мес.",back>18?gold:back<=6?cyan:ink)];
        int cell=wide/cells.Length;Box(left,y,wide,58,coal,edge,12);for(int i=0;i<cells.Length;i++){if(i>0)R(left+i*cell,y+1,1,56,edge);Put(sans,cells[i].Item1,left+i*cell+13,y+23,13,dim);Put(mono,Cut(mono,cells[i].Item2,cell-18,16),left+i*cell+13,y+45,16,cells[i].Item3);}
        Tip(left+2*cell,y,3*cell,58,"Прогноз на третий месяц продаж"+(crew.Length>0?" для всего поколения":"")+". Окупаемость считается от всех затрат на создание и рекламу.");
        // The money of every model that comes out today.
        if(crew.Length>0){
            // Debut.Parts follows the flagship, then Crew. Luau's Zip only produces pairs.
            var shares=new List<string>();
            for(int i=0;i<Math.Min(crew.Length+1,will.Parts.Length);i++){
                var model=i==0?m:crew[i-1];
                shares.Add($"«{model.Name}» {Usd(will.Parts[i])}");
            }
            Put(sans,Cut(sans,"Из них "+string.Join(", ",shares),wide,14),left,y+78,14,dim);
        }
        string how=string.Join(", ",Enumerable.Range(0,4).Where(k=>m.Price[k]>0).Select(k=>Tariff(k,m.Price[k])));
        // The forecast counts everybody who wants the model. Without power for them it will not come true.
        double need=will.Power,have=Us.PF()*Us.Serve;bool auto=Us.Policy.On&&Us.Policy.Cloud;
        Put(sans,Cut(sans,need>have*1.02?$"Новым клиентам понадобится {Petas(need)}, сейчас им отдано {Petas(have)}."+(auto?" Аренду добавит автоматизация.":" Возьмите мощность на бирже."):$"На создание ушло {Usd(made)}. Цены: "+how,wide-150,14),left,662,14,need>have*1.02&&!auto?gold:dim);int at=Us.Models.IndexOf(m);
        var link=new Rect2(left+wide-142,644,146,26);Put(bold,"Изменить цены  ›",left+wide-Len(bold,"Изменить цены  ›",14),662,14,link.HasPoint(pointer)?deep:copper);Link(link,"Изменить цены",()=>{launching=null;saleAt=0;ShowModel(at,4);});
        string block=g.LaunchBlock(Us,m,spend,star);if(block!="")Put(sans,block+".",left+180,706,14,gold);
        Button("Позже",left,680,150,42,()=>{launching=null;note="Модель ждёт. Выпустить её можно кнопкой наверху или из окна «Модели».";});
        Button(loud?"Выпустить громко":"Выпустить тихо",left+wide-230,680,230,42,()=>{
            var (_,_,over_)=g.Promise(Us,m,spend,star);if(!Go(()=>g.Launch(Us,m,spend,star))){note=block+".";return;}
            launching=null;Signal(loud&&over_>=0?"record":"ready");note=spend==0?$"«{m.Name}» вышла без шума.":over_>=0?$"«{m.Name}» побила рекорд, о ней говорят все.":over_>-40?$"О «{m.Name}» много говорят.":$"Показ «{m.Name}» разочаровал.";
        },true,block=="");
    }
}
