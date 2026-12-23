using Godot;
using Singularity;
using Talent=Singularity.Skills;
using System;
using System.Linq;
using System.Collections.Generic;

// Scenarios that press what a player reads on the screen, and pictures of any moment of a campaign. Started by Tools/ui-tests.sh.
public partial class Main {
    async void StudioTest(){
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        await Press("Модели");await Press("Быстрая модель");await Press("Подсказки при наборе");await Sees("");Expect(aim==1&&plan.Share(Knobs.Books)>.4,"the engineer reads books for a keyboard");
        await Press("Открыть в конструкторе");Expect(shelf==2,"the maker opens");
        await Press("Устройство");await Press("Глубина");int deep=plan.Set[Knobs.Depth];await PressLast("›");Expect(plan.Set[Knobs.Depth]==deep+1,"one step deeper");
        await Press("Закрепить");Expect(held[Knobs.Depth],"a lock");await Press("Запомнить вариант");Expect(versions.Count==1,"a version");
        await Press("Глубина → 6 слоёв");Expect(plan.Set[Knobs.Depth]==0,"a click on the curve");await Press("Вариант Б");Expect(plan.Set[Knobs.Depth]==deep+1,"back to the version");
        await Press("Цена ответа");Expect(Gauge()==Price,"another figure");await Press("Обучение");await Press("Способ обучения");await Press("Adam");Expect(plan.Set[Knobs.Optimizer]==0,"a technology");
        await Press("Темп");await Press("Пробный запуск");Expect(Us.Trial.Count==1,"a trial");
        await Press("Доводка");await Press("Размышления");await Press("Чувства");await Press("Выпуск");await Press("Тексты");
        await Press("Подобрать за меня");Expect(plan.Set[Knobs.Depth]==deep+1&&plan.Set[Knobs.Optimizer]==1,"the engineer respects the lock");
        await Press("Начать обучение");Expect(Us.Project!=null,"training");
        await Press("Быстрая модель");await Press("Мягче");Expect(Us.Rescue==1,"what to do after a setback");
        for(int i=0;i<12&&Us.Project!=null;i++)await Press("Месяц  ›");Expect(Us.Models.Count==1&&Us.Known[Knobs.Pace]>.3,"a model and a trial are ready");
        await Press("Мои модели");await Press("Открыть в конструкторе");Expect(plan.Same(Us.Models[0].Design),"a model becomes a plan");
        await Press("Мои модели");await Press("Сделать потомка");await Press("Сменить форму");await Press("Дообучить");await Press("Дообучить: Общение");Expect(kin==1&&lesson==Talent.Talk,"lessons of talk");await Press("Начать");Expect(Us.Project?.Kind==Origin.Tuned&&kin==0,"extra lessons");
        await Press("Месяц  ›");Expect(Us.Models.Count==2&&Us.Models[1].Scores[Talent.Talk]>Us.Models[0].Scores[Talent.Talk],"a descendant talks better");
        await Press("Наука");await Press("Выпуск");await Press("Обучение");Expect(branch==3,"a branch");var idea=Science.Studies.First(x=>!g.Published(x.Code)&&g.StudyBlock(Us,x)==""&&g.Studios.All(q=>!q.Has(x.Code)));await Press(Knobs.Groups[idea.Branch]);await Press(idea.Name);await Press("Изучать сейчас");Expect(Us.Queue[0]==idea.Code,"the lab has work");
        await Press("Лаборатория");await Slide(.5f);Expect(Math.Abs(Us.Trials()-.3)<.03,"share of the lab "+Us.Trials());await Press("Вы сами");Expect(!Us.Helper,"own choice of studies");await Press("Скрывать");Expect(Us.Hide,"discoveries are kept");await Press("Публиковать");Us.Reached[idea.Code]=.9999;await Press("Месяц  ›");
        Expect(g.Papers[idea.Code].Studio==Us.Name&&Us.Fame==1,"a publication without a question");await Press("Открытия мира");await Press("Ваша студия");await Press(idea.Name);Expect(study==idea.Code&&shelf==0,"from a publication to the tree");
        await Press("Рынок");await Press("Подсказки при наборе");await Slide(.4f);await Press("Начать продавать");Expect(Us.Offers.Count==1,"an offer");
        await Press("Месяц  ›");await Press("Месяц  ›");Expect(Us.Pages[^1].Income>0,"clients pay");
        await Press("Мощность");await Slide(.5f);await Slide(.4f,1);Expect(Math.Abs(Us.Train-.5)<.03&&Math.Abs(Us.Serve-.4)<.03,"the pool is divided "+Us.Train+" "+Us.Serve);
        await Press("Серверы");await Press("DGX-1");await Press("Купить");await Press("Подтвердить");Expect(Us.Coming.Count==1,"a server is ordered");
        await Press("Облако");await Slide(.6f);Expect(Us.Rented>0,"rent "+Us.Rented);await Slide(0);Expect(Us.Rented==0,"no rent");
        await Press("Финансы");await Press("Инвесторы");await Press("Продать");await Press("Подтвердить");Expect(Us.Rounds==1,"investors");
        await Press("Мощность");await Press("Места");await Press("Серверный зал");await Press("Построить");await Press("Подтвердить");Expect(Us.Building.Count==1,"building");
        await Press("Статистика");foreach(string group in Measures.All.Where(g.Shown).Select(m=>m.Group).Distinct()){await PressLast(group);Expect(Measures.Find(statCode).Group==group,group);}
        await Press("Студии");await Press("Google");Expect(rivalAt==g.Studios.FindIndex(s=>s.Name=="Google"),"card of a rival");
        await Press("График: Весь пул");Expect(shelf==0&&statCode=="pf"&&litFirm==rivalAt,"from a figure to its chart");await Press("Все модели");await Press("Чувства");await Press("Сортировка: Картинки");Expect(sortBy=="test"+Talent.Sight,"sorted by a test");await Press("Обзор");
        await Press("Модель: "+Us.Models[0].Name);await Press("Сравнить с другой");await Press("Модель: "+g.Studios[1].Models[^1].Name);Expect(pinnedKey==Us.Models[0]&&chosenKey==g.Studios[1].Models[^1],"two models side by side");await Press("Убрать сравнение");
        await Press("Кто где продаёт");await Press("Подсказки при наборе");Expect(hall==1&&nicheAt==1,"from the table to the niche");await Press("Статистика");await Press("Кто где продаёт");
        int month=g.Month;g.Month=60;await Press("Картинки и речь");Expect(shareGroup==1,"another group of niches");await Press("Каталоги магазинов");Expect(hall==1&&shelf==1,"its niche");g.Month=month;await Press("Статистика");await Press("Кто что изучил");await Press("Обучение");await Press("Работа: Числа BF16");Expect(branch==3&&study=="bf16","a row of the studies");await Press("Открыть в «Науке»");Expect(hall==ScienceHall&&study=="bf16","from the table to the tree");await Press("Статистика");await Press("Хроника");await Press("Рынок и техника");Expect(newsOf==-2,"news of the market");await Press("Главная");
        preview=false;SaveStudio();preview=true;string kept=g.Encode();Expect(LoadStudio()&&g.Encode()==kept,"save and load");
        // Tools and open models, in a later year.
        StudioPreview(["month75"]);await Press("Рынок");await Press("Чат-помощник");await Press("Инструменты модели");var chat=Us.Offers.Find(o=>o.Niche==nicheAt);
        Expect(kit.Contains("recall")&&!kitHand,"the engineer has chosen tools");await Press("Инструмент: Память о собеседнике");Expect(!kit.Contains("recall")&&kitHand,"a tool is off");await Press("Сохранить предложение");Expect(!chat.Kit.Contains("recall")&&chat.Hand,"the choice is kept");
        await Press("Подобрать инструменты");await Press("Сохранить предложение");Expect(chat.Kit.Contains("recall")&&!chat.Hand,"back to the engineer");
        await Press("Модели");await Press("Инструменты");await Press("Память о собеседнике");Expect(Tools.All[toolAt].Code=="recall","card of a tool");await Press("Чат-помощник");Expect(hall==1&&bench,"from a tool to its niche");
        await Press("Модели");await Press("Открытые модели");await Press("Qwen3");int had=Us.Models.Count;await Press("Взять за основу");Expect(Us.Models.Count==had+1&&Us.Models[^1].Owner=="Alibaba","a base");
        var mine=Us.Models[had-1];await Press(mine.Name);await Press("Открыть миру");await Press("С условиями");await Press("Открыть модель");await Press("Подтвердить");Expect(mine.Open==Licence.Terms&&kin==0,"an open model");
        await Press("Месяц  ›");Expect(mine.Fans>0,"developers");
        GD.Print("Model, niche, pool, servers, cloud, investors, building and save: "+ok);GetTree().Quit(ok?0:1);
    }
    // The first screen, names, keys, help, a new campaign, saves of a broken disk and the last month.
    async void StartTest(){
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        void Type(string text){foreach(char c in text)_Input(new InputEventKey{Unicode=c,Pressed=true});}
        void Hit(Key key)=>_Input(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
        g=null;Welcome();SaveStudio();Expect(!LoadStudio()&&opening,"nothing to load at the first start");
        await Press("Обычный");Type("OpenAI");Hit(Key.Enter);Expect(opening,"a rival's name is refused");for(int i=0;i<6;i++)Hit(Key.Backspace);
        Type("Дальний  свет");await Press("Скромный");await Press("Настройки");await Press("Готово");preview=false;Hit(Key.Enter);
        Expect(!opening&&Us.Name=="Дальний  свет"&&Us.Cash==Starts[0].Cash&&FileAccess.FileExists(StudioPath),"a campaign begins and is saved");preview=true;
        Hit(Key.M);Expect(g.Month==1,"M goes to the next month");Hit(Key.Space);Expect(pace>0,"time runs");Hit(Key.F1);Expect(guide&&pace==0,"help stops the time");await Sees("");Hit(Key.Escape);Expect(!guide,"help closed");
        await Press("Меню");await Press("Название:");for(int i=0;i<20;i++)Hit(Key.Backspace);Type("Маяк");Hit(Key.Space);Expect(pace==0,"keys go to the text");await Press("Сохранить");
        Expect(Us.Name=="Маяк"&&g.Notes.Any(n=>n.Studio=="Маяк")&&g.Notes.All(n=>n.Studio!="Дальний  свет"),"a new name reaches the news");
        await Press("Меню");await Press("Новая партия");Expect(opening&&nameDraft=="Маяк","the first screen again");await Press("Вернуться в партию");Expect(!opening&&g.Month==1,"the old campaign waits");
        preview=false;SaveStudio();SaveStudio();using(var file=FileAccess.Open(StudioPath,FileAccess.ModeFlags.Write))file.StoreString("{broken");Expect(LoadStudio()&&Us.Name=="Маяк","a broken save leads to its copy");preview=true;
        while(!g.Over){Us.Cash=Math.Max(Us.Cash,5_000_000);g.Step();}OpenHall(0);await Sees("");Expect(await Sees("Новая партия"),"results after the last month");await Press("Мировых рекордов");Expect(hall==5&&statCode=="records","from the results to a chart");
        GD.Print("First screen, names, help, saves and results: "+ok);GetTree().Quit(ok?0:1);
    }
    // Walks through every hall and tab at several moments: each must open, have help, stay inside the window and keep its buttons apart.
    async void TabsTest(){
        bool ok=true;int seen=0;var window=new Rect2(-192,0,1472,768);
        void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        void Hit(Key key)=>_Input(new InputEventKey{Keycode=key,Pressed=true});
        async System.Threading.Tasks.Task Look(string where){
            await Sees("");await Sees("");seen++;
            foreach(var (box,name) in named)Expect(window.Encloses(box),$"{where}: «{name}» leaves the window {box}");
            for(int i=0;i<named.Count;i++)for(int k=i+1;k<named.Count;k++){
                var common=named[i].box.Intersection(named[k].box);
                if(common.Size.X>3&&common.Size.Y>3)Expect(false,$"{where}: «{named[i].name}» covers «{named[k].name}»");
            }
        }
        async System.Threading.Tasks.Task Walk(string when){
            for(int i=0;i<Rail.Length;i++){
                OpenHall(0);Hit(Key.Key1+i);Expect(hall==Rail[i],$"{when}: key {i+1}");
                for(int k=0;k<Halls[hall].Tabs.Length;k++){Expect(shelf==k&&Lessons.ContainsKey(Halls[hall].Tabs[k]),$"{when}: {Halls[hall].Tabs[k]}");await Look($"{when}, {Halls[hall].Tabs[k]}");Hit(Key.Right);}
                Expect(shelf==0,$"{when}: arrows go round");
            }
        }
        await Walk("2019");
        menu=true;await Look("menu");menu=false;guide=true;await Look("help");guide=false;settings=true;await Look("settings");settings=false;
        foreach(int month in new[]{30,60,100,Dates.Last}){StudioPreview(["month"+month]);await Walk(Dates.Name(month));}
        Welcome();await Look("the first screen");
        GD.Print($"Halls, tabs, keys and menu, {seen} screens: "+ok);GetTree().Quit(ok?0:1);
    }
    async void SoundTest(){
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        foreach(string name in Tunes)Expect(Sound(name)?.GetLength()>60,"tune "+name);
        foreach(string name in new[]{"click","month","money","ready","record","era","bad","win"})Expect(Sound(name)?.GetLength() is >0 and <6,"signal "+name);
        preview=false;PlayMusic(2);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);Expect(music.Playing,"music plays");
        await Press("Меню");await Press("Настройки");await Sees("");
        var bars=hit.Where(h=>h.box.Size.Y==36).Select(h=>h.box).ToArray();ClickAt(new(bars[0].Position.X+14,bars[0].GetCenter().Y));Expect(musicLevel==0,"music off");
        PlayMusic(.1f);Expect(!music.Playing,"music stops");await Sees("");
        ClickAt(new(bars[1].End.X-14,bars[1].GetCenter().Y));Expect(signalLevel==100,"signals at full volume");await Press("Готово");
        musicLevel=33;signalLevel=33;OpenAudio();Expect(musicLevel==0&&signalLevel==100,"settings are kept");
        StepStudio();Expect(signals.Playing,"a month is heard");
        Expect(Heard([new(1,Us.Name,"Модель «А» готова.")])=="ready"&&Heard([new(1,Us.Name,"Первое в мире открытие: «Б».")])=="record"&&Heard([])=="month","news have their own signals");
        preview=true;GD.Print("Tunes, signals and settings: "+ok);GetTree().Quit(ok?0:1);
    }
    // Text must stay readable in both themes, and the chosen theme is kept.
    async void ThemeTest(){
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        await Press("Меню");await Press("Настройки");await Press("Тёмная");Expect(dusk,"dark theme");await Press("Готово");
        foreach(bool dark in new[]{true,false}){
            UseTheme(dark);
            foreach(var (name,text,back) in new[]{("ink on a panel",ink,panel),("ink on paper",ink,paper),("ink on the chosen row",ink,pick),("notes on a panel",dim,panel),("notes on the bar",dim,bar),("notes on the chosen row",dim,pick),
                ("good",cyan,panel),("bad",gold,panel),("a button",white,copper),("a link",copper,panel)})Expect(Contrast(text,back)>=4.5,$"{(dark?"dark":"light")}: {name} {Contrast(text,back):F1}");
            foreach(var tint in Series.Append(second).Append(mark))Expect(Contrast(tint,panel)>=3,$"{(dark?"dark":"light")}: line {tint.ToHtml(false)} {Contrast(tint,panel):F1}");
        }
        preview=false;UseTheme(true);KeepSettings();UseTheme(false);OpenAudio();Expect(dusk,"the theme is kept");preview=true;
        GD.Print("Both themes: "+ok);GetTree().Quit(ok?0:1);
    }
    // Screens for a look at a later year, played by the same careful player as in the tests.
    void StudioPreview(string[] args){
        BeginStudio(World.Create(73));
        int until=args.Where(a=>a.StartsWith("month")).Select(a=>int.Parse(a[5..])).DefaultIfEmpty(0).First();
        while(g.Month<until&&!g.Over){
            if(Us.Cash<10*g.Payroll(Us)||g.Month-Us.LastRound>=14)g.Raise(Us,.12);
            Bot.Learn(g,Us,Enumerable.Repeat(1.0,Talent.Count).ToArray(),3);Bot.Trade(g,Us,1);Bot.Grow(g,Us,.65);g.Step();
        }
        foreach(var a in args){if(a.StartsWith("hall"))OpenHall(a[4]-'0',a.Length>5?a[5]-'0':0);}
        if(args.Contains("free"))Us.Project=null;if(args.Contains("menu"))menu=true;if(args.Contains("help"))guide=true;if(args.Contains("settings"))settings=true;if(args.Contains("welcome"))Welcome();if(args.Contains("pair")){pinnedKey=Us.Models[^1];chosenKey=g.Studios[1].Models[^1];}foreach(var a in args)if(a.StartsWith("view"))traitView=new[]{"Обзор","Устройство","Умения","Тексты","Чувства","Работа","Рынок"}[a[4]-'0'];
        nicheAt=hall==1?Us.Offers.Select(o=>o.Niche).Where(i=>GroupOf(i)==shelf).DefaultIfEmpty(Enumerable.Range(0,Market.Niches.Length).First(i=>GroupOf(i)==shelf)).Last():0;PreviewPlan(args);modelAt=Math.Max(0,Us.Models.Count-1);machineAt=Power.Newest(g.Month);
        foreach(var a in args){if(a.StartsWith("branch")){branch=a[6]-'0';study=OfBranch(branch)[int.Parse(a[7..])].Code;}if(a.StartsWith("kin"))PlanKin(a[3]-'0',Us.Models[modelAt]);}
        if(args.Contains("secret")){Us.Learn("shape");Us.Secrets.Add("shape");}
        if(args.Contains("train")&&Us.Project==null){g.Start(Us,Us.Models[^1].Design,"Проба");Us.Project.Done=Us.Project.Need*.6;}bench=args.Contains("bench");foreach(var a in args){if(a.StartsWith("tool"))toolAt=int.Parse(a[4..]);if(a.StartsWith("niche")){ShowNiche(int.Parse(a[5..]));}if(a.StartsWith("open"))openAt=int.Parse(a[4..]);}if(args.Contains("tutor")){group=3;tutor=true;}
    }
}
