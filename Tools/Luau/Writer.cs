using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
namespace Singularity.Luau;

// Declarations: classes, records, enums, static fields in the order they need each other, and the shape of everything that is saved.
sealed class Writer(CSharpCompilation all,List<SyntaxTree> trees,bool screens=false){
    // Files, reflection and JSON belong to .NET. Roblox has its own versions of these members in Roblox/src/shared/Kernel.
    static readonly HashSet<string> Skipped=["Codes","Orders","Order","World.Encode","World.Decode","World.Widen","World.Bytes","World.Read","World.Print","World.Become","World.fields","World.Alive","World.Graft","World.Same",
        "Epilogue.Pack","Epilogue.Open","Epilogue.Sum","Epilogue.Encode","Epilogue.Read","Epilogue.Parse","Rulebook.Copy"];
    // Screens: whole files and single members that touch the computer (windows, files, sockets, keys, drawing itself). Roblox has its own ones in Roblox/src/client.
    static readonly HashSet<string> OwnFiles=["Audio","Router","Scenarios","Evening","Friends","Talk","Tongue"];
    static readonly HashSet<string> Own=[..("_Ready Preview _Notification _Process _Input _Draw hit t Main Hits hit "+
        "Speak Raw tongue Tongues Face sans bold mono f Seen Place nights Night styles Box Panel Shade R Dot Put Len Hair "+
        "Blank blanks blankOrder Field TypeKey Fill named Link Drawn Press PressLast Slide ClickAt Sees SendSlide Slider slide slideKey slideNow slideNext slideRest SlidePause slideAt slideZoom "+
        "Hex SettingsPath Shelves Widths Paces Windowed Themes Act Acts keys Is KeyName KeyOf OpenSettings KeepSettings ForgetSettings full WidthOf HeightOf ShowWindow Widen SettingsPane ScreenRows SoundRows KeyRows Bind NetRows DataRows Version "+
        "router scout door gate shown outside doorDraft Full MatchFolder keyFile secret Secret Myself copies copiesRead Copies Seat OpenRoom Resume Join JoinTyped LeaveParty QuitParty TakeOver Code Findings StopScout RunParty Heir Follow Go "+
        "LoadStudio SaveStudio StudioKey RunStudio NextMonth StepStudio shade DrawWindow StudioMenu Quit WelcomeKey DrawNav sheets Country DrawWelcome RoomKey "+
        "PastPath SlotPath StudioPath brew ReadCards ReadPasts KeepPast KeepPasts StartCampaign Brew Enter ContinueCampaign Erase AskKey DrawNet DrawCalling DrawInvite codeKept codeAt previewRooms DrawReturning ShutBox MatchMenu").Split(' ')];
    public bool Hand(ISymbol s)=>screens&&(s.ContainingType is {Name:"Main"} or {Name:"Hits"}?Own.Contains(s.Name):false);
    bool Mine(SyntaxTree t)=>!OwnFiles.Contains(Path.GetFileNameWithoutExtension(t.FilePath));
    public readonly List<string> Faults=new();
    public readonly HashSet<string> Used=new();
    public CSharpCompilation All=>all;
    readonly Dictionary<SyntaxTree,SemanticModel> models=new();
    public SemanticModel Of(SyntaxTree t)=>models.TryGetValue(t,out var m)?m:models[t]=all.GetSemanticModel(t);
    public SemanticModel Of(SyntaxNode n)=>Of(n.SyntaxTree);
    public bool Screens=>screens;
    public void Fault(SyntaxNode n,string what){var at=n.GetLocation().GetLineSpan();Faults.Add($"{Path.GetFileName(at.Path)}:{at.StartLinePosition.Line+1}: {what}: {(n.ToString().Length>90?n.ToString()[..90]:n)}");}
    public bool Ours(ISymbol s)=>s!=null&&SymbolEqualityComparer.Default.Equals(s.ContainingAssembly,all.Assembly);
    static readonly HashSet<string> Words=["and","break","do","else","elseif","end","false","for","function","if","in","local","nil","not","or","repeat","return","then","true","until","while","continue","type","export","self","math","table","string","utf8","R","D"];
    public static string Safe(string name)=>Words.Contains(name)?name+"_":name.TrimStart('@');
    public string TypeName(ITypeSymbol t)=>(t.ContainingType!=null?TypeName(t.ContainingType)+"_":"")+t.Name;
    public string Global(ITypeSymbol t){var n=TypeName(t.OriginalDefinition);Used.Add(n);return n;}
    // Overloads get the number of their parameters, and their types when the number is the same.
    readonly Dictionary<ISymbol,string> names=new(SymbolEqualityComparer.Default);
    public string Name(IMethodSymbol m){
        m=(m.ReducedFrom??m).OriginalDefinition;if(names.TryGetValue(m,out var had))return had;
        var kin=m.ContainingType.GetMembers(m.Name).OfType<IMethodSymbol>().Where(x=>!Skip(x)).ToArray();string name=Safe(m.Name);
        if(kin.Length>1){
            name+=m.Parameters.Length;
            if(kin.Count(x=>x.Parameters.Length==m.Parameters.Length)>1)name+="_"+string.Join("",m.Parameters.Select(p=>p.Type is IArrayTypeSymbol a?a.ElementType.Name+"s":p.Type.Name));
        }
        return names[m]=name;
    }
    public bool Skip(ISymbol s)=>Skipped.Contains(TypeNameOf(s))||s.ContainingType!=null&&(Skipped.Contains(TypeNameOf(s.ContainingType))||Skipped.Contains(TypeNameOf(s.ContainingType)+"."+s.Name));
    string TypeNameOf(ISymbol s)=>s is ITypeSymbol t?TypeName(t):"";
    // A property without a body is a plain field of the table.
    public static bool Auto(IPropertySymbol p)=>!p.IsIndexer&&(p.DeclaringSyntaxReferences.Length==0||p.DeclaringSyntaxReferences[0].GetSyntax() is ParameterSyntax||
        p.DeclaringSyntaxReferences[0].GetSyntax() is PropertyDeclarationSyntax {ExpressionBody:null} d&&d.AccessorList!.Accessors.All(a=>a.Body==null&&a.ExpressionBody==null));
    public string Zero(ITypeSymbol t)=>t.OriginalDefinition.SpecialType==SpecialType.System_Nullable_T||!t.IsValueType?"nil":t.SpecialType==SpecialType.System_Boolean?"false":
        t.ContainingNamespace?.Name=="Godot"?t.Name switch{"Vector2"=>"R.v2(0,0)","Rect2"=>"R.rect(0,0,0,0)",_=>"0"}:t is INamedTypeSymbol {IsTupleType:true} u?"{"+string.Join(",",u.TupleElements.Select(e=>Zero(e.Type)))+"}":"0";

    IEnumerable<INamedTypeSymbol> Types(){
        foreach(var tree in trees.Where(Mine)){var m=Of(tree);foreach(var d in tree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>())yield return (INamedTypeSymbol)m.GetDeclaredSymbol(d)!;}
    }
    // Static fields wait for those they are computed from, also through the methods they call.
    List<(ISymbol Symbol,ExpressionSyntax Value)> Statics(){
        var list=new List<(ISymbol Symbol,ExpressionSyntax Value)>();
        foreach(var tree in trees.Where(Mine)){
            var m=Of(tree);
            foreach(var n in tree.GetRoot().DescendantNodes()){
                if(n is VariableDeclaratorSyntax {Parent.Parent:FieldDeclarationSyntax} v&&m.GetDeclaredSymbol(v) is IFieldSymbol {IsStatic:true} f&&!Skip(f)&&!Hand(f))list.Add((f,v.Initializer?.Value));
                if(n is PropertyDeclarationSyntax q&&m.GetDeclaredSymbol(q) is IPropertySymbol {IsStatic:true} p&&Auto(p)&&!Skip(p)&&!Hand(p))list.Add((p,q.Initializer?.Value));
            }
        }
        var where=list.ToDictionary(x=>x.Symbol,x=>x,SymbolEqualityComparer.Default);var known=new Dictionary<ISymbol,HashSet<ISymbol>>(SymbolEqualityComparer.Default);
        HashSet<ISymbol> Needs(ISymbol s){
            if(known.TryGetValue(s,out var got))return got;var need=known[s]=new(SymbolEqualityComparer.Default);
            IEnumerable<SyntaxNode> bodies=where.TryGetValue(s,out var x)?x.Value==null?[]:[x.Value]:s.DeclaringSyntaxReferences.Select(r=>r.GetSyntax());
            foreach(var body in bodies){
                var m=Of(body);
                foreach(var n in body.DescendantNodesAndSelf().OfType<ExpressionSyntax>()){
                    var t=m.GetSymbolInfo(n).Symbol;if(t is IMethodSymbol {MethodKind:MethodKind.Constructor} c)t=c.ContainingType;if(t==null||!Ours(t)||t is ITypeSymbol&&n is not BaseObjectCreationExpressionSyntax)continue;
                    if(where.ContainsKey(t))need.Add(t);else if(t is IMethodSymbol or IPropertySymbol&&!SymbolEqualityComparer.Default.Equals(t,s)&&!Skip(t))need.UnionWith(Needs(t));
                }
            }
            return need;
        }
        var done=new List<(ISymbol,ExpressionSyntax)>();var seen=new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        void Visit(ISymbol s){if(!seen.Add(s))return;foreach(var n in Needs(s))Visit(n);done.Add(where[s]);}
        foreach(var x in list)Visit(x.Symbol);return done;
    }

    public IEnumerable<(string Name,string Text)> Files(){
        string head=(screens?"":"--!native\n")+"--!optimize 2\n--!nocheck\n--!nolint\n-- Made by Tools/Luau from "+(screens?"Game":"Domain")+". Change the C# file, not this one.\n";
        var modules=new List<string>();
        foreach(var tree in trees.Where(Mine)){
            string file=Path.GetFileNameWithoutExtension(tree.FilePath);var m=Of(tree);Used.Clear();var text=new StringBuilder();
            foreach(var d in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>()){var t=(INamedTypeSymbol)m.GetDeclaredSymbol(d)!;if(!Skip(t)&&!Hand(t))Declare(t,d,text);}
            if(text.Length==0)continue;modules.Add(file);
            yield return (file,head+"return function(D,R)\n"+Head()+text+"end\n");
        }
        Used.Clear();var fields=new StringBuilder();
        foreach(var (s,value) in Statics()){
            if(s is IFieldSymbol {IsConst:true} c){fields.Append($"{Global(s.ContainingType)}.{s.Name}={Body.Literal(c.ConstantValue)}\n");continue;}
            var type=s is IFieldSymbol f?f.Type:((IPropertySymbol)s).Type;
            if(value==null){fields.Append($"{Global(s.ContainingType)}.{s.Name}={Zero(type)}\n");continue;}
            var b=new Body(this);string e=b.Take(value,type);fields.Append(b.Text(0,$"{Global(s.ContainingType)}.{s.Name}={e}"));
        }
        // A function may hold two hundred locals, so the values are split between several.
        yield return ("Values",head+"return function(D,R)\n"+Head()+fields+"end\n");
        if(screens){yield return ("Index",Index(modules));yield break;}
        var shape=new StringBuilder("-- Made by Tools/Luau from Domain.\nlocal S={}\n");
        foreach(var t in Types().Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).Where(t=>!t.IsStatic&&t.TypeKind!=TypeKind.Enum&&!Skip(t)))
            shape.Append($"S.{TypeName(t)}={{{string.Join(",",Saved(t).Select(p=>$"{{\"{p.Name}\",{Describe(p.Type)}}}"))}}}\n");
        shape.Append("-- Commands of a player with the types of what they take after the studio of the sender.\nS.Orders={\n");
        foreach(var (name,types,free) in Commands())shape.Append($"\t{name}={{{string.Join(",",types.Select((t,i)=>$"{{{t},{(free[i]?"true":"false")}}}"))}}},\n");
        shape.Append("}\n");
        if(all.GetTypeByMetadataName("Singularity.World")?.GetMembers("Now").FirstOrDefault() is IFieldSymbol {HasConstantValue:true} now)shape.Append($"-- Saves of other rules are not opened.\nS.Edition={now.ConstantValue}\n");
        shape.Append("-- Names of enumerations.\nS.Enums={\n");
        foreach(var t in Types().Where(t=>t.TypeKind==TypeKind.Enum))shape.Append($"\t{TypeName(t)}={{{string.Join(",",t.GetMembers().OfType<IFieldSymbol>().Select(f=>$"{f.Name}={f.ConstantValue}"))}}},\n");
        yield return ("Shape",shape+"}\nreturn S\n");
        yield return ("Index",Index(modules));
    }
    string Index(List<string> modules)=>"-- Made by Tools/Luau.\nreturn {Classes={"+string.Join(",",Types().Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).Where(t=>t.TypeKind!=TypeKind.Enum&&!Skip(t)).Select(t=>$"\"{TypeName(t)}\""))+"},Files={"+string.Join(",",modules.Select(x=>$"\"{x}\""))+"}}\n";
    string Head()=>Used.Count==0?"":"local "+string.Join(",",Used.Order(StringComparer.Ordinal))+"="+string.Join(",",Used.Order(StringComparer.Ordinal).Select(n=>"D."+n))+"\n";
    static IEnumerable<IPropertySymbol> Saved(INamedTypeSymbol t)=>t.GetMembers().OfType<IPropertySymbol>().Where(p=>!p.IsStatic&&p.Name!="EqualityContract"&&Auto(p)&&!p.GetAttributes().Any(a=>a.AttributeClass!.Name=="JsonIgnoreAttribute"));
    // Types for the reader and writer of saves: a letter for a plain value, a table for a list, a dictionary or a tuple, a name for a class.
    public string Describe(ITypeSymbol t){
        if(t.OriginalDefinition.SpecialType==SpecialType.System_Nullable_T)return $"{{\"?\",{Describe(((INamedTypeSymbol)t).TypeArguments[0])}}}";
        if(t.TypeKind==TypeKind.Enum)return "\"i\"";
        if(t is IArrayTypeSymbol a)return $"{{\"[\",{Describe(a.ElementType)}}}";
        switch(t.SpecialType){case SpecialType.System_Boolean:return "\"b\"";case SpecialType.System_String:return "\"s\"";case SpecialType.System_Double:return "\"d\"";case SpecialType.System_Int32 or SpecialType.System_Int64:return "\"i\"";}
        if(t is INamedTypeSymbol n){
            if(n.IsTupleType)return $"{{\"(\",{string.Join(",",n.TupleElements.Select(e=>Describe(e.Type)))}}}";
            if(n.Name=="List"||n.Name=="IReadOnlyList")return $"{{\"[\",{Describe(n.TypeArguments[0])}}}";
            if(n.Name is "Dictionary" or "SortedDictionary")return $"{{\"{(n.Name=="Dictionary"?"{":"<")}\",{Describe(n.TypeArguments[0])},{Describe(n.TypeArguments[1])}}}";
            if(Ours(n))return $"\"{TypeName(n)}\"";
        }
        return "\"-\"";
    }
    IEnumerable<(string,string[],bool[])> Commands(){
        var tree=trees.First(t=>t.FilePath.EndsWith("Orders.cs"));var m=Of(tree);
        var field=tree.GetRoot().DescendantNodes().OfType<VariableDeclaratorSyntax>().First(v=>v.Identifier.Text=="names");
        foreach(var n in field.DescendantNodes().OfType<InvocationExpressionSyntax>()){
            string name=((MemberAccessExpressionSyntax)n.ArgumentList.Arguments[0].Expression).Name.Identifier.Text;
            var world=all.GetTypeByMetadataName("Singularity.World")!;
            var method=world.GetMembers(name).OfType<IMethodSymbol>().First(x=>x.DeclaredAccessibility==Accessibility.Public&&x.ReturnType.SpecialType==SpecialType.System_Boolean&&x.Parameters.Length>0&&x.Parameters[0].Type.Name=="Studio"&&(name!="Leave"||x.Parameters[1].Type.Name=="Site"));
            var p=method.Parameters.Skip(1).ToArray();yield return ($"[\"{name}\"]",[$"\"{Name(method)}\"",..p.Select(x=>Describe(x.Type))],[false,..p.Select(x=>!x.Type.IsValueType||x.Type.Name=="Nullable")]);
        }
    }

    // A class table with a constructor, methods and computed properties. Plain properties are fields.
    void Declare(INamedTypeSymbol t,TypeDeclarationSyntax d,StringBuilder text){
        string name=Global(t);var m=Of(d);
        bool first=SymbolEqualityComparer.Default.Equals(t,t)&&t.DeclaringSyntaxReferences[0].GetSyntax()==d;
        if(first&&!t.IsStatic)Construct(t,name,text);
        foreach(var x in d.Members){
            var s=m.GetDeclaredSymbol(x);if(s!=null&&(Skip(s)||Hand(s)))continue;
            if(x is MethodDeclarationSyntax f){
                var symbol=(IMethodSymbol)s!;var b=new Body(this);
                text.Append(b.Function($"function {name}{(symbol.IsStatic?".":":")}{Name(symbol)}",symbol,f.Body,f.ExpressionBody?.Expression,Hot(symbol,f)));
            }else if(x is PropertyDeclarationSyntax p&&!Auto((IPropertySymbol)s!)){
                var symbol=(IPropertySymbol)s!;var get=p.AccessorList?.Accessors.FirstOrDefault(a=>a.Kind()==SyntaxKind.GetAccessorDeclaration);
                if(p.AccessorList?.Accessors.Any(a=>a.Kind() is SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration)==true)Fault(x,"a computed property with a setter");
                text.Append(new Body(this).Function($"function {name}{(symbol.IsStatic?".":":")}{Safe(symbol.Name)}",symbol.GetMethod!,get?.Body,p.ExpressionBody?.Expression??get?.ExpressionBody?.Expression,false));
            }else if(x is IndexerDeclarationSyntax or OperatorDeclarationSyntax or EventDeclarationSyntax)Fault(x,"not supported here");
        }
    }
    // Long work asks from time to time whether the server needs a pause.
    static bool Hot(IMethodSymbol s,MethodDeclarationSyntax f)=>f.Body!=null&&f.Body.Statements.Count>1&&s.ContainingType.Name is "World" or "Bot" or "Engineer";
    void Construct(INamedTypeSymbol t,string name,StringBuilder text){
        var lead=t.InstanceConstructors.FirstOrDefault(c=>c.DeclaringSyntaxReferences.Length>0&&c.DeclaringSyntaxReferences[0].GetSyntax() is TypeDeclarationSyntax);
        var own=t.InstanceConstructors.Where(c=>c.DeclaringSyntaxReferences.Length>0&&c.DeclaringSyntaxReferences[0].GetSyntax() is ConstructorDeclarationSyntax).ToArray();
        if(own.Length>1||own.Length==1&&lead!=null)Fault(t.DeclaringSyntaxReferences[0].GetSyntax(),"several constructors");
        var made=own.FirstOrDefault()??lead;var b=new Body(this);var args=made==null?[]:made.Parameters.Select(p=>b.Local(p)).ToArray();
        if(made!=null)b.Defaults(made);
        var parts=new List<string>();
        if(lead!=null&&t.IsRecord)foreach(var p in lead.Parameters)parts.Add($"{Safe(p.Name)}={b.Local(p)}");
        foreach(var p in t.GetMembers()){
            if(p.IsStatic||p.IsImplicitlyDeclared||Hand(p)||!Mine(p.DeclaringSyntaxReferences[0].SyntaxTree))continue;var type=p is IPropertySymbol q&&Auto(q)?q.Type:p is IFieldSymbol f?f.Type:null;if(type==null)continue;
            var syntax=p.DeclaringSyntaxReferences[0].GetSyntax();if(syntax is ParameterSyntax)continue;
            var value=syntax is PropertyDeclarationSyntax a?a.Initializer?.Value:(syntax as VariableDeclaratorSyntax)?.Initializer?.Value;
            string e=value==null?Zero(type):b.Take(value,type);if(e!="nil")parts.Add($"{Safe(p.Name)}={e}");
        }
        string tail=$"local self=setmetatable({{{string.Join(",",parts)}}},{name})\n";
        text.Append($"{name}.__index={name}\nfunction {name}.new({string.Join(",",args)})\n"+b.Text(1,tail.TrimEnd()));
        if(own.Length==1){var s=(ConstructorDeclarationSyntax)own[0].DeclaringSyntaxReferences[0].GetSyntax();var inner=new Body(this);foreach(var p in own[0].Parameters)inner.Local(p);inner.Run(s.Body,s.ExpressionBody?.Expression,false);text.Append(inner.Text(1,null));}
        text.Append("\treturn self\nend\n");
        if(t.IsRecord&&lead!=null)text.Append($"{name}.__order={{{string.Join(",",lead.Parameters.Select(p=>$"\"{Safe(p.Name)}\""))}}}\n");
    }
}
