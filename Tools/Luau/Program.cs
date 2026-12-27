using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Singularity.Luau;

// Turns the rules of the game (Domain, C#) into Luau for Roblox, one module for a file.
// Both editions then share one source: a rule changed in Domain changes on Roblox with the next build.
// Usage: dotnet run --project Tools/Luau -- <Domain folder> <output folder>
var source=args[0];var target=args[1];
var parse=new CSharpParseOptions(LanguageVersion.Preview);
var trees=Directory.GetFiles(source,"*.cs").OrderBy(f=>f,StringComparer.Ordinal).Select(f=>CSharpSyntaxTree.ParseText(File.ReadAllText(f),parse,f,Encoding.UTF8)).ToList();
var usings=CSharpSyntaxTree.ParseText("global using System;global using System.Collections.Generic;global using System.IO;global using System.Linq;global using System.Threading;global using System.Threading.Tasks;",parse);
var refs=((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p=>MetadataReference.CreateFromFile(p));
var all=CSharpCompilation.Create("Domain",[..trees,usings],refs,new(OutputKind.DynamicallyLinkedLibrary));
var bad=all.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error).ToArray();
if(bad.Length>0){foreach(var d in bad.Take(20))Console.Error.WriteLine(d);return 1;}
var writer=new Writer(all,trees);
Directory.CreateDirectory(target);
foreach(var old in Directory.GetFiles(target,"*.luau"))File.Delete(old);
foreach(var (name,text) in writer.Files())File.WriteAllText(Path.Combine(target,name+".luau"),text);
foreach(var f in writer.Faults.Distinct())Console.Error.WriteLine(f);
Console.WriteLine($"Rules: {trees.Count} files of C#, {Directory.GetFiles(target,"*.luau").Sum(f=>new FileInfo(f).Length)/1000} KB of Luau, {writer.Faults.Count} faults");
return writer.Faults.Count==0?0:1;
