using Godot;
using System;
using System.Collections.Generic;

// Music and signals.
public partial class Main {
    static readonly string[] Tunes={"morning","night","growth"};
    int masterLevel=100,musicLevel=50,signalLevel=70,tune;
    bool hush,ticks=true,bells=true; // silence while the game is not in front, a sound for every month, sounds of a match
    bool sounded,away;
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
        if(music==null){
            music=new();signals=new(){MaxPolyphony=4};AddChild(music);AddChild(signals);
            music.Finished+=()=>{tune=(tune+1)%Tunes.Length;silence=9;};
        }
        silence=1;Levels();
    }
    void Levels(){if(music==null)return;float all=hush&&away?0:Volume(masterLevel);music.VolumeLinear=all*Volume(musicLevel);signals.VolumeLinear=all*Volume(signalLevel);}
    // The next tune starts after a short silence. Without music nothing is loaded.
    void PlayMusic(float delta){
        if(preview||music==null)return;
        if(musicLevel==0||masterLevel==0){if(music.Playing)music.Stop();silence=0;return;}
        if(music.Playing||(silence-=delta)>0)return;
        music.Stream=Sound(Tunes[tune]);if(music.Stream!=null)music.Play();
    }
    void Signal(string name){
        sounded=true;if(preview||signals==null||signalLevel==0||masterLevel==0||name=="month"&&!ticks||Sound(name) is not {} sound)return;
        signals.Stream=sound;signals.Play();
    }
}
