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
        async System.Threading.Tasks.Task Sections(int count,string when){
            for(int i=0;i<Menu.Length;i++)Expect(await Sees(Menu[i].Name)==i<count,$"{when}: {Menu[i].Name}");
        }
        await Sections(2,"start");Expect(named.Count<=7,"few buttons at the start: "+named.Count);
        await Press("Дальше  ›");Expect(page==0&&w.Now==0,"next leads to the order");
        Expect(!await Sees("Мои модели"),"no advanced choices yet");
        Expect(spec==Presets[1]&&price==10000,"suggested model");
        await Press("Подробнее");await Press("Скрыть подробности");
        // Dragging the price: press, move, release.
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var grip=hit.Last(h=>h.box.Size.Y==36&&h.box.Size.X>1000).box;var at=grip.GetCenter()+Position;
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
        for(int i=0;i<9;i++)await Press("+");
        await Press("Подать заявку на "+Cash(10000));
        Expect(page==7&&w.Me.Jobs.Count==1,"bid sent");
        await Press("Дождаться решения");Expect(w.Me.Wins==1,"order won");await Sections(2,"won");
        await Press("Дождаться оплаты");Expect(w.Me.Pending.Count==0,"paid");await Sections(3,"paid");
        await Press("Запустить продукт");Expect(page==4&&segment==0,"product form");
        await Press("Запустить продукт за");Expect(page==7&&w.Me.Products.Count==1,"product sold");await Sections(5,"product");
        await Press("К началу месяца");await Press("Дальше  ›");
        Expect(w.Period>=1&&w.Me.Products.Single().Bill!=null,"first clients");
        foreach(var item in Menu){await Press(item.Name);Expect(page==item.Page,item.Name);}
        var copy=Session.Decode(State().Encode());
        Restore(copy);await Sections(5,"reloaded");
        // A new game starts closed again.
        Restore(Session.New(74));await Sections(2,"new game");
        GD.Print("First order, slider, unlocking, product and reload: "+ok);
        GetTree().Quit(ok?0:1);
    }
    async void SectionsTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        w=World.FreePlay(73);
        await Press("Модели");await Press("Обучить новую модель");await Press("4   Данные");
        await Click(216,617);bool ok=step==3&&D.Corpus.Dialogue==39;
        await Click(362,479);ok&=D.Tokens==23;
        await Press("Серверы");await Press("Сравнить с арендой");ok&=compareCompute;
        await Press("‹  Серверы");ok&=!compareCompute&&page==6;
        await Press("Сравнить с арендой");await Press("Выбрать");ok&=page==5&&step==4;
        await Press("Серверы");await Press("Дата-центры в США");await Press("Сравнить штаты");ok&=locations;
        await Press("На карте");ok&=!locations&&section==1;
        await Press("Продажи");
        foreach(var (tab,where) in new[]{("Продукты",4),("Приложение",11),("Договоры",11),("Спрос",3),("Итоги",2),("Заказы",0)}){await Press(tab);ok&=page==where&&Section()==1;}
        await Press("Другая модель");await Press("Собрать модель");ok&=page==5&&step==0;
        await Press("Компания");
        await Press("Все операции");ok&=ledger;await Press("Компания");
        await Press("Рейтинг и цели");ok&=page==3&&standings;await Press("Журнал решений");ok&=page==9;
        await Press("Главная");await Press("Другая цель");ok&=w.Me.Goal==1;
        await Press("Пуск");ok&=pace==360;await Press("Пауза");ok&=pace==0;
        GD.Print("Mix, arrows, compute, locations, tabs, goal and pause: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
