using Godot;
using Singularity;
using System;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;

// The settings of the program. They belong to the computer and not to a campaign. Everything works at once, there is nothing to confirm.
public partial class Main {
    const string SettingsPath="user://settings.cfg";
    static readonly (string Name,string Say)[] Shelves=[("Экран","Окно, цвета и буквы"),("Звук","Музыка и сигналы"),("Игра","Паузы, скорость и подсказки"),("Управление","Клавиши"),("Сеть","Имя, вход для друзей и проверка связи"),("Данные","Сохранения и итоги")];
    bool settings;
    int settingsAt;
    // The screen.
    static readonly int[] Widths=[1280,1440,1600,1920,2240,2560,3200],Paces=[30,60,120,0];
    static readonly string[] Windowed=["Окно","Развёрнутое","Весь экран"],Themes=["Светлая","Тёмная","Как в системе"];
    int look,widthAt=1,rate=30,theme;
    bool sync=true,calm;
    // The game.
    int firstGear=1;
    bool twice=true,patient; // expensive steps ask to be pressed twice, explanations wait until the pointer rests
    // Keys. The rest are the same for everybody: digits open halls, arrows turn tabs, Esc closes.
    enum Act{Pause,Month,Faster,Slower,Talk,Help,Wide}
    static readonly (string Name,string Say,Key Usual)[] Acts=[("Остановить и пустить время","В сетевой партии просит паузу для всех.",Key.Space),("Месяц до конца","В сетевой партии говорит остальным, что вы готовы.",Key.M),("Ускорить время","В сетевой партии время у всех общее.",Key.Equal),
        ("Замедлить время","",Key.Minus),("Написать игрокам","Открывает разговор сетевой партии.",Key.Enter),("Помощь","Объясняет открытую вкладку.",Key.F1),("Во весь экран","",Key.F11)];
    readonly Key[] keys=Acts.Select(a=>a.Usual).ToArray();
    int binding=-1; // the action that waits for its new key
    string settled=""; // what a button of this page has done
    bool Is(Act act,InputEventKey key){var k=keys[(int)act];return key.Keycode==k||key.PhysicalKeycode==k||act==Act.Faster&&key.Keycode==Key.KpAdd||act==Act.Slower&&key.Keycode==Key.KpSubtract||act==Act.Talk&&key.Keycode==Key.KpEnter&&k==Key.Enter;}
    static string KeyName(Key k)=>k switch{Key.Space=>"Пробел",Key.Equal=>"+",Key.Minus=>"−",Key.Comma=>",",Key.Period=>".",Key.Slash=>"/",Key.Quoteleft=>"Ё",_=>OS.GetKeycodeString(k)};
    string KeyOf(Act act)=>KeyName(keys[(int)act]);

    void OpenSettings(){
        if(!preview)tongue=HomeTongue();var file=new ConfigFile();if(preview||file.Load(SettingsPath)!=Error.Ok)return;
        int Number(string shelf,string name,int now,int low,int high)=>Math.Clamp((int)file.GetValue(shelf,name,now),low,high);bool Yes(string shelf,string name,bool now)=>(bool)file.GetValue(shelf,name,now);
        masterLevel=Number("sound","all",masterLevel,0,100);musicLevel=Number("sound","music",musicLevel,0,100);signalLevel=Number("sound","signals",signalLevel,0,100);hush=Yes("sound","hush",hush);ticks=Yes("sound","months",ticks);bells=Yes("sound","match",bells);
        tongue=Number("window","tongue",tongue,0,Tongues.Length-1);theme=Number("window","theme",Yes("window","dark",false)?1:0,0,2);look=Number("window","look",Yes("window","full",false)?2:0,0,2);widthAt=Number("window","width",widthAt,0,Widths.Length-1);rate=Number("window","rate",rate,0,120);sync=Yes("window","sync",sync);calm=Yes("window","calm",calm);large=Yes("window","large",large);
        halts=Yes("time","halts",halts);for(int i=0;i<stops.Length;i++)stops[i]=Yes("time","stop"+i,stops[i]);
        slot=Number("game","slot",slot,0,Slots-1);firstGear=Number("game","gear",firstGear,1,5);twice=Yes("game","twice",twice);patient=Yes("game","patient",patient);
        for(int i=0;i<keys.Length;i++)keys[i]=(Key)Number("keys",((Act)i).ToString(),(int)keys[i],0,int.MaxValue);
        nick=(string)file.GetValue("net","nick",nick);door=Number("net","door",door,1024,65535);gate=Yes("net","gate",gate);shown=Yes("net","shown",shown);outside=(string)file.GetValue("net","outside",outside);
        studioDraft=(string)file.GetValue("net","studio",studioDraft);homeDraft=(string)file.GetValue("net","home",homeDraft);if(States.All.All(s=>s.Code!=homeDraft))homeDraft="CA";
        try{if((string)file.GetValue("net","rules","") is {Length:>0} rules&&JsonSerializer.Deserialize<Charter>(rules) is {} c&&c.Block()=="")charter=c;}catch(JsonException){}
        gear=firstGear;UseTheme(theme==1||theme==2&&DisplayServer.IsDarkMode());
    }
    void KeepSettings(){
        if(preview)return;
        var file=new ConfigFile();void Put(string shelf,params (string Name,Variant Value)[] all){foreach(var (name,value) in all)file.SetValue(shelf,name,value);}
        Put("sound",("all",masterLevel),("music",musicLevel),("signals",signalLevel),("hush",hush),("months",ticks),("match",bells));
        Put("window",("tongue",tongue),("theme",theme),("look",look),("width",widthAt),("rate",rate),("sync",sync),("calm",calm),("large",large));
        Put("time",("halts",halts));for(int i=0;i<stops.Length;i++)file.SetValue("time","stop"+i,stops[i]);
        Put("game",("slot",slot),("gear",firstGear),("twice",twice),("patient",patient));for(int i=0;i<keys.Length;i++)file.SetValue("keys",((Act)i).ToString(),(int)keys[i]);
        Put("net",("nick",nick),("door",door),("gate",gate),("shown",shown),("outside",outside),("studio",studioDraft),("home",homeDraft),("rules",JsonSerializer.Serialize(charter)));file.Save(SettingsPath);
    }
    // Everything as it was on the first day. Names and the place of the campaign stay.
    void ForgetSettings(){
        masterLevel=100;musicLevel=50;signalLevel=70;hush=false;ticks=bells=true;theme=look=0;widthAt=1;rate=30;sync=true;calm=large=false;halts=true;for(int i=0;i<stops.Length;i++)stops[i]=i<4;
        firstGear=1;twice=true;patient=false;for(int i=0;i<keys.Length;i++)keys[i]=Acts[i].Usual;door=Wire.Door;gate=shown=true;outside="";
        UseTheme(false);ShowWindow();Levels();KeepSettings();
    }
    bool full=>look==2;
    static int WidthOf(int i)=>Widths[i];
    static int HeightOf(int width)=>(int)Math.Round(width*Canvas.Size.Y/Canvas.Size.X);
    // The window as the settings ask for it.
    void ShowWindow(){
        Engine.MaxFps=rate;if(preview)return;
        DisplayServer.WindowSetVsyncMode(sync?DisplayServer.VSyncMode.Enabled:DisplayServer.VSyncMode.Disabled);
        DisplayServer.WindowSetMode(look switch{2=>DisplayServer.WindowMode.Fullscreen,1=>DisplayServer.WindowMode.Maximized,_=>DisplayServer.WindowMode.Windowed});
        if(look!=0)return;
        var room=DisplayServer.ScreenGetUsableRect();int width=Widths[widthAt];while(width>1000&&(width>room.Size.X||HeightOf(width)>room.Size.Y-30))width-=80;
        var size=new Vector2I(width,HeightOf(width));DisplayServer.WindowSetSize(size);DisplayServer.WindowSetPosition(room.Position+(room.Size-size)/2);
    }
    void Widen(){look=look==2?0:2;ShowWindow();KeepSettings();}

    // The same page in the menu and over a campaign.
    void SettingsPane(int x,int y,int w,int h){
        const int side=232;Panel(x,y,w,h);R(x+side,y+1,1,h-2,edge);
        for(int i=0;i<Shelves.Length;i++){
            int k=i,top=y+16+i*50;var box=new Rect2(x+12,top,side-24,44);bool on=i==settingsAt,hover=box.HasPoint(pointer);
            if(on||hover)Box(box.Position.X,top,box.Size.X,44,on?pick:over,on?pick:over,8);if(on)Box(x+12,top+8,4,28,copper,copper,2);
            Put(on?bold:sans,Shelves[i].Name,x+32,top+28,16,ink);Link(box,"Настройки: "+Shelves[i].Name,()=>{settingsAt=k;binding=-1;settled="";typing="";});
        }
        RowsAt(x+side+32,y+24,w-side-64);
        switch(settingsAt){case 0:ScreenRows();break;case 1:SoundRows();break;case 2:PlayRows();break;case 3:KeyRows();break;case 4:NetRows();break;default:DataRows();break;}
    }
    void Kept(Action change){change();KeepSettings();}
    void ScreenRows(){
        RowOf(Raw("Язык / Language"),"",Tongues,tongue,i=>Kept(()=>tongue=i),360,true,60);
        RowOf("Вид окна","Клавиша "+KeyOf(Act.Wide)+" включает и выключает весь экран.",Windowed,look,i=>Kept(()=>{look=i;ShowWindow();}));
        var room=DisplayServer.ScreenGetUsableRect().Size;var fit=Enumerable.Range(0,Widths.Length).Where(i=>Widths[i]<=Math.Max(1280,room.X)&&HeightOf(Widths[i])<=Math.Max(669,room.Y)).TakeLast(5).ToArray();
        RowOf("Размер окна","Окно можно растянуть и мышью.",fit.Select(i=>Widths[i]+"×"+HeightOf(Widths[i])).ToArray(),Array.IndexOf(fit,widthAt),i=>Kept(()=>{widthAt=fit[i];ShowWindow();}),Math.Max(200,fit.Length*92),look==0);
        int screens=DisplayServer.GetScreenCount();if(screens>1)RowOf("Монитор","Игра перейдёт на него сразу.",Enumerable.Range(1,screens).Select(i=>i.ToString()).ToArray(),DisplayServer.WindowGetCurrentScreen(),i=>{DisplayServer.WindowSetCurrentScreen(i);ShowWindow();},screens*56);
        RowOf("Цвета","Тёмная тема легче для глаз вечером.",Themes,theme,i=>Kept(()=>{theme=i;UseTheme(i==1||i==2&&DisplayServer.IsDarkMode());}));
        RowYes("Крупный текст","Длинные названия сократятся, целиком их видно при наведении.",large,v=>Kept(()=>large=v));
        RowOf("Кадров в секунду","Тридцати достаточно, и компьютер греется меньше.",Paces.Select(p=>p==0?"Без предела":p.ToString()).ToArray(),Array.IndexOf(Paces,rate),i=>Kept(()=>{rate=Paces[i];ShowWindow();}));
        RowYes("Вертикальная синхронизация","Убирает разрывы картинки.",sync,v=>Kept(()=>{sync=v;ShowWindow();}));
        RowYes("Меньше движения","Огни на карте и сообщения появляются сразу.",calm,v=>Kept(()=>calm=v));
    }
    void SoundRows(){
        RowLevel("Общая громкость","",masterLevel,v=>{masterLevel=v;Levels();});
        RowLevel("Музыка","",musicLevel,v=>{musicLevel=v;Levels();});
        RowLevel("Звуки","Щелчки, готовые модели, деньги и новости.",signalLevel,v=>{signalLevel=v;Levels();});
        RowYes("Сигнал каждого месяца","Тихий звук, когда начинается новый месяц.",ticks,v=>Kept(()=>ticks=v));
        RowYes("Сигналы сетевой партии","Кто-то вошёл, написал, предложил сделку или напал.",bells,v=>Kept(()=>bells=v));
        RowOf("Когда игра не на экране","Удобно, если вы ждёте остальных в другом окне.",["Играть","Молчать"],hush?1:0,i=>Kept(()=>{hush=i==1;Levels();}),200);
    }
    void PlayRows(){
        RowYes("Останавливать время при событиях","Отметьте ниже, о чём. Готовая модель сама откроет окно выпуска.",halts,v=>Kept(()=>halts=v),true,58);
        int x=rowX,w=(rowW-8*(Stops.Length-1))/Stops.Length;for(int i=0;i<Stops.Length;i++){int k=i;Button(Stops[i].Name,x,rowY,w,36,()=>Kept(()=>stops[k]=!stops[k]),halts&&stops[i],halts);if(halts)Tip(x,rowY,w,36,Stops[i].Say);x+=w+8;}
        rowY+=62;
        RowOf("Скорость новой партии","С ней начинается одиночная игра.",["1х","2х","3х","4х","5х"],firstGear-1,i=>Kept(()=>firstGear=i+1),260);
        RowYes("Подтверждать дорогие шаги","Стройка, покупка серверов и продажа доли просят нажать кнопку ещё раз.",twice,v=>Kept(()=>twice=v));
        RowOf("Подсказки при наведении","С задержкой они появятся, когда указатель остановится.",["Сразу","С задержкой"],patient?1:0,i=>Kept(()=>patient=i==1),240);
    }
    void KeyRows(){
        for(int i=0;i<Acts.Length;i++){int k=i;string text=binding==i?"Нажмите клавишу":KeyName(keys[i]);RowButton(Acts[i].Name,Acts[i].Say,text,()=>{binding=binding==k?-1:k;settled="";},true,190,58);}
        Para(settled!=""?settled:"Цифры открывают разделы, стрелки ← → переключают вкладки, Esc закрывает окно.",rowX,rowY+18,rowW,15,settled!=""?gold:dim);
    }
    // The next key becomes the key of the chosen action. If another action had it, the two change places.
    void Bind(InputEventKey key){
        var k=key.PhysicalKeycode!=Key.None?key.PhysicalKeycode:key.Keycode;int at=binding;if(key.Keycode==Key.Escape){binding=-1;return;}
        if(k is >=Key.Key0 and <=Key.Key9 or Key.Left or Key.Right or Key.Up or Key.Down or Key.Tab or Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.Backspace or Key.Delete){settled=$"Клавиша {KeyName(k)} занята самой игрой. Выберите другую.";return;}
        int other=Array.IndexOf(keys,k);if(other>=0&&other!=at){keys[other]=keys[at];settled=$"«{Acts[other].Name}» теперь на клавише {KeyName(keys[other])}.";}else settled="";
        keys[at]=k;binding=-1;KeepSettings();
    }
    void NetRows(){
        RowField("Имя игрока","Так вас увидят остальные.",()=>nick,v=>nick=v,Party.NickLimit,"Игрок",260);
        RowYes("Видеть мои партии в домашней сети","Друзья в той же сети найдут партию без кода.",shown,v=>Kept(()=>{shown=v;if(party is Host h)h.Visible=v;}));
        RowYes("Просить роутер открыть вход","Без этого друзья не войдут через интернет. Когда вы закроете партию, вход закроется.",gate,v=>Kept(()=>{gate=v;if(!v)router.Close();}));
        RowField("Порт","Меняйте, если этот порт занят другой программой.",()=>doorDraft??door.ToString(),v=>{doorDraft=v;if(int.TryParse(v,out int p)&&p is >=1024 and <=65535)door=p;},5,Wire.Door.ToString(),140);
        RowField("Мой адрес в интернете","Впишите, если открыли порт на роутере сами. Обычно игра узнаёт его у роутера.",()=>outside,v=>outside=v.Trim(),45,"узнать у роутера",260);
        RowButton("Проверка связи","Смотрит, смогут ли друзья войти к вам через интернет.",router.Now==Router.State.Asking?"Проверяем":"Проверить",()=>{settled="check";router.Open(door);},router.Now!=Router.State.Asking&&party is not Host,190);
        if(settled=="check"||router.Now!=Router.State.Idle)foreach(var (good,text) in Findings()){DrawCircle(new(rowX+6,rowY+11),4,good?cyan:gold,true,-1,true);rowY=Para(text,rowX+20,rowY+16,rowW-20,15,ink)-6;}
    }
    void DataRows(){
        RowButton("Папка с сохранениями","Партии, копии сетевых партий и настройки лежат вместе.","Открыть папку",()=>OS.ShellOpen(ProjectSettings.GlobalizePath("user://")));
        var copies=Copies();int done=copies.Count(k=>k.Over);
        RowButton("Копии сетевых партий",copies.Length==0?"Пока их нет.":$"{Count(copies.Length,"партия","партии","партий")}, законченных {done}. С копии партию может продолжить любой её участник.","Убрать законченные",()=>{foreach(var k in copies.Where(k=>k.Over))Archive.Delete(MatchFolder,k);copiesRead=0;},done>0);
        Twice("Итоги партий",pasts.Count==0?"Список пуст.":$"{Count(pasts.Count,"партия","партии","партий")} в списке. Сохранения останутся.","Очистить список",()=>{pasts.Clear();KeepPasts();},pasts.Count>0);
        Twice("Обычные настройки","Имя игрока и сохранения останутся.","Вернуть обычные",ForgetSettings,true);
        Chapter("Об игре");
        Para($"Singularity {Version}. Настоящие технологии, цены и даты до конца 2026 года; числа и всё, что позже, придуманы для игры.",rowX,rowY+6,rowW,15,dim);
        Para("Границы штатов: us-atlas, лицензия ISC. Шрифты: Noto Sans и JetBrains Mono, лицензия OFL.",rowX,rowY+58,rowW,15,dim);
    }
    // What cannot be taken back asks to be pressed twice.
    void Twice(string name,string say,string button,Action act,bool enabled){bool sure=settled==name;RowButton(name,say,sure?"Нажмите ещё раз":button,()=>{if(!sure){settled=name;return;}settled="";act();},enabled);}
    static string Version=>ProjectSettings.GetSetting("application/config/version").AsString() is {Length:>0} v?v.EndsWith(".0")?v[..^2]:v:"";

    void SettingsBox(){
        overlay=true;hit.Clear();named.Clear();blanks.Clear();blankOrder.Clear();hint="";Veil();
        const int x=-20,y=20,w=1128,h=728;Box(x,y,w,h,paper,edge,16);Put(bold,"Настройки",x+28,y+44,24,ink);
        SettingsPane(x+20,y+66,w-40,h-134);Button("Готово",x+w-220,y+h-56,200,44,()=>{settings=false;binding=-1;typing="";KeepSettings();},true);
    }
}
