using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

// The research tree of campaigns with a laboratory: five branches, the chosen study and the lab itself.
public partial class Main {
    int topic=-1;
    static readonly Color[] BranchTint={new("94b6ff"),new("7fd4c1"),new("ffbc6b"),new("d79be8"),new("e79a8b")};
    static readonly string[] BranchAbout={"Из чего собрана сеть","На чём она учится","Дешевле и крупнее","Шлифовка ответов","Дешевле отвечать"};
    static string MonthYear(int time)=>MonthOf(Origin.AddMinutes(time).Year*12+Origin.AddMinutes(time).Month-1-2019*12);
    static string One(double x)=>x.ToString("0.#",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
    static string Often(int months)=>Count(months,"месяц","месяца","месяцев");
    void OpenTopic(int id){Go(10);topic=id;}
    static Rect2 Node(int id)=>new(ListX+22+112+id%Topics.Row*123,Top+76+id/Topics.Row*101,116,82);
    static readonly Color[] BranchInk={new("6b7f9e"),new("5f8f6b"),new("c08a2e"),new("8a6fa3"),new("b5635a")};
    void Tree(){
        var a=w.Me;var lab=a.Lab;int advice=w.SuggestTopic(a);
        if(topic<0)topic=lab.Plan.Count>0?lab.Plan[0]:advice>=0?advice:0;
        Mid("Исследования","",true);Put(sans,"Пять веток. Каждое открытие меняет ваши модели. Выбранная тема описана справа.",midX+230,Top+44,15,dim);
        for(int b=0;b<Topics.Branches.Length;b++){
            int y=Top+76+b*101;Box(midX,y+4,4,74,BranchInk[b],BranchInk[b],2);
            Put(bold,Topics.Branches[b],midX+14,y+22,15,ink);Para(BranchAbout[b],midX+14,y+43,92,13,dim);
        }
        // Lines inside a branch are always there. Lines between branches appear for the chosen study.
        for(int id=0;id<Topics.All.Length;id++)foreach(int need in Topics.All[id].Needs){
            bool own=need/Topics.Row==id/Topics.Row,lit=topic==id;
            if(!own&&!lit)continue;
            var from=Node(need);var to=Node(id);var color=lit?copper:lab.Knows(need)?new Color("8fb59a"):edge;
            if(own&&need==id-1)DrawLine(new(from.End.X,from.GetCenter().Y),new(to.Position.X,to.GetCenter().Y),color,lit?3:2);
            else if(own){
                float top=from.Position.Y-8;DrawLine(new(from.GetCenter().X,from.Position.Y),new(from.GetCenter().X,top),color,lit?3:2);
                DrawLine(new(from.GetCenter().X,top),new(to.GetCenter().X,top),color,lit?3:2);DrawLine(new(to.GetCenter().X,top),new(to.GetCenter().X,to.Position.Y),color,lit?3:2);
            }else{
                bool down=to.Position.Y>from.Position.Y;var start=new Vector2(from.GetCenter().X,down?from.End.Y:from.Position.Y);var end=new Vector2(to.GetCenter().X,down?to.Position.Y:to.End.Y);
                float mid=down?end.Y-8:end.Y+8;
                DrawLine(start,new(start.X,mid),color,3);DrawLine(new(start.X,mid),new(end.X,mid),color,3);DrawLine(new(end.X,mid),end,color,3);
            }
        }
        for(int id=0;id<Topics.All.Length;id++)TopicCard(id,advice==id);
        TopicDetail();
    }
    void TopicCard(int id,bool advised){
        var a=w.Me;var lab=a.Lab;var item=Topics.All[id];var box=Node(id);int x=(int)box.Position.X,y=(int)box.Position.Y,place=lab.Plan.IndexOf(id);
        bool known=lab.Knows(id),needs=item.Needs.All(lab.Knows),ripe=w.Now>=w.Earliest(id),early=w.Now<w.OpenSince(id),on=topic==id,hover=box.HasPoint(pointer),free=needs&&ripe;
        var green=new Color("e3eee1");Box(x,y,116,82,known?green:place==0?pick:free?panel:coal,on?copper:hover?copper:place>=0?glow:known?new Color("a9c9b0"):edge,10,on?3:1);
        // Three lines at most. A long word makes the text smaller.
        var words=item.Name.Split(' ');int size=13;while(size>11&&words.Max(v=>Len(bold,v,size))>98)size--;
        var lines=new System.Collections.Generic.List<string>();
        foreach(var word in words){if(lines.Count>0&&Len(bold,lines[^1]+" "+word,size)<=99)lines[^1]+=" "+word;else lines.Add(word);}
        for(int i=0;i<Math.Min(3,lines.Count);i++)Put(bold,lines[i],x+9,y+20+i*15,size,known||free||place>=0?ink:dim);
        string state=known?w.First(id)?.Firm==a.Name?"открыли вы":"изучено":place==0?"ещё "+Often(w.MonthsLeft(a,id)):place>0?"в очереди: "+(place+1):!ripe?"с "+MonthOf(PeriodOf(w.Earliest(id))):!needs?"закрыто":early?"стать первым":Often(w.MonthsLeft(a,id));
        Put(sans,Cut(sans,state,100,13),x+9,y+71,13,known?cyan:place>=0||free&&early?copper:dim);
        if(!known&&lab.Part[id]>.01){Box(x+9,y+76,98,3,edge,edge,1);Box(x+9,y+76,(float)Math.Max(2,98*lab.Part[id]),3,copper,copper,1);}
        if(advised){DrawCircle(new(x+111,y+5),9,copper,true,-1,true);Put(bold,"!",x+109,y+10,13,white);}
        Link(box,item.Name,()=>topic=id);
        Tip(x,y,116,82,(advised?"Совет инженера. ":"")+item.Gives);
    }
    static string MonthGen(int time){var d=Origin.AddMinutes(time);return MonthNames[d.Month-1]+" "+d.Year;}
    void TopicDetail(){
        var a=w.Me;var lab=a.Lab;int id=topic;var item=Topics.All[id];string branch=Topics.Branches[id/Topics.Row];
        bool known=lab.Knows(id),early=w.Now<w.OpenSince(id),ripe=w.Now>=w.Earliest(id);int place=lab.Plan.IndexOf(id);
        Panel(LiveX,Top,LiveW,High,true);liveY=Top+36;string line="";
        foreach(var word in item.Name.Split(' ')){string longer=line==""?word:line+" "+word;if(line!=""&&Len(serif,longer,20)>LiveW-36){Put(serif,line,LiveX+18,liveY,20,ink);liveY+=27;line=word;}else line=longer;}
        Put(serif,line,LiveX+18,liveY,20,ink);liveY+=14;
        var missing=item.Needs.Where(n=>!lab.Knows(n)).ToArray();int cost=w.StudyCost(a,id)/100*100;
        if(!known)Stats(("Цена",Cash(cost),cost>a.Cash?gold:null),("Займёт",Often(w.MonthsLeft(a,id)),null),("Ветка",branch,null),("Изучено",$"{lab.Done.Count(d=>d>0)} из {Topics.All.Length}",null));
        else Stats(("Изучено",MonthYear(lab.Done[id]),null),("Ветка",branch,null));
        Say(item.Gives,mint);Say(item.Story+" "+(w.Now>=item.Paper?"Опубликовано: ":"По истории выйдет: ")+MonthYear(item.Paper)+".");
        if(!known){
            int now=lab.Plan.Count>0?lab.Plan[0]:-1;
            Rows("Очередь лаборатории",lab.Plan.Count==0?[("Никто не занят","",(Color?)null)]:lab.Plan.Take(3).Select((t,i)=>(Topics.All[t].Name,i==0?Often(w.MonthsLeft(a,t)):"",(Color?)(t==id?glow:null))).ToArray());
        }
        var first=w.First(id);string block=w.StudyBlock(a,id);
        if(known){
            bool secret=w.CanReveal(a,id);
            Say(first?.Firm==a.Name?first.Opened>0?"Вы открыли это раньше всех и опубликовали статью.":secret?"Вы открыли это раньше всех. Соперники пока не знают, как это сделать.":"Вы открыли это раньше всех в мире.":"Метод уже помогает вашим новым моделям.");
            if(secret)Say("Статья даст славу +10, но метод получат все. Если молчать, фора продлится до "+MonthGen(item.Paper)+".");
            Foot("Метод изучен",true,secret?("Опубликовать статью",()=>{w.Reveal(a,id);note="Статья вышла. О вас заговорили.";},true):default,!secret&&w.SuggestTopic(a) is >=0 and var good?("Показать совет инженера",()=>topic=good,true):default);return;
        }
        if(missing.Length>0)Say("Сначала нужно: "+string.Join(", ",missing.Select(n=>"«"+Topics.All[n].Name+"»"))+".",gold);
        else if(!ripe)Say($"Наука дорастёт до этого {LongDate(w.Earliest(id))} года.",gold);
        else if(early)Say("Статьи ещё нет: работы больше, зато вы можете стать первыми в мире.",glow);
        else if(w.Effort(id)<1.5*item.Work)Say("Метод уже всем известен, поэтому дешевле.");
        string status=place==0?"Лаборатория занята этой темой":place>0?$"Место в очереди: {place+1}":missing.Length>0?"Эта тема пока закрыта":!ripe?"До этой темы наука ещё не доросла":lab.Plan.Count==0?"Лаборатория свободна":"Лаборатория занята темой «"+Topics.All[lab.Plan[0]].Name+"»";
        if(missing.Length>0&&place<0){
            int need=missing[0];while(Topics.All[need].Needs.FirstOrDefault(n=>!lab.Knows(n),-1) is >=0 and var deeper)need=deeper;
            Foot(status,false,("Начать с «"+Topics.All[need].Name+"»",()=>topic=need,true));return;
        }
        if(place==0){Foot(status,true,("Остановить",()=>{w.Drop(a,id);note="Сделанная часть работы сохранилась.";},!w.Over));return;}
        bool can=block==""&&missing.Length==0;
        Foot(status,can,(lab.Plan.Count==0?"Изучать":"Изучать сейчас",()=>{if(w.Research(a,id,true))note="Лаборатория взялась за дело.";},can),
            place>0?("Убрать из очереди",()=>w.Drop(a,id),true):can&&lab.Plan.Count is >0 and <4?("В очередь",()=>w.Research(a,id),true):default);
    }
    // The laboratory itself: what it does now, its queue, pace and fame.
    void LabTab(){
        var a=w.Me;var lab=a.Lab;int now=lab.Plan.Count>0?lab.Plan[0]:-1,advice=w.SuggestTopic(a);
        List("Очередь");
        for(int i=0;i<lab.Plan.Count;i++){int id=lab.Plan[i];Item(Topics.All[id].Name,i==0?"сейчас":(i+1).ToString(),i==0?"Осталось "+Often(w.MonthsLeft(a,id)):Topics.Branches[id/Topics.Row],i==0,()=>OpenTopic(id),i==0?cyan:null);}
        if(lab.Plan.Count<4&&advice>=0&&!lab.Plan.Contains(advice))Item("Совет инженера","добавить",Topics.All[advice].Name,false,()=>{if(w.Research(a,advice))note="Тема добавлена в очередь.";},copper,!w.Over);
        else if(lab.Plan.Count==0)Para("Лаборатория ничем не занята.",ListX+18,listY+20,ListW-36,15,dim);
        var found=w.Found.Where(d=>d.Firm==a.Name).ToArray();
        Facts("Ваши открытия",("Раньше всех в мире",found.Length.ToString()),("Опубликовано статей",found.Count(d=>d.Opened>0).ToString()),("Изучено тем",$"{lab.Done.Count(d=>d>0)} из {Topics.All.Length}"));
        Mid(now<0?Finished?"Лаборатория закончила работу":"Лаборатория простаивает":Topics.All[now].Name,now<0?Finished?"Все открытия этой партии видны во вкладке «Исследования».":"Выберите исследование. Каждый открытый метод делает новые модели сильнее или дешевле.":Topics.All[now].Gives,false,now<0&&!Finished?gold:null);
        Ring(midX+midW/2f,Top+276,112,now<0?0:lab.Part[now],now<0?"0 %":$"{Math.Floor(lab.Part[now]*100)} %",now<0?"ничего не изучаем":"готово");
        for(int b=0;b<5;b++){
            int done=Enumerable.Range(0,Topics.Row).Count(i=>lab.Knows(b*Topics.Row+i)),x=midX+b*(midW/5),k=b;
            Put(sans,Topics.Branches[b],x+2,Top+444,14,dim);for(int i=0;i<Topics.Row;i++)Box(x+2+i*15,Top+456,12,8,i<done?BranchInk[b]:edge,i<done?BranchInk[b]:edge,3);
            Tip(x,Top+426,midW/5-6,44,$"{BranchAbout[b]}. Изучено {done} из {Topics.Row}.");
        }
        Strip(("В месяц",now<0?"0 $":Cash(w.LabCost(a,now)),null),("Осталось",now<0?"—":Often(w.MonthsLeft(a,now)),null),("Всего людей",a.Team.Count==0?"основатели":Count(a.Team.Count,"специалист","специалиста","специалистов"),null));
        Live("Как идёт работа");int branch=(now>=0?now:Math.Max(0,topic))/Topics.Row;double speed=w.Speed(a,branch);var best=a.Team.Where(c=>!c.Leaving).OrderByDescending(c=>w.Hands(c.Person,branch)).Take(3).ToArray();
        Stats(("Скорость",One(speed*World.Paces[lab.Pace].Speed),null),("Слава",$"{lab.Fame:F0} из 100",null));
        Choice("Темп",World.Paces.Take(3).Select(p=>p.Name).ToArray(),lab.Pace,i=>w.SetPace(a,i),!w.Over);
        Tip(LiveX+18,liveY-94,LiveW-36,82,"Спокойный темп дешевле на 15 %. Рывок в полтора раза быстрее, но каждая единица работы в полтора раза дороже.");
        Rows("Кто помогает",best.Select(c=>(c.Person.Name,One(w.Hands(c.Person,branch)),(Color?)null)).Prepend(("Основатели","4",null)).ToArray());
        Say($"Ветке «{Topics.Branches[branch]}» лучше всего помогает {new[]{"исследователь","инженер ML","аналитик данных"}[Topics.Expert[branch]]}.");
        LiveLink("Нанять специалиста",()=>OpenScience(0));
        Foot(now<0?Finished?"Партия закончена":"Лаборатория свободна":"Лаборатория работает",Finished||now>=0,("Выбрать исследование",()=>{Go(10);topic=advice>=0?advice:-1;},!w.Over));
    }
    // What really happened in the field and who managed to get there first.
    void HistoryTab(){
        List("Годы");
        for(int y=2019;y<=w.LastYear;y++){int k=y,at=y;var all=News.Where(n=>Origin.AddMinutes(n.Time).Year==at).ToArray();Item(y.ToString(),all.Length.ToString(),"",yearView==y,()=>yearView=k);}
        Mid($"{yearView} год","Настоящие публикации и поставки того времени.");int top=Top+88;
        foreach(var n in News.Where(x=>Origin.AddMinutes(x.Time).Year==yearView)){
            bool past=n.Time<=w.Now;DrawCircle(new(midX+6,top+18),5,past?copper:edge,true,-1,true);Put(bold,DayOf(n.Time),midX+22,top+24,15,past?ink:dim);
            int end=Para(Tales.News(n.Text),midX+132,top+24,midW-136,15,past?ink:dim);R(midX,end-11,midW,1,new Color("e9dfcf"));top=end-10;
        }
        // What studios of this campaign did in the same year.
        var done=w.Labs?w.Found.Where(d=>Origin.AddMinutes(d.At).Year==yearView).OrderBy(d=>d.At).ToArray():[];
        if(done.Length>0&&top+90<Top+High){
            T("В вашей партии",midX,top+42,18,ink);top+=54;
            foreach(var d in done.Take((Top+High-14-top)/34)){bool me=d.Firm==w.Me.Name;Cell(DayOf(d.At),22,top+23,false,dim);Cell(Topics.All[d.Id].Name,132,top+23,false,me?copper:null,me,midW-330);Cell(me?"вы первые в мире":d.Firm,midW,top+23,true,me?copper:dim);R(midX,top+33,midW,1,new Color("e9dfcf"));top+=34;}
        }
        Live("Кто опередил науку");
        if(w.Labs){
            var list=w.Found.OrderByDescending(d=>d.At).Take(7).ToArray();
            if(list.Length==0)Say("Пока никто. Исследование можно начать за год до статьи и стать первым в мире.");
            foreach(var d in list){Put(bold,Cut(bold,Topics.All[d.Id].Name,LiveW-36,15),LiveX+18,liveY+16,15,d.Firm==w.Me.Name?glow:ink);Put(sans,(d.Firm==w.Me.Name?"Вы":d.Firm)+", "+MonthYear(d.At)+(d.Opened>0?", есть статья":""),LiveX+18,liveY+38,14,dim);liveY+=54;}
        }
        Foot("Цветные точки отмечают то, что уже случилось",true);
    }

    // Records, the arch-rival and the way to beat it.
    bool racing;
    int report=-1;
    void ShowRace(){Go(12);racing=true;}
    // What came out of a training: strength, places, lessons and the next step.
    static string Capital(string s)=>s==""?s:char.ToUpper(s[0])+s[1..];
    void OpenReport(int id){Go(12);report=id;w.Me.Fresh=-1;}
    string LabGuide()=>page==10?labTab==1||timeline?null:"Исследования|Каждое открытие меняет ваши модели: даёт силу, скидку или новый выбор в конструкторе.|Начните раньше даты статьи, и сможете стать первыми в мире. Чужие методы изучать дешевле.":
        racing?"Гонка моделей|Рекорд держит самая сильная модель в мире. Он приносит славу, а слава даёт доверие клиентов.|Три рекорда из шести в конце партии означают победу. Сильно помогают огромные модели.":
        report>=0?"Итоги модели|Белая черта показывает прогноз. Разница появляется из-за случайности и удачных сочетаний.|Совет справа подсказывает, что сильнее всего поднимет следующую модель.":
        !making?null:quick?"Быстрый конструктор|Выберите, для чего нужна модель, и один из готовых вариантов. Остальное сделает инженер.|Хотите больше силы за те же деньги? Откройте «Настроить подробно»: варианты перенесутся туда.":
        makerTab switch{
            0=>"Основа|Размер решает больше всего. Лишние умения делают модель дороже и слабее.|Для ниши хватает её умений. Остальные добавляйте, только если модель будет работать в двух нишах.",
            1=>"Устройство|Слои дают силу, внимание снижает расходы, память помогает с длинными текстами.|Под каждым вариантом видно, что изменится. Закрытый вариант ведёт к нужному исследованию.",
            2=>"Данные|У каждого умения есть любимые источники. Нажимайте «+» и следите за силой справа.|Узкой модели нужны два источника, широкой почти все. Синтетики больше трёх частей вредит.",
            3=>"Обучение|Долгое обучение поднимает силу примерно за половину цены. Сжатие удешевляет работу модели.|Свои серверы снижают цену любого обучения.",
            4=>"Доводка|Мест мало, поэтому выбирайте то, что нужно вашим умениям. Общению нужны оценки людей.|Коду и объяснению помогают рассуждения, документам поиск, действиям инструменты.",
            _=>"Сочетания|Восемь рецептов дают силу сверх прогноза. Подсказка намекает, что нужно совместить.|Найденное сочетание остаётся открытым до конца партии."};

    // One reminder at a time for the laboratory, below urgent business.
    bool ReportCoach(Action<string,string,string,Action> card){
        var a=w.Me;
        if(!w.Labs||w.Period>=w.Months-1)return false;
        if(a.Fresh>=0&&a.Fresh<a.Nets.Count){int id=a.Fresh;card($"«{a.Nets[id].Name}» готова","Посмотрите, какой она вышла, что сработало и где её продавать.","Открыть итоги",()=>OpenReport(id));return true;}
        return false;
    }
    bool LabCoach(Action<string,string,string,Action> card){
        var a=w.Me;
        if(!w.Labs||w.Period>=w.Months-1||Opened<2&&w.Era()==0)return false;
        int secret=Enumerable.Range(0,Topics.All.Length).FirstOrDefault(i=>w.CanReveal(a,i)&&w.Now-w.First(i).At<45*Day,-1);
        if(a.Lab.Plan.Count==0&&w.SuggestTopic(a) is >=0 and var next&&a.Cash>3*Upkeep()){
            card("Лаборатория ждёт задания",(secret>=0?$"Вы первыми открыли «{Topics.All[secret].Name}» и можете опубликовать статью. ":"")+$"Инженер советует «{Topics.All[next].Name}». {Topics.All[next].Gives}","Выбрать исследование",()=>OpenTopic(next));return true;
        }
        return false;
    }
}
