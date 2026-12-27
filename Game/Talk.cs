using Godot;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// The language of the letters on the screen. The rules, saves and orders keep their Russian texts, which are also keys. Each text is translated
// at the moment it is drawn or measured, so players of one match may read different languages. The table is Languages/words.tsv.
// Roblox does the same in Roblox/src/client/Tongue.luau, Roblox/tests/tongue.py compares the two.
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
public sealed class Tongue {
    public const char Mark='\u2060';
    // A key with holes: what stands around the holes, the translation with the numbers of the holes, the length of the letters.
    sealed record Form(string[] Parts,string[] Told,int[] Holes,int Weight,int Row);
    readonly Dictionary<string,string> exact=new();
    readonly List<Form> forms=new();
    readonly Dictionary<string,(string Text,int Left)> known=new();
    readonly bool english;
    public Tongue(string code,IEnumerable<string> table){
        english=code=="en";int column=0,row=0;
        foreach(string line in table){
            var cells=line.Split('\t');if(column==0){column=Array.IndexOf(cells,code);continue;}
            if(cells.Length<=column)continue;string key=cells[0],told=cells[column];row++;
            // Spaces at the ends are put back when the text is made, so a key knows itself without them too.
            string bare=key.Trim(' ');if(!key.Contains('{')){exact[key]=told;exact.TryAdd(bare,told.Trim(' '));continue;}
            Add(bare,told.Trim(' '),row);
            // The news of a studio are also shown without its name in front.
            foreach(string gap in Gaps)if(bare.StartsWith("{0}"+gap)&&told.StartsWith("{0}"+gap)&&bare.Length>3+gap.Length){
                string less=bare[(3+gap.Length)..],said=told.Trim(' ')[(3+gap.Length)..];if(less.Contains('{'))Add(less,said,row);else exact.TryAdd(less,said);break;
            }
        }
        // The more letters a key has, the better it knows what it is about.
        forms.Sort((a,b)=>a.Weight!=b.Weight?b.Weight-a.Weight:a.Row!=b.Row?a.Row-b.Row:b.Parts.Length-a.Parts.Length);
    }
    static readonly string[] Gaps=[" ",": "];
    void Add(string key,string told,int row){
        var holes=Regex.Matches(key,@"\{(\d+)\}");
        var parts=Regex.Split(key,@"\{\d+\}");var order=holes.Select(h=>h.Groups[1].Value).ToList();
        forms.Add(new(parts,Regex.Split(told,@"\{\d+\}"),Regex.Matches(told,@"\{(\d+)\}").Select(h=>order.IndexOf(h.Groups[1].Value)).ToArray(),parts.Sum(p=>Encoding.UTF8.GetByteCount(p)),row));
    }
    public static IEnumerable<string> Table(){
        using var s=new StreamReader(typeof(Tongue).Assembly.GetManifestResourceStream("Singularity.Languages.words.tsv")!,Encoding.UTF8);
        while(s.ReadLine() is {} line)yield return line;
    }
    public static string Bare(string text)=>text.Length>0&&text[0]==Mark?text[1..]:text;
    public string Say(string text)=>text==""?"":text[0]==Mark?text[1..]:Turn(text,0).Text;
    static bool Letter(char c)=>c is >='\u0400' and <='\u047f';
    static int Count(string s){int n=0;foreach(char c in s)if(Letter(c))n++;return n;}
    (string Text,int Left) Turn(string s,int deep){
        if(known.TryGetValue(s,out var had))return had;
        var r=Count(s)==0?(Tidy(s),0):Find(s,deep);
        if(known.Count>20000)known.Clear();
        return known[s]=r;
    }
    string Look(string s){
        if(exact.TryGetValue(s,out var r))return r;
        // The same words with a large or a small first letter.
        char c=s[0];if(!Letter(c))return null;
        bool small=char.IsLower(c);return exact.TryGetValue((small?char.ToUpperInvariant(c):char.ToLowerInvariant(c))+s[1..],out r)&&r!=""?(small?r[..1].ToLowerInvariant():r[..1].ToUpperInvariant())+r[1..]:null;
    }
    (string Text,int Left) Find(string s,int deep){
        if(Look(s) is {} whole)return (Tidy(whole),0);
        string core=s.Trim(' ');if(core!=s){var (t,l)=Turn(core,deep);int from=s.IndexOf(core[0]);return (s[..from]+t+s[(from+core.Length)..],l);}
        if(deep>7)return (s,Count(s));
        var best=(Text:s,Left:Count(s)+1);
        bool Better((string Text,int Left) r){if(r.Left<best.Left)best=r;return best.Left==0;}
        // A number and what is counted: only 1 is followed by the singular.
        foreach(string sign in Money)if(s.EndsWith(sign)){var (t,l)=Turn(s[..^2],deep);return (Tidy(t+sign),l);}
        int digits=Number(s);
        if(digits>0&&digits<s.Length){
            string number=s[..digits],rest=s[digits..],word=rest.TrimStart(' ','\u00a0');
            if(Look(rest) is {} unit)return (Tidy(number+unit),0);
            if(number!="1"&&exact.TryGetValue("# "+word,out var many))return (Tidy(number)+" "+many,0);
            if(Look(word) is {} one)return (Tidy(number)+rest[..^word.Length]+one,0);
        }
        foreach(var f in forms){
            if(Match(f.Parts,s) is not {} holes)continue;
            var told=new StringBuilder(f.Told[0]);int left=0;
            for(int i=0;i<f.Holes.Length;i++){var (t,l)=Turn(holes[f.Holes[i]],deep+1);left+=l;told.Append(t).Append(f.Told[i+1]);}
            if(Better((Tidy(told.ToString()),left)))return best;
        }
        if(s[^1] is '.' or ',' or ':' or ';' or '!' or '?'){var (t,l)=Turn(s[..^1],deep+1);if(Better((t+s[^1],l)))return best;}
        // Signs at the ends.
        int a=0,b=s.Length;while(a<b&&!Letter(s[a])&&!char.IsAsciiLetterOrDigit(s[a]))a++;while(b>a&&!Letter(s[b-1])&&!char.IsAsciiLetterOrDigit(s[b-1]))b--;
        if(a>0||b<s.Length){var (t,l)=Turn(s[a..b],deep+1);if(Better((Tidy(Quoted(s[..a])+t+Quoted(s[b..])),l)))return best;}
        foreach(string cut in Cuts){
            if(!s.Contains(cut))continue;
            var parts=s.Split(cut);var told=new string[parts.Length];int left=0;
            for(int i=0;i<parts.Length;i++){string p=parts[i];if(p=="")told[i]="";else{var (t,l)=Turn(cut==". "&&i<parts.Length-1?p+".":p,deep+1);told[i]=t;left+=l;}}
            string glue=cut switch{" и "=>english?" and ":" y ",". "=>" ",_=>cut};
            if(Better((string.Join(glue,told),left)))return best;
        }
        // Word by word, only when every word is known: names of models are made like this.
        var words=s.Split(' ');
        if(words.Length>1){var told=new string[words.Length];int left=0;for(int i=0;i<words.Length;i++){if(words[i]=="")told[i]="";else{var (t,l)=Turn(words[i],deep+1);told[i]=t;left+=l;}}if(left==0)return (Tidy(string.Join(" ",told)),0);if(words.Length<4)Better((string.Join(" ",told),left));}
        return best.Left>Count(s)?(s,Count(s)):best;
    }
    static readonly string[] Money=["\u00a0$"," $"];
    static readonly string[] Cuts=["\n",". ","; "," · ",": ",", ","  "," и "," → "," — ","/","\u00a0"];
    string Quoted(string s)=>english?s.Replace('«','“').Replace('»','”'):s;
    // Digits at the beginning with their groups and the comma.
    static int Number(string s){
        int i=0;if(i<s.Length&&(s[i] is '+' or '−' or '-' or '×'))i++;int from=i;
        while(i<s.Length&&(char.IsAsciiDigit(s[i])||i>from&&(s[i] is ',' or '\u00a0' or '.')&&i+1<s.Length&&char.IsAsciiDigit(s[i+1])))i++;
        if(i==from)return 0;
        return i+1<s.Length&&(s[i]==' '||s[i]=='\u00a0')&&s[i+1]=='%'?i+2:i;
    }
    // What stands in the holes. The words around them are looked for from left to right, the last ones stand at the end.
    static string[] Match(string[] parts,string s){
        string first=parts[0],last=parts[^1];if(s.Length<first.Length+last.Length||!s.StartsWith(first,StringComparison.Ordinal)||!s.EndsWith(last,StringComparison.Ordinal))return null;
        var holes=new string[parts.Length-1];int at=first.Length,end=s.Length-last.Length;
        for(int i=1;i<parts.Length-1;i++){int next=s.IndexOf(parts[i],at,end-at,StringComparison.Ordinal);if(next<0)return null;holes[i-1]=s[at..next];at=next+parts[i].Length;}
        holes[^1]=s[at..end];return holes;
    }
    // Numbers in the English way: 1,234.5 and $5.
    string Tidy(string s){
        if(!english)return s;
        bool digit=false;foreach(char c in s)if(char.IsAsciiDigit(c)){digit=true;break;}if(!digit)return s;
        s=Regex.Replace(s,@"([0-9]),([0-9]{1,2})(?![0-9])","$1.$2");
        s=Regex.Replace(s,"([0-9])\u00a0([0-9]{3})(?![0-9])","$1,$2");
        s=Regex.Replace(s,"([0-9])[ \u00a0]%","$1%");
        s=Regex.Replace(s,"([0-9][0-9.,]*[KMBT]?)[ \u00a0]\\$","$$$1");
        return Regex.Replace(s,@"\$([+−-])","$1$$");
    }
}
