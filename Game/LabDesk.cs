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
    static Rect2 Node(int id)=>new(166+id%Topics.Row*153,170+id/Topics.Row*67,145,56);
    void Tree(){
        Panel(32,151,1216,546);
        var a=w.Me;var lab=a.Lab;int advice=w.SuggestTopic(a);
        if(topic<0)topic=lab.Plan.Count>0?lab.Plan[0]:advice>=0?advice:0;
        for(int b=0;b<Topics.Branches.Length;b++){
            int y=170+b*67;R(48,y+4,4,48,BranchTint[b]);
            T(Topics.Branches[b],60,y+17,16,ink);Para(BranchAbout[b],60,y+35,104,12,dim);
        }
        // Lines inside a branch are always there. Lines between branches appear for the chosen study.
        for(int id=0;id<Topics.All.Length;id++)foreach(int need in Topics.All[id].Needs){
            bool own=need/Topics.Row==id/Topics.Row,lit=topic==id;
            if(!own&&!lit)continue;
            var from=Node(need);var to=Node(id);var color=lit?gold:lab.Knows(need)?new Color("3d6f69"):edge;
            if(own&&need==id-1)DrawLine(new(from.End.X,from.GetCenter().Y),new(to.Position.X,to.GetCenter().Y),color,lit?3:2);
            else if(own){
                float top=from.Position.Y-5;DrawLine(new(from.GetCenter().X,from.Position.Y),new(from.GetCenter().X,top),color,lit?3:2);
                DrawLine(new(from.GetCenter().X,top),new(to.GetCenter().X,top),color,lit?3:2);DrawLine(new(to.GetCenter().X,top),new(to.GetCenter().X,to.Position.Y),color,lit?3:2);
            }else{
                bool down=to.Position.Y>from.Position.Y;var start=new Vector2(from.GetCenter().X,down?from.End.Y:from.Position.Y);var end=new Vector2(to.GetCenter().X,down?to.Position.Y:to.End.Y);
                float mid=down?end.Y-5:end.Y+5;
                DrawLine(start,new(start.X,mid),color,3);DrawLine(new(start.X,mid),new(end.X,mid),color,3);DrawLine(new(end.X,mid),end,color,3);
            }
        }
        for(int id=0;id<Topics.All.Length;id++)TopicCard(id,advice==id);
        TopicDetail();LabCard();
    }
    void TopicCard(int id,bool advised){
        var a=w.Me;var lab=a.Lab;var item=Topics.All[id];var box=Node(id);int x=(int)box.Position.X,y=(int)box.Position.Y,place=lab.Plan.IndexOf(id);
        bool known=lab.Knows(id),needs=item.Needs.All(lab.Knows),ripe=w.Now>=w.Earliest(id),early=w.Now<w.OpenSince(id);
        Box(x,y,145,56,known?new("193a39"):place==0?new("33301f"):needs&&ripe?new("24354c"):coal,topic==id?ink:place>=0?gold:box.HasPoint(pointer)?dim:known?new("2f6660"):edge,7);
        // Two lines at most. Names are chosen to fit.
        string line="",rest="";
        foreach(var word in item.Name.Split(' ')){string longer=line==""?word:line+" "+word;if(rest==""&&Wide(longer,13)<=128)line=longer;else rest=rest==""?word:rest+" "+word;}
        var color=known?cyan:needs&&ripe||place>=0?ink:dim;
        Fit(line,x+9,y+(rest==""?22:17),130,13,color);if(rest!="")Fit(rest,x+9,y+32,130,13,color);
        string state=known?w.First(id)?.Firm==a.Name?"✓ открыли вы":"✓ изучено":place==0?"ещё "+Often(w.MonthsLeft(a,id)):place>0?"в очереди: "+(place+1):!ripe?"с "+MonthGen(w.Earliest(id)):!needs?"закрыто":early?"опередить всех":Often(w.MonthsLeft(a,id));
        Fit(state,x+9,y+49,130,12,known?new("6fbfae"):place>=0?gold:needs&&ripe&&early?gold:dim);
        if(!known&&lab.Part[id]>.01){R(x+4,y+53,137,2,edge);R(x+4,y+53,(float)(137*lab.Part[id]),2,gold);}
        if(advised){DrawCircle(new(x+136,y+9),7,gold);DrawString(f,new(x+133,y+14),"!",HorizontalAlignment.Left,-1,13,navy);}
        Link(box,item.Name,()=>topic=id);
        Tip(x,y,145,56,(advised?"Совет инженера. ":"")+item.Gives);
    }
    static string MonthGen(int time){var d=Origin.AddMinutes(time);return MonthNames[d.Month-1]+" "+d.Year;}
    void TopicDetail(){
        var a=w.Me;var lab=a.Lab;int id=topic;var item=Topics.All[id];var tint=BranchTint[id/Topics.Row];
        R(48,508,1184,1,edge);
        bool known=lab.Knows(id),early=w.Now<w.OpenSince(id),ripe=w.Now>=w.Earliest(id);int place=lab.Plan.IndexOf(id);
        T(item.Name,56,534,21,ink);T(Topics.Branches[id/Topics.Row],70+Wide(item.Name,21),534,15,tint);
        int y=Para(item.Gives,56,558,735,16,cyan);
        y=Para(item.Story+" "+(w.Now>=item.Paper?"Опубликовано: ":"По истории выйдет: ")+MonthYear(item.Paper)+".",56,y,735,14,dim);
        var first=w.First(id);string block=w.StudyBlock(a,id);
        if(known){
            Fit(first?.Firm==a.Name?first.Opened>0?"Вы открыли это раньше всех и опубликовали статью.":w.CanReveal(a,id)?"Вы открыли это раньше всех. Соперники пока не знают, как это сделать.":"Вы открыли это раньше всех в мире.":"Изучено "+LongDate(lab.Done[id])+".",56,y+3,735,15,ink);
            if(w.CanReveal(a,id)){int at=Primary("Опубликовать статью",56,636,()=>{w.Reveal(a,id);note="Статья вышла. О вас заговорили.";});T("Слава +10, но метод получат все.",at+6,659,15,dim);T("Если молчать, фора продлится до "+MonthGen(item.Paper)+".",at+6,679,15,dim);}
            return;
        }
        var missing=item.Needs.Where(n=>!lab.Knows(n)).ToArray();
        string when=!ripe?$"Наука дорастёт до этого {DayOf(w.Earliest(id))} {Origin.AddMinutes(w.Earliest(id)).Year} года.":missing.Length>0?"Сначала нужно: "+string.Join(", ",missing.Select(n=>"«"+Topics.All[n].Name+"»"))+".":
            early?$"Статьи ещё нет: работы больше, зато вы можете стать первыми в мире. {Often(w.MonthsLeft(a,id))}, около {Cash(w.StudyCost(a,id)/100*100)}.":
            $"Займёт {Often(w.MonthsLeft(a,id))} и около {Cash(w.StudyCost(a,id)/100*100)}."+(World.Points(1)>0&&w.Effort(id)<1.5*item.Work?" Метод уже всем известен, поэтому дешевле.":"");
        Fit(when,56,y+3,735,15,early&&ripe&&missing.Length==0?gold:ink);
        if(missing.Length>0&&place<0){
            int need=missing[0];while(Topics.All[need].Needs.FirstOrDefault(n=>!lab.Knows(n),-1) is >=0 and var deeper)need=deeper;
            Primary("Начать с «"+Topics.All[need].Name+"»",56,636,()=>topic=need);return;
        }
        if(place==0){Second("Остановить",56,636,()=>{w.Drop(a,id);note="Сделанная часть работы сохранилась.";});return;}
        int next=56;
        if(block==""&&missing.Length==0)next=Primary(lab.Plan.Count==0?"Изучать":"Изучать сейчас",next,636,()=>{if(w.Research(a,id,true))note="Лаборатория взялась за дело.";});
        if(place>0)Second("Убрать из очереди",next,636,()=>w.Drop(a,id));
        else if(block==""&&lab.Plan.Count is >0 and <4)Second("В очередь",next,636,()=>w.Research(a,id));
    }
    void LabCard(){
        var a=w.Me;var lab=a.Lab;
        Box(812,520,420,168,coal,edge);
        int now=lab.Plan.Count>0?lab.Plan[0]:-1,branch=(now>=0?now:topic)/Topics.Row;
        Fit(now<0?"Лаборатория простаивает":"Сейчас: "+Topics.All[now].Name,828,546,388,17,now<0?gold:ink);
        if(now>=0){Meter(828,555,388,lab.Part[now]*100,100,gold);T($"Осталось {Often(w.MonthsLeft(a,now))}, {Cash(w.LabCost(a,now))} в месяц",828,581,14,dim);}
        else T("Выберите исследование на схеме.",828,572,14,dim);
        double speed=w.Speed(a,branch);var best=a.Team.Where(c=>!c.Leaving).OrderByDescending(c=>w.Hands(c.Person,branch)).FirstOrDefault();
        Fit($"Скорость {One(speed*World.Paces[lab.Pace].Speed)}: основатели 4"+(best!=null?$", {best.Person.Name} {One(w.Hands(best.Person,branch))}":"")+(a.Team.Count>1?" и другие":""),828,603,388,14,dim);
        Tip(820,588,404,20,$"Ветке «{Topics.Branches[branch]}» лучше всего помогает {new[]{"исследователь","инженер ML","аналитик данных"}[Topics.Expert[branch]]}.");
        for(int i=0;i<3;i++){int k=i;Button(World.Paces[i].Name,828+i*88,614,82,32,()=>w.SetPace(a,k),lab.Pace==i,!w.Over);
            Tip(828+i*88,614,82,32,new[]{"Медленно, зато работа обходится на 15 % дешевле.","Обычная скорость и цена.","В полтора раза быстрее, но каждая единица работы в полтора раза дороже."}[i]);}
        Button("Команда",1096,614,120,32,()=>OpenScience(0));
        T("Слава",828,674,14,dim);Meter(880,667,160,lab.Fame,100,cyan);T($"{lab.Fame:F0} из 100",1052,674,14,dim);
        Tip(820,655,404,30,"Славу дают рекорды и статьи. С ней новые клиенты доверяют сразу, а специалисты охотнее идут к вам.");
        Tip(1096,614,120,32,"Нанятые специалисты ускоряют исследования. Подбирайте их под ветку.");
    }
    void Discoveries(){
        T("Кто открыл раньше статьи",846,199,20,ink);
        var list=w.Found.OrderByDescending(d=>d.At).Take(8).ToArray();int y=236;
        if(list.Length==0)Para("Пока никто не опередил науку. Исследование можно начать за год до статьи.",846,y,380,16,dim);
        foreach(var d in list){
            Fit(Topics.All[d.Id].Name,846,y,376,16,d.Firm==w.Me.Name?cyan:ink);
            Fit($"{d.Firm}, {MonthYear(d.At)}"+(d.Opened>0?", статья опубликована":""),846,y+21,376,14,dim);y+=52;
        }
    }

    // Records, the arch-rival and the way to beat it.
    bool racing;
    int report=-1;
    void ShowRace(){Go(12);racing=true;}
    void RaceDesk(){
        var a=w.Me;var open=Enumerable.Range(0,Niches.Skills.Length).Where(i=>Niches.SkillEra[i]<=w.Era()).ToArray();
        Panel(32,151,800,546);Panel(848,151,400,546,true);
        T("Чья модель сильнее",57,190,22,ink);
        T("Сила лучшей модели каждой студии. Золотом отмечен мировой рекорд.",57,216,15,dim);
        int step=Math.Min(104,560/open.Length),left=252;
        for(int k=0;k<open.Length;k++)Fit(open[k]==0?"Разбор":Niches.Skills[open[k]],left+k*step,250,step-8,14,dim);
        var firms=w.Firms.Where(f=>!f.Closed&&(f==a||f.Nets.Count>0)).OrderByDescending(w.Records).ThenByDescending(f=>open.Sum(s=>w.Best(f,s))).ToArray();
        int y=268;
        foreach(var firm in firms){
            bool foe=w.Nemesis==firm.Name;
            Box(48,y,768,42,firm==a?new("193a39"):coal,foe?gold:edge);
            Fit(firm.Name,62,y+(foe?20:27),176,foe?16:17,firm==a?cyan:ink);if(foe)T("главный соперник",62,y+36,12,gold);
            for(int k=0;k<open.Length;k++){
                double best=w.Best(firm,open[k]);bool record=w.Crowns[open[k]]?.Firm==firm.Name;
                if(record)Box(left-6+k*step,y+8,54,26,gold,gold,6);
                string v=best<=0?"—":Force(best);DrawString(f,new(left+k*step,y+27),v,HorizontalAlignment.Left,-1,16,record?navy:best<=0?edge:ink);
                if(best>0)Tip(left-8+k*step,y,step-4,42,(firm.Nets.Where(n=>n.Power!=null).MaxBy(n=>n.Power[open[k]])?.Name??"")+(record?": рекорд с "+MonthGen(w.Crowns[open[k]].Since):""));
            }
            y+=48;
        }
        if(a.Nets.Count==0)T("Ваших моделей здесь пока нет. Создайте первую.",57,y+20,16,gold);
        y=Math.Max(y+22,626);
        T($"Победа в гонке: три рекорда из шести в конце {w.LastYear} года. Сейчас у вас {w.Records(a)}.",57,Math.Min(y,652),16,w.Records(a)>=3?cyan:ink);
        Meter(57,Math.Min(y,652)+12,750,w.Records(a),3,gold);
        var enemy=w.Foe();
        if(enemy==null){
            T("Выберите главного соперника",868,192,20,ink);
            Para("Обгоните его модель, и часть его репутации перейдёт к вам. Он будет стараться вернуть рекорд.",868,218,360,15,dim);
            y=286;
            foreach(var firm in w.Firms.Skip(1).Where(f=>!f.Closed)){
                var habit=Rivals.Find(firm.Name);var box=new Rect2(862,y,372,52);
                Box(862,y,372,52,box.HasPoint(pointer)?new("222e42"):panel,box.HasPoint(pointer)?gold:edge);
                T(firm.Name,878,y+22,17,ink);Fit(habit?.Title??"",878,y+43,340,14,dim);
                Link(box,"Соперник: "+firm.Name,()=>w.Challenge(firm.Name));Tip(862,y,372,52,habit?.Habit??"");y+=58;
            }
            if(w.Nemesis!=null)Para($"{w.Nemesis} больше нет на рынке. Можно выбрать нового соперника.",868,Math.Max(y+12,640),360,14,gold);
            return;
        }
        T("Вы против "+enemy.Name,868,192,20,ink);
        int ahead=open.Count(s=>w.Best(a,s)>w.Best(enemy,s));int below=Para(Rivals.Find(enemy.Name)?.Habit??"",868,216,360,14,dim);
        T($"Вы впереди: {ahead} из {open.Length}",868,below+10,17,ahead*2>open.Length?cyan:gold);
        y=below+44;
        foreach(int s in open){
            double mine=w.Best(a,s),theirs=w.Best(enemy,s),most=Math.Max(80,Math.Max(mine,theirs));
            float Len(double v)=>v<=0?0:(float)(200*Math.Clamp((v-50)/(most-50),.04,1));
            T(Niches.Skills[s],868,y,15,ink);
            R(990,y-13,200,6,edge);R(990,y-13,Len(mine),6,cyan);R(990,y-4,200,6,edge);R(990,y-4,Len(theirs),6,gold);
            T(mine<=0?"—":Force(mine),1198,y-7,13,cyan);T(theirs<=0?"—":Force(theirs),1198,y+6,13,gold);y+=38;
        }
        // The cheapest record to take back is the smallest gap.
        var goal=open.Where(s=>w.Best(enemy,s)>=w.Best(a,s)&&w.Best(enemy,s)>0).OrderBy(s=>w.Best(enemy,s)-w.Best(a,s)).DefaultIfEmpty(-1).First();
        if(goal>=0)Para(w.Best(a,goal)<=0?$"У вас ещё нет модели с умением «{Niches.Skills[goal]}».":$"Ближе всего реванш в умении «{Niches.Skills[goal]}»: не хватает {Count(Math.Max(1,World.Points(w.Best(enemy,goal))-World.Points(w.Best(a,goal))),"балла","баллов","баллов")}.",868,y+10,360,15,gold);
        else Para("Вы впереди во всём. Держите темп: он готовит ответ.",868,y+10,360,15,cyan);
        if(w.Firms.Skip(1).Any(f=>f!=enemy&&w.NemesisBlock(f.Name)==""))Button("Сменить соперника",868,584,190,36,()=>w.Nemesis=null);
        Button(goal>=0?"Создать модель и обойти":"Создать новую модель",862,634,372,50,()=>StartMaker(ForRecord,goal>=0?1<<goal:0),true,!w.Over&&w.Period<w.Months-1);
    }
    // What came out of a training: strength, places, lessons and the next step.
    static string Capital(string s)=>s==""?s:char.ToUpper(s[0])+s[1..];
    void OpenReport(int id){Go(12);report=id;w.Me.Fresh=-1;}
    void ReportDesk(){
        var a=w.Me;if(report>=a.Nets.Count){report=-1;return;}
        var net=a.Nets[report];var ids=Skills(net.Plan.Skills);
        Panel(32,151,1216,546);
        T(net.Name,57,200,30,ink);
        Fit($"{Niches.Sizes[net.Plan.Size].Name} модель{(net.Plan.Kind==1?", копия большой":net.Plan.Kind==2?", на открытой основе":"")}. Готова {LongDate(Month(net.Made))}.",57,230,560,16,dim);
        int gold1=ids.Count(s=>w.Crowns[s]?.Model==net.Name&&w.Crowns[s]?.Firm==a.Name);
        if(gold1>0){string text=gold1==1?"Мировой рекорд":"Мировых рекордов: "+gold1;int width=Wide(text,18)+40;Box(1224-width,172,width,40,gold,gold,8);DrawString(f,new(1244-width,199),text,HorizontalAlignment.Left,-1,18,navy);}
        T("Сила по умениям",57,276,18,ink);T("Белая черта — прогноз",330,276,14,dim);
        int y=306;
        foreach(int s in ids){
            var board=w.Ranking(s);double most=Math.Max(board.Length>0?board[0].Power:0,net.Power[s]);
            float Len(double v)=>(float)(240*Math.Clamp((v-50)/(most-50),.03,1));
            int place=1+board.Count(p=>p.Firm!=a&&p.Power>net.Power[s]);
            T(Niches.Skills[s],57,y,17,ink);R(200,y-12,240,12,edge);R(200,y-12,Len(net.Power[s]),12,place==1?gold:cyan);
            if(net.Promise!=null&&net.Promise.Length>s&&net.Promise[s]>0)R(199+Len(net.Promise[s]),y-16,3,20,ink);
            T(Force(net.Power[s]),456,y,18,place==1?gold:ink);T(place+"-е место",512,y,16,dim);y+=36;
        }
        R(640,252,1,350,edge);
        T("Что мы узнали",668,276,18,ink);int line=306;
        foreach(var text in w.Review(a,net)){DrawCircle(new(674,line-5),4,gold);line=Para(text,688,line,530,16,ink)+8;}
        var suits=w.Serves(net).Where(i=>!w.Over).ToArray();
        y=Math.Max(y+10,520);
        T("Где пригодится",57,y,18,ink);
        Para(suits.Length>0?Capital(NicheNames(suits))+(ids.Contains(0)?", а также заказы и продукты.":"."):ids.Contains(0)?"Заказы и продукты для компаний. В нишах эта модель пока слабовата.":"Клиенты уже ждут большего. Модель даёт опыт и имя, но продать её трудно.",57,y+26,560,16,suits.Length>0||ids.Contains(0)?cyan:gold);
        int id=report,at=57;
        if(suits.Length>0)at=Primary("Назначить цену и продавать",at,628,()=>{ShowNiches(suits.OrderBy(k=>a.Listings.Any(l=>l.Niche==k)).First());offerNet=id;if(a.Listings.All(l=>l.Niche!=niche))offerPrice=Suggested();});
        else if(ids.Contains(0)&&w.Period<w.Months-1)at=Primary("Продавать компаниям",at,628,()=>Go(4));
        at=Second("Гонка моделей",at,628,ShowRace);
        if(!w.Over&&w.Period<w.Months-1)Second("Сделать лучше",at,628,()=>{int skills=net.Plan.Skills,tone=net.Plan.Tone;Go(12);making=true;quick=false;makerTab=0;draft=w.Advise(a,new(Math.Min(2,net.Plan.Size),skills,tone),2);if(w.RecipeBlock(a,draft)!="")draft=w.Advise(a,new(1,skills,tone),2);});
    }

    string LabGuide()=>page==10?"Исследования|Каждое открытие меняет ваши модели: даёт силу, скидку или новый выбор в конструкторе.|Начните раньше даты статьи, и сможете стать первыми в мире. Чужие методы изучать дешевле.":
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
