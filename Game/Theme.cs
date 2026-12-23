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
    static Color ink=>Of(Hex(0x2a2421),Hex(0xf3eadf));
    static Color dim=>Of(Hex(0x6f655c),Hex(0xbcab9b));
    static Color faint=>Of(Hex(0xa5998b),Hex(0x857668)); // switched off
    static Color edge=>Of(Hex(0xded5c5),Hex(0x4a3d34));
    static Color rule=>Of(Hex(0xe9dfcf),Hex(0x3a2f28)); // between rows and behind charts
    // Surfaces.
    static Color paper=>Of(Hex(0xefe8db),Hex(0x191411));
    static Color bar=>Of(Hex(0xfbf8f1),Hex(0x211a16));
    static Color panel=>Of(Hex(0xfffdf9),Hex(0x2a221d));
    static Color navy=>Of(Hex(0xf3ecdf),Hex(0x241d18));
    static Color coal=>Of(Hex(0xfaf5ec),Hex(0x2b221d));
    static Color pick=>Of(Hex(0xf3e8da),Hex(0x4b3528));
    static Color over=>Of(Hex(0xf8efe2),Hex(0x382c25));
    static Color night=>Of(Hex(0x2a201c),Hex(0x211a16));
    static Color veil=>Of(new(.13f,.09f,.07f,.62f),new(.04f,.03f,.02f,.72f));
    static Color dawnTint=>Of(Hex(0xf6ecda),Hex(0x3a2c23));
    // The accent and the text on top of it.
    static Color copper=>Of(Hex(0xa9643a),Hex(0xd08a5c));
    static Color deep=>Of(Hex(0x8c4f2b),Hex(0xe3a378));
    static Color white=>Of(Hex(0xfffdfa),Hex(0x201612));
    // Good and bad figures. The names come from the first interface.
    static Color cyan=>Of(Hex(0x2f7a4f),Hex(0x8fd3a6));
    static Color gold=>Of(Hex(0xb0472f),Hex(0xffb08f));
    static Color leaf=>Of(Hex(0x3f8d60),Hex(0x5fae82));
    static Color brick=>Of(Hex(0xbd6a57),Hex(0xc97a66));
    static Color blush=>Of(Hex(0xd8a493),Hex(0x9c5f4f));
    static Color moss=>Of(Hex(0x7fb492),Hex(0x5f9574));
    static Color wheat=>Of(Hex(0xe0bd72),Hex(0xb08f4a));
    static Color meadow=>Of(Hex(0xdfeadd),Hex(0x2b3a2f)); // soft fill for "enough" and "known"
    static Color hedge=>Of(Hex(0xa9c9b0),Hex(0x50775d));
    static Color rose=>Of(Hex(0xf3ddd3),Hex(0x4a2f27));
    // Charts and drawings.
    static Color mark=>Of(Hex(0x8d8176),Hex(0xa39689));
    static Color sand=>Of(Hex(0xcbb49d),Hex(0x8b7160));
    static Color track=>Of(Hex(0xe6dccb),Hex(0x40342c));
    static Color wire_=>Of(new(Hex(0xdcb89c),.75f),new(Hex(0x8a6146),.75f));
    static Color coolest=>Of(Hex(0xf7efe3),Hex(0x332a24));
    static Color warmest=>Of(Hex(0xd59f77),Hex(0x9a5d38));
    static Color second=>Of(Hex(0x2f6cb3),Hex(0x4a90d9)); // the other side of a comparison
    static Color floor=>Of(Hex(0xe4d6bf),Hex(0x1f1814));
    static Color tileA=>Of(Hex(0xf7efe2),Hex(0x352b25));
    static Color tileB=>Of(Hex(0xf1e6d5),Hex(0x2f2620));
    // Colours of the dark panel on the right. They do not depend on the theme.
    static readonly Color glow=Hex(0xd08a5c),mint=Hex(0x8fd3a6),peach=Hex(0xffb08f);
    static readonly Color[] SeriesDay={Hex(0xa9643a),Hex(0x2f6cb3),Hex(0x2f8f5b),Hex(0x7b52ab),Hex(0xb8860b),Hex(0xc2456a)},SeriesNight={Hex(0xd08a5c),Hex(0x4a90d9),Hex(0x3f9f6c),Hex(0x9a78d0),Hex(0xb8901f),Hex(0xd8607f)};
    static Color[] Series=>dusk?SeriesNight:SeriesDay;
    static readonly Color[] BranchDay={Hex(0x6b7f9e),Hex(0x5f8f6b),Hex(0xc08a2e),Hex(0x8a6fa3),Hex(0xb5635a)},BranchNight={Hex(0x8fa8cf),Hex(0x7db48a),Hex(0xd9b25a),Hex(0xb79ad4),Hex(0xe08d82)};
    static Color[] BranchInk=>dusk?BranchNight:BranchDay;

    // The light theme keeps one dark panel. Everything drawn inside it changes its colour here.
    static readonly Dictionary<Color,Color> evening=new(){[Hex(0x2a2421)]=Hex(0xf3eadf),[Hex(0x6f655c)]=Hex(0xcdbdac),[Hex(0x2f7a4f)]=mint,[Hex(0xb0472f)]=peach,[Hex(0xf3ecdf)]=Hex(0x241a16),[Hex(0xfffdf9)]=Hex(0x352a24),[Hex(0xfaf5ec)]=Hex(0x30261f),
        [Hex(0xded5c5)]=Hex(0x55463c),[Hex(0xa9643a)]=glow,[Hex(0xf3e8da)]=Hex(0x553a28),[Hex(0xf8efe2)]=Hex(0x40322a),[Hex(0x8d8176)]=Hex(0xa39689),[Hex(0xa5998b)]=Hex(0x8b7c6f),[Hex(0xe9dfcf)]=Hex(0x44372f),[Hex(0x3f6f9e)]=Hex(0x8ab4e0),[Hex(0xe6dccb)]=Hex(0x55463c)};
    static Color Evening(Color c)=>evening.TryGetValue(c,out var v)?v:c;
    void UseTheme(bool dark){dusk=dark;dawn=null;}

    // How well a text reads on a surface: 4.5 is enough for small letters.
    static double Contrast(Color a,Color b){
        static double Light(Color c){static double One(double v)=>v<=.04045?v/12.92:Math.Pow((v+.055)/1.055,2.4);return .2126*One(c.R)+.7152*One(c.G)+.0722*One(c.B);}
        double x=Light(a),y=Light(b);return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
}
