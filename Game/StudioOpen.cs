using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Open models of the world and the choice to open one's own.
public partial class Main {
    int openAt,licence=3;
    bool openStrong,openInside; // the strongest ones first, not the latest; how a model with many tests is made
    static readonly string[] Allowed={"","изучать","продавать с условиями","всё"};
    void StudioOpen(){
        List("Открытые модели");var all=Memo("library",openStrong+"|"+g.Seed+"|"+g.Month+"|"+Us.Models.Count+"|"+Us.Made.Count(m=>m.Open!=Licence.Closed),()=>(openStrong?g.Library().OrderBy(x=>x.Model.Home).ThenByDescending(x=>World.Mark(x.Model)):g.Library().OrderByDescending(x=>x.Model.Opened).ThenBy(x=>x.Model.Name)).ToArray());
        if(all.Length==0){
            Para("Первую открытую модель мир увидит в "+In(Commons.Gifts.Min(q=>q.From))+".",ListX+18,listY+20,ListW-36,15,dim);
            Mid("Открытых моделей пока нет","Открытую модель может скачать каждый. На ней строят свои модели, по ней учат маленькие, а часть покупателей обходится ею вместо платных.");
            Live("Открыть свою");Say("Можно открыть и свою модель. Её покупателей станет меньше, зато появятся разработчики, доверие и чужие улучшения.");LiveLink("Мои модели  ›",()=>OpenHall(2));return;
        }
        int half=(ListW-34)/2;for(int i=0;i<2;i++){bool strong=i==1;Button(strong?"Сильные":"Новые",ListX+14+i*(half+6),listY,half,30,()=>{openStrong=strong;openAt=scroll=0;},openStrong==strong);}listY+=40;
        int from=Turn(all.Length,9,ListX+16,Top+High-50);openAt=Math.Clamp(openAt,0,all.Length-1);
        foreach(int i in Enumerable.Range(0,all.Length).Skip(from).Take(9)){int k=i;var z=all[i];Slim(z.Model.Name,openStrong?World.Mark(z.Model).ToString("0"):Dates.Short(Math.Round(z.Model.Fans)),i==openAt,()=>openAt=k,z.Studio==Us?glow:openStrong?null:cyan,Called(z.Author)+". Средняя оценка в тестах "+World.Mark(z.Model).ToString("0")+", разработчиков "+Dates.Short(Math.Round(z.Model.Fans))+".");}
        var x=all[openAt];var m=x.Model;var deal=Commons.Deals[(int)m.Open];
        int under=Mid(m.Name,$"{(x.Studio==Us?"Ваша модель":"Автор "+Called(x.Author))}, открыта в {In(m.Opened)}. {Params(m.Design.Size)} параметров, работает {Market.Where[m.Home]}.");
        // Eight tests and the recipe do not fit on one page, so such a model has two.
        int y=Math.Max(Top+118,under+22),many=m.Scores.Count(v=>v>0),each=many>7?28:many>5?25:30;bool two=many>7;float aside=midX+Len(bold,"Оценки в тестах",17)+18;
        if(two){Button("Оценки",midX,y-21,130,30,()=>openInside=false,!openInside);Button("Как сделана",midX+136,y-21,150,30,()=>openInside=true,openInside);aside=midX+304;}else Put(bold,"Оценки в тестах",midX,y,17,ink);
        if(two&&openInside)Inside(m.Design,y+44);else{Put(sans,"черта отмечает лучшую модель в мире",aside,y,14,dim);ScoreBars(m.Scores,y+38,each);if(!two)Inside(m.Design,y+38+many*each+12);}
        double fee=x.Studio==Us?g.Royalties(Us).GetValueOrDefault(m):0;Live("Что с ней можно делать");Rows("",[("Лицензия",deal.Name,m.Open==Licence.Free?mint:m.Open==Licence.Study?peach:null),("Разработчиков",Dates.Short(Math.Round(m.Fans)),null),("Чужих улучшений",m.Finds+" из "+Commons.Finds,null),..fee>0?new (string,string,Color?)[]{(OpenLab?"Платят за помощь":"Платят по лицензии",Usd(fee),mint)}:[]]);
        Say(deal.About,ink);liveY+=8;
        var free=Enumerable.Range(0,Market.Niches.Length).Where(i=>g.FreeAt(i).Who?.Model==m&&g.Free(i)>.005).OrderByDescending(i=>g.Free(i)*g.Size(i,g.Month)).Take(large?3:4).ToArray();
        if(free.Length>0)Rows("Обходятся ею без студий",free.Select(i=>(Market.Niches[i].Name,Pct(g.Free(i)),(Color?)null)).ToArray());
        string block=g.TakeBlock(Us,x);bool own=x.Studio==Us;
        if(!own&&block=="")Say("Взятая модель сразу готова к продаже, но покупатели ценят её на "+Pct(1-World.Borrowed(new(){Owner="x"}))+" ниже, потому что она есть у всех. Каждое дообучение сокращает разницу."+(m.Open==Licence.Terms?$" Если клиентов в нише станет больше {Dates.Short(Commons.Quiet)}, автор возьмёт {Pct(Commons.Fee)} её дохода.":""));
        bool pupil=g.Teaches(Us,m)&&m.Design.Size>1;
        if(pupil&&Us.Has("distil"))LiveLink("Учить по ней свою модель  ›",()=>TeachPupil(m));else if(pupil&&!own)Say("По ней можно учить маленькие модели, когда лаборатория изучит «"+Science.Get("distil").Name+"».");
        Foot(own?"Это ваша модель.":block==""?"Можно взять за основу бесплатно.":block+".",own||block=="",own?("Дообучить",()=>{modelAt=Us.Models.IndexOf(m);OpenHall(2);PlanKin(1,m);},!g.Over):("Взять за основу",()=>{if(Go(()=>g.Take(Us,x))){modelAt=Us.Models.Count-1;OpenHall(2);note=$"«{m.Name}» теперь среди ваших моделей. Выпустите её как есть или дообучите, чтобы она отличалась от остальных.";}},block==""));
    }
    // What happens when the model of the studio becomes everybody's.
    void StudioRelease(){
        var m=Us.Models[modelAt];List("Лицензия");
        for(int i=1;i<Commons.Deals.Length;i++){int k=i;Item(Commons.Deals[i].Name,"","Можно "+Allowed[i],licence==i,()=>{licence=k;confirm="";});}
        Facts("Модель",("Название",m.Name),("Размер",Params(m.Design.Size)),("Готова",Dates.Name(m.Made)));
        var deal=Commons.Deals[licence];int y=Mid("Открыть «"+m.Name+"»",deal.About)+6;y=Para(deal.Real,midX,y,midW,14,faint)+30;
        var (before,after)=Memo("open",$"{g.Seed}|{g.Month}|{modelAt}|{licence}|{Us.Offers.Sum(o=>o.Price+o.Model)}",()=>g.OpenCost(Us,m,(Licence)licence));
        void Point(string title,string text,Color tint){Box(midX,y-13,10,10,tint,tint,5);Put(bold,title,midX+22,y,17,ink);y=Para(text,midX+22,y+25,midW-22,16,dim)+18;}
        Point("Разработчики",$"Вашу модель будут пробовать другие. Сейчас в мире {Dates.Short(Commons.Makers(g.Month))} разработчиков, {(licence==1?"с такой лицензией придут немногие":"больше всего их у лучшей открытой модели")}. Инвесторы платят за них.",leaf);
        Point("Доверие и слава",licence==1?"Модель только для учёных доверия почти не добавит.":"Лучшая открытая модель своего рода приносит славу, но не чаще раза в год. Чем популярнее модель, тем быстрее растёт доверие.",leaf);
        Point("Чужие улучшения",$"Разработчики находят то, что вы пропустили: до {Commons.Finds} улучшений. Одни поднимают оценки модели, другие уточняют настройки в конструкторе.",leaf);
        Point("Потери",licence==1?"Продавать копию нельзя, поэтому покупатели останутся с вами.":"Часть покупателей возьмёт бесплатную копию, а за платную попросит скидку. "+(licence==3?"Соперники смогут учить по вашей модели свои.":"Соперники смогут взять её за основу."),copper);
        Live("Цена решения");
        double loss=before>0?after/before-1:0;
        Rows("Доход через год, в месяц",("Если не открывать",Usd(before),null),("Если открыть",Usd(after),after<before*.98?peach:null),("Разница",before>0?Plus(loss):"нет продаж",loss<-.02?peach:null));
        Say(before<=0?"Эта студия пока ничего не продаёт, поэтому терять нечего.":loss<-.25?"Потеря большая. Обычно открывают прошлую модель, когда уже готова новая.":loss<-.02?"Потеря заметна, но слава и разработчики могут её вернуть.":"Доход почти не изменится.");
        Say("Закрыть открытую модель уже нельзя.",peach);
        string block=g.OpenBlock(Us,m,(Licence)licence);
        Foot(block==""?"Решение необратимо.":block+".",block=="",Firm("open"+licence,"Открыть модель",()=>g.Release(Us,m,(Licence)licence),block,()=>kin=0),("Назад",()=>kin=0,true));
    }
}
