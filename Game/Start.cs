using Godot;
using Singularity;
using System;
using System.Linq;

// The first screen: a name for the studio and how much money it starts with. A campaign in play waits behind it.
public partial class Main {
    bool opening;
    string nameDraft="";
    int startAt=1;
    static readonly (string Name,string About,long Cash)[] Starts={
        ("Скромный","Хватит на одну небольшую модель. Ошибки обходятся дорого.",300_000),
        ("Обычный","Хватит на первую модель и спокойный поиск покупателей.",600_000),
        ("С запасом","Можно пробовать разные идеи и не бояться первых неудач.",3_000_000)};
    void Welcome(){opening=true;menu=guide=false;pace=0;note="";nameDraft=g==null||g.Me.Name==World.NoName?"":g.Me.Name;}
    void StartCampaign(){
        if(nameDraft!=""&&World.NameBlock(nameDraft)!="")return;
        int seed=preview?73:Random.Shared.Next(1,1_000_000);
        BeginStudio(World.Create(seed,nameDraft==""?World.NoName:nameDraft.Trim(),Starts[startAt].Cash));SaveStudio();Signal("money");
    }
    void WelcomeKey(InputEventKey key){
        if(!key.Pressed)return;
        if(key.Keycode==Key.Escape){if(g!=null)opening=false;}
        else if(key.Keycode is Key.Enter or Key.KpEnter)StartCampaign();
        else if(key.Keycode==Key.Backspace){if(nameDraft!="")nameDraft=nameDraft[..^1];}
        else if(key.Unicode>=32&&key.Unicode<0x10000&&nameDraft.Length<World.NameLimit)nameDraft+=(char)key.Unicode;
    }
    void DrawWelcome(){
        DrawRect(Canvas,paper);
        const int x=184,w=720;Panel(x,64,w,640);DrawTextureRect(Dawn,new Rect2(x+8,72,w-16,420),false);
        void Center(Font face,string s,int y,int size,Color c)=>Put(face,s,x+(w-Len(face,s,size))/2,y,size,c);
        Center(serif,"Singularity",146,54,ink);Center(sans,"Своя студия искусственного интеллекта, 2019–2030 годы",182,17,dim);
        Put(bold,"Название студии",x+60,240,16,ink);Box(x+60,254,w-120,50,navy,copper);
        Put(sans,nameDraft,x+76,286,20,ink);if((int)(t*2)%2==0||preview)R(x+78+Len(sans,nameDraft,20),266,2,26,copper);
        if(nameDraft=="")Put(sans,"Можно придумать позже",x+86,286,18,faint);
        string wrong=nameDraft==""?"":World.NameBlock(nameDraft);if(wrong!="")Put(sans,wrong+".",x+60,326,15,gold);
        Put(bold,"Деньги на старте",x+60,360,16,ink);
        for(int i=0;i<Starts.Length;i++){
            int k=i,cx=x+60+i*204;var s=Starts[i];var box=new Rect2(cx,374,192,150);bool on=startAt==i;
            Box(cx,374,192,150,on?pick:box.HasPoint(pointer)?over:panel,on||box.HasPoint(pointer)?copper:edge,14,on?2:1);
            Put(bold,s.Name,cx+16,402,16,ink);Put(mono,Usd(s.Cash),cx+16,430,18,on?copper:ink);Para(s.About,cx+16,454,164,14,dim);Link(box,s.Name,()=>startAt=k);
        }
        if(g!=null)Center(sans,"Начатая партия будет заменена, когда вы начнёте новую.",556,15,dim);
        else if(!preview&&(FileAccess.FileExists("user://studio-v2.json")||FileAccess.FileExists("user://campaign-v11.json")))Center(sans,"Правила изменились. Прежняя партия осталась на диске, её можно доиграть в старой версии.",556,15,dim);
        int left=x+60;Button("Настройки",left,592,140,52,()=>settings=true);
        if(g!=null)Button("Вернуться в партию",left+152,592,190,52,()=>opening=false);else Button("Выйти",left+152,592,120,52,()=>GetTree().Quit());
        Button("Начать",x+w-60-200,592,200,52,StartCampaign,true,wrong=="");
        Center(sans,"Настоящие технологии и даты до конца 2026 года. Числа и всё, что позже, придуманы для игры.",682,14,dim);
    }
}
