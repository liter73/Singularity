using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;

// Descendants of a finished model: extra lessons for one test, another form of release or a smaller pupil.
public partial class Main {
    int kin,lesson,cutSqueeze,cutDraft,cutHome; // 0 no descendant is planned, 1 lessons, 2 another form
    static readonly string[] Origins={"обучена с нуля","ученик","дообучена","другая форма","обновлена"};
    void PlanKin(int kind,Model m){
        kin=kind;lesson=Enumerable.Range(0,Talent.Count).Where(i=>m.Scores[i]>0).MaxBy(i=>m.Scores[i]);
        cutSqueeze=m.Design.Set[Knobs.Squeeze];cutDraft=m.Design.Set[Knobs.Draft];cutHome=m.Home;
        if(kind==2&&Us.Can(Knobs.Squeeze,cutSqueeze+1))cutSqueeze++;
    }
    void TeachPupil(Model m){
        mentor=m;plan=m.Design;months=3;plan=plan.With(Knobs.Size,Math.Max(0,g.LargestSize(Us,plan,Reach(),m)));GoStep(2);force=false;tutor=true;
        note="Учитель выбран. Задайте размер ученика и для кого он.";
    }
    void StudioKin(){
        var m=Us.Models[modelAt];List("Потомок модели");
        Item("Дообучить","","Подтянуть одно умение",kin==1,()=>PlanKin(1,m));Item("Сменить форму","","Сжать или перенести",kin==2,()=>PlanKin(2,m));
        Item("Обучить ученика","",Us.Has("distil")?"Маленькая, но сильная":"Нужно исследование",false,()=>{if(Us.Has("distil"))TeachPupil(m);else OpenStudy("distil");},null,m.Design.Size>1);
        Facts("Модель",("Название",m.Name),("Размер",Params(m.Design.Size)),("Готова",Dates.Name(m.Made)),("Дообучений",m.Tunes+" из 3"));
        var form=g.Recut(m,cutSqueeze,cutDraft,cutHome);double[] after=kin==1?g.Tuned(m,lesson):g.Recasted(m,form);
        var way=g.Stages(Us,kin==1?Origin.Tuned:Origin.Recast,m.Design,g.Guess(Us),m);double wait=World.Span(way,Math.Max(1e-9,g.Force(Us)),Us.Crew.Engineers).Sum();string block=kin==1?g.TuneBlock(Us,m,lesson):g.RecastBlock(Us,m,form);
        Mid(kin==1?"Дообучить: "+Talent.Names[lesson].ToLower():"Другая форма",kin==1?"Модель решает задачи одного вида. Это умение растёт, остальные немного забываются. Каждый следующий раз даёт меньше.":"Та же модель, но короче числа, с помощником или в другом месте. Учить её заново не нужно.");
        int y=Top+172;Heads(y-40,("Тест",0,false),("Было",midW-250,true),("Станет",midW-130,true),("Разница",midW,true));
        double most=Math.Max(m.Scores.Max(),after.Max())*1.05;int step=m.Scores.Count(v=>v>0)>8?28:m.Scores.Count(v=>v>0)>6?34:42;
        for(int i=0;i<Talent.Count;i++){
            if(m.Scores[i]<=0)continue;int k=i;double gap=after[i]-m.Scores[i];
            if(kin==1){var row=new Rect2(midX-8,y-19,midW+16,step-2);if(i==lesson||row.HasPoint(pointer))Box(midX-8,y-19,midW+16,step-2,i==lesson?pick:over,i==lesson?copper:over,8);Link(row,"Дообучить: "+Talent.Names[i],()=>lesson=k);}
            Put(i==lesson&&kin==1?bold:sans,Talent.Names[i],midX+4,y,16,ink);float left=midX+130,room=midW-430;Box(left,y-12,room,13,track,track,5);Box(left,y-12,(float)Math.Max(6,room*after[i]/most),13,copper,copper,5);R((float)(left+room*m.Scores[i]/most),y-15,2,19,ink);
            Cell(m.Scores[i].ToString("0"),midW-250,y,true,dim);Cell(after[i].ToString("0"),midW-130,y,true,null,true);Cell(gap==0?"0":gap.ToString("+0;−0"),midW-6,y,true,gap==0?dim:gap>0?cyan:gold);y+=step;
        }
        if(kin==1)Put(sans,"Нажмите на тест, чтобы выбрать, чему учить.",midX,y+14,14,dim);
        Live(kin==1?"Уроки":"Форма");
        if(kin==2){
            void Pick_(int k,int now,Action<int> set){var all=Us.Choices(k);int at=Array.IndexOf(all,now);Picker(k==Knobs.Draft?"Помощник":Knobs.All[k].Name,char.ToUpper(Knobs.All[k].Levels[now].Name[0])+Knobs.All[k].Levels[now].Name[1..],all.Length,d=>set(all[(Math.Max(0,at)+d+all.Length)%all.Length]));}
            Pick_(Knobs.Squeeze,cutSqueeze,v=>cutSqueeze=v);Pick_(Knobs.Draft,cutDraft,v=>cutDraft=v);Pick_(Knobs.Home,cutHome,v=>cutHome=v);
            var bend=g.Guess(Us);var n=g.Needs(Us,form,bend);double speed=Rules.SpeedOf(form,n,g.Month);
            Twin("было","станет",("Мощность",m.Load.ToString("0.###",Ru),n.Load.ToString("0.###",Ru),null,n.Load<m.Load?mint:null),("Скорость",m.Speed.ToString("0"),speed.ToString("0"),null,speed>m.Speed?mint:null));
            Say("Мощность показана в петафлопсах на тысячу клиентов."+(form.Set[Knobs.Home]>0?$" На устройстве модель займёт {Dates.Short(n.Device)} ГБ из {Dates.Short(Rules.DeviceRoom(form.Set[Knobs.Home],g.Month))}.":""));
            if(Science.Next(Knobs.Squeeze,Us.Has) is {} next)LiveLink("Сжать сильнее: исследование  ›",()=>OpenStudy(next.Code));
        }else{
            Rows("",("Прибавит",after[lesson]-m.Scores[lesson] is var up?up.ToString("+0;−0;0"):"",mint),("Срок",Months(wait),null),("Инженеров",Folk(way.Max(t=>t.Labour/t.Months)),null));
            var sold=Us.Offers.Where(o=>o.Model==modelAt&&o.Clients>0).GroupBy(o=>o.Niche).OrderByDescending(q=>q.Sum(o=>o.Income)).Select(q=>q.Key).ToArray();Rows("Нишам, где продаётся",sold.Length==0?[("Пока нигде","",null)]:sold.Take(5).Select(k=>{double was=g.Fit(k,m.Scores,g.Month),will=g.Fit(k,after,g.Month);return (Market.Niches[k].Name,(will-was).ToString("+0 %;−0 %;0 %",Ru),(Color?)(will>was+.004?mint:will<was-.004?peach:null));}).ToArray());
            if(!Us.Has("lora")){Say("Исследование «Лёгкое дообучение» сделает уроки втрое дешевле.");LiveLink("Открыть исследование  ›",()=>OpenStudy("lora"));}
        }
        Foot(block==""?$"Новая модель появится {Wait(wait)}. Старая останется.":block+".",block=="",("Начать",()=>{
            string root=m.Name.Split(':')[0].Split(" · ")[0];
            string name=$"{root} · {(cutHome!=m.Home?Knobs.All[Knobs.Home].Levels[cutHome].Name.ToLower():cutSqueeze!=m.Design.Set[Knobs.Squeeze]?Knobs.All[Knobs.Squeeze].Levels[cutSqueeze].Name:"быстрая")}";
            int copy=2;string plain=name;while(Us.Models.Any(x=>x.Name==name))name=plain+" "+copy++;
            if(kin==1?Go(()=>g.Tune(Us,m,lesson)):Go(()=>g.Recast(Us,m,form,name))){kin=0;note="Вторая команда взялась за работу.";}
        },block==""&&!g.Over),("Назад",()=>kin=0,true));
    }
}
