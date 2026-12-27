using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;

// What the start of a campaign changes on the screens: the words for the place, the licences and the large models that only teach.
public partial class Main {
    bool OpenLab=>g.Bound(Us,Mode.Open);
    bool Gadgets=>g.Bound(Us,Mode.Devices);
    // Without investors whole studios are compared, not the parts of their founders.
    string Worth()=>Worth_(g.Mode);
    string WorthBy()=>g.Mode==Mode.Alone?"по полной стоимости студии":"по доле основателей";
    // The least open licence of this campaign.
    Licence Deal(Licence wish)=>OpenLab&&wish<Licence.Terms?Licence.Terms:wish;
    // The plan in the maker is a model that nobody will buy.
    bool Teaching=>mentor==null&&Gadgets&&plan.Set[Knobs.Home]==0;
    // Niches where this studio may sell at all.
    bool Mine(int niche)=>g.Exists(niche)&&(!Gadgets||Market.Niches[niche].Home>0);
    // The model for the chosen buyers that the planned teacher would make.
    Model PlanPupil()=>Memo("pupil",PlanKey(),()=>Market.Niches[aim].Home is >0 and var home&&Us.Can(Knobs.Home,home)?g.Pupil(Us,plan,Tiers.At(home)):null);
    static string Head(Model m)=>m.Mentor?"Учитель":"Флагман";
    // The day when a generation began for its buyers.
    static int Born(Generation x)=>x.Flagship.Out>=0?x.Flagship.Out:x.From;

    // Help for the tabs that work differently after some of the starts.
    (string What,string How) Lesson(string tab)=>(g.Mode,tab) switch{
        (Mode.Alone,"Обзор")=>(Lessons[tab].What,"Место считают по полной стоимости студии в среднем за последний год. Так же определят победителя в конце 2030 года."),
        (Mode.Alone,"Инвесторы")=>("В этой партии продать долю нельзя, студия целиком остаётся у основателей.","Здесь видно, из чего складывается её стоимость. По ней считают место всех студий."),
        (Mode.Open,"Продажа")=>("Как и за сколько продавать модель. Скачать её сможет каждый, поэтому выбирать можно только из двух открытых лицензий.","С условиями платят те, кто зарабатывает на вашей модели. Со свободной лицензией разработчиков приходит больше, а платят только за помощь."),
        (Mode.Open,"Открытые модели")=>("Модели, которые авторы разрешили скачивать. Ваши выходят сюда сразу.","Чем больше людей строит на ваших моделях, тем больше платят за помощь и за лицензии."),
        (Mode.Devices,"Продажа")=>("Большую модель здесь не продают, она остаётся в студии и учит маленькие.","Таблица показывает, какие модели из неё получатся и сколько принесёт каждая."),
        (Mode.Devices,"Линейка")=>("Какие модели для устройств вторая команда сделает из большой.","Чем сильнее учитель, тем лучше ученики. У каждого видно размер, месяц выхода, цену создания и доход."),
        (Mode.Devices,"Поколения")=>("Учитель и все модели для устройств, которые из него сделали. Здесь видно, окупилось ли поколение целиком.",Lessons[tab].How),
        (Mode.Devices,"На устройствах")=>("Здесь живёт вся ваша студия: телефоны, ноутбуки, очки, роботы и серверы покупателей.",Lessons[tab].How),
        _=>Lessons[tab]};

    // The step of prices for a model without a price: who will bring the money instead of it.
    void TeacherDesk(){
        LineUp();var now=Foreseen(planLine);List("Продажа");
        Item("Не продаётся","","Остаётся в студии и учит",true,()=>{});
        listY=Para("Цены моделей для устройств поставит инженер. Поменять их можно перед выпуском каждой из них.",ListX+18,listY+14,ListW-36,14,dim)+6;
        int y=Mid("Учителя не продают","Большая модель остаётся в студии и учит маленькие. Деньги приносят они, поэтому цены и лицензии у неё нет.")+16;
        Heads(y,("Кто принесёт деньги",0,false),("Размер",268,true),("Выйдет",358,true),("Клиентов",462,true),("В месяц",midW-6,true));y+=16;
        if(now==null)Para("Инженер считает прогноз.",midX,y+24,midW,16,dim);
        else if(now.Berths.Count<2)Para("Пока никто: в линейке нет ни одной модели для устройств. Вернитесь на шаг назад и выберите их.",midX,y+24,midW,16,gold);
        else foreach(var b in now.Berths.Skip(1).OrderBy(b=>b.Wait).Take(10)){
            R(midX,y+32,midW,1,rule);Cell(b.Name,0,y+22,false,null,b.What.Kind==Origin.Student,190);Cell(Params(b.Design.Size),268,y+22,true,dim);Cell(Due(b.Wait),358,y+22,true,dim);Cell(Dates.Short(b.Clients),462,y+22,true);Cell(Usd(b.Income),midW-6,y+22,true,null,true);
            Tip(midX,y,midW,32,LineName(b.What)+". Работает "+Market.Where[b.Design.Set[Knobs.Home]]+".");y+=33;
        }
        LineSum(now);StepFoot();
    }
    // Nobody may buy a part of this studio.
    void WholeStudio(){
        Live("Без инвесторов");Say("Продать долю в этой партии нельзя. Студия растёт на том, что заработала сама, и целиком остаётся у основателей.");liveY+=8;
        Rows("Гонка: стоимость за год",g.Ranking().Where(s=>!s.Closed).Select((s,i)=>($"{i+1}. {s.Name}",Usd(g.Standing(s)),s==Us?glow:(Color?)null)).Take(8).ToArray());
        LiveLink("Доходы и расходы  ›",()=>OpenHall(4));Foot(Status(),!Poor());
    }
    // What the price of the studio is made of. Fame raises all the parts.
    void Merits(int x,int y,int w){
        var parts=g.Merits(Us);double all=Math.Max(1,parts.Sum());Put(bold,"Из чего складывается оценка",x,y,16,ink);y+=34;
        for(int i=0;i<parts.Length;i++){
            string v=Usd(parts[i]);Put(sans,World.MeritNames[i],x,y,15,ink);Put(mono,v,x+w-Len(mono,v,15),y,15,ink);Box(x,y+9,w,8,track,track,4);float len=(float)(w*parts[i]/all);if(len>=2)Box(x,y+9,Math.Max(6,len),8,copper,copper,4);
            Tip(x,y-18,w,40,World.MeritSays[i]);y+=48;
        }
        Put(sans,Cut(sans,g.Luster(Us)>1?$"Слава открытий уже прибавила к каждой части {Pct(g.Luster(Us)-1)}.":"Опубликованные открытия поднимут каждую часть, до 45 %.",w,14),x,y,14,dim);
    }
}
