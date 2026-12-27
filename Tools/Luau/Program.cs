using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Singularity.Luau;

// Turns the game (C#) into Luau for Roblox, one module for a file: the rules from Domain and the screens from Game.
// Both editions then share one source: a rule or a screen changed there changes on Roblox with the next build.
// Usage: dotnet run --project Tools/Luau -- <folder of the repository> <folder for the rules or -> <folder for the screens>
var root=args[0];var parse=new CSharpParseOptions(LanguageVersion.Preview);
List<SyntaxTree> Read(string folder)=>Directory.GetFiles(Path.Combine(root,folder),"*.cs").OrderBy(f=>f,StringComparer.Ordinal).Select(f=>CSharpSyntaxTree.ParseText(File.ReadAllText(f),parse,f,Encoding.UTF8)).ToList();
var usings=CSharpSyntaxTree.ParseText("global using System;global using System.Collections.Generic;global using System.IO;global using System.Linq;global using System.Threading;global using System.Threading.Tasks;",parse);
var refs=((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p=>MetadataReference.CreateFromFile(p)).ToArray();
var domain=Read("Domain");
int faults=args[1]=="-"?0:Make("Rules",domain,domain,[usings],args[1]);
if(args.Length>2){var game=Read("Game");faults+=Make("Screens",game,[..domain,..Read("Net"),..game],[],args[2]);}
return faults==0?0:1;

int Make(string name,List<SyntaxTree> trees,List<SyntaxTree> known,SyntaxTree[] extra,string target){
    // The rules and the network get their common usings, the screens name everything they use.
    if(extra.Length==0)known=known.Select(t=>trees.Contains(t)?t:CSharpSyntaxTree.ParseText("using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Threading;using System.Threading.Tasks;"+t.GetText(),parse,t.FilePath,Encoding.UTF8)).ToList();
    var all=CSharpCompilation.Create(name,[..known,..extra],refs,new(OutputKind.DynamicallyLinkedLibrary));
    var bad=all.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error).ToArray();
    if(bad.Length>0){foreach(var d in bad.Take(20))Console.Error.WriteLine(d);return bad.Length;}
    var writer=new Writer(all,trees,name=="Screens");Directory.CreateDirectory(target);
    foreach(var old in Directory.GetFiles(target,"*.luau"))File.Delete(old);
    foreach(var (file,text) in writer.Files())File.WriteAllText(Path.Combine(target,file+".luau"),text);
    foreach(var f in writer.Faults.Distinct())Console.Error.WriteLine(f);
    Console.WriteLine($"{name}: {trees.Count} files of C#, {Directory.GetFiles(target,"*.luau").Sum(f=>new FileInfo(f).Length)/1000} KB of Luau, {writer.Faults.Distinct().Count()} faults");
    return writer.Faults.Count;
}
