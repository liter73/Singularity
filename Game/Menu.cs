using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// The main menu: the list of pages on the left, a page on the right. The first page is the country at night with the servers of the last campaign.
public partial class Main {
    enum Page{Home,Solo,Net,Past,Guide,Settings}
    static readonly (Page Page,string Name)[] MenuPages=[(Page.Solo,"Одиночная игра"),(Page.Net,"Сетевая игра"),(Page.Past,"Итоги партий"),(Page.Guide,"Как играть"),(Page.Settings,"Настройки")];
    const int NavW=336,PageX=384,PageW=1168;
    Page page;
    bool opening,within; // the menu is on the screen, a campaign waits behind it
    float opened; // when the page came up
    void ShowPage(Page p){
        page=p;typing="";binding=-1;settled="";netTrouble="";scroll=0;opened=t;blanks.Clear();blankOrder.Clear();
        if(p==Page.Solo&&Filling)Fill("Название студии");if(p!=Page.Net)StopScout();
    }
    // The menu over a campaign or instead of it.
    void Welcome(Page first=Page.Home){
        if(!opening)SaveStudio();ReadCards();within=g!=null&&!opening;opening=true;menu=guide=settings=false;pace=0;note="";slotAt=slot;fresh=false;
        nameDraft=g==null||g.Me.Name==World.NoName?"":g.Me.Name;ShowPage(first);
    }
    // A new campaign goes to an empty place while there is one.
    void Anew(){Welcome(Page.Solo);int free=Array.IndexOf(cards,null);if(free>=0)slotAt=free;else fresh=true;Fill("Название студии");}
    bool Resumable=>cards[slot] is {Month:>=0};
    void Carry(){if(g!=null&&Resumable){opening=false;typing="";if(!within)pace=0;KeepSettings();}else{ShowPage(Page.Solo);}}
    void WelcomeKey(InputEventKey key){
        if(!key.Pressed)return;
        if(party!=null){RoomKey(key);return;}
        if(TypeKey(key))return;
        if(key.Keycode==Key.Escape){if(page==Page.Solo&&fresh)fresh=false;else if(page!=Page.Home)ShowPage(Page.Home);else if(within)opening=false;}
        else if(key.Keycode is Key.Up or Key.Down){int n=MenuPages.Length+1,at=page==Page.Home?0:Array.FindIndex(MenuPages,p=>p.Page==page)+1;at=(at+(key.Keycode==Key.Down?1:n-1))%n;ShowPage(at==0?Page.Home:MenuPages[at-1].Page);typing="";}
        else if(key.Keycode is Key.Enter or Key.KpEnter){if(page==Page.Home)Carry();else if(page==Page.Solo){if(Filling)StartCampaign();else ContinueCampaign();}}
    }

    void DrawWelcome(){
        blanks.Clear();blankOrder.Clear();DrawRect(Canvas,paper);Place(Canvas.Position);
        if(party!=null)DrawRoom();
        else{
            if(page!=Page.Net)StopScout();
            switch(page){case Page.Home:DrawHome();break;case Page.Solo:DrawSolo();break;case Page.Net:DrawNet();break;case Page.Past:DrawPasts();break;case Page.Guide:DrawGuide();break;default:PageHead("Настройки","Всё начинает действовать сразу.");SettingsPane(PageX,150,PageW,650);break;}
            DrawNav();
        }
        Place(Vector2.Zero);
    }
    void PageHead(string name,string say){Put(bold,name,PageX,92,34,ink);Put(sans,say,PageX,122,16,dim);}
    void DrawNav(){
        DrawRect(new Rect2(0,0,NavW,836),bar);DrawRect(new Rect2(NavW,0,1,836),edge);
        var title=new Rect2(32,44,272,56);Put(bold,"Singularity",40,88,36,title.HasPoint(pointer)?copper:ink);Link(title,"Главная",()=>ShowPage(Page.Home));
        Para("Своя студия искусственного интеллекта, 2019–2030 годы",40,116,250,15,dim);
        // What most people come for.
        bool first=!Resumable;var go=new Rect2(24,168,288,74);bool over_=go.HasPoint(pointer);Box(24,168,288,74,over_?deep:copper,over_?deep:copper,10);
        Put(bold,first?"Начать первую партию":"Продолжить",44,first?212:198,first?18:19,white);if(!first){var c=cards[slot];Put(sans,Cut(sans,c.Name+(c.Over?", партия завершена":", "+Dates.Name(c.Month)),248,15),44,224,15,white);}
        Link(go,first?"Начать первую партию":"Продолжить",Carry);
        for(int i=0;i<MenuPages.Length;i++){
            var (p,name)=MenuPages[i];int y=268+i*54;var box=new Rect2(0,y,NavW,48);bool on=p==page,hover=box.HasPoint(pointer);
            if(on||hover)DrawRect(box,on?pick:over);if(on)DrawRect(new Rect2(0,y,5,48),copper);
            Put(on?bold:sans,name,44,y+31,18,ink);Link(box,name,()=>ShowPage(p));
        }
        Word("Выход",44,772,17,Quit,dim);Put(sans,"Версия "+Version,44,804,14,dim);
    }
    void Quit(){SaveStudio();KeepSettings();LeaveParty();router.Close(true);GetTree().Quit();}

    // The outlines are scaled once for every size.
    static readonly Dictionary<float,(string Code,Vector2[][] Rings)[]> sheets=new();
    void Country(Vector2 at,float k,Color land,Color line,Func<string,Color?> own=null){
        if(!sheets.TryGetValue(k,out var all))sheets[k]=all=UsaMap.Shapes.Select(s=>(s.Code,s.Rings.Select(r=>r.Select(p=>p*k).ToArray()).ToArray())).ToArray();
        DrawSetTransform(at*zoom+shift,0,new(zoom,zoom));
        foreach(var (code,rings) in all){var fill=own?.Invoke(code)??land;foreach(var r in rings)DrawColoredPolygon(r,fill);}
        foreach(var (_,rings) in all)foreach(var r in rings)DrawPolyline([..r,r[0]],line,1.1f,true);
        DrawSetTransform(shift,0,new(zoom,zoom));
    }
    // Where servers of a world stand. Several places of one state lie around its middle.
    public readonly record struct Lamp(Vector2 At,double MW,int Since,int Studio);
    static Lamp[] LampsOf(World w){
        var all=new List<Lamp>();var used=new Dictionary<string,int>();var middle=UsaMap.Shapes.ToDictionary(s=>s.Code,s=>s.Label);
        foreach(var (s,i) in w.Studios.Select((s,i)=>(s,i)).Where(x=>!x.s.Closed).OrderBy(x=>x.s!=w.Me))foreach(var x in s.Sites.Where(x=>x.MW>0).OrderByDescending(x=>x.MW)){
            int n=used[x.State]=used.GetValueOrDefault(x.State,-1)+1;float turn=n*2.4f;all.Add(new(middle[x.State]+new Vector2(Mathf.Cos(turn),Mathf.Sin(turn))*(n==0?0:5+4*Mathf.Sqrt(n)),x.MW,x.Since,i));
        }
        return all.ToArray();
    }
    // Lights come on in the order in which the places were built.
    void Lights(Vector2 at,float k,Lamp[] lamps,int seat,float age,int month,bool rivals=true){
        foreach(var l in lamps.OrderBy(l=>l.Studio==seat)){
            bool own=l.Studio==seat;if(!own&&!rivals)continue;float up=calm||preview?1:Math.Clamp((age-.15f-1.5f*l.Since/Math.Max(1,month))*3,0,1);if(up<=0)continue;
            var c=at+l.At*k;float r=(float)Math.Clamp((own?2.6:1.5)+Math.Pow(l.MW,.42)*(own?.62:.4),own?3:1.6,own?17:9)*Mathf.Sqrt(k);var tint=own?glow:new Color(.66f,.74f,.82f);
            if(own){DrawCircle(c,r*3.4f*up,new Color(tint,.07f),true,-1,true);DrawCircle(c,r*2f*up,new Color(tint,.16f),true,-1,true);}
            DrawCircle(c,r*up,own?new Color(1,.82f,.66f):new Color(tint,.62f),true,-1,true);
        }
    }
    static Color landNight=>Of(Hex(0x262f37),Hex(0x212a31));
    static Color lineNight=>Of(Hex(0x3a4650),Hex(0x36424b));
    Lamp[] lamps=[];World lampsOf;int lampsAt=-1;
    void DrawHome(){
        var sky=new Rect2(NavW+1,0,1600-NavW-1,836);DrawRect(sky,night);nights.Add(Seen(sky));const float k=1.2f;var at=new Vector2(NavW+54,36);
        Country(at,k,landNight,lineNight);
        if(g!=null&&(lampsOf!=g||lampsAt!=g.Month)){lamps=LampsOf(g);lampsOf=g;lampsAt=g.Month;}
        const int x=NavW+54;
        if(g==null){Lights(at,k,[new(UsaMap.Shapes.First(s=>s.Code=="CA").Label,.03,0,0)],0,t-opened,1);Put(bold,"Январь 2019 года",x,682,30,ink);Para("У вас офис в Калифорнии, один сервер и деньги на первую модель. Остальное вы построите сами.",x,714,430,16,dim);return;}
        Lights(at,k,lamps,g.Seat,t-opened,g.Month);
        Put(bold,Cut(bold,g.Me.Name,420,30),x,690,30,ink);var c=CardOf(g);
        Put(sans,c.Closed?"Студия закрылась в "+In(c.Month):c.Over?$"Партия завершена, {c.Place}-е место из {c.Of}":$"{Capital(Dates.Name(c.Month))}, {c.Place}-е место из {c.Of}",x,720,17,dim);
        double mw=g.Me.Sites.Sum(s=>s.MW);Put(sans,$"{Count(g.Me.Sites.Count,"площадка","площадки","площадок")}, {Mega(mw)}",x,746,17,dim);
        DrawCircle(new(1330,790),5,new Color(1,.82f,.66f),true,-1,true);Put(sans,"ваши серверы",1344,795,14,dim);DrawCircle(new(1466,790),4,new Color(.66f,.74f,.82f,.7f),true,-1,true);Put(sans,"соперники",1479,795,14,dim);
    }

    // Three places for campaigns of one player.
    void DrawSolo(){
        PageHead("Одиночная игра","Семь соперников, двенадцать лет. Игра сама записывает каждый ваш шаг.");const int w=344;
        for(int i=0;i<Slots;i++){
            int k=i,y=150+i*112;var c=cards[i];var box=new Rect2(PageX,y,w,100);bool on=slotAt==i,hover=box.HasPoint(pointer);
            Box(PageX,y,w,100,on?pick:hover?over:panel,on||hover?copper:edge,10,on?2:1);if(on)Box(PageX,y+14,4,72,copper,copper,2);
            Put(bold,c==null?"Свободное место":Cut(bold,c.Name,w-44,18),PageX+22,y+34,18,c==null?dim:ink);
            Put(sans,c==null?"Новая партия":c.Month<0?"Сохранение другой версии":c.Closed?"Студия закрылась":c.Over?"Партия завершена":Capital(Dates.Name(c.Month)),PageX+22,y+60,15,dim);
            if(c is {Month:>=0,Closed:false})Put(sans,$"{c.Place}-е место из {c.Of}",PageX+22,y+83,15,copper);
            Link(box,"Партия "+(i+1),()=>{slotAt=k;fresh=false;settled="";if(cards[k]==null)Fill("Название студии");else typing="";});
        }
        const int x=PageX+w+24,wide=PageW-w-24;Panel(x,150,wide,650);if(Filling)DrawForm(x+32,150,wide-64,650);else DrawSaved(x+32,150,wide-64,650,cards[slotAt]);
    }
    void DrawForm(int x,int y,int w,int h){
        Put(bold,"Новая партия",x,y+50,26,ink);Put(bold,"Название студии",x,y+92,16,ink);
        Field("Название студии",x,y+104,w,50,()=>nameDraft,v=>nameDraft=v,World.NameLimit,"Можно придумать позже",StartCampaign);
        string wrong=nameDraft==""?"":World.NameBlock(nameDraft);if(wrong!="")Put(sans,wrong+".",x,y+178,15,gold);
        Put(bold,"Деньги на старте",x,y+218,16,ink);int part=(w-24)/3;
        for(int i=0;i<Starts.Length;i++){
            int k=i,cx=x+i*(part+12);var s=Starts[i];var box=new Rect2(cx,y+232,part,150);bool on=startAt==i,hover=box.HasPoint(pointer);
            Box(cx,y+232,part,150,on?pick:hover?over:panel,on||hover?copper:edge,10,on?2:1);
            Put(bold,s.Name,cx+18,y+262,17,ink);Put(mono,Usd(s.Cash),cx+18,y+292,19,on?copper:ink);Para(s.About,cx+18,y+320,part-32,15,dim);Link(box,s.Name,()=>startAt=k);
        }
        var old=cards[slotAt];if(old!=null)Para($"Партия «{old.Name}» исчезнет с этого места, когда вы начнёте новую.",x,y+h-104,w-240,15,gold);
        else if(!preview&&cards.All(c=>c==null)&&Enumerable.Range(2,3).Any(v=>FileAccess.FileExists($"user://studio-v{v}.json")))Para("Прежняя партия осталась на диске, но правила с тех пор изменились. Доиграть её можно в прошлой версии игры.",x,y+h-104,w-240,15,dim);
        if(old!=null)Button("Отмена",x,y+h-70,130,46,()=>{fresh=false;typing="";});
        Button("Начать",x+w-200,y+h-70,200,46,StartCampaign,true,nameDraft==""||World.NameBlock(nameDraft)=="");
    }
    void DrawSaved(int x,int y,int w,int h,Saved c){
        void Anew_(int at)=>Button("Новая партия здесь",at,y+h-70,210,46,()=>{fresh=true;Fill("Название студии");});
        if(c.Month<0){Put(bold,"Сохранение другой версии",x,y+50,26,ink);Para("Правила с тех пор изменились. Эту партию можно доиграть в той версии игры, которая её записала.",x,y+84,w,16,dim);Anew_(x);return;}
        Put(bold,Cut(bold,c.Name,w,28),x,y+52,28,ink);
        Put(sans,c.Closed?"Деньги закончились в "+In(c.Month)+".":c.Over?"Партия завершена, можно посмотреть итоги.":$"{Capital(Dates.Name(c.Month))}. До конца партии {Count(Dates.Last-c.Month,"месяц","месяца","месяцев")}.",x,y+82,16,dim);
        Panel(x,y+104,w,372,true);const float k=.5f;var at=new Vector2(x+w-UsaMap.Sheet.X*k-14,y+134);Country(at,k,landNight,lineNight);Lights(at,k,c.Lamps,c.Seat,9,Math.Max(1,c.Month),false);
        int fy=y+140;foreach(var (name,value) in new[]{("Место",c.Closed?"—":$"{c.Place}-е из {c.Of}"),("Деньги",Usd(c.Cash)),("Моделей",Num(c.Models)),("Площадок",Num(c.Lamps.Count(l=>l.Studio==c.Seat))),("Мощность",Mega(c.Lamps.Where(l=>l.Studio==c.Seat).Sum(l=>l.MW)))}){Put(sans,name,x+22,fy,14,dim);Put(mono,value,x+22,fy+24,19,ink);fy+=66;}
        Button(c.Over?"Посмотреть итоги":"Продолжить",x+w-200,y+h-70,200,46,ContinueCampaign,true);Anew_(x);
        bool sure=settled=="слот"+slotAt;Word(sure?"Нажмите ещё раз, партия исчезнет":"Удалить партию",x+232,y+h-41,15,()=>{if(!sure){settled="слот"+slotAt;return;}settled="";Erase(slotAt);},sure?gold:dim);
    }

    // Finished campaigns and matches.
    int pastKind;
    void DrawPasts(){
        PageHead("Итоги партий","Лучшие сверху. Место считают по доле основателей за последний год.");
        var all=pasts.Where(p=>pastKind==0||pastKind==1==string.IsNullOrEmpty(p.With)).OrderBy(p=>p.Closed).ThenByDescending(p=>p.Stake).ToArray();Panel(PageX,150,PageW,650);midX=PageX+28;midW=PageW-56;
        Answers("Показать",PageX+PageW-388,166,360,38,["Все","Одиночные","Сетевые"],pastKind,i=>{pastKind=i;scroll=0;});
        if(all.Length==0){Put(bold,pasts.Count==0?"Законченных партий пока нет":"Таких партий пока нет",midX,238,20,ink);Para("Партия попадёт сюда, когда закончится 2030 год или когда студия закроется.",midX,268,620,16,dim);return;}
        const int per=11;int first=Turn(all.Length,per,midX,168),y=238;
        Heads(y,("Место",0,false),("Студия",70,false),("С кем",330,false),("Моделей",676,true),("Крупнейшая",812,true),("Доля основателей",978,true),("Когда",midW,true));
        foreach(var p in all.Skip(first).Take(per)){
            y+=46;string with=string.IsNullOrEmpty(p.With)?"в одиночку":p.With;
            Put(bold,p.Closed?"—":p.Won&&p.With!=""?"1":p.Place.ToString(),midX+4,y,19,p.Won||p.Place==1&&!p.Closed&&string.IsNullOrEmpty(p.With)?copper:ink);Cell(p.Name,70,y,false,null,true,244);Cell(with,330,y,false,dim,false,Len(sans,with,16)>250?250:270);
            Cell(Num(p.Models),676,y,true);Cell(p.Largest>0?Params(p.Largest):"—",812,y,true);Cell(p.Closed?"закрылась":Usd(p.Stake),978,y,true,p.Closed?dim:null);Cell(p.Day,midW,y,true,dim);R(midX,y+16,midW,1,rule);
        }
    }
}
