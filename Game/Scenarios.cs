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
        await Press("Релиз");Expect(!await Sees("Данные")&&hall==ReleaseHall,"a step cannot be skipped");
        await Press("Глубина");int deep=plan.Set[Knobs.Depth];await PressLast("›");Expect(plan.Set[Knobs.Depth]==deep+1,"one step deeper");
        await Press("Закрепить");Expect(held[Knobs.Depth],"a lock");await Press("Запомнить вариант");Expect(versions.Count==1,"a version");
        await Press("Глубина → 6 слоёв");Expect(plan.Set[Knobs.Depth]==0,"a click on the curve");await Press("Вариант Б");Expect(plan.Set[Knobs.Depth]==deep+1,"back to the version");
        await Press("Цена ответа");Expect(Gauge()==Price,"another figure");await Press("Дальше: данные");Expect(shelf==1,"the second step");await Press("Книги");Expect(knob==Knobs.Books,"books");
        await Press("Подобрать этап");Expect(plan.Set[Knobs.Depth]==deep+1&&shelf==1,"the engineer does one step");await Press("Дальше: обучение");Expect(force,"power first");
        await Press("Инженеры релиза");Expect(hall==4&&shelf==1,"from a release to the people");await Press("Вы сами");await Slide(.5f);Expect(!Us.Crew.Auto&&Us.Crew.WantEngineers>50,"own hiring "+Us.Crew.WantEngineers);await Press("Студия");Expect(Us.Crew.Auto,"the studio hires");await Press("Релиз");await Press("Обучение");
        await Press("Темп");await Press("Пробный запуск");Expect(Us.Trial.Count==1,"a trial");await Press("Способ обучения");await Press("Adam");Expect(plan.Set[Knobs.Optimizer]==0,"a technology");await Press("Способности");Expect(byMind,"abilities");await Press("Способность: Логика");Expect(gauge==Mind+Traits.Logic,"an ability as a figure");await Press("Тесты");
        await Press("Дальше: доводка");await Press("Откроется с наукой");await Press("Размышления");await Press("Откроется с наукой");await Press("Архитектура");Expect(shelf==0,"back to an early step");await Press("Доводка");await Press("Дальше: линейка");Expect(shelf==4&&lineAuto,"the line-up");await Press("Только флагман");await Sees("");Expect(planLine.Count==0&&!lineAuto,"only the large model");await Press("Линейка: Дообучить: код");Expect(planLine.Count==1&&planLine[0] is {Kind:Origin.Tuned,Skill:Talent.Code},"work for the second team");await Press("Дальше: продажа");Expect(shelf==5,"the sale");
        await Press("Способ: API");Expect(Planned().Price[1]==0&&Planned().Price[0]>0,"no API");await Press("Способ: Подписка");Expect(Planned().Price[0]>0,"one way is always left");await Press("Способ: API");await Press("Способ: Договор");Expect(Planned().Price.Take(3).All(v=>v>0),"all ways at once");
        await Press("Вы сами");Expect(!planAuto,"own prices");await Press("Инженер");Expect(planAuto,"prices of the engineer");await Press("Инструменты");await Press("Лицензия");await Press("Лицензия: закрытая");
        await Press("Собрать всё за меня");Expect(shelf==6&&lineAuto&&plan.Set[Knobs.Depth]==deep+1&&plan.Set[Knobs.Optimizer]==1,"the engineer respects the lock");
        await Press("Новое семейство");foreach(char c in "Север")_Input(new InputEventKey{Unicode=c,Pressed=true});await Press("Сохранить");Expect(FreshName()=="Север","a name for the family");await Press("Изменить линейку");Expect(shelf==4,"back to the line-up");await Press("Только флагман");await Press("Линейка: Дообучить: код");await Press("Дальше: продажа");await Press("Дальше: запуск");Expect(shelf==6&&planLine.Count==1,"the last look");
        await Press("Начать");Expect(Us.Project?.Name=="Север"&&Us.Project.Price.Take(3).All(v=>v>0)&&hall==2&&shelf==2,"training");
        await Press("Мягче");Expect(Us.Rescue==1,"what to do after a setback");
        for(int i=0;i<30&&Us.Project!=null;i++)await Press("Месяц  ›");Expect(Us.Models.Count==1&&Us.Known[Knobs.Pace]>.3&&launching==Us.Models[0]&&pace==0,"a model is ready and asks for a release");
        await Press("Позже");Expect(launching==null&&Us.Models[0].Out<0,"the release waits");await Press("Выпустить «");await Press("Изменить цены");Expect(kin==4,"prices before the release");await Press("Выпустить");
        long cash=Us.Cash;await Press("Громкий релиз");await Press("Показать: "+Talent.Names[star]);await Press("Выпустить громко");Expect(Us.Models[0].Live&&Us.Models[0].Buzz>0&&Us.Cash<cash&&launching==null,"a loud release");
        await Press("Месяц  ›");await Press("Месяц  ›");Expect(Us.Pages[^1].Income>0&&Us.Offers.Count>0,"the model sells itself");
        await Press("Модели");await Press("Мои модели");await Press("Задачи");await Press("Задачи: Код");Expect(examAt==Talent.Code,"tasks of a test");await PressLast("Способность: Программирование");Expect(modelView==5&&mindAt==Traits.Coding,"from a test to an ability");await Press("Тесты");await Press("Цены и продажа");await Press("Вы сами");await Press("Способ: API");Expect(!Us.Models[0].Auto&&Us.Models[0].Price[1]==0,"prices of a model on sale");await Press("Снять с продажи");Expect(!Us.Models[0].Live,"off the shelf");await Press("Вернуть в продажу");await Press("Готово");
        await Press("Новый релиз на её основе");Expect(plan.Same(Us.Models[0].Design)&&hall==ReleaseHall,"a model becomes a plan");
        Expect(Us.Side?.Kind==Origin.Tuned||Us.Models.Count>1,"the second team follows the plan");halts=false;Run(true);for(int i=0;i<8&&Us.Side!=null;i++)await Press("Месяц  ›");Expect(Us.Models.Count==2&&Us.Models[1].Live&&Us.Models[1].Family=="Север"&&launching==null&&pace>0,"the second team releases by itself and nothing stops the time");halts=true;pace=0;
        await Press("Модели");await Press("Мои модели");modelAt=0;await Sees("");await Press("Сделать потомка");await Press("Сменить форму");await Press("Дообучить");await Press("Дообучить: Общение");Expect(kin==1&&lesson==Talent.Talk,"lessons of talk");await Press("Начать");Expect(Us.Side?.Kind==Origin.Tuned&&kin==0,"extra lessons");
        await Press("Поколения");await Sees("");Expect(genAt=="Север|1","a generation");await Press("Что добавить");await Press("Дообучить: рассуждения");Expect(Us.Line.Count==1,"a queue for the second team");await Press("Дообучить: рассуждения");Expect(Us.Line.Count==0,"and out of it");await Press("Дообучить: код");Expect(shelf==0&&Us.Models[modelAt].Kind==Origin.Tuned,"from its place to the model");await Press("Что улучшить");await Sees("");await Press("Покупатели");await Sees("");await Press("Итог");await Press("По месяцам");Expect(byMonths,"money by months");await Press("Поколения");await Press("Ждать меня");Expect(!Us.Ship,"releases wait for the player");await Press("Выпускать");await Press("Что учится");Expect(shownSide,"the second team at work");
        await Press("Наука");await Press("Выпуск");await Press("Обучение");Expect(branch==3,"a branch");var idea=Science.Studies.First(x=>x.From>g.Month+1&&!g.Published(x.Code)&&g.StudyBlock(Us,x)==""&&g.Studios.All(q=>!q.Has(x.Code)));await Press(Knobs.Groups[idea.Branch]);await Press(idea.Name);await Press("Изучать сейчас");Expect(Us.Queue[0]==idea.Code,"the lab has work");
        await Press("Лаборатория");await Press("Вы сами");Expect(!Us.Helper,"own choice of studies");await Press("Скрывать");Expect(Us.Hide,"discoveries are kept");await Press("Публиковать");Us.Reached[idea.Code]=.9999;await Press("Месяц  ›");
        Expect(g.Papers[idea.Code].Studio==Us.Name&&Us.Fame>0,"a publication without a question");await Press("Открытия мира");await Press("Ваша студия");await Press(idea.Name);Expect(study==idea.Code&&shelf==0,"from a publication to the tree");
        await Press("Рынок");await Press("Подсказки при наборе");await Press("Релиз для этой ниши");Expect(hall==ReleaseHall&&aim==1,"a release for a niche");
        // Cards beside the window.
        await Press("Рынок");await Press("Подсказки при наборе");await Press("Закрепить рядом");Expect(pins.Count==1,"a card of a niche");await Press("Модели");await Press("Мои модели");await Press("Закрепить рядом");await Press("Релиз");Expect(await Sees("Карточка: Подсказки при наборе")&&zoom==1,"cards stay beside the release");
        await Press("Мощность");await Press("Пул");await Press("Вы сами");await Slide(.3f);Expect(!Us.Balance&&Math.Abs(Us.Keep-.3)<.02,"sliders work in the smaller window "+Us.Keep);await Press("Автоматика");await Press("Релиз");await Press("Карточка: Подсказки при наборе");Expect(hall==1&&nicheAt==1,"from a card to its niche");
        await Press("Убрать карточку: Подсказки при наборе");await Press("Убрать карточку");Expect(pins.Count==0,"no cards");await Press("Релиз");await Press("Архитектура");int seen=named.Count;await Press("Откроется с наукой");await Sees("");Expect(unfold&&named.Count>seen,"settings of the future");await Press("Откроется с наукой");
        // Which news stop the time.
        await Press("Меню");await Press("Настройки");await Press("Настройки: Игра");await Press("Ниша");await Press("Серверы");Expect(!stops[1]&&stops[4],"news that stop the time");settings=false;
        Expect(Halts(new(1,"","",false,Topic.Servers))&&!Halts(new(1,"","",false,Topic.Niche))&&!Halts(new(1,"","")),"only the chosen news");stops[1]=true;stops[4]=false;
        await Press("2х");Expect(gear==2&&pace==2,"the second speed");await Press("5х");Expect(pace==5,"the fifth speed");await Press("Пауза");Expect(pace==0&&gear==5,"a pause keeps the speed");await Press("1х");await Press("Пауза");
        await Press("Закрыть окно");Expect(hall==0,"a window closes");await Press("Финансы");await Sees("");var grip=named.First(q=>q.name=="Передвинуть окно").box.GetCenter();
        _Input(new InputEventMouseButton{Position=grip+Position,ButtonIndex=MouseButton.Left,Pressed=true});_Input(new InputEventMouseMotion{Position=grip+Position+new Vector2(80,60),ButtonMask=MouseButtonMask.Left});_Input(new InputEventMouseButton{Position=grip+Position,ButtonIndex=MouseButton.Left,Pressed=false});
        Expect(windows[4]==new Vector2(80,60),"a window moves");await Press("Инвесторы");Expect(shelf==2,"its buttons move too");windows.Clear();
        // The map, a hall, servers and the rules of the automation.
        Us.Cash=300_000_000;await Press("Мощность");await Press("Климат");Expect(layer==1,"another layer");await Press("Штат: Техас");Expect(land=="TX","a state");await Press("Зал в аренду");await Slide(.5f);await Press("Снять зал");await Press("Подтвердить");Expect(Us.Sites.Count(x=>x.State=="TX"&&x.Kind==Plot.Hall)==1,"a hall");
        await Press("Штат: Вайоминг");await Press("Датацентр");await Slide(.3f);await Press("Начать стройку");await Press("Подтвердить");Expect(Us.Sites.Any(x=>x.State=="WY"&&x.Kind==Plot.Own&&x.Work?.MW>=5),"a data center");await Press("Отменить работы");await Press("Подтвердить");Expect(Us.Sites.All(x=>x.State!="WY"),"the work is called off");
        await Press("Запретить автоматике");Expect(Us.Policy.Avoid.Contains("WY"),"a state is closed for the rules");await Press("Разрешить автоматике");await Press("Калифорния: офис");Expect(land=="CA","from the list to the map");
        await Press("Автоматизация");await PressLast("Автоматизация");Expect(!Us.Policy.On,"by hand");await PressLast("Автоматизация");await Press("Дешёвый ток");Expect(Us.Policy.Taste==1,"what matters");await Press("Брать облако");Expect(!Us.Policy.Cloud,"no cloud");
        while(Us.Sites.First(x=>x.State=="TX").Work!=null){Us.Policy.On=false;await Press("Месяц  ›");launching=null;}await Press("Карта");await Press("Штат: Техас");int racks=Us.Sites.First(x=>x.State=="TX").Coming.Count;await Press("Купить за");await Press("Подтвердить");Expect(Us.Sites.First(x=>x.State=="TX").Coming.Count==racks+1,"servers are ordered");await Press("Расширить");Expect(job==1,"a larger hall");
        await Press("Биржа");await Press("Срок: Помесячно");await Slide(.6f);Expect(Us.Rented>0,"rent "+Us.Rented);await Slide(0);Expect(Us.Rented==0,"no rent");await Press("Срок: На год");await Slide(.4f);await Press("Подписать");await Press("Подтвердить");Expect(Us.Leases.Any(l=>!l.Out&&l.PF>0),"a contract");await Press("С начала");Expect(priceSpan==2,"the whole chart");await Press("Сдать своё");await Press("Срок: Помесячно");await Press(Us.Policy.Sell?"Не продавать свободное":"Продавать свободное");Expect(dealSide==1,"the other side");Us.Policy.Sell=Us.Policy.On=true;
        await Press("Финансы");await Press("Инвесторы");await Press("Продать");await Press("Подтвердить");Expect(Us.Rounds==1,"investors");
        long purse=Us.Cash;Us.Cash=-50_000;Us.Owes=g.Month;Us.Limit=g.Credit(Us);OpenHall(0);await Press("Вернуть долг банку");Expect(hall==4&&shelf==0,"a debt leads to the books");await Press("Проверить команду");Expect(shelf==1,"help with the expenses");
        Us.Cash=purse;Us.Owes=-1;OpenHall(4);Expect(!Poor(),"no debt");
        await Press("Статистика");foreach(string way in new[]{"Слои","Столбцы","Круг","Места","Линии"}){await Press(way);Expect(kind==way,way);await Sees("");}await Press("Гонка поколений");await Press("Поколение: Север");Expect(raceAt=="0|Север|1","a band of the race");await Press("Открыть поколение");Expect(hall==2&&shelf==1&&genAt=="Север|1","from the race to the generation");await Press("Статистика");await Press("Сила моделей");await Press("Код");Expect(task==Talent.Code,"a task");await Press("Лучшие модели");await Press("Все задачи");await Press("Тест: Знания");Expect(task==0&&taskView=="По годам","from all tasks to one");await Press("Ниши");Expect(task>=Talent.Count,"strength in a niche");await Press("Рейтинг");foreach(string group in Measures.All.Where(g.Shown).Select(m=>m.Group).Distinct()){await PressLast(group);Expect(Measures.Find(statCode).Group==group,group);}
        await Press("Студии");await Press("Google");Expect(rivalAt==g.Studios.FindIndex(s=>s.Name=="Google"),"card of a rival");
        var gem=g.Generations(g.Studios[rivalAt])[^1].Flagship;await Press("Модель студии: "+gem.Name);Expect(shelf==4&&chosenKey==gem,"from a dossier to the model");await Press("Студии");await Press("Все числа");Expect(byNumbers,"all figures of a studio");
        await Press("График: Весь пул");Expect(shelf==0&&statCode=="pf"&&litFirm==rivalAt,"from a figure to its chart");await Press("Все модели");await Press("Чувства");await Press("Сортировка: Картинки");Expect(sortBy=="test"+Talent.Sight,"sorted by a test");await Press("Обзор");
        await Press("Модель: "+Us.Models[0].Name);await Press("Сравнить с другой");await Press("Модель: "+g.Studios[1].Models[^1].Name);Expect(pinnedKey==Us.Models[0]&&chosenKey==g.Studios[1].Models[^1],"two models side by side");await Press("Убрать сравнение");
        await Press("Кто где продаёт");await Press("Подсказки при наборе");Expect(hall==1&&nicheAt==1,"from the table to the niche");await Press("Статистика");await Press("Кто где продаёт");
        int month=g.Month;g.Month=60;await Press("Картинки и речь");Expect(shareGroup==1,"another group of niches");await Press("Каталоги магазинов");Expect(hall==1&&shelf==1,"its niche");g.Month=month;await Press("Статистика");await Press("Кто что изучил");await Press("Обучение");await Press("Работа: Числа BF16");Expect(branch==3&&study=="bf16","a row of the studies");await Press("Открыть в «Науке»");Expect(hall==ScienceHall&&study=="bf16","from the table to the tree");await Press("Статистика");await Press("Хроника");await Press("Рынок и техника");Expect(newsOf==-2,"news of the market");await Press("Главная");
        preview=false;SaveStudio();preview=true;string kept=g.Encode();Expect(LoadStudio()&&g.Encode()==kept,"save and load");
        // Tools and open models, in a later year.
        StudioPreview(["month75"]);
        await Press("Модели");await Press("Открытые модели");await Press("Сильные");Expect(openStrong&&openAt==0,"the strongest open models");await Press("Новые");await Press("Qwen3");int had=Us.Models.Count;await Press("Взять за основу");Expect(Us.Models.Count==had+1&&Us.Models[^1].Owner=="Alibaba","a base");
        var mine=Us.Models[had-1];await Press(mine.Name);await Press("Открыть миру");await Press("С условиями");await Press("Открыть модель");await Press("Подтвердить");Expect(mine.Open==Licence.Terms&&kin==0,"an open model");
        await Press("Месяц  ›");Expect(mine.Fans>0,"developers");
        GD.Print("Release by steps, sale, windows, speeds, charts, pool, servers, cloud, investors, building and save: "+ok);GetTree().Quit(ok?0:1);
    }
    // The first screen, names, keys, help, a new campaign, saves of a broken disk and the last month.
    async void StartTest(){
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        void Type(string text){foreach(char c in text)_Input(new InputEventKey{Unicode=c,Pressed=true});}
        void Hit(Key key)=>_Input(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
        g=null;Welcome();SaveStudio();Expect(!LoadStudio()&&opening&&page==Page.Home,"nothing to load at the first start");
        await Press("Начать первую партию");Expect(page==Page.Solo&&Filling&&typing!="","a form for the first campaign");await Press("Обычный старт");await Press("Название студии");Type("OpenAI");Hit(Key.Enter);Expect(opening,"a rival's name is refused");for(int i=0;i<6;i++)Hit(Key.Backspace);
        Type("Дальний  свет");await Press("Деньги: "+Usd(1_600_000));preview=false;Hit(Key.Enter);
        Expect(!opening&&Us.Name=="Дальний  свет"&&Us.Cash==1_600_000&&FileAccess.FileExists(StudioPath),"a campaign begins and is saved");preview=true;
        Hit(Key.M);Expect(g.Month==1,"M goes to the next month");Hit(Key.Space);Expect(pace>0,"time runs");Hit(Key.F1);Expect(guide&&pace==0,"help stops the time");await Sees("");Hit(Key.Escape);Expect(!guide,"help closed");
        await Press("Меню");await Press("Название:");for(int i=0;i<20;i++)Hit(Key.Backspace);Type("Маяк");Hit(Key.Space);Expect(pace==0,"keys go to the text");await Press("Сохранить");
        Expect(Us.Name=="Маяк"&&g.Notes.Any(n=>n.Studio=="Маяк")&&g.Notes.All(n=>n.Studio!="Дальний  свет"),"a new name reaches the news");
        await Press("Меню");await Press("В главное меню");Expect(opening&&page==Page.Home&&nameDraft=="Маяк"&&cards[0]?.Name=="Маяк"&&cards[1]==null,"the menu again");Hit(Key.Down);Hit(Key.Down);Expect(page==Page.Net,"arrows turn the pages");Hit(Key.Escape);Expect(page==Page.Home&&opening,"back to the first page");await Press("Продолжить");Expect(!opening&&g.Month==1,"the old campaign waits");
        // Three places keep three campaigns.
        preview=false;Welcome();preview=true;await Press("Одиночная игра");await Press("Партия 2");await Sees("");Expect(Filling&&typing!="","an empty place asks for a name");for(int i=0;i<20;i++)Hit(Key.Backspace);Type("Вторая");preview=false;Hit(Key.Enter);Expect(slot==1&&Us.Name=="Вторая"&&FileAccess.FileExists(SlotPath(1)),"a second campaign");
        Welcome(Page.Solo);Expect(cards[0]?.Name=="Маяк"&&cards[1]?.Name=="Вторая","both are there");await Press("Партия 1");await Press("Продолжить");Expect(!opening&&slot==0&&Us.Name=="Маяк"&&g.Month==1,"back to the first");
        Anew();Expect(slotAt==2,"a new one takes the free place");await Press("Партия 2");await Press("Новая партия здесь");Expect(Filling,"or replaces an old one");Hit(Key.Escape);Hit(Key.Escape);Expect(!Filling&&opening,"nothing is lost");Hit(Key.Escape);Hit(Key.Escape);Expect(!opening&&Us.Name=="Маяк","back to the campaign");slot=2;OpenSettings();Expect(slot==0,"the place is remembered");preview=true;
        preview=false;SaveStudio();SaveStudio();using(var file=FileAccess.Open(StudioPath,FileAccess.ModeFlags.Write))file.StoreString("{broken");Expect(LoadStudio()&&Us.Name=="Маяк","a broken save leads to its copy");preview=true;
        while(g.Month<Dates.Last-1){Us.Cash=Math.Max(Us.Cash,50_000_000);g.Step();}preview=false;halts=true;StepStudio();preview=true;Expect(g.Over&&hall==0&&pasts.Count==1&&FileAccess.FileExists(PastPath),"the campaign joins the list");await Sees("");Expect(await Sees("Новая партия"),"results after the last month");await Press("Мировых рекордов");Expect(hall==5&&statCode=="records","from the results to a chart");
        // The line of a friend who has played the same world stands next to the own campaign.
        await Press("Главная");await Press("Сравнить с другом");Expect(opening&&page==Page.Past&&pastAt==0&&pasts.Count==1,"from the results to a friend");preview=false;
        var mine=Epilogue.Read(pasts[0].Line);var friend=mine with{Name="Север",Stake=mine.Stake*2};await Write("Итог друга","привет");await Press("Добавить");Expect(lineSay!=""&&pasts[0].Friends==null,"words are not a result");
        await Write("Итог друга",(friend with{Seed=friend.Seed+1}).Encode());await Press("Добавить");Expect(lineSay.Contains("другой партии")&&pasts[0].Friends==null,"another world");
        await Write("Итог друга",Letter(friend));await Press("Добавить");pasts.Clear();ReadPasts();Expect(Friends_(pasts[0]).SingleOrDefault()?.Name=="Север","both campaigns on one page, and on the disk");await Sees("");await Press("‹  Все партии");Expect(pastAt<0,"back to the list");
        preview=false;Welcome();await Press("Итоги партий");Expect(page==Page.Past,"finished campaigns");await Press("Сетевые");await Press("Все");await Press("Одиночная игра");await Press("Партия 2");await Press("Удалить партию");Expect(cards[1]!=null,"asked twice");await Press("Нажмите ещё раз");Expect(cards[1]==null&&Filling&&!FileAccess.FileExists(SlotPath(1)),"a place is free again");preview=true;
        // Every start in the form, and a world by the code of a friend.
        foreach(var s in Starts.All){await Press(s.Name);Expect(startMode==s.Mode&&Codes.Read(codeDraft)==new Codes.Key(s.Mode,startAt,startSeed),"the start and its code: "+s.Name);}
        await Write("Код мира","ABCD-2345");Hit(Key.Enter);await Sees("");Expect(opening&&brew==null&&FormBlock()!="","a mistake in the code");await Write("Код мира",Codes.Write(new(Mode.Alone,2,777)).ToLower());Expect((startMode,startAt,startSeed)==(Mode.Alone,2,777),"a code sets everything");
        await Write("Код мира",Codes.Write(new(Mode.Late,1,778)));preview=false;await Press("Начать");Expect(brew!=null,"the years before the player");for(double end=Time.GetTicksMsec()+20000;opening&&Time.GetTicksMsec()<end;)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        Expect(!opening&&slot==1&&g.Mode==Mode.Late&&g.Seed==778&&g.Month==Starts.Of(Mode.Late).From&&launching!=null&&FileAccess.FileExists(SlotPath(1)),"a late start with a model to release");preview=true;
        GD.Print("First screen, names, starts, help, saves, results and friends: "+ok);GetTree().Quit(ok?0:1);
    }
    // Walks through every hall and tab at several moments: each must open, have help, stay inside the window and keep its buttons apart.
    async void TabsTest(){
        bool ok=true;int seen=0;var window=Canvas;Engine.MaxFps=0;RenderingServer.RenderLoopEnabled=false; // the names of the buttons are enough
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
                if(hall==ReleaseHall)stepMax=6;int count=hall==ReleaseHall?Reached()+1:Halls[hall].Tabs.Length;int first=shelf;for(int k=0;k<count;k++){Expect(shelf==(first+k)%count&&Lessons.ContainsKey(Halls[hall].Tabs[k]),$"{when}: {Halls[hall].Tabs[k]}");await Look($"{when}, {Halls[hall].Tabs[k]}");Hit(Key.Right);}
                Expect(shelf==first,$"{when}: arrows go round");
            }
        }
        // Pages inside the tabs: everything about one model, what a generation lacks, both sides of the exchange, every sort of buyers.
        async System.Threading.Tasks.Task Pages(string when){
            OpenHall(2,0);for(int page=0;page<7;page++){modelView=page;await Look($"{when}, page {page} of a model");}modelView=0;byMonths=true;await Look(when+", money by months");byMonths=false;
            OpenHall(2,1);genView=1;await Look(when+", what a generation lacks");genView=0;OpenHall(3,3);for(int side=0;side<2;side++)foreach(int term in new[]{0,2}){dealSide=side;dealTerm=term;await Look($"{when}, exchange {side} {term}");}dealSide=0;
            for(int i=0;i<g.Studios.Count;i+=3)foreach(bool all in new[]{false,true}){OpenHall(StatsHall,3);rivalAt=i;byNumbers=all;await Look($"{when}, {g.Studios[i].Name}");}byNumbers=false;
            OpenHall(1);for(buyers=2;buyers>=0;buyers--)await Look($"{when}, buyers {buyers}");buyers=-1;if(!g.Over)foreach(int side in new[]{0,1}){OpenHall(ReleaseHall);PickForMe();shelf=4+side*2;await Look($"{when}, the plan {shelf}");}
        }
        await Walk("2019");
        menu=true;await Look("menu");menu=false;guide=true;await Look("help");guide=false;settings=true;await Look("settings");settings=false;
        
        foreach(int month in new[]{30,60,100,Dates.Last}){StudioPreview(["month"+month]);await Walk(Dates.Name(month));await Pages(Dates.Name(month));if(!g.Over){Us.Models[^1].Out=-1;foreach(bool noise in new[]{true,false}){Present(Us.Models[^1]);loud=noise;await Look(Dates.Name(month)+", the release");}launching=null;for(int page=0;page<3;page++){saleAt=page;ShowModel(Us.Models.Count-1,4);await Look(Dates.Name(month)+", sale "+page);}}}
        // The starts change the words, the steps of the maker and the lists.
        for(int mode=1;mode<Starts.All.Length;mode++){string name=Starts.All[mode].Name;StudioPreview(["mode"+mode,"month"+(mode==4?20:70)]);await Walk(name);await Pages(name);g.Month=Dates.Last;OpenHall(0);await Look(name+", results");}
        // Large letters and cards beside the window.
        StudioPreview(["month60","large"]);await Walk("large text");await Pages("large text");settings=true;await Look("large settings");settings=false;large=false;
        Pin(Pinned.Niche,5);Pin(Pinned.Model,0,Us.Models.Count-1);Pin(Pinned.Studio,1);await Walk("with cards");Us.Models[^1].Out=-1;Present(Us.Models[^1]);await Look("the release over cards");launching=null;
        Welcome();await Look("the menu");foreach(var (p,name) in MenuPages){await Press(name);Expect(page==p,name);await Look(name);}for(int i=0;i<Shelves.Length;i++){settingsAt=i;await Look("settings, "+Shelves[i].Name);}for(int i=0;i<Guide_.Length;i++){ShowPage(Page.Guide);guideAt=i;await Look("how to play, "+Guide_[i].Topic);}
        ShowPage(Page.Solo);cards[1]=cards[0];cards[2]=new("Другая версия",-1,0,0,0,0,true,false,[]);slotAt=0;await Look("a campaign on the disk");fresh=true;await Look("a new campaign");slotAt=2;fresh=false;await Look("a save of another version");
        GD.Print($"Halls, tabs, keys and menu, {seen} screens: "+ok);GetTree().Quit(ok?0:1);
    }
    async void SoundTest(){
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        foreach(string name in Tunes)Expect(Sound(name)?.GetLength()>60,"tune "+name);
        foreach(string name in new[]{"click","month","money","ready","record","era","bad","win"})Expect(Sound(name)?.GetLength() is >0 and <6,"signal "+name);
        preview=false;PlayMusic(2);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);Expect(music.Playing,"music plays");
        await Press("Меню");await Press("Настройки");await Press("Настройки: Звук");await Sees("");
        // Three volumes one under another: everything, music, signals.
        var bars=hit.Where(h=>h.box.Size.Y==36).Select(h=>h.box).OrderBy(b=>b.Position.Y).ToArray();Expect(bars.Length==3,"three volumes "+bars.Length);
        ClickAt(new(bars[1].Position.X+14,bars[1].GetCenter().Y));Expect(musicLevel==0&&masterLevel>0,"music off");PlayMusic(.1f);Expect(!music.Playing,"music stops");await Sees("");
        ClickAt(new(bars[2].End.X-14,bars[2].GetCenter().Y));Expect(signalLevel==100,"signals at full volume");await Press("Готово");
        musicLevel=33;signalLevel=33;OpenSettings();OpenAudio();Expect(musicLevel==0&&signalLevel==100,"settings are kept");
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
                ("good",cyan,panel),("bad",gold,panel),("a button",onAccent,copper),("tooltip",onNight,night),("hover link",onNight,Hex(0x232b32)),("disabled",faint,navy),("a link",copper,panel)})Expect(Contrast(text,back)>=4.5,$"{(dark?"dark":"light")}: {name} {Contrast(text,back):F1}");
            foreach(var bg in Series.Concat(BranchInk).Concat(new[]{mark,second,deep,leaf,edge,Evening(copper),night,coal,panel})
                    .Concat(Enumerable.Range(0,101).Select(n=>coolest.Lerp(warmest,n/100f))))
                Expect(Contrast(OnFill(bg),bg)>=4.5,$"label on {bg.ToHtml(false)}");
            foreach(var tint in Series.Append(second).Append(mark))Expect(Contrast(tint,panel)>=3,$"{(dark?"dark":"light")}: line {tint.ToHtml(false)} {Contrast(tint,panel):F1}");
        }
        preview=false;theme=1;KeepSettings();theme=0;UseTheme(false);OpenSettings();Expect(dusk,"the theme is kept");preview=true;
        GD.Print("Both themes: "+ok);GetTree().Quit(ok?0:1);
    }
    // Screens for a look at a later year, played by the same careful player as in the tests.
    void StudioPreview(string[] args){
        var start=(Mode)args.Where(a=>a.Length==5&&a.StartsWith("mode")).Select(a=>a[4]-'0').FirstOrDefault();BeginStudio(World.Create(73,World.NoName,Starts.Of(start).Purses[1],"CA",start));large=args.Contains("large");
        int until=args.Where(a=>a.StartsWith("month")).Select(a=>int.Parse(a[5..])).DefaultIfEmpty(0).First();
        while(g.Month<until&&!g.Over){
            Bot.Play(g,Us);g.Step();
        }
        foreach(var a in args){if(a.StartsWith("hall"))OpenHall(a[4]-'0',a.Length>5?a[5]-'0':0);}
        if(args.Contains("free"))Us.Project=null;foreach(var a in args){if(a.StartsWith("land"))ShowLand(a[4..]);if(a.StartsWith("layer"))layer=a[5]-'0';if(a.StartsWith("job"))job=a[3]-'0';if(a.StartsWith("page"))modelView=a[4]-'0';}openStrong=args.Contains("strong");openInside=args.Contains("inside");if(args.Contains("minds"))byMind=true;if(args.Contains("pins")){Pin(Pinned.Niche,5);Pin(Pinned.Model,1,g.Studios[1].Models.Count-1);}if(args.Contains("pin3"))Pin(Pinned.Studio,2);if(args.Contains("unfold"))unfold=true;if(args.Contains("menu"))menu=true;if(args.Contains("help"))guide=true;if(args.Contains("settings"))settings=true;MenuPreview(args);if(args.Contains("pair")){pinnedKey=Us.Models[^1];chosenKey=g.Studios[1].Models[^1];}foreach(var a in args)if(a.StartsWith("view"))traitView=new[]{"Обзор","Устройство","Умения","Тексты","Чувства","Работа","Рынок"}[a[4]-'0'];
        nicheAt=hall==1?Us.Offers.Select(o=>o.Niche).Where(i=>GroupOf(i)==shelf).DefaultIfEmpty(Enumerable.Range(0,Market.Niches.Length).First(i=>GroupOf(i)==shelf)).Last():0;PreviewPlan(args);modelAt=Math.Max(0,Us.Models.Count-1);foreach(var a in args)if(a.StartsWith("model"))modelAt=Math.Max(0,Us.Models.Count-1-int.Parse(a[5..]));
        foreach(var a in args){if(a.StartsWith("branch")){branch=a[6]-'0';study=OfBranch(branch)[int.Parse(a[7..])].Code;}if(a.StartsWith("kin"))PlanKin(a[3]-'0',Us.Models[modelAt]);}
        if(args.Contains("poor"))Us.Cash=(long)(4.4*Math.Max(50_000,Us.Cash-g.Forecast(Us)));if(args.Contains("debt")){Us.Cash=-180_000;Us.Owes=g.Month-2;Us.Limit=g.Credit(Us);}
        foreach(var a in args)if(a.StartsWith("firm"))rivalAt=int.Parse(a[4..]);byNumbers=args.Contains("numbers");if(args.Contains("secret")){Us.Learn("shape");Us.Secrets.Add("shape");}
        if(args.Contains("train")&&Us.Project==null){g.Start(Us,Us.Models.Last(m=>m.Kind==Origin.New).Design,"Проба");Us.Project.Stages[0].Done=1;Us.Project.Stages[1].Done=.6;}foreach(var a in args){if(a.StartsWith("tool"))toolAt=int.Parse(a[4..]);if(a.StartsWith("niche")){ShowNiche(int.Parse(a[5..]));}if(a.StartsWith("open"))openAt=int.Parse(a[4..]);}if(args.Contains("tutor")){GoStep(2);force=false;tutor=true;}if(args.Contains("deal")){saleAt=args.Contains("tooled")?1:0;ShowModel(Us.Models.Count-1,4);}if(args.Contains("ready")&&Us.Models.Any(m=>m.Kind==Origin.New)){var top=Us.Models.Last(m=>m.Kind==Origin.New);foreach(var x in Us.Models.Where(x=>x.Family==top.Family&&x.Gen==top.Gen))x.Out=-1;Present(top);if(args.Contains("quiet"))loud=false;if(args.Contains("loud"))loud=true;}if(args.Contains("empty")){var at=opening?page:Page.Home;if(!opening)Welcome();cards[0]=null;g=null;ShowPage(at);return;}foreach(var a in args){if(a.StartsWith("kind"))kind=new[]{"Линии","Слои","Столбцы","Круг","Места"}[a[4]-'0'];if(a.StartsWith("task"))task=int.Parse(a[4..]);if(a.StartsWith("chart"))taskView=new[]{"По годам","Лучшие модели","Все задачи"}[a[5]-'0'];if(a.StartsWith("stat"))statCode=a[4..];if(a.StartsWith("sale")){PickForMe();shelf=5;saleAt=a[4]-'0';}if(a=="line"){PickForMe();shelf=4;counts=99;foreach(var f in LineOptions()){Foreseen(With(f));Foreseen(Without(f));}}if(a.StartsWith("deal")&&a.Length>4){dealSide=a[4]-'0';dealTerm=a[5]-'0';}if(a.StartsWith("span"))priceSpan=a[4]-'0';if(a.StartsWith("buyers"))buyers=a[6]-'0';if(a=="more")genView=1;if(a=="months")byMonths=true;if(a.StartsWith("gen")&&a.Length>3&&Gens(Us) is {Length:>0} all)genAt=all[Math.Max(0,all.Length-1-(a[3]-'0'))].Gen is var x?x.Family+"|"+x.Gen:"";}note="";
    }
}
