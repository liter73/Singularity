// Looks after the table of languages:
// dotnet run --project Tools/Words -- <folder of the repository> [file]
// Every Russian text of the game has to stand in Languages/words.tsv in English and Spanish, with the same holes. With a second argument it also
// writes what the PC game says for each text of the table, as a module for Roblox/tests/tongue.luau.
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Tests, scenarios and names of letters are not shown to players.
HashSet<string> apart=["Scenarios","Friends","Evening","Talk","Tongue"];
HashSet<string> letters=["АВСЕНКМРТХУ","OОILUАВЕЗКМНРСТХУ","Язык / Language","{0} ч{1}"];
var faults=new List<string>();var table=new Dictionary<string,string[]>();
foreach(string line in Tongue.Table().Skip(1)){
    var cells=line.Split('\t');
    if(cells.Length!=3||cells[1]==""||cells[2]==""){if(!(cells.Length==3&&cells[0].Trim()!=""))faults.Add("Not three cells: "+line);}
    if(!table.TryAdd(cells[0],cells))faults.Add("Twice in the table: "+cells[0]);
    string Holes(string s)=>string.Join(",",Regex.Matches(s,@"\{\d+\}").Select(m=>m.Value).Order());
    foreach(string told in cells.Skip(1)){
        if(Holes(told)!=Holes(cells[0]))faults.Add($"Other holes: {cells[0]} | {told}");
        if(Regex.IsMatch(told,"[а-яёА-ЯЁ]"))faults.Add($"Russian letters: {cells[0]} | {told}");
    }
}
int texts=0;
foreach(string folder in new[]{"Domain","Game","Net"})foreach(string file in Directory.GetFiles(Path.Combine(args[0],folder),"*.cs").Order(StringComparer.Ordinal)){
    if(apart.Contains(Path.GetFileNameWithoutExtension(file)))continue;
    foreach(var node in CSharpSyntaxTree.ParseText(File.ReadAllText(file),new CSharpParseOptions(LanguageVersion.Preview)).GetRoot().DescendantNodes()){
        if(!IsText(node)||node.Parent is BinaryExpressionSyntax up&&IsText(up))continue;
        var key=new StringBuilder();int holes=0;Put(node,key,ref holes);string text=key.ToString();
        if(!Regex.IsMatch(text,"[а-яёА-ЯЁ]")||letters.Contains(text))continue;
        texts++;if(!table.ContainsKey(text))faults.Add($"No translation, {Path.GetFileName(file)}: {text}");
    }
}
foreach(string fault in faults.Distinct())Console.WriteLine(fault);
if(faults.Count>0)return 1;
if(args.Length>1){
    string[] fill=["12","1","«Атлас 3»","июль 2027","4,72 млн $","до 5 %","1 месяц","OpenAI"];
    var asked=new List<string>();int turn=0;
    foreach(string key in table.Keys)asked.Add(Regex.Replace(key.StartsWith("# ")?"5 "+key[2..]:key,@"\{\d+\}",_=>fill[turn++%fill.Length]));
    var module=new StringBuilder("return {\n");Tongue english=new("en",Tongue.Table()),spanish=new("es",Tongue.Table());
    foreach(string text in asked)module.Append($"{{{Quote(text)},{Quote(english.Say(text))},{Quote(spanish.Say(text))}}},\n");
    File.WriteAllText(args[1],module+"}\n");
}
Console.WriteLine($"{texts} texts of the game are translated, {table.Count} rows in the table");
return 0;

static string Quote(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n")+"\"";
static bool IsText(SyntaxNode n)=>n is LiteralExpressionSyntax l&&l.Token.Value is string||n is InterpolatedStringExpressionSyntax||n is BinaryExpressionSyntax b&&b.IsKind(SyntaxKind.AddExpression)&&(IsText(b.Left)||IsText(b.Right));
// The text of an expression, everything that is not known before the game runs is a hole with a number.
static void Put(SyntaxNode n,StringBuilder to,ref int holes){
    if(n is LiteralExpressionSyntax l&&l.Token.Value is string s)to.Append(s);
    else if(n is InterpolatedStringExpressionSyntax i)foreach(var part in i.Contents){if(part is InterpolatedStringTextSyntax t)to.Append(t.TextToken.ValueText.Replace("{{","{"));else to.Append("{"+holes+++"}");}
    else if(n is BinaryExpressionSyntax b&&IsText(b)){Put(b.Left,to,ref holes);Put(b.Right,to,ref holes);}
    else to.Append("{"+holes+++"}");
}
