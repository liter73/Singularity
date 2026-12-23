using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int demandField,buyerGroup;
    bool standings;
    static readonly string[] Segments={"Малые команды","Крупные потоки","Закрытые данные","Частные лица","Заказчики проектов"};
    static int Group(Customer c)=>c.Private?2:c.Units<=12?0:1;
    void OpenDemand(int field,int group=0){
        Go(3);standings=false;documents=true;demandField=field;buyerGroup=group;
    }
    async void MarketTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        w=World.FreePlay(73);w.Labs=false;opened=2;OpenDemand(0);await Press(Areas[1]);await Press("Закрытые данные");
        bool ok=page==3&&!standings&&demandField==1&&buyerGroup==2;
        await Press("Создать модель");ok&=page==5&&step==0&&D.Field==1;
        await Press("Быстрая настройка");await Click(245,304);ok&=guided&&Blueprint.Width==Presets[0].Width;
        await Press("Перейти к обучению");ok&=step==4;
        await Press("Наука");await Press("Технологии");await Press("Внедрить технологию");ok&=w.Me.Build?.Id==3;
        if(w.Me.Build!=null)Move(w.Me.Build.End);
        ok&=w.Me.Knows(3);
        GD.Print("Demand, guided model and research: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
