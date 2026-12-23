using Godot;
using Singularity;
using System;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;

// The first screen: three places for campaigns, a new studio with a name and money, and the list of finished campaigns.
public partial class Main {
    const int Slots=3;
    const string PastPath="user://finished.json";
    static string SlotPath(int i)=>i==0?"user://studio-v3.json":$"user://studio-v3-{i+1}.json";
    string StudioPath=>SlotPath(slot);
    int slot,slotAt; // the place of the campaign in play and the one chosen on the first screen
    bool opening,fresh,trophies;
    string nameDraft="";
    int startAt=1;
    // What a place holds. Month below zero means that this version cannot read it.
    sealed record Saved(string Name,int Month,int Place,int Of,long Cash,int Models,bool Over,bool Closed);
    readonly Saved[] cards=new Saved[Slots];
    // A finished campaign as it stays in the list.
    public sealed record Past(string Name,int Place,int Of,double Stake,int Month,bool Closed,int Models,double Largest,string Day);
    List<Past> pasts=new();
    static readonly (string Name,string About,long Cash)[] Starts={
        ("Скромный","Хватит на одну небольшую модель. Ошибки обходятся дорого.",300_000),
        ("Обычный","Хватит на первую модель и спокойный поиск покупателей.",600_000),
        ("С запасом","Можно пробовать разные идеи и не бояться первых неудач.",3_000_000)};
    static Saved CardOf(World w)=>new(w.Me.Name,w.Month,w.Place(w.Me),w.Studios.Count,w.Me.Cash,w.Me.Models.Count,w.Over,w.Me.Closed);
    void ReadCards(){
        for(int i=0;i<Slots;i++){
            if(i==slot&&g!=null){cards[i]=CardOf(g);continue;}
            cards[i]=null;if(preview)continue;
            foreach(string path in new[]{SlotPath(i),SlotPath(i)+".bak"})if(cards[i] is not {Month:>=0}&&FileAccess.FileExists(path))
                try{cards[i]=CardOf(World.Decode(FileAccess.GetFileAsString(path)));}catch(Exception){cards[i]=new("Другая версия",-1,0,0,0,0,true,false);}
        }
        if(!preview&&FileAccess.FileExists(PastPath))try{pasts=JsonSerializer.Deserialize<List<Past>>(FileAccess.GetFileAsString(PastPath))??new();}catch(JsonException){pasts=new();}
    }
    // The last month puts the campaign on the list.
    void KeepPast(){
        var s=Us;ReadCards();pasts.Add(new(s.Name,g.Place(s),g.Studios.Count,g.Standing(s),g.Month,s.Closed,s.Made.Count(),s.Made.Select(m=>m.Design.Size).DefaultIfEmpty(0).Max(),DateTime.Now.ToString("dd.MM.yyyy")));
        if(preview)return;
        using var file=FileAccess.Open(PastPath,FileAccess.ModeFlags.Write);file?.StoreString(JsonSerializer.Serialize(pasts));
    }
    // A new campaign goes to an empty place while there is one.
    void Welcome(bool anew=false){
        SaveStudio();ReadCards();opening=true;menu=guide=trophies=false;pace=0;note="";slotAt=slot;fresh=false;nameDraft=g==null||g.Me.Name==World.NoName?"":g.Me.Name;
        if(anew){int free=Array.IndexOf(cards,null);if(free>=0)slotAt=free;else fresh=true;}
    }
    bool Filling=>!trophies&&(cards[slotAt]==null||fresh);
    void StartCampaign(){
        if(nameDraft!=""&&World.NameBlock(nameDraft)!="")return;
        int seed=preview?73:Random.Shared.Next(1,1_000_000);slot=slotAt;
        BeginStudio(World.Create(seed,nameDraft==""?World.NoName:nameDraft.Trim(),Starts[startAt].Cash));SaveStudio();KeepSettings();Signal("money");
    }
    void ContinueCampaign(){
        if(cards[slotAt] is not {Month:>=0})return;
        if(slotAt==slot&&g!=null){opening=false;return;}
        int from=slot;slot=slotAt;if(LoadStudio()){opening=false;KeepSettings();}else slot=from;
    }
    void WelcomeKey(InputEventKey key){
        if(!key.Pressed)return;
        if(key.Keycode==Key.Escape){if(trophies)trophies=false;else if(g!=null)opening=false;}
        else if(key.Keycode is Key.Enter or Key.KpEnter){if(Filling)StartCampaign();else if(!trophies)ContinueCampaign();}
        else if(!Filling)return;
        else if(key.Keycode==Key.Backspace){if(nameDraft!="")nameDraft=nameDraft[..^1];}
        else if(key.Unicode>=32&&key.Unicode<0x10000&&nameDraft.Length<World.NameLimit)nameDraft+=(char)key.Unicode;
    }
    void DrawWelcome(){
        DrawRect(Canvas,paper);
        const int x=184,w=720,left=x+60,wide=w-120;Panel(x,14,w,740);DrawTextureRect(Dawn,new Rect2(x+8,22,w-16,420),false);
        void Center(Font face,string s,int y,int size,Color c){size=Snug(face,s,w-40,size);Put(face,s,x+(w-Len(face,s,size))/2,y,size,c);}
        Center(serif,"Singularity",90,50,ink);Center(sans,"Своя студия искусственного интеллекта, 2019–2030 годы",124,17,dim);
        for(int i=0;i<Slots;i++){
            int k=i,cx=left+i*204;var c=cards[i];var box=new Rect2(cx,150,192,96);bool on=slotAt==i&&!trophies,hover=box.HasPoint(pointer);
            Box(cx,150,192,96,on?pick:hover?over:panel,on||hover?copper:edge,14,on?2:1);
            Put(bold,c==null?"Свободное место":Cut(bold,c.Name,164,16),cx+14,178,16,c==null?dim:ink);
            Put(sans,c==null?"Новая партия":c.Month<0?"Сохранение не открыть":c.Closed?"Студия закрылась":c.Over?"Партия завершена":Dates.Name(c.Month),cx+14,204,15,dim);
            if(c is {Month:>=0,Closed:false})Put(sans,$"{c.Place}-е место из {c.Of}",cx+14,229,15,copper);
            Link(box,"Партия "+(i+1),()=>{slotAt=k;fresh=trophies=false;});
        }
        if(trophies)DrawPasts(left,284,wide);else if(Filling)DrawForm(left,wide);else DrawSaved(left,wide,cards[slotAt]);
        int at=left;void Low(string text,int width,Action act){Button(text,at,664,width,50,act);at+=width+8;}
        Low("Настройки",112,()=>settings=true);if(pasts.Count>0)Low(trophies?"К партиям":"Итоги партий",126,()=>trophies=!trophies);
        if(g!=null)Low("Назад",84,()=>opening=false);else Low("Выйти",84,()=>GetTree().Quit());
        if(Filling)Button("Начать",left+wide-190,664,190,50,StartCampaign,true,nameDraft==""||World.NameBlock(nameDraft)=="");
        else if(!trophies)Button("Продолжить",left+wide-190,664,190,50,ContinueCampaign,true,cards[slotAt].Month>=0);
        Center(sans,"Настоящие технологии и даты до конца 2026 года. Числа и всё, что позже, придуманы для игры.",739,14,dim);
    }
    void DrawForm(int left,int wide){
        Put(bold,"Название студии",left,286,16,ink);Box(left,298,wide,50,navy,copper);
        Put(sans,nameDraft,left+16,330,20,ink);if((int)(t*2)%2==0||preview)R(left+18+Len(sans,nameDraft,20),310,2,26,copper);
        if(nameDraft=="")Put(sans,"Можно придумать позже",left+26,330,18,faint);
        string wrong=nameDraft==""?"":World.NameBlock(nameDraft);if(wrong!="")Put(sans,wrong+".",left,371,15,gold);
        Put(bold,"Деньги на старте",left,406,16,ink);
        for(int i=0;i<Starts.Length;i++){
            int k=i,cx=left+i*204;var s=Starts[i];var box=new Rect2(cx,420,192,166);bool on=startAt==i;
            Box(cx,420,192,166,on?pick:box.HasPoint(pointer)?over:panel,on||box.HasPoint(pointer)?copper:edge,14,on?2:1);
            Put(bold,s.Name,cx+16,448,16,ink);Put(mono,Usd(s.Cash),cx+16,476,18,on?copper:ink);Para(s.About,cx+16,500,164,14,dim);Link(box,s.Name,()=>startAt=k);
        }
        var old=cards[slotAt];
        if(old!=null)Para($"Партия «{old.Name}» исчезнет с этого места, когда вы начнёте новую.",left,620,wide,15,gold);
        else if(g==null&&!preview&&(FileAccess.FileExists("user://studio-v2.json")||FileAccess.FileExists("user://campaign-v11.json")))Para("Правила изменились. Прежняя партия осталась на диске, её можно доиграть в старой версии.",left,620,wide,15,dim);
    }
    void DrawSaved(int left,int wide,Saved c){
        if(c.Month<0){Para("Это сохранение сделала другая версия игры. Его можно доиграть в ней или начать здесь новую партию.",left,300,wide,16,dim);Button("Новая партия здесь",left,370,220,44,()=>fresh=true);return;}
        Put(serif,Cut(serif,c.Name,wide,30),left,314,30,ink);
        Put(sans,c.Closed?"Деньги закончились в "+In(c.Month)+".":c.Over?"2030 год закончился, можно посмотреть итоги.":$"Сейчас {Dates.Name(c.Month)}. До конца партии {Count(Dates.Last-c.Month,"месяц","месяца","месяцев")}.",left,346,16,dim);
        (string,string)[] cells=[("Место",c.Closed?"—":$"{c.Place}-е из {c.Of}"),("Деньги",Usd(c.Cash)),("Моделей",Num(c.Models))];int cell=wide/3;Box(left,372,wide,70,coal,edge,12);
        for(int i=0;i<3;i++){if(i>0)R(left+i*cell,373,1,68,edge);Put(sans,cells[i].Item1,left+i*cell+16,398,14,dim);Put(mono,cells[i].Item2,left+i*cell+16,425,18,ink);}
        Button("Новая партия здесь",left,470,220,44,()=>fresh=true);Para("Для новой партии лучше выбрать свободное место: тогда сохранятся обе.",left,548,wide,15,dim);
    }
    void DrawPasts(int left,int y,int wide){
        Put(bold,"Итоги законченных партий, лучшие сверху",left,y,16,ink);y+=18;
        foreach(var p in pasts.OrderBy(p=>p.Closed).ThenByDescending(p=>p.Stake).Take(8)){
            Put(serif,p.Closed?"—":p.Place+".",left+4,y+27,20,p.Place==1&&!p.Closed?copper:ink);Put(bold,Cut(bold,p.Name,210,16),left+44,y+19,16,ink);
            Put(sans,p.Closed?"закрылась в "+In(p.Month):$"из {p.Of}, моделей {p.Models}",left+44,y+38,14,dim);
            string sum=Usd(p.Stake);Put(mono,p.Closed?"":sum,left+wide-Len(mono,sum,17),y+20,17,ink);Put(sans,p.Day,left+wide-Len(sans,p.Day,14),y+38,14,dim);
            string big=p.Largest>0?"до "+Params(p.Largest)+" параметров":"";Put(sans,big,left+290,y+28,14,dim);R(left,y+45,wide,1,rule);y+=46;
        }
    }
}
