using Godot;
using Singularity.Race;
using System;
using System.Linq;
using System.Collections.Generic;

// Music, signals and the settings of the program. They belong to the computer, not to a campaign, so they live in their own file.
public partial class Main {
    const string SettingsPath="user://settings.cfg";
    static readonly string[] Tunes={"morning","night","growth"};
    int musicLevel=50,signalLevel=70,tune;
    bool settings,wide,sounded;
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
            UseTheme((bool)file.GetValue("window","dark",false));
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
    // One signal for everything that has just happened: the most important of the new lines.
    void SignalNews(int from,bool month){
        string best=w.Log.Skip(from).Select(l=>Tales.Signal(Story(l))).Append(month?"month":"").MaxBy(s=>Array.IndexOf(Tales.Signals,s));
        if(w.Over&&w.Me.Closed)best="bad";
        if(best!="")Signal(best);
    }
    void Widen(bool on){
        wide=on;DisplayServer.WindowSetMode(on?DisplayServer.WindowMode.Fullscreen:DisplayServer.WindowMode.Windowed);
    }
    void KeepSettings(){
        if(preview)return;
        var file=new ConfigFile();file.SetValue("sound","music",musicLevel);file.SetValue("sound","signals",signalLevel);file.SetValue("window","full",wide);file.SetValue("window","dark",dusk);file.Save(SettingsPath);
    }
    void SettingsBox(){
        overlay=true;hit.Clear();named.Clear();hint="";
        DrawRect(new Rect2(-192,0,1472,768),veil);Panel(314,150,444,450);
        T("Настройки",342,196,26,ink);
        void Level(string name,int y,int value,Action<int> set){
            T(name,342,y,17,ink);string now=value==0?"выключено":value+" %";Put(bold,now,730-Len(bold,now,16),y,16,value==0?dim:copper);
            Slider(352,y+26,368,0,100,5,value,v=>{if(v==value)return;set(v);Levels();});
        }
        Level("Музыка",240,musicLevel,v=>musicLevel=v);
        Level("Звуки",304,signalLevel,v=>signalLevel=v);
        void Switch(string name,int y,bool on,Action act){T(name,342,y+29,17,ink);Button(on?"Да":"Нет",630,y,100,42,act,on);}
        T("Тема",342,393,17,ink);
        for(int i=0;i<2;i++){bool dark=i==1;Button(dark?"Тёмная":"Светлая",498+i*119,364,113,42,()=>{UseTheme(dark);KeepSettings();},dusk==dark);}
        Switch("Во весь экран  F11",416,wide,()=>{Widen(!wide);KeepSettings();});
        Switch("Советы на главном экране",468,w.Me.Tutorial,()=>w.Me.Tutorial=!w.Me.Tutorial);
        Button("Готово",342,534,388,46,()=>{settings=false;KeepSettings();},true);
    }
}
