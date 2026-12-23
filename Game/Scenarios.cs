using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    // A newcomer's path: only the visible buttons, from an empty studio to the first product.
    async void FirstOrderTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;
        void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        async System.Threading.Tasks.Task Sections(int stage,string when){
            foreach(var item in Menu)Expect(await Sees(item.Name)==(item.Stage<=stage),$"{when}: {item.Name}");
        }
        await Sections(0,"start");Expect(named.Count<=13,"few buttons at the start: "+named.Count);
        await Press("Дальше  ›");Expect(page==0&&w.Now==0,"next leads to the order");
        Expect(!await Sees("Мои модели"),"no advanced choices yet");
        Expect(spec==Presets[1]&&price==10000,"suggested model");
        await Press("Подробнее");Expect(orderMore,"details");await Press("Скрыть");Expect(!orderMore,"details closed");
        // Dragging the price: press, move, release.
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var grip=hit.Last(h=>h.box.Size.Y==36&&h.box.Size.X>200&&h.box.Position.X>LiveX).box;var at=grip.GetCenter()+Position;
        _Input(new InputEventMouseButton{Position=at,ButtonIndex=MouseButton.Left,Pressed=true});
        int middle=price;
        _Input(new InputEventMouseMotion{Position=at+new Vector2(1200,0),ButtonMask=MouseButtonMask.Left});
        Expect(price>middle,"drag raises the price");
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        Expect(!await Sees("Подать заявку на "+Cash(price)),"too expensive to send");
        _Input(new InputEventMouseMotion{Position=at-new Vector2(1200,0),ButtonMask=MouseButtonMask.Left});
        _Input(new InputEventMouseButton{Position=at,ButtonIndex=MouseButton.Left,Pressed=false});
        Expect(price==1000,"drag to the lowest price");
        _Input(new InputEventMouseMotion{Position=at+new Vector2(400,0)});Expect(price==1000,"released");
        {var o=w.Market.ElementAt(slot);int most=Math.Max(5000,Math.Min(o.Limit/1000,(o.Limit-Loss(o,w.Price(w.Me,new(o.Id,spec,node,1000)).Forecast))/1000+4)*1000);await Slide((10000-1000)/(float)(most-1000));}
        await Press("Подать заявку на "+Cash(10000));
        Expect(page==7&&w.Me.Jobs.Count==1,"bid sent");
        await Press("Дождаться решения");Expect(w.Me.Wins==1,"order won");await Sections(0,"won");
        await Press("Дождаться оплаты");Expect(w.Me.Pending.Count==0,"paid");await Sections(1,"paid");
        await Press("Запустить продукт");Expect(page==4&&segment==0,"product form");
        await Press("Запустить продукт за");Expect(page==7&&w.Me.Products.Count==1,"product sold");await Sections(2,"product");
        await Press("Выбрать исследование");Expect(page==10,"the lab is the next step");await Press("Изучать");Expect(w.Me.Lab.Plan.Count==1,"first study");
        await Press("Главная");await Press("К началу месяца");await Press("Дальше  ›");
        Expect(w.Period>=1&&w.Me.Products.Single().Bill!=null,"first clients");
        for(int i=0;i<Menu.Length;i++){await Press(Menu[i].Name);Expect(Section()==i,Menu[i].Name);}
        var copy=Session.Decode(State().Encode());
        Restore(copy);await Sections(2,"reloaded");
        // A new game starts closed again.
        Restore(Session.New(74));await Sections(0,"new game");
        GD.Print("First order, slider, unlocking, product and reload: "+ok);
        GetTree().Quit(ok?0:1);
    }
    // Every sound must load, music must play and stop with its slider, and the settings must survive a restart.
    async void SoundTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        foreach(string name in Tunes)Expect(Sound(name)?.GetLength()>60,"tune "+name);
        foreach(string name in Tales.Signals.Skip(1).Append("click"))Expect(Sound(name)?.GetLength() is >0 and <6,"signal "+name);
        preview=false;PlayMusic(2);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);Expect(music.Playing,"music plays");
        await Press("Меню");await Press("Настройки");await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var bars=hit.Where(h=>h.box.Size.Y==36).Select(h=>h.box).ToArray();ClickAt(new(bars[0].Position.X+14,bars[0].GetCenter().Y));Expect(musicLevel==0,"music off");
        PlayMusic(.1f);Expect(!music.Playing,"music stops");
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        ClickAt(new(bars[1].End.X-14,bars[1].GetCenter().Y));Expect(signalLevel==100,"signals at full volume");await Press("Готово");
        musicLevel=33;signalLevel=33;OpenAudio();Expect(musicLevel==0&&signalLevel==100,"settings are kept");
        int from=w.Log.Count;w.Advance(Month(1));SignalNews(from,true);Expect(signals.Playing,"a month is heard");
        preview=true;GD.Print("Tunes, signals and settings: "+ok);GetTree().Quit(ok?0:1);
    }
    // Walks through every category and tab at four moments of the game: each must open, stay inside the window and keep its buttons apart.
    async void TabsTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;int seen=0;
        void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        void Hit(Key key)=>_Input(new InputEventKey{Keycode=key,Pressed=true});
        var window=new Rect2(-192,0,1472,768);
        async System.Threading.Tasks.Task Look(string where){
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            foreach(var (box,name) in named)Expect(window.Encloses(box),$"{where}: «{name}» leaves the window {box}");
            for(int i=0;i<named.Count;i++)for(int k=i+1;k<named.Count;k++){
                var common=named[i].box.Intersection(named[k].box);
                if(common.Size.X>3&&common.Size.Y>3)Expect(false,$"{where}: «{named[i].name}» covers «{named[k].name}»");
            }
            seen++;
        }
        async System.Threading.Tasks.Task Walk(string when){
            for(int i=0;i<Menu.Length;i++){
                if(!OpenAt(i)){Go(7);Hit(Key.Key1+i);Expect(Section()==0&&note!="",$"{when}: {Menu[i].Name} stays closed and says why");continue;}
                Go(7);Hit(Key.Key1+i);Expect(Section()==i,$"{when}: key {i+1}");
                await Look($"{when}, {Menu[i].Name}");
                foreach(var leaf in Leaves(i)){
                    await Press(leaf.Name);Expect(Section()==i,$"{when}: {leaf.Name} left {Menu[i].Name}");
                    var on=Leaves(i).Where(l=>l.On).Select(l=>l.Name).ToArray();
                    Expect(on.Length==1&&on[0]==leaf.Name,$"{when}: {leaf.Name} is lit as {string.Join(", ",on)}");
                    await Look($"{when}, {leaf.Name}");
                }
            }
        }
        await Walk("start");
        Hit(Key.Key1);Hit(Key.Right);Expect(homeTab==2,"arrow turns the tab");Hit(Key.Left);Expect(homeTab==0,"arrow back");
        await Press("Меню");await Look("menu");await Press("Продолжить");Expect(!menu,"menu closed");
        await Press("Меню");await Press("Настройки");await Look("settings");Expect(settings&&!menu,"settings open");await Press("Готово");Expect(!settings,"settings closed");
        void Run(int month){while(w.Period<month&&!w.Over){Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));}pace=0;}
        Run(10);await Walk("2019");Run(30);await Walk("2021");Run(57);await Walk("2023");
        w.Labs=false;await Walk("old save");w.Labs=true;
        while(!w.Over)w.Advance(Month(w.Period+1));await Walk("the end");
        GD.Print($"Categories, tabs, keys and menu, {seen} screens: "+ok);
        GetTree().Quit(ok?0:1);
    }
    // Naming the studio, studies, both ways of making a model, its report, a niche and the race.
    async void LabTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;
        void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        void Type(string text){foreach(char c in text)_Input(new InputEventKey{Unicode=c,Pressed=true});}
        void Hit(Key key)=>_Input(new InputEventKey{Keycode=key,Pressed=true});
        void Wait(int year,int month,int cash){while(w.Now<Calendar.At(year,month,1)){w.Me.Cash=Math.Max(w.Me.Cash,200000);w.Advance(Month(w.Period+1));}w.Me.Cash=cash;Go(7);}
        await Press("Меню");await Press("Назвать компанию");Type("OpenAI");Expect(await Sees("Сохранить")==false||askWrong(askText)!="","a rival's name is refused");
        for(int i=0;i<6;i++)Hit(Key.Backspace);Type("Дальний свет");Hit(Key.Space);Expect(pace==0,"keys go to the text");Hit(Key.Enter);
        Expect(w.Me.Name=="Дальний свет"&&!Asking,"company named");
        opened=2;await Press("Наука");await Press("Оценки людей");await Press("Изучать");
        Expect(w.Me.Lab.Plan.SequenceEqual([Topics.People]),"study started");
        await Press("Лаборатория");await Press("Рывок");Expect(w.Me.Lab.Pace==2,"rush");await Press("Исследования");
        await Press("Учитель и ученик");await Press("В очередь");await Press("Очистка текстов");await Press("Изучать сейчас");
        Expect(w.Me.Lab.Plan.SequenceEqual([Topics.Clean,Topics.People,Topics.Pupil]),"queue");
        await Press("Учитель и ученик");await Press("Убрать из очереди");Expect(w.Me.Lab.Plan.Count==2,"left the queue");
        await Press("Точный объём данных");await Press("Начать с");Expect(topic==Topics.Stable||topic==Topics.Clean||topic==Topics.Laws,"leads to the first step");
        await Press("История и открытия");Expect(timeline,"history");
        await Press("Модели");await Press("Конструктор");await Press("Экономно");await Press("Разумно");
        await Press("Имя модели");Type(" Пробный шар");for(int i=0;i<30;i++)Hit(Key.Backspace);Type("Чтец");await Press("Сохранить");
        await Press("Сила: Разбор текста");Expect(skillView==0,"breakdown");
        await Press("Обучить за");Expect(w.Me.Run?.Name=="Чтец"&&!making,"training started");
        while(w.Me.Run!=null)w.Advance(Month(w.Period+1));
        await Press("Главная");await Press("Открыть итоги");Expect(report==0,"report");await Press("Гонка моделей");Expect(racing,"race");
        await Press("Соперник: OpenAI");Expect(w.Nemesis=="OpenAI","arch-rival");
        Wait(2021,3,900000);foreach(int id in new[]{Topics.Gated,Topics.Laws,Topics.People,Topics.Cards})w.Me.Lab.Done[id]=1;
        await Press("Модели");await Press("Конструктор");await Press("Поддержка клиентов");Expect(answers.Length>1&&draft!=null,"answers for a niche");
        await Press("Настроить подробно");Expect(!quick,"detailed maker");
        await Press("Средняя");await Press("Разбор текста");await Press("Тексты");int skills=draft.Skills;Expect(skills!=0,"skills");
        await Press("Настроить всё за меня");await Press("Устройство");await Press("Обычные");Expect(draft.Recipe.Layers==0,"plain layers");await Press("SwiGLU");Expect(draft.Recipe.Layers==1,"layers");
        await Press("Данные");int books=Recipes.Share(draft.Recipe.Mix,Recipes.Books);await Sees("+");var plus=named.Where(b=>b.name=="+").ToArray();Expect(plus.Length>=5,"sources");ClickAt(plus[1].box.GetCenter());
        Expect(Recipes.Share(draft.Recipe.Mix,Recipes.Books)==books+1&&Recipes.Whole(draft.Recipe.Mix),"one more part of books");
        await Press("Обучение");await Press("Долгое");Expect(draft.Recipe.Length==2,"long training");
        await Press("Доводка");int polish=draft.Recipe.Polish;await Press("Оценки людей");Expect(draft.Recipe.Polish!=polish,"polish");
        await Press("Изучить: Работа с инструментами");Expect(page==10&&topic==Topics.Tools,"a locked choice leads to its study");
        await Press("Модели");await Press("Конструктор");await Press("Поддержка клиентов");await Press("Настроить подробно");await Press("Сочетания");await Press("Быстрый выбор");Expect(quick&&purpose==1,"back to quick mode");
        await Press("Обучить за");while(w.Me.Run!=null){w.Me.Cash=900000;w.Advance(Month(w.Period+1));}w.Me.Cash=900000;
        await Press("Главная");await Press("Открыть итоги");await Press("Назначить цену и продавать");Expect(page==3&&niche>=0,"niche from the report");
        await Press("Выйти в нишу");Expect(w.Me.Listings.Count==1,"on sale");
        await Press("Модели");Expect(await Sees("Открыть нишу"),"sold model leads to its niche");await Press("Гонка моделей");
        if(await Sees("Создать модель и обойти")){await Press("Создать модель и обойти");Expect(making&&purpose==ForRecord&&recordSkill!=0,"record maker");}
        guide=true;await Press("Понятно");
        Restore(Session.Decode(State().Encode()));Expect(w.Labs&&w.Me.Name=="Дальний свет"&&w.Me.Nets.Any(n=>n.Name=="Чтец")&&w.Nemesis=="OpenAI","reloaded");
        await Press("Меню");await Press("Новая игра");await Press("Кампания");Expect(Asking&&w.Me.Name=="Дальний свет"&&w.Now==0,"the name stays for a new game");Hit(Key.Escape);Expect(!Asking,"closed");
        GD.Print("Names, studies, both makers, report, niche, race and reload: "+ok);
        GetTree().Quit(ok?0:1);
    }
    // From the first new era to a niche of one's own, then a large model with its decision. Rules of saves made before the laboratory.
    async void NicheTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;
        void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        void Wait(int year,int month,int cash){while(w.Now<Calendar.At(year,month,1)){w.Me.Cash=Math.Max(w.Me.Cash,200000);w.Advance(Month(w.Period+1));}w.Me.Cash=cash;Go(7);}
        Expect(w.Eras&&w.Labs,"new campaigns have eras and a laboratory");w.Labs=false;
        Wait(2020,5,300000);await Press("Модели");Expect(!await Sees("Новая модель"),"no niches in 2019");
        Wait(2020,7,300000);await Press("Создать модель");Expect(page==12&&making&&draft.Size==1,"maker from the home screen");
        Expect(await Sees("Код: позже")==false,"locked skills are not links");
        await Press("Маленькая");await Press("Средняя");await Press("Обучить за");
        Expect(w.Me.Run!=null&&!making,"training started");
        await Press("Дальше  ›");while(w.Me.Run!=null)w.Advance(Month(w.Period+1));
        await Press("Главная");await Press("Открыть нишу");Expect(page==3&&niche==0,"niche from the home screen");
        await Press("Выйти в нишу");Expect(w.Me.Listings.Count==1,"on sale");
        w.Advance(Month(w.Period+1));
        Expect(w.Me.Listings[0].Bill!=null,"first bill");
        await Press("Рынок");await Press("Сравнение");Expect(comparing,"all niches in one table");
        await Press("Компании");Expect(documents,"companies are a tab too");await Press("Ниши");
        await Press("Тексты");offerPrice++;await Press("Сохранить изменения");Expect(w.Me.Listings[0].Price==offerPrice,"price changed");
        await Press("Уйти из ниши");Expect(w.Me.Listings.Count==0,"left");
        Wait(2023,1,900000);await Press("Модели");Expect(await Sees(NetTitle(w.Me.Nets[0])),"old models stay reachable");
        await Press("Создать модель");await Press("Большая");await Press("Общение");await Press("Код");
        Expect((draft.Skills&Niches.Code)!=0,"skill added");await Press("Тёплый");await Press("Начать за");
        Expect(w.Me.Run?.Rest>0,"first part paid");w.Advance(Month(w.Period+1));w.Me.Cash=900000;
        await Press("Главная");await Press("Посмотреть прогноз");int rest=w.Me.Run.Rest;await Press("Продолжить за");Expect(w.Me.Run.Rest==0&&w.Me.Cash==900000-rest,"second part paid");
        w.Advance(Month(w.Period+2));Expect(w.Me.Nets.Count==2,"large model ready");
        await Press("Модели");await Press("Создать модель");await Press("Маленькая");await Press("Из своей большой");Expect(draft.Kind==1,"light version");
        Expect(w.Living,"new campaigns have characters");
        // A rival runs out of money and its model goes on sale.
        var gone=w.Firms.Skip(1).First(f=>!f.Closed&&f.Nets.Count>0);gone.Cash=-9000000;w.Me.Cash=2000000;w.Advance(Month(w.Period+1));w.Me.Cash=2000000;
        await Press("Главная");await Press("Посмотреть модели");Expect(page==12&&!making,"lots from the home screen");
        int owned=w.Me.Nets.Count;await Press("Купить за");Expect(w.Me.Nets.Count==owned+1,"lot bought");
        await Press("Статистика");await Press("Доходы");Expect(section==4,"rivals");
        Restore(Session.Decode(State().Encode()));Expect(w.Me.Nets.Count==owned+1&&w.Eras&&w.Living,"reloaded");
        GD.Print("Eras, maker, niche, price, leaving, large model, light version and a closed rival: "+ok);
        GetTree().Quit(ok?0:1);
    }
    // Fixtures for screenshots of the niche screens.
    void NichePreview(string[] args){
        var date=args.Contains("niche-early")?At(2020,7,1):At(2023,args.Contains("niche-late")?12:4,1);
        while(w.Now<date){w.Me.Cash=Math.Max(w.Me.Cash,200000);w.Advance(Month(w.Period+1));}
        w.Me.Cash=640000;
        if(!args.Contains("niche-empty")&&w.Era()>1){
            w.Me.Nets.Add(new Net{Plan=new(1,Niches.Code),Era=2});w.Me.Nets.Add(new Net{Plan=new(0,Niches.Talk,1),Era=2});
            w.Offer(w.Me,2,1,5);w.Offer(w.Me,4,0,38);
            for(int i=0;i<4;i++)w.Advance(Month(w.Period+1));
            w.Me.Cash=640000;
        }
        if(args.Contains("rival-closed")){var gone=w.Firms.Skip(1).First(f=>!f.Closed&&f.Nets.Count>1);gone.Cash=-9000000;w.Advance(Month(w.Period+1));w.Me.Cash=640000;}
        if(args.Contains("niche-end"))w.Advance(Month(73));
        if(args.Contains("niche-poor"))w.Me.Cash=130000;
        Go(7);
        if(args.Contains("niche-list"))ShowNiches();
        if(args.Contains("niche-code"))ShowNiches(4);
        if(args.Contains("niche-study"))ShowNiches(3);
        if(args.Contains("niche-all"))ShowNiches(5);
        if(args.Contains("niche-models"))Go(12);
        if(args.Contains("niche-maker"))Make(new(1,Niches.Talk|Niches.Teaching));
        if(args.Contains("niche-large"))Make(new(2,Niches.Talk|Niches.Teaching|Niches.Code|Niches.Writing));
        if(args.Contains("niche-choice")){w.Train(w.Me,new(2,Niches.Code|Niches.Talk));w.Advance(Month(w.Period+1));if(!args.Contains("niche-home"))Go(12);}
        if(args.Contains("niche-goals"))Go(3);
        if(args.Contains("niche-help"))guide=true;
        if(args.Contains("rival-list")){OpenBusiness(4);compareFirm=1;}
    }
    // Fixtures for screenshots of the laboratory: "lab-screen", a month as "at30" and a screen.
    void LabPreview(string[] args){
        int until=args.Where(a=>a.StartsWith("at")&&int.TryParse(a[2..],out _)).Select(a=>int.Parse(a[2..])).DefaultIfEmpty(0).First();
        while(w.Period<until&&!w.Over){
            if(args.Contains("decide")&&w.Case!=null)for(int i=0;i<3;i++)if(w.Case.Kind!=Affairs.Buyout&&w.Resolve((w.Period+i)%w.Ways(w.Case).Length))break;
            Bot.Act(w,w.Me);w.Advance(Month(w.Period+1));
        }
        int cash=args.Where(a=>a.StartsWith("cash")&&int.TryParse(a[4..],out _)).Select(a=>int.Parse(a[4..])).DefaultIfEmpty(0).First();
        if(cash>0)w.Me.Cash=cash;
        if(args.Contains("rename"))w.Rename("Хуавей");
        int goal=args.Where(a=>a.StartsWith("goal")&&int.TryParse(a[4..],out _)).Select(a=>int.Parse(a[4..])).DefaultIfEmpty(ForDocs).First();
        int id=args.Where(a=>a.StartsWith("topic")&&int.TryParse(a[5..],out _)).Select(a=>int.Parse(a[5..])).DefaultIfEmpty(-1).First();
        int tab=args.Where(a=>a.StartsWith("tab")&&int.TryParse(a[3..],out _)).Select(a=>int.Parse(a[3..])).DefaultIfEmpty(-1).First();
        if(args.Contains("idle"))foreach(int t in w.Me.Lab.Plan.ToArray())w.Drop(w.Me,t);
        // An open event as "case7", the option as "way1", then "told"; an early end as "broke" or "sold".
        int kind=args.Where(a=>a.StartsWith("case")&&int.TryParse(a[4..],out _)).Select(a=>int.Parse(a[4..])).DefaultIfEmpty(-1).First();
        if(kind>=0){
            w.Case=kind==Affairs.Rescue?new(kind,w.Period,20000,Who:w.Firms.Skip(1).First(f=>!f.Closed&&f.Nets.Count>0).Name):w.Draft(kind);
            if(w.Case==null)GD.PrintErr("Nothing for this event: "+Affairs.Titles[kind]);
        }else if(until>0&&!args.Contains("keep")&&w.Case!=null)w.Resolve(Affairs.Quiet[w.Case.Kind]);
        way=args.Where(a=>a.StartsWith("way")&&int.TryParse(a[3..],out _)).Select(a=>int.Parse(a[3..])).DefaultIfEmpty(-1).First();
        if(args.Contains("sold")){w.Case=w.Draft(Affairs.Buyout);w.Resolve(0);}
        if(args.Contains("broke")){w.Me.Cash=-90000000;w.Advance(Month(w.Period+1));}
        Go(7);
        if(args.Contains("told")&&w.Resolve(way))decided=true;
        if(args.Contains("moment"))moment=1;
        if(args.Contains("research")){Go(10);topic=id;}
        if(args.Contains("history"))timeline=true;
        if(args.Contains("maker")){StartMaker(goal);if(tab>=0){Answer();draft=answers.Length>0?answers[1]:w.Advise(w.Me,new(1,PurposeSkills()));quick=false;makerTab=tab;}}
        if(args.Contains("why"))skillView=Skills(quick?PurposeSkills():draft.Skills)[0];
        if(args.Contains("models"))Go(12);
        if(args.Contains("race")){if(args.Contains("foe"))w.Challenge(w.Firms.Skip(1).First(x=>!x.Closed).Name);ShowRace();}
        if(args.Contains("result")&&w.Me.Nets.Count>0)OpenReport(w.Me.Nets.Count-1);
        if(args.Contains("ask"))AskCompany();
        if(args.Contains("hire"))OpenScience(0);
        if(args.Contains("company"))Go(1);
        if(args.Contains("goals")){Go(3);standings=true;}
        if(args.Contains("own-goal")){w.Me.Goal=3;Go(7);}
        if(args.Contains("lab-help"))guide=true;
        if(args.Contains("menu-box"))menu=true;
        if(args.Contains("settings-box"))settings=true;
        // Any tab by number: "cat1" and "leaf2".
        int cat=args.Where(a=>a.StartsWith("cat")&&int.TryParse(a[3..],out _)).Select(a=>int.Parse(a[3..])).DefaultIfEmpty(-1).First();
        if(cat>=0){OpenCategory(cat);int leaf=args.Where(a=>a.StartsWith("leaf")&&int.TryParse(a[4..],out _)).Select(a=>int.Parse(a[4..])).DefaultIfEmpty(0).First();Leaves(cat)[leaf].Open();}
        // A second model beside the chosen one, a line of a rival and the pointer over the middle of the chart.
        if(args.Contains("pair")){var all=w.AllModels().Where(m=>m.Net.Power!=null).OrderByDescending(m=>m.Net.Made).ToArray();pinnedNet=all[0].Net;chosenNet=all.First(m=>m.Firm!=all[0].Firm).Net;}
        if(args.Contains("powers"))traitView="Сила";
        if(args.Contains("over")){litFirm=1;mouse=new(midX+540,Top+320);}
        // Two servers in the room, for the shop that offers to replace one.
        if(args.Contains("two-servers")){for(int i=0;i<2;i++)w.Me.Hardware.Bays[i]=new(0,Hardware.Catalog[0].Price,0);w.Me.Hardware.Power=true;OpenShop();}
        if(args.Contains("cheaper")&&page==4)rate=rate*2/3;
        if(args.Contains("own-order")){
            foreach(var o in w.Market.Where(Open))foreach(var m in w.Me.Models.Where(m=>m.Field==o.Field&&w.NetOf(w.Me,m.Spec)!=null))if(Judge(o,m.Spec).Fits){OpenCategory(2);slot=Array.IndexOf(w.Market.ToArray(),o);spec=m.Spec;node=Judge(o,m.Spec).Node;orderMore=args.Contains("more");}
        }
        var hover=args.FirstOrDefault(a=>a.StartsWith("hover"));
        if(hover!=null){var p=hover[5..].Split(',');mouse=new(int.Parse(p[0]),int.Parse(p[1]));}
    }
    // An event from its card to its consequence, put off and decided, then the end of the campaign.
    async void AffairTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        bool ok=true;
        void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        void Play(Func<bool> stop){while(!w.Over&&!stop()){Bot.Act(w,w.Me);Move(Month(w.Period+1));}}
        Go(1);Play(()=>w.Case!=null);opened=2;
        Expect(w.Case!=null&&page==7,"an event opens the home screen");string title=Affairs.Titles[w.Case.Kind];int month=w.Period;
        Expect(await Sees(title),"the title of the event");
        await Press("Позже");Expect(putOff,"put off");await Press("Дальше  ›");Expect(w.Period==month&&!putOff,"time waits for the first look");
        await Press("Рынок");Expect(alerts[0],"a red mark on the home button");await Press("Главная");
        Restore(Session.Decode(State().Encode()));opened=2;Go(7);Expect(w.Case!=null&&w.Case.Kind==Array.IndexOf(Affairs.Titles,title),"the event is in the save");
        var ways=w.Ways(w.Case);int free=Array.FindLastIndex(ways,v=>v.Block=="");
        await Press(ways[free].Name);Expect(way==free,"an option is chosen");await Press("Решить");
        Expect(w.Case==null&&w.Story.Count==1&&w.Story[0].Way==free&&decided,"decided");await Press("Продолжить");Expect(!decided,"back to the studio");
        Play(()=>w.Case!=null);int kind=w.Case.Kind;Move(Month(w.Period+1));
        Expect(w.Story.Count==2&&w.Story[1].Late&&w.Story[1].Way==Affairs.Quiet[kind],"the safe option after a month");
        Play(()=>w.Period>=w.Months);await Press("Главная");
        if(!w.Over){await Press("Завершить партию");}
        Expect(w.Over&&page==7&&w.Trail.Count==w.Months,"the story of the campaign");
        var best=w.Moments();Expect(best.Length==3,"three decisions");await Press(best[1].Title);Expect(moment>=0,"a decision on the chart");
        await Press("Рейтинг студий");Expect(page==3&&standings,"rating");await Press("Рынок");await Press("Финансы");await Press("Главная");
        Restore(Session.Decode(State().Encode()));Expect(w.Over&&w.Moments().Length==3,"the story is in the save");
        await Press("Новая игра");Expect(reset,"new game");
        GD.Print("Events, a late decision, the end and its story: "+ok);
        GetTree().Quit(ok?0:1);
    }
    async void SectionsTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        w=World.FreePlay(73);w.Labs=false;opened=2;bool ok=true;
        void Expect(bool good,string what){if(!good){ok=false;GD.PrintErr("Failed: "+what);}}
        await Press("Модели");await Press("Создать модель");await Press("Собрать по блокам");await Press("К размеру сети");await Press("К данным");
        await Click(216,617);Expect(step==3&&D.Corpus.Dialogue==39,"mix");await Click(362,479);Expect(D.Tokens==23,"tokens");
        await Press("Серверы");await Press("Аренда");Expect(compareCompute,"rent");await Slide(1);Expect(usage==100,"usage");
        await Press("Перейти в магазин");Expect(rack&&!compareCompute&&bay==1,"shop starts from the free place");
        await Press("Дата-центры");await Press("Таблица штатов");Expect(locations,"table");await Press("Орегон");Expect(World.Zones[region].Code=="OR","state");
        await Press("Вернуться к карте");Expect(!locations&&section==1,"map");
        await Press("Заказы");foreach(var (tab,where) in new[]{("Договоры",11),("Продукты",4),("Прошлые заказы",2),("Заявки",0)}){await Press(tab);Expect(page==where&&Section()==2,tab);}
        await Press("Рынок");await Press("Приложение");Expect(page==11&&section==2,"app");
        await Press("Финансы");await Press("Операции");Expect(ledger,"ledger");await Press("Приход");Expect(ledgerMode==2,"filter");await Press("Доходы и расходы");Expect(!ledger&&moneyTab==0,"money");
        await Press("Статистика");await Press("Рейтинг");Expect(page==3&&standings&&rivalTab==1,"rating");await Press("Журнал");Expect(page==9,"journal");await Press("OpenAI");Expect(archiveIndex==1,"journal of a rival");
        await Press("Главная");await Press("Цели");await Press(Aim(1).Name);await Press("Сделать главной");Expect(w.Me.Goal==1,"goal");
        await Press("Статистика");await Press("Главная");
        int wins=w.Me.Wins;w.Me.Wins=18;goalView=0;Expect(!w.SalesLead&&Aim(0).Share<1&&Aim(0).State=="продажи не первые","18 wins without the sales lead are not a victory");w.Me.Wins=wins;
        await Press("Пуск");Expect(pace==360,"clock");await Press("Пауза");Expect(pace==0,"pause");
        GD.Print("Mix, arrows, compute, locations, tabs, goal and pause: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
