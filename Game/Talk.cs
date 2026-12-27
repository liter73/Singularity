using Godot;

// The language of the letters on the screen. The rules, saves and orders keep their Russian texts, which are also keys. Each text is translated
// at the moment it is drawn or measured, so players of one match may read different languages. The table is Languages/words.tsv.
// Roblox does the same in Roblox/src/client/Tongue.luau, Tools/Words and Roblox/tests/tongue.luau compare the two.
public partial class Main {
    static readonly string[] Tongues=["Русский","English","Español"];
    static readonly string[] TongueCodes=["ru","en","es"];
    static readonly Tongue[] spoken=new Tongue[3];
    static int tongue; // 0 is the language the game is written in
    static string Speak(string text)=>tongue==0?Tongue.Bare(text):(spoken[tongue]??=new(TongueCodes[tongue],Tongue.Table())).Say(text);
    // What a player has written stays as it is.
    static string Raw(string text)=>Tongue.Mark+text;
    static int HomeTongue()=>OS.GetLocaleLanguage() switch{"ru" or "be" or "uk" or "kk"=>0,"es"=>2,_=>1};
}
