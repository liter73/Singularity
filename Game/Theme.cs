using Godot;
using System;
using System.Collections.Generic;

// Every colour of the game has one name and two values, for the light theme and for the dark one.
// Screens use the names only, so a new screen works in both themes at once.
public partial class Main {
    static bool dusk;
    static Color Of(Color light,Color dark)=>dusk?dark:light;
    static Color Hex(uint v)=>new((v<<8)|255);
    // Text and lines.
    static Color ink=>Of(Hex(0x1d2329),Hex(0xe8edf1));
    static Color dim=>Of(Hex(0x59646e),Hex(0xa5b1bb));
    static Color faint=>Of(Hex(0x646e77),Hex(0xa1adb8)); // switched off
    static Color edge=>Of(Hex(0xd2d8dd),Hex(0x38434c));
    static Color rule=>Of(Hex(0xe2e6ea),Hex(0x2a333b)); // between rows and behind charts
    // Surfaces.
    static Color paper=>Of(Hex(0xe8ebee),Hex(0x11161a));
    static Color bar=>Of(Hex(0xf8f9fa),Hex(0x171d22));
    static Color panel=>Of(Hex(0xffffff),Hex(0x1d242a));
    static Color navy=>Of(Hex(0xeef1f3),Hex(0x192026));
    static Color coal=>Of(Hex(0xf5f7f8),Hex(0x20282f));
    static Color pick=>Of(Hex(0xf5e9e0),Hex(0x46342a));
    static Color over=>Of(Hex(0xf0f3f5),Hex(0x2a333b));
    static Color night=>Of(Hex(0x1b2127),Hex(0x171d22));
    static Color veil=>Of(new(.07f,.09f,.11f,.62f),new(.02f,.03f,.04f,.72f));
    // The accent and the text on top of it.
    static Color copper=>Of(Hex(0xa9643a),Hex(0xd08a5c));
    static Color deep=>Of(Hex(0x8c4f2b),Hex(0xe3a378));
    // Foreground follows the actual surface. A tooltip stays dark in BOTH themes.
    static Color OnFill(Color fill){
        var light=Hex(0xffffff);
        if(Contrast(light,fill)>=4.5)return light;
        var dark=Hex(0x181008);
        return Contrast(dark,fill)>=4.5?dark:Hex(0x000000);
    }
    static Color onAccent=>OnFill(copper);
    static Color onNight=>OnFill(night);
    // Good and bad figures. The names come from the first interface.
    static Color cyan=>Of(Hex(0x2f7a4f),Hex(0x8fd3a6));
    static Color gold=>Of(Hex(0xb0472f),Hex(0xffb08f));
    static Color leaf=>Of(Hex(0x3f8d60),Hex(0x5fae82));
    static Color brick=>Of(Hex(0xbd6a57),Hex(0xc97a66));
    static Color blush=>Of(Hex(0xd8a493),Hex(0x9c5f4f));
    static Color wheat=>Of(Hex(0xe0bd72),Hex(0xb08f4a));
    static Color meadow=>Of(Hex(0xdfeadd),Hex(0x2b3a2f)); // soft fill for "enough" and "known"
    static Color hedge=>Of(Hex(0xa9c9b0),Hex(0x50775d));
    // Charts and drawings.
    static Color mark=>Of(Hex(0x7a8690),Hex(0x94a1ad));
    static Color sand=>Of(Hex(0xb3bdc6),Hex(0x66737f));
    static Color track=>Of(Hex(0xdde2e7),Hex(0x323c45));
    static Color coolest=>Of(Hex(0xedf1f4),Hex(0x28323a));
    static Color warmest=>Of(Hex(0xd08a5e),Hex(0x9a5d38));
    static Color second=>Of(Hex(0x2f6cb3),Hex(0x4a90d9)); // the other side of a comparison
    // Colours of the dark panel on the right. They do not depend on the theme.
    static readonly Color glow=Hex(0xd08a5c),mint=Hex(0x8fd3a6),peach=Hex(0xffb08f);
    // One colour for every studio, in the order they came to the market. A pair of neighbours stays different for the colour-blind too.
    static readonly Color[] SeriesDay={Hex(0xa9643a),Hex(0x2a78d6),Hex(0x2f8f5b),Hex(0x8a5fd0),Hex(0xb8860b),Hex(0xc2456a),Hex(0x4a4fb0),Hex(0x1a9aa5)},SeriesNight={Hex(0xd08a5c),Hex(0x3f8fe0),Hex(0x3f9f6c),Hex(0xa070d8),Hex(0xb8901f),Hex(0xe0508a),Hex(0x7068e8),Hex(0x18aaa8)};
    static Color[] Series=>dusk?SeriesNight:SeriesDay;
    static readonly Color[] BranchDay={Hex(0x6b7f9e),Hex(0x5f8f6b),Hex(0xc08a2e),Hex(0x8a6fa3),Hex(0xb5635a)},BranchNight={Hex(0x8fa8cf),Hex(0x7db48a),Hex(0xd9b25a),Hex(0xb79ad4),Hex(0xe08d82)};
    static Color[] BranchInk=>dusk?BranchNight:BranchDay;

    // The light theme keeps one dark panel. Everything drawn inside it changes its colour here.
    static readonly Dictionary<Color,Color> evening=new(){[Hex(0x1d2329)]=Hex(0xe8edf1),[Hex(0x59646e)]=Hex(0xb4bfc8),[Hex(0x2f7a4f)]=mint,[Hex(0xb0472f)]=peach,[Hex(0xeef1f3)]=Hex(0x1a2026),[Hex(0xffffff)]=Hex(0x232b32),[Hex(0xf5f7f8)]=Hex(0x222a31),
        [Hex(0xd2d8dd)]=Hex(0x3d4852),[Hex(0xa9643a)]=glow,[Hex(0xf5e9e0)]=Hex(0x4d3829),[Hex(0xf0f3f5)]=Hex(0x2f3942),[Hex(0x7a8690)]=Hex(0x94a1ad),[Hex(0x646e77)]=Hex(0xa1adb8),[Hex(0xe2e6ea)]=Hex(0x323c45),[Hex(0xdde2e7)]=Hex(0x3d4852)};
    static Main(){for(int i=1;i<SeriesDay.Length;i++)evening[SeriesDay[i]]=SeriesNight[i];}
    static Color Evening(Color c)=>evening.TryGetValue(c,out var v)?v:c;
    void UseTheme(bool dark){dusk=dark;}

    // How well a text reads on a surface: 4.5 is enough for small letters.
    static double Contrast(Color a,Color b){
        static double Light(Color c){static double One(double v)=>v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);return .2126*One(c.R)+.7152*One(c.G)+.0722*One(c.B);}
        double x=Light(a),y=Light(b);return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
}
