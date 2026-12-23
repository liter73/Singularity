using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// Music, signals and the settings of the program. They belong to the computer, not to a campaign, so they live in their own file.
public partial class Main {
    const string SettingsPath="user://settings.cfg";
    static readonly string[] Tunes={"morning","night","growth"};
    int musicLevel=50,signalLevel=70,tune;
    bool settings,full,sounded;
    float silence;
    AudioStreamPlayer music,signals;
    readonly Dictionary<string,AudioStreamOggVorbis> sounds=new();
    AudioStreamOggVorbis Sound(string name){
        if(sounds.TryGetValue(name,out var ready))return ready;
        using var file=typeof(Main).Assembly.GetManifestResourceStream("Singularity.Sounds."+name+".ogg");
        if(file==null)return sounds[name]=null;
        var bytes=new byte[file.Length];file.ReadExactly(bytes);
        return sounds[name]=AudioStreamOggVorbis.LoadFromBuffer(bytes);
    }
    // Hearing is not linear: half of the slider should sound like a half.
    static float Volume(int level)=>level*level/10000f;
    void OpenAudio(){
        var file=new ConfigFile();
        if(!preview&&file.Load(SettingsPath)==Error.Ok){
            musicLevel=Math.Clamp((int)file.GetValue("sound","music",musicLevel),0,100);
            signalLevel=Math.Clamp((int)file.GetValue("sound","signals",signalLevel),0,100);
            UseTheme((bool)file.GetValue("window","dark",false));halts=(bool)file.GetValue("time","halts",true);large=(bool)file.GetValue("window","large",false);
            slot=Math.Clamp((int)file.GetValue("game","slot",0),0,Slots-1);
            for(int i=0;i<stops.Length;i++)stops[i]=(bool)file.GetValue("time","stop"+i,stops[i]);
            if((bool)file.GetValue("window","full",false))Widen(true);
        }
        music=new();signals=new(){MaxPolyphony=4};AddChild(music);AddChild(signals);
        music.Finished+=()=>{tune=(tune+1)%Tunes.Length;silence=9;};
        silence=1;Levels();
    }
    void Levels(){music.VolumeLinear=Volume(musicLevel);signals.VolumeLinear=Volume(signalLevel);}
    // The next tune starts after a short silence. Without music nothing is loaded.
    void PlayMusic(float delta){
        if(preview||music==null)return;
        if(musicLevel==0){if(music.Playing)music.Stop();silence=0;return;}
        if(music.Playing||(silence-=delta)>0)return;
        music.Stream=Sound(Tunes[tune]);if(music.Stream!=null)music.Play();
    }
    void Signal(string name){
        sounded=true;if(preview||signals==null||signalLevel==0||Sound(name) is not {} sound)return;
        signals.Stream=sound;signals.Play();
    }
    void Widen(bool on){
        full=on;DisplayServer.WindowSetMode(on?DisplayServer.WindowMode.Fullscreen:DisplayServer.WindowMode.Windowed);
    }
    void KeepSettings(){
        if(preview)return;
        var file=new ConfigFile();file.SetValue("sound","music",musicLevel);file.SetValue("sound","signals",signalLevel);file.SetValue("window","full",full);file.SetValue("window","dark",dusk);file.SetValue("game","slot",slot);file.SetValue("window","large",large);file.SetValue("time","halts",halts);for(int i=0;i<stops.Length;i++)file.SetValue("time","stop"+i,stops[i]);file.Save(SettingsPath);
    }
    void SettingsBox(){
        overlay=true;hit.Clear();named.Clear();hint="";
        Veil();Panel(284,74,504,600);const int left=316,wide=440;
        T("Настройки",left,122,26,ink);
        void Level(string name,int y,int value,Action<int> set){
            T(name,left,y,17,ink);string now=value==0?"выключено":value+" %";Put(bold,now,left+wide-Len(bold,now,16),y,16,value==0?dim:copper);
            Slider(left+10,y+26,wide-20,0,100,5,value,v=>{if(v==value)return;set(v);Levels();});
        }
        Level("Музыка",162,musicLevel,v=>musicLevel=v);
        Level("Звуки",224,signalLevel,v=>signalLevel=v);
        // A row with two answers.
        void Either(string name,int y,string a,string b,bool second,Action<bool> set,string tip=""){
            T(name,left,y+29,17,ink);if(tip!="")Tip(left,y,wide-240,42,tip);
            for(int i=0;i<2;i++){bool other=i==1;Button(other?b:a,left+wide-226+i*116,y,110,42,()=>{set(other);KeepSettings();},second==other);}
        }
        Either("Тема",280,"Светлая","Тёмная",dusk,UseTheme);
        Either("Во весь экран  F11",332,"Нет","Да",full,Widen);
        Either("Крупный текст",384,"Нет","Да",large,v=>large=v,"Подписи и пояснения станут больше. Длинные названия могут сократиться, целиком их видно при наведении.");
        Either("Пауза при событиях",436,"Нет","Да",halts,v=>halts=v,"С паузой время останавливается, когда случается что-то из отмеченного ниже. Без неё оно идёт дальше, а готовую модель можно выпустить кнопкой наверху.");
        T("О чём останавливать время",left,506,15,halts?dim:faint);
        for(int i=0,x=left;i<Stops.Length;i++){
            int k=i,w=(int)Len(bold,Stops[i].Name,15)+22;Button(Stops[i].Name,x,520,w,38,()=>{stops[k]=!stops[k];KeepSettings();},halts&&stops[i],halts);if(halts)Tip(x,520,w,38,Stops[i].Say);x+=w+8;
        }
        Button("Готово",left,604,wide,46,()=>{settings=false;KeepSettings();},true);
    }
}
