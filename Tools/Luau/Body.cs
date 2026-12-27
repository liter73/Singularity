using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
namespace Singularity.Luau;

// A piece of Luau. Rank is how tightly it holds together, Busy says that the order of evaluation matters.
readonly record struct Ex(string S,int Rank=10,bool Busy=false){
    public const int If=1,Or=2,And=3,Compare=4,Join=5,Add=6,Mul=7,Unary=8,Whole=10;
    public string At(int rank)=>Rank>=rank?S:"("+S+")";
    public override string ToString()=>S;
    public bool Simple=>S.All(c=>char.IsLetterOrDigit(c)||c is '_' or '.')||S.Length>1&&S[0]=='"';
}
// Statements and expressions of one member. An expression that needs statements first (a loop instead of LINQ,
// an assignment inside, a pattern with a name) writes them to the current list of lines and returns what is left.
sealed partial class Body(Writer w){
    sealed class Lines{public readonly List<string> All=new();public int Deep;public void Add(string s)=>All.Add(new string('\t',Deep)+s);}
    Lines o=new();
    readonly Dictionary<ISymbol,Ex> locals=new(SymbolEqualityComparer.Default);
    readonly Dictionary<string,int> taken=new();
    readonly List<string> hoisted=new();
    readonly Stack<Ex> holes=new(); // what stands before the dot in a?.b
    int assigned;
    string back; // the only ref parameter of the member: its last value is what the member returns
    SemanticModel M(SyntaxNode n)=>w.Of(n);
    ITypeSymbol T(ExpressionSyntax e){var i=M(e).GetTypeInfo(e);return i.Type??i.ConvertedType;}
    Ex Fail(SyntaxNode n,string what){w.Fault(n,what);return new("nil");}

    string Fresh(string name){name=Writer.Safe(name);if(!taken.TryAdd(name,1)){string next;do next=name+"_"+ ++taken[name];while(!taken.TryAdd(next,1));return next;}return name;}
    public string Local(ISymbol s){if(!locals.TryGetValue(s,out var e))locals[s]=e=new(Fresh(s.Name));return e.S;}
    string Temp(string name="t")=>Fresh(name+"_");
    void Hoist(string name)=>hoisted.Add(name);

    // Lines of the whole piece. With a tail they get their own block, so that helpers do not use up the locals of a function.
    public string Text(int deep,string tail){
        var text=new StringBuilder();string pad=new('\t',deep);
        if(hoisted.Count>0){o.All.Insert(0,"local "+string.Join(",",hoisted));hoisted.Clear();}
        bool block=tail!=null&&o.All.Count>0&&!tail.StartsWith("local ");
        if(block)text.Append(pad+"do\n");
        foreach(var l in o.All)text.Append(pad+(block?"\t":"")+l+"\n");
        if(tail!=null)text.Append(pad+(block?"\t":"")+tail+"\n");
        if(block)text.Append(pad+"end\n");
        o=new();return text.ToString();
    }
    public string Take(ExpressionSyntax e,ITypeSymbol to)=>Value(e,to).S;
    public void Defaults(IMethodSymbol s){
        foreach(var p in s.Parameters)if(p.HasExplicitDefaultValue&&p.ExplicitDefaultValue!=null)o.Add($"if {Local(p)}==nil then {Local(p)}={Literal(p.ExplicitDefaultValue)} end");
            else if(p.HasExplicitDefaultValue&&p.Type.IsValueType&&w.Zero(p.Type)!="nil")o.Add($"if {Local(p)}==nil then {Local(p)}={w.Zero(p.Type)} end");
    }
    public string Function(string head,IMethodSymbol s,BlockSyntax block,ExpressionSyntax arrow,bool hot){
        var args=s.Parameters.Select(p=>Local(p)).ToArray();
        foreach(var p in s.Parameters)if(p.RefKind==RefKind.Ref&&s.ReturnsVoid&&back==null)back=Local(p);else if(p.RefKind!=RefKind.None)w.Fault(s.DeclaringSyntaxReferences[0].GetSyntax(),"ref and out parameters");
        Defaults(s);if(hot)o.Add("if R.tick then R.tick() end");
        Run(block,arrow,!s.ReturnsVoid);if(back!=null)o.Add("return "+back);
        return head+"("+string.Join(",",args)+")\n"+Text(1,null)+"end\n";
    }
    public void Run(BlockSyntax block,ExpressionSyntax arrow,bool gives){
        if(block!=null){Block(block);return;}
        if(arrow is ThrowExpressionSyntax t){o.Add($"error({Value(t.Expression)})");return;}
        if(arrow!=null)Statement(()=>{if(gives)o.Add("return "+Value(arrow,M(arrow).GetTypeInfo(arrow).ConvertedType));else Effect(arrow);});
    }

    // ---- statements
    // Names from patterns live until the end of the block, so they are declared before the statement that makes them.
    void Statement(Action write){
        int at=o.All.Count,had=hoisted.Count;write();
        if(hoisted.Count>had){var mine=hoisted.Skip(had).ToArray();hoisted.RemoveRange(had,mine.Length);o.All.Insert(at,new string('\t',o.Deep)+"local "+string.Join(",",mine));}
    }
    void Nest(Action write){o.Deep++;write();o.Deep--;}
    void Block(StatementSyntax s){
        if(s is not BlockSyntax b){Statement(()=>Do(s));return;}
        // A local function may be called above the line where it is written. It is made just before the first statement that needs it.
        var early=new Dictionary<StatementSyntax,List<LocalFunctionStatementSyntax>>();var moved=new HashSet<StatementSyntax>();
        foreach(var f in b.Statements.OfType<LocalFunctionStatementSyntax>()){
            var user=b.Statements.TakeWhile(x=>x!=f).FirstOrDefault(x=>x.DescendantNodes().OfType<IdentifierNameSyntax>().Any(i=>i.Identifier.Text==f.Identifier.Text));if(user==null)continue;
            o.Add("local "+Local(M(f).GetDeclaredSymbol(f)!));moved.Add(f);if(!early.TryGetValue(user,out var list))early[user]=list=new();list.Add(f);
        }
        void Write(StatementSyntax x){if(early.Remove(x,out var first))foreach(var f in first)Write(f);Statement(()=>Do(x));}
        foreach(var x in b.Statements)if(!moved.Contains(x))Write(x);
    }
    bool Leaves(StatementSyntax s)=>s is ReturnStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax or ThrowStatementSyntax||s is BlockSyntax b&&b.Statements.Count>0&&Leaves(b.Statements[^1]);
    void Do(StatementSyntax s){
        switch(s){
            case BlockSyntax b:o.Add("do");Nest(()=>Block(b));o.Add("end");break;
            case EmptyStatementSyntax:break;
            case ExpressionStatementSyntax e:Effect(e.Expression);break;
            case LocalDeclarationStatementSyntax d:if(d.UsingKeyword!=default)w.Fault(s,"using");Declare(d.Declaration);break;
            case ReturnStatementSyntax r:{
                if(r.Expression==null){o.Add(back!=null?$"do return {back} end":"do return end");break;}
                var e=Value(r.Expression,M(r.Expression).GetTypeInfo(r.Expression).ConvertedType);bool last=r.Parent is BlockSyntax p?p.Statements[^1]==r:true;o.Add(last?"return "+e:$"do return {e} end");break;}
            case BreakStatementSyntax:o.Add(s.Parent is BlockSyntax or SwitchSectionSyntax&&!Last(s)?"do break end":"break");break;
            case ContinueStatementSyntax:o.Add("continue");break;
            case ThrowStatementSyntax t:o.Add($"error({(t.Expression is BaseObjectCreationExpressionSyntax {ArgumentList.Arguments:{Count:>0} a}?Value(a[0].Expression):"\"Wrong data\"")})");break;
            case IfStatementSyntax f:If(f,false);break;
            case ForEachStatementSyntax f:Each(f.Expression,f.Statement,item=>{var x=M(f).GetDeclaredSymbol(f)!;if(item.Simple&&!WrittenBy(x,f.Statement)&&item.S.All(c=>char.IsLetterOrDigit(c)||c=='_'))locals[x]=item;else{o.Add($"local {Local(x)}={item}");}});break;
            case ForEachVariableStatementSyntax f:Each(f.Expression,f.Statement,item=>Split(f.Variable,item,T(f.Expression) is {} t?Element(t):null));break;
            case ForStatementSyntax f:For(f);break;
            case WhileStatementSyntax f:Loop(()=>f.Condition,f.Statement);break;
            case LocalFunctionStatementSyntax f:{
                var symbol=(IMethodSymbol)M(f).GetDeclaredSymbol(f)!;bool early=locals.ContainsKey(symbol);string name=Local(symbol);
                var args=symbol.Parameters.Select(p=>Local(p)).ToArray();o.Add($"{(early?"":"local ")}{(early?name+"=function":"function "+name)}({string.Join(",",args)})");
                Inside(()=>{Defaults(symbol);Run(f.Body,f.ExpressionBody?.Expression,!symbol.ReturnsVoid);});o.Add("end");break;}
            case SwitchStatementSyntax f:Switch(f);break;
            case TryStatementSyntax {Catches.Count:0,Finally:{} last} f:{
                // Nothing is thrown on purpose there: the values are put back after the work, and the answer is given after that.
                var all=f.Block.Statements;var end=all[^1] as ReturnStatementSyntax;if(f.Block.DescendantNodes(n=>n is not AnonymousFunctionExpressionSyntax and not LocalFunctionStatementSyntax).OfType<ReturnStatementSyntax>().Any(r=>r!=end))w.Fault(f,"return inside of try");
                foreach(var x in all)if(x!=end)Statement(()=>Do(x));
                string t=Temp();if(end!=null)o.Add($"local {t}={Value(end.Expression!)}");
                foreach(var x in last.Block.Statements)Statement(()=>Do(x));if(end!=null)o.Add("return "+t);break;}
            default:w.Fault(s,"statement "+s.Kind());break;
        }
    }
    static bool Last(StatementSyntax s)=>s.Parent is BlockSyntax b?b.Statements[^1]==s:s.Parent is SwitchSectionSyntax c&&c.Statements[^1]==s;
    // A nested function has its own names from patterns.
    void Inside(Action write){Nest(()=>Statement(write));}
    void If(IfStatementSyntax f,bool chained){
        var c=Value(f.Condition);o.Add($"if {c} then");Nest(()=>Block(f.Statement));
        if(f.Else!=null){
            if(f.Else.Statement is IfStatementSyntax next){
                // An else-if whose condition needs lines of its own becomes a nested one.
                var keep=o;o=new(){Deep=keep.Deep};int had=hoisted.Count,mark=assigned;var probe=Value(next.Condition);bool plain=o.All.Count==0;var lines=o.All;o=keep;
                if(plain){o.Add($"elseif {probe} then");Nest(()=>Block(next.Statement));Tail(next);}
                else{o.Add("else");Nest(()=>{foreach(var l in lines)o.All.Add("\t"+l);o.Add($"if {probe} then");Nest(()=>Block(next.Statement));Tail(next);o.Add("end");});}
            }else{o.Add("else");Nest(()=>Block(f.Else.Statement));}
        }
        o.Add("end");
    }
    void Tail(IfStatementSyntax f){
        if(f.Else==null)return;
        if(f.Else.Statement is IfStatementSyntax n){o.Add("else");Nest(()=>If(n,true));}else{o.Add("else");Nest(()=>Block(f.Else.Statement));}
    }
    void Declare(VariableDeclarationSyntax d){
        foreach(var v in d.Variables){
            var s=(ILocalSymbol)M(v).GetDeclaredSymbol(v)!;
            if(v.Initializer==null){o.Add("local "+Local(s));continue;}
            if(s.IsConst){locals[s]=new(Literal(s.ConstantValue),s.ConstantValue is string?10:Ex.Unary);continue;}
            // A function that calls itself needs its name first.
            if(v.Initializer.Value is AnonymousFunctionExpressionSyntax){string f=Local(s);o.Add("local "+f);o.Add($"{f}={Value(v.Initializer.Value,s.Type)}");continue;}
            int at=o.All.Count;var e=Value(v.Initializer.Value,s.Type);string name=Local(s);
            // Helpers of a long expression go out of sight after it.
            if(o.All.Count-at>3&&o.All.Skip(at).Any(l=>l.TrimStart().StartsWith("local "))){
                for(int i=at;i<o.All.Count;i++)o.All[i]="\t"+o.All[i];o.All.Insert(at,new string('\t',o.Deep)+"local "+name+" do");o.Add("\t"+name+"="+e);o.Add("end");
            }else o.Add($"local {name}={e}");
        }
    }
    // var (a,b)=pair
    void Split(ExpressionSyntax target,Ex value,ITypeSymbol type){
        if(target is DeclarationExpressionSyntax d){Split(d.Designation,value,type);return;}
        if(target is TupleExpressionSyntax t){if(!value.Simple){string v=Temp();o.Add($"local {v}={value}");value=new(v);}for(int i=0;i<t.Arguments.Count;i++)Split(t.Arguments[i].Expression,Part(value,type,i,target),PartType(type,i));return;}
        if(target is IdentifierNameSyntax {Identifier.Text:"_"})return;
        Store(target,value);
    }
    void Split(VariableDesignationSyntax d,Ex value,ITypeSymbol type){
        if(d is DiscardDesignationSyntax)return;
        if(d is SingleVariableDesignationSyntax s){o.Add($"local {Local(M(d).GetDeclaredSymbol(s)!)}={value}");return;}
        var all=((ParenthesizedVariableDesignationSyntax)d).Variables;if(!value.Simple){string v=Temp();o.Add($"local {v}={value}");value=new(v);}
        for(int i=0;i<all.Count;i++)Split(all[i],Part(value,type,i,d),PartType(type,i));
    }
    static ITypeSymbol PartType(ITypeSymbol t,int i)=>t is INamedTypeSymbol {IsTupleType:true} n?n.TupleElements[i].Type:null;
    Ex Part(Ex v,ITypeSymbol t,int i,SyntaxNode at){
        if(t is INamedTypeSymbol {IsTupleType:true})return new($"{v.At(10)}[{i+1}]");
        if(t is INamedTypeSymbol {Name:"KeyValuePair"})return new($"{v.At(10)}.{(i==0?"Key":"Value")}");
        if(t is INamedTypeSymbol {IsRecord:true} r){var lead=r.InstanceConstructors.First(c=>c.DeclaringSyntaxReferences.Length>0);return new($"{v.At(10)}.{Writer.Safe(lead.Parameters[i].Name)}");}
        return Fail(at,"taking apart "+t);
    }
    static ITypeSymbol Element(ITypeSymbol t)=>t is IArrayTypeSymbol a?a.ElementType:t.SpecialType==SpecialType.System_String?null:
        (t.OriginalDefinition.SpecialType==SpecialType.System_Collections_Generic_IEnumerable_T?(INamedTypeSymbol)t:t.AllInterfaces.FirstOrDefault(i=>i.OriginalDefinition.SpecialType==SpecialType.System_Collections_Generic_IEnumerable_T))?.TypeArguments[0];
    bool Written(ISymbol x,SyntaxNode where)=>where.DescendantNodesAndSelf().Any(n=>(n is AssignmentExpressionSyntax a&&Points(a.Left)||n is PostfixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression} p&&Points(p.Operand)||n is PrefixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression} q&&Points(q.Operand)));
    bool WrittenBy(ISymbol x,SyntaxNode where){target=x;return Written(x,where);}
    ISymbol target;
    bool Points(ExpressionSyntax e)=>e is IdentifierNameSyntax or MemberAccessExpressionSyntax&&target!=null&&SymbolEqualityComparer.Default.Equals(M(e).GetSymbolInfo(e).Symbol,target)||e is TupleExpressionSyntax t&&t.Arguments.Any(a=>Points(a.Expression));
    void Each(ExpressionSyntax source,StatementSyntax body,Action<Ex> bind){
        bool jumps=body.DescendantNodesAndSelf(n=>n is not (ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or ForEachVariableStatementSyntax or AnonymousFunctionExpressionSyntax)).OfType<BreakStatementSyntax>().Any();
        Chain(source,(item,deep)=>{target=null;bind(item);Block(body);return null;},jumps);
    }
    void Loop(Func<ExpressionSyntax> test,StatementSyntax body){
        var keep=o;o=new(){Deep=keep.Deep+1};var c=Value(test());var pre=o.All;o=keep;
        if(pre.Count==0)o.Add($"while {c} do");else{o.Add("while true do");o.All.AddRange(pre);Nest(()=>o.Add($"if not {c.At(Ex.Unary)} then break end"));}
        Nest(()=>Block(body));o.Add("end");
    }
    // A plain count becomes the fast loop of Luau, everything else keeps the exact order of C#.
    void For(ForStatementSyntax f){
        if(f.Declaration is {Variables.Count:1} d&&f.Condition is BinaryExpressionSyntax {RawKind:(int)SyntaxKind.LessThanExpression or (int)SyntaxKind.LessThanOrEqualExpression or (int)SyntaxKind.GreaterThanOrEqualExpression or (int)SyntaxKind.GreaterThanExpression} c&&c.Left is IdentifierNameSyntax id&&id.Identifier.Text==d.Variables[0].Identifier.Text&&f.Incrementors.Count==1){
            var x=M(f).GetDeclaredSymbol(d.Variables[0])!;var step=f.Incrementors[0];bool up=c.Kind() is SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression;
            bool one=up?step is PostfixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.PostIncrementExpression}:step is PostfixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.PostDecrementExpression};
            if(one&&!WrittenBy(x,f.Statement)&&Steady(c.Right,f.Statement)){
                var e=Seq(()=>Value(d.Variables[0].Initializer!.Value),()=>Value(c.Right));
                string end=c.Kind() switch{SyntaxKind.LessThanExpression=>Shift(e[1],-1),SyntaxKind.GreaterThanExpression=>Shift(e[1],1),_=>e[1].S};
                o.Add($"for {Local(x)}={e[0]},{end}{(up?"":",-1")} do");Nest(()=>Block(f.Statement));o.Add("end");return;
            }
        }
        if(f.Declaration!=null)Declare(f.Declaration);
        string go=Temp("go");o.Add($"local {go}=false");o.Add("while true do");
        Nest(()=>{Statement(()=>{o.Add($"if {go} then");Nest(()=>{foreach(var i in f.Incrementors)Effect(i);});o.Add($"else {go}=true end");if(f.Condition!=null){var c=Value(f.Condition);o.Add($"if not {c.At(Ex.Unary)} then break end");}});Block(f.Statement);});o.Add("end");
    }
    // The bound of a loop does not change while it runs.
    bool Steady(ExpressionSyntax e,StatementSyntax body){
        if(M(e).GetConstantValue(e).HasValue)return true;
        foreach(var n in e.DescendantNodesAndSelf().OfType<ExpressionSyntax>()){
            var s=M(n).GetSymbolInfo(n).Symbol;if(s is ILocalSymbol or IParameterSymbol&&WrittenBy(s,body))return false;
            if(s is IPropertySymbol {Name:"Count"} p&&!w.Ours(p)){
                string list=(n as MemberAccessExpressionSyntax)?.Expression.ToString()??"";
                if(body.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(i=>i.Expression is MemberAccessExpressionSyntax m&&m.Expression.ToString()==list&&m.Name.Identifier.Text is "Add" or "Remove" or "RemoveAt" or "RemoveAll" or "Insert" or "Clear" or "AddRange"))return false;
            }else if(s is IPropertySymbol q&&w.Ours(q)&&WrittenBy(q,body))return false;
            else if(n is InvocationExpressionSyntax&&s is IMethodSymbol h&&w.Ours(h)&&!SymbolEqualityComparer.Default.Equals(h.ContainingType,null)&&h.ReturnType.SpecialType==SpecialType.None)return false;
        }
        return true;
    }
    void Switch(SwitchStatementSyntax f){
        var subject=Hold(Value(f.Expression));bool first=true;
        foreach(var c in f.Sections){
            var tests=c.Labels.Select(l=>l switch{CaseSwitchLabelSyntax v=>$"{subject}=={Value(v.Value).At(5)}",DefaultSwitchLabelSyntax=>null,_=>Fail(l,"switch label").S}).ToArray();
            o.Add(tests.Contains(null)?"else":(first?"if ":"elseif ")+string.Join(" or ",tests)+" then");first=false;
            Nest(()=>{foreach(var x in c.Statements)if(x is BlockSyntax b)foreach(var y in b.Statements.Where(y=>y is not BreakStatementSyntax))Statement(()=>Do(y));else if(x is not BreakStatementSyntax)Statement(()=>Do(x));});
        }
        o.Add("end");
    }
    // An expression whose value nobody needs.
    void Effect(ExpressionSyntax e){
        switch(e){
            case AssignmentExpressionSyntax {Left:TupleExpressionSyntax or DeclarationExpressionSyntax} a when a.IsKind(SyntaxKind.SimpleAssignmentExpression):{
                // (a,b)=(b,a) reads everything before it writes.
                if(a.Left is TupleExpressionSyntax l&&a.Right is TupleExpressionSyntax r){
                    var v=Seq(r.Arguments.Select((x,i)=>(Func<Ex>)(()=>Value(x.Expression,l.Arguments[i].Expression is DeclarationExpressionSyntax?null:T(l.Arguments[i].Expression)))).ToArray());
                    var held=v.Select(x=>{string t=Temp();o.Add($"local {t}={x}");return new Ex(t);}).ToArray();
                    for(int i=0;i<held.Length;i++)Split(l.Arguments[i].Expression,held[i],T(r.Arguments[i].Expression));
                }else Split(a.Left,Value(a.Right),T(a.Right));
                break;}
            case AssignmentExpressionSyntax a:Assign(a);break;
            case PostfixUnaryExpressionSyntax u:Step(u.Operand,u.IsKind(SyntaxKind.PostIncrementExpression)?"+":"-");break;
            case PrefixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression} u:Step(u.Operand,u.IsKind(SyntaxKind.PreIncrementExpression)?"+":"-");break;
            case ParenthesizedExpressionSyntax p:Effect(p.Expression);break;
            case ConditionalAccessExpressionSyntax c:{
                var t=Hold(Value(c.Expression));o.Add($"if {t}~=nil then");holes.Push(t);Nest(()=>Effect(c.WhenNotNull));holes.Pop();o.Add("end");break;}
            case InvocationExpressionSyntax i when i.ArgumentList.Arguments.FirstOrDefault(a=>a.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)) is {} last:{var v=Value(e);o.Add($"{Place(last.Expression)}={v}");break;}
            default:{
                var v=Value(e);if(v.S.EndsWith(')')&&v.Rank==10&&!v.S.StartsWith('(')&&!v.S.StartsWith("if "))o.Add(v.S);else if(v.Busy)o.Add($"local _={v}");break;}
        }
    }
    void Step(ExpressionSyntax x,string op){assigned++;o.Add($"{Place(x)}{op}=1");}
    // The left side of an assignment. What is computed on the way is computed once.
    string Place(ExpressionSyntax x){
        if(x is ParenthesizedExpressionSyntax p)return Place(p.Expression);
        return Value(x).S;
    }
    void Store(ExpressionSyntax x,Ex v){
        assigned++;
        if(x is ElementAccessExpressionSyntax a&&T(a.Expression) is INamedTypeSymbol {Name:"Dictionary" or "SortedDictionary"}){var e=Seq(()=>Value(a.Expression),()=>Keyed(Value(a.ArgumentList.Arguments[0].Expression),T(a.ArgumentList.Arguments[0].Expression)));o.Add($"R.put({e[0]},{e[1]},{v})");return;}
        o.Add($"{Place(x)}={v}");
    }
    Ex Assign(AssignmentExpressionSyntax a){
        var kind=a.Kind();
        if(kind==SyntaxKind.SimpleAssignmentExpression){
            if(a.Left is IdentifierNameSyntax {Identifier.Text:"_"}&&M(a.Left).GetSymbolInfo(a.Left).Symbol is null or IDiscardSymbol){Effect(a.Right);return new("nil");}
            if(a.Left is ElementAccessExpressionSyntax d&&T(d.Expression) is INamedTypeSymbol {Name:"Dictionary" or "SortedDictionary"}){
                var e=Seq(()=>Value(d.Expression),()=>Keyed(Value(d.ArgumentList.Arguments[0].Expression),T(d.ArgumentList.Arguments[0].Expression)),()=>Value(a.Right,T(a.Left)));assigned++;var held=a.Parent is ExpressionStatementSyntax?e[2]:Hold(e[2]);o.Add($"R.put({e[0]},{e[1]},{held})");return held;}
            var v=Value(a.Right,T(a.Left));if(a.Parent is not (ExpressionStatementSyntax or ArrowExpressionClauseSyntax or ForStatementSyntax))v=Hold(v);Store(a.Left,v);return v;
        }
        if(kind==SyntaxKind.CoalesceAssignmentExpression){
            string at=Place(a.Left);o.Add($"if {at}==nil then");Nest(()=>Store(a.Left,Value(a.Right,T(a.Left))));o.Add("end");return new(at);
        }
        var type=T(a.Left);
        if(a.Left is ElementAccessExpressionSyntax da&&T(da.Expression) is INamedTypeSymbol {Name:"Dictionary" or "SortedDictionary"})return Fail(a,"changing a value of a dictionary in place");
        var right=Value(a.Right);assigned++;string place=Place(a.Left);
        if(Text(type)){o.Add($"{place}..={Word(a.Right,right)}");return new(place);}
        string op=kind switch{SyntaxKind.AddAssignmentExpression=>"+",SyntaxKind.SubtractAssignmentExpression=>"-",SyntaxKind.MultiplyAssignmentExpression=>"*",SyntaxKind.DivideAssignmentExpression=>"/",_=>null};
        if(op==null||op=="/"&&Whole(type)||Whole(type)&&!Whole(T(a.Right))){Fail(a,"compound assignment");return new("nil");}
        o.Add($"{place}{op}={right}");return new(place);
    }

    // ---- helpers for expressions
    static bool Text(ITypeSymbol t)=>t?.SpecialType==SpecialType.System_String;
    static ITypeSymbol Bare(ITypeSymbol t)=>t is INamedTypeSymbol {OriginalDefinition.SpecialType:SpecialType.System_Nullable_T} n?n.TypeArguments[0]:t;
    static bool Maybe(ITypeSymbol t)=>t?.OriginalDefinition.SpecialType==SpecialType.System_Nullable_T;
    static bool Whole(ITypeSymbol t)=>Bare(t) is {} b&&(b.TypeKind==TypeKind.Enum||b.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Char or SpecialType.System_Byte or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_Int16 or SpecialType.System_UInt16);
    static bool Real(ITypeSymbol t)=>Bare(t)?.SpecialType is SpecialType.System_Double or SpecialType.System_Single;
    // Records and tuples are equal when everything in them is.
    static bool Alike(ITypeSymbol t)=>t is INamedTypeSymbol {IsTupleType:true}||t is INamedTypeSymbol {IsRecord:true};
    Ex Hold(Ex e){if(e.Simple)return e;string t=Temp();o.Add($"local {t}={e}");return new(t);}
    // Several expressions in their order: if a later one needs lines first, the earlier ones are computed before those lines.
    Ex[] Seq(params Func<Ex>[] all){
        var got=new Ex[all.Length];
        for(int i=0;i<all.Length;i++){
            int at=o.All.Count,mark=assigned;got[i]=all[i]();if(o.All.Count==at)continue;
            for(int j=0;j<i;j++)if((got[j].Busy||assigned>mark)&&!Fixed(got[j])){string t=Temp();o.All.Insert(at++,new string('\t',o.Deep)+$"local {t}={got[j]}");got[j]=new(t);}
        }
        return got;
    }
    static bool Fixed(Ex e)=>e.S.Length>0&&(char.IsDigit(e.S[0])||e.S[0]=='"'||e.S.StartsWith("t_"));
    public static string Literal(object v)=>v switch{
        null=>"nil",bool b=>b?"true":"false",string s=>Quote(s),char c=>((int)c).ToString(CultureInfo.InvariantCulture),
        double d=>double.IsNaN(d)?"(0/0)":double.IsPositiveInfinity(d)?"math.huge":double.IsNegativeInfinity(d)?"-math.huge":d.ToString("R",CultureInfo.InvariantCulture),
        IFormattable f=>f.ToString(null,CultureInfo.InvariantCulture),_=>v.ToString()};
    public static string Quote(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\r","\\r").Replace("\t","\\t").Replace("\0","\\0")+"\"";
    // A number with one added or taken away, folded where it can be.
    static string Shift(Ex e,int by){
        if(double.TryParse(e.S,NumberStyles.Float,CultureInfo.InvariantCulture,out var n))return (n+by).ToString("R",CultureInfo.InvariantCulture);
        string back=by>0?"-1":"+1";if(e.Rank==Ex.Add&&e.S.EndsWith(back)&&!e.S[..^2].EndsWith('e')&&e.S.LastIndexOf('(')<=e.S.LastIndexOf(')'))return e.S[..^2];
        return e.At(Ex.Add)+(by>0?"+1":"-1");
    }
    // Text of a value inside a longer text.
    string Word(ExpressionSyntax e,Ex v,string format=null){
        var t=T(e);if(format!=null)return $"R.format({v},{Quote(format)})";
        if(M(e).GetConstantValue(e) is {HasValue:true,Value:string s})return Quote(s);
        if(Text(t))return e is ConditionalAccessExpressionSyntax?$"R.text({v})":v.At(Ex.Add);
        if(t?.SpecialType==SpecialType.System_Char)return $"utf8.char({v})";
        if(Bare(t)?.SpecialType is SpecialType.System_Boolean)return $"R.text({v})";
        if(Bare(t)?.TypeKind==TypeKind.Enum&&!w.Screens){Fail(e,"name of an enumeration in a text");}
        return Whole(t)&&!Maybe(t)?$"R.whole({v})":$"R.text({v})";
    }
}
