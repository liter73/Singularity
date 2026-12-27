using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
namespace Singularity.Luau;

sealed partial class Body {
    bool wild; // inside unchecked(...) whole numbers wrap around as they do in C#
    // A part that may need lines of its own: they are kept apart until it is clear where they go.
    (List<string> Lines,Ex Value) Probe(Func<Ex> f){var keep=o;o=new(){Deep=keep.Deep};var v=f();var lines=o.All;o=keep;return (lines,v);}
    void Paste(List<string> lines,int deeper=0){foreach(var l in lines)o.All.Add(new string('\t',deeper)+l);}

    public Ex Value(ExpressionSyntax e,ITypeSymbol to=null){
        var m=M(e);
        // list?.Where(...): the query is asked of what stands before the dot.
        if(e is MemberBindingExpressionSyntax {Parent:InvocationExpressionSyntax} q&&m.GetSymbolInfo(q).Symbol is IMethodSymbol {ContainingType.Name:"Enumerable"})return holes.Peek();
        if(e is not (ParenthesizedExpressionSyntax or LiteralExpressionSyntax {RawKind:(int)SyntaxKind.NullLiteralExpression or (int)SyntaxKind.DefaultLiteralExpression})&&m.GetConstantValue(e) is {HasValue:true} k){string s=Literal(k.Value);return new(s,s[0]=='-'?Ex.Unary:10);}
        switch(e){
            case ParenthesizedExpressionSyntax p:return Value(p.Expression,to);
            case LiteralExpressionSyntax l:return l.IsKind(SyntaxKind.DefaultLiteralExpression)?new(w.Zero(to??m.GetTypeInfo(e).ConvertedType)):new("nil");
            case DefaultExpressionSyntax d:return new(w.Zero(T(d)));
            case ThisExpressionSyntax:return new("self");
            case PostfixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.SuppressNullableWarningExpression} p:return Value(p.Operand,to);
            case PostfixUnaryExpressionSyntax p:{string t=Temp();o.Add($"local {t}={Value(p.Operand)}");Step(p.Operand,p.IsKind(SyntaxKind.PostIncrementExpression)?"+":"-");return new(t);}
            case PrefixUnaryExpressionSyntax u:return Prefix(u);
            case IdentifierNameSyntax or GenericNameSyntax:return Named((SimpleNameSyntax)e);
            case MemberAccessExpressionSyntax a:return Member(a);
            case MemberBindingExpressionSyntax b:return Point(holes.Peek(),m.GetSymbolInfo(b).Symbol,b);
            case ElementBindingExpressionSyntax b:return Item(holes.Peek(),((ConditionalAccessExpressionSyntax)b.Ancestors().First(x=>x is ConditionalAccessExpressionSyntax)).Expression,b.ArgumentList.Arguments[0].Expression);
            case ConditionalAccessExpressionSyntax c:{
                var t=Hold(Value(c.Expression));holes.Push(t);var (lines,v)=Probe(()=>Value(c.WhenNotNull));holes.Pop();
                if(lines.Count==0)return new($"if {t}==nil then nil else {v}",Ex.If,v.Busy);
                string r=Temp();o.Add("local "+r);o.Add($"if {t}~=nil then");Paste(lines,1);o.Add($"\t{r}={v}");o.Add("end");return new(r);}
            case ElementAccessExpressionSyntax a:{var x=Seq(()=>Value(a.Expression),()=>a.ArgumentList.Arguments[0].Expression is RangeExpressionSyntax or PrefixUnaryExpressionSyntax{RawKind:(int)SyntaxKind.IndexExpression}?new("0"):Value(a.ArgumentList.Arguments[0].Expression));return Item(x[0],a.Expression,a.ArgumentList.Arguments[0].Expression,x[1]);}
            case CheckedExpressionSyntax c:{bool had=wild;wild=c.IsKind(SyntaxKind.UncheckedExpression);var v=Value(c.Expression);wild=had;return v;}
            case BinaryExpressionSyntax b:return Binary(b);
            case IsPatternExpressionSyntax p:{var s=Value(p.Expression);bool many=p.Pattern is not (ConstantPatternSyntax or RelationalPatternSyntax);if(many)s=Hold(s);var c=Test(s,T(p.Expression),p.Pattern);return c.S==""?new("true"):c;}
            case ConditionalExpressionSyntax c:return Choose(c,to);
            case CastExpressionSyntax c:return Cast(c);
            case AssignmentExpressionSyntax a:return Assign(a);
            case InterpolatedStringExpressionSyntax s:return Interpolate(s);
            case TupleExpressionSyntax t:{var v=Seq(t.Arguments.Select(a=>(Func<Ex>)(()=>Value(a.Expression))).ToArray());return new("{"+string.Join(",",v)+"}",Ex.Unary);}
            case SwitchExpressionSyntax s:return Pick(s,to);
            case WithExpressionSyntax x:{
                string t=Temp();o.Add($"local {t}=table.clone({Value(x.Expression)})");
                foreach(var i in x.Initializer.Expressions.Cast<AssignmentExpressionSyntax>())o.Add($"{t}.{Writer.Safe(i.Left.ToString())}={Value(i.Right,T(i.Left))}");return new(t);}
            case AnonymousFunctionExpressionSyntax f:return Lambda(f);
            case InvocationExpressionSyntax i:return Call(i);
            case BaseObjectCreationExpressionSyntax n:return Create(n,(INamedTypeSymbol)(T(n)??to));
            case ImplicitArrayCreationExpressionSyntax a:return Listed(a.Initializer.Expressions.Select(x=>(CSharpSyntaxNode)x),(T(a) as IArrayTypeSymbol)?.ElementType,a);
            case ArrayCreationExpressionSyntax a:return Room(a);
            case InitializerExpressionSyntax a when a.IsKind(SyntaxKind.ArrayInitializerExpression):return Listed(a.Expressions,(to as IArrayTypeSymbol)?.ElementType,a);
            case CollectionExpressionSyntax c:{
                var type=m.GetTypeInfo(c).ConvertedType;if(type is INamedTypeSymbol {Name:"Dictionary" or "SortedDictionary"})return new("R.dict()");
                if(type is INamedTypeSymbol {Name:"HashSet"})return new($"R.set({Listed(c.Elements,Element(type),c)})",10,true);
                return Listed(c.Elements,Element(type),c);}
            case ThrowExpressionSyntax t:o.Add($"error(\"Wrong data\")");return new("nil");
            case PredefinedTypeSyntax or TypeOfExpressionSyntax:return Fail(e,"a type as a value");
            default:return Fail(e,"expression "+e.Kind());
        }
    }
    Ex Prefix(PrefixUnaryExpressionSyntax u){
        switch(u.Kind()){
            case SyntaxKind.LogicalNotExpression:return new("not "+Value(u.Operand).At(Ex.Unary),Ex.Unary);
            case SyntaxKind.UnaryMinusExpression:{var v=Value(u.Operand);return new("-"+(v.S[0]=='-'?$"({v})":v.At(Ex.Whole)),Ex.Unary,v.Busy);}
            case SyntaxKind.UnaryPlusExpression:return Value(u.Operand);
            case SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression:Step(u.Operand,u.IsKind(SyntaxKind.PreIncrementExpression)?"+":"-");return new(Place(u.Operand));
            default:return Fail(u,"unary "+u.Kind());
        }
    }
    // Names without a dot: locals, members of the same object, members of the same class.
    Ex Named(SimpleNameSyntax n){
        var s=M(n).GetSymbolInfo(n).Symbol;
        switch(s){
            case ILocalSymbol or IParameterSymbol or IRangeVariableSymbol:return locals.TryGetValue(s,out var had)?had:new(Local(s));
            case IMethodSymbol {MethodKind:MethodKind.LocalFunction}:return new(Local(s));
            case ITypeSymbol t:return new(w.Global(t));
            case null:return Fail(n,"unknown name");
            default:return Point(s.IsStatic?default:new("self"),s,n);
        }
    }
    Ex Member(MemberAccessExpressionSyntax a){
        var s=M(a).GetSymbolInfo(a).Symbol;if(s==null)return Fail(a,"unknown member");
        if(s is ITypeSymbol t)return new(w.Global(t));
        if(s.IsStatic&&s is not IMethodSymbol {ReducedFrom:not null})return Point(default,s,a);
        return Point(Value(a.Expression),s,a);
    }
    // on.Name for everything that has a name
    Ex Point(Ex on,ISymbol s,ExpressionSyntax at){
        if(w.Ours(s)&&s is not ILocalSymbol){
            string root=s.IsStatic?w.Global(s.ContainingType):on.At(10);
            if(s.ContainingType.IsTupleType&&s is IFieldSymbol tf)return new($"{on.At(10)}[{tf.ContainingType.TupleElements.IndexOf(tf)+1}]");
            switch(s){
                case IFieldSymbol:return new($"{root}.{Writer.Safe(s.Name)}");
                case IPropertySymbol p:return Writer.Auto(p)?new($"{root}.{Writer.Safe(s.Name)}"):new($"{root}{(s.IsStatic?".":":")}{Writer.Safe(s.Name)}()",10,true);
                case IMethodSymbol f:{
                    // A method given to somebody as a function.
                    if(f.IsStatic&&f.ReducedFrom==null)return new($"{root}.{w.Name(f)}");
                    var x=Hold(on);string args=string.Join(",",f.Parameters.Select((_,i)=>"a"+i));return new($"function({args}) return {x}:{w.Name(f)}({args}) end",Ex.If);}
            }
        }
        var c=s.ContainingType;string v=on.S==null?"":on.At(10);
        if(c.ContainingNamespace?.Name=="Godot"&&c.Name is "Vector2" or "Rect2" or "Color")return s.IsStatic?new($"R.{c.Name}_{s.Name}"):s.Name is "End"?new($"{v}:End()",10,true):new($"{v}.{s.Name}");
        if(s is IFieldSymbol {ContainingType.IsTupleType:true} e){
            var all=c.TupleElements;int i=all.IndexOf(e);if(i<0)i=all.IndexOf(all.FirstOrDefault(x=>x.Name==e.Name));
            return new($"{v}[{(i>=0?(i+1).ToString():(e.CorrespondingTupleField??e).Name["Item".Length..])}]");}
        if(s is IFieldSymbol {Name:"MaxValue"} max)return Fail(at,"MaxValue");
        switch(c.Name+"."+s.Name){
            case "Array.Length" or "List.Count" or "IReadOnlyCollection.Count" or "ICollection.Count" or "IReadOnlyList.Count":return new("#"+v,Ex.Unary);
            case "String.Length":return new($"R.len({on})");
            case "Dictionary.Count" or "SortedDictionary.Count":return new($"#{v}.o",Ex.Unary);
            case "Dictionary.Keys":return new($"{v}.o");
            case "SortedDictionary.Keys":return new($"R.sorted({on})");
            case "Dictionary.Values":return new($"R.values({on})");
            case "IGrouping.Key" or "KeyValuePair.Key":return new($"{v}.Key");
            case "KeyValuePair.Value":return new($"{v}.Value");
            case "Nullable.Value":return on;
            case "Nullable.HasValue":return new($"{v}~=nil",Ex.Compare);
            case "List.Contains":return new($"function(x) return table.find({v},x)~=nil end",Ex.If);
            case "SortedDictionary.ContainsKey" or "Dictionary.ContainsKey":return new($"function(x) return {v}.m[x]~=nil end",Ex.If);
            case "Math.Abs":return new("math.abs");
            case "String.IsNullOrWhiteSpace":return new("R.blank");
            case "Char.IsWhiteSpace":return new("R.white");
            case "HashSet.Count":return new($"#{v}.o",Ex.Unary);
            case "IEnumerable.Contains" or "Enumerable.Contains":return new($"function(x) return R.find({v},x)>0 end",Ex.If);
        }
        return Fail(at,"no translation of "+s.ToDisplayString());
    }
    Ex Item(Ex on,ExpressionSyntax receiver,ExpressionSyntax index,Ex? ready=null){
        var t=Bare(T(receiver));
        if(t is INamedTypeSymbol {Name:"Dictionary" or "SortedDictionary" or "IReadOnlyDictionary"})return new($"{on.At(10)}.m[{ready??Value(index)}]");
        if(t is INamedTypeSymbol {Name:"ILookup"})return new($"R.look({on},{ready??Value(index)})");
        if(Text(t)){
            if(index is RangeExpressionSyntax {LeftOperand:PrefixUnaryExpressionSyntax} or RangeExpressionSyntax {RightOperand:PrefixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.IndexExpression}}){
                // Counted from the end of the text.
                var both=(RangeExpressionSyntax)index;var h=Hold(on);string End(ExpressionSyntax x,string none)=>x==null?none:x is PrefixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.IndexExpression} b?$"R.len({h})-{Value(b.Operand).At(Ex.Mul)}":Value(x).S;
                return new($"R.sub({h},{End(both.LeftOperand,"0")},{End(both.RightOperand,"nil")})");
            }
            if(index is RangeExpressionSyntax r)return new($"R.sub({on},{(r.LeftOperand==null?"0":Value(r.LeftOperand))},{(r.RightOperand==null?"nil":Value(r.RightOperand))})");
            return new($"R.char({on},{ready??Value(index)})");
        }
        if(index is PrefixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.IndexExpression} back){var h=Hold(on);var n=Value(back.Operand);return new(n.S=="1"?$"{h}[#{h}]":$"{h}[#{h}+1-{n.At(Ex.Mul)}]");}
        if(index is RangeExpressionSyntax range){
            var h=Hold(on);string from=range.LeftOperand==null?"0":range.LeftOperand is PrefixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.IndexExpression} a?$"#{h}-{Value(a.Operand).At(Ex.Mul)}":Value(range.LeftOperand).S;
            string end=range.RightOperand==null?"nil":range.RightOperand is PrefixUnaryExpressionSyntax {RawKind:(int)SyntaxKind.IndexExpression} b?$"#{h}-{Value(b.Operand).At(Ex.Mul)}":Value(range.RightOperand).S;return new($"R.slice({h},{from},{end})");
        }
        return new($"{on.At(10)}[{Shift(ready??Value(index),1)}]");
    }
    static bool Numeric(ITypeSymbol t)=>Whole(t)||Real(t);
    Ex Binary(BinaryExpressionSyntax b){
        var kind=b.Kind();ITypeSymbol l=T(b.Left),r=T(b.Right),t=T(b);
        if(kind is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression){
            bool and=kind==SyntaxKind.LogicalAndExpression;var x=Value(b.Left);var (lines,y)=Probe(()=>Value(b.Right));int rank=and?Ex.And:Ex.Or;
            if(lines.Count==0)return new($"{x.At(rank)} {(and?"and":"or")} {y.At(rank+1)}",rank,x.Busy||y.Busy);
            string h=Temp();o.Add($"local {h}={x}");o.Add(and?$"if {h} then":$"if not {h} then");Paste(lines,1);o.Add($"\t{h}={y}");o.Add("end");return new(h);
        }
        if(kind==SyntaxKind.CoalesceExpression){
            var x=Hold(Value(b.Left));var (lines,y)=Probe(()=>Value(b.Right));
            if(lines.Count==0)return Bare(l).SpecialType==SpecialType.System_Boolean?new($"if {x}==nil then {y} else {x}",Ex.If,y.Busy):new($"{x} or {y.At(Ex.And)}",Ex.Or,y.Busy);
            string h=Temp();o.Add($"local {h}={x}");o.Add($"if {h}==nil then");Paste(lines,1);if(b.Right is not ThrowExpressionSyntax)o.Add($"\t{h}={y}");o.Add("end");return new(h);
        }
        if(kind==SyntaxKind.AddExpression&&Text(t)){
            var parts=new List<ExpressionSyntax>();void Flat(ExpressionSyntax e){if(e is BinaryExpressionSyntax {RawKind:(int)SyntaxKind.AddExpression} q&&Text(T(q))&&!M(q).GetConstantValue(q).HasValue){Flat(q.Left);Flat(q.Right);}else parts.Add(e);}Flat(b);
            var v=Seq(parts.Select(p=>(Func<Ex>)(()=>{var x=Value(p);return new Ex(Word(p,x),Ex.Add,x.Busy);})).ToArray());return new(string.Join("..",v),Ex.Join,v.Any(x=>x.Busy));
        }
        // The only type that the screens ask about is the one who leads a match.
        if(kind is SyntaxKind.IsExpression or SyntaxKind.AsExpression){if(r?.Name!="Host")return Fail(b,"a question about a type");var on=Value(b.Left);return kind==SyntaxKind.AsExpression?new($"R.host({on})"):new($"R.host({on})~=nil",Ex.Compare);}
        var both=Seq(()=>Value(b.Left),()=>Value(b.Right));var (p1,p2)=(both[0],both[1]);bool busy=p1.Busy||p2.Busy;
        Ex Op(string s,int rank)=>new($"{p1.At(rank)}{s}{(s=="-"&&p2.S.StartsWith('-')?"("+p2+")":p2.At(rank+1))}",rank,busy);
        switch(kind){
            case SyntaxKind.AddExpression:return wild&&Whole(t)?new($"R.wrap({p1.At(Ex.Add)}+{p2.At(Ex.Mul)})"):Lift(Op("+",Ex.Add));
            case SyntaxKind.SubtractExpression:return wild&&Whole(t)?new($"R.wrap({p1.At(Ex.Add)}-{p2.At(Ex.Mul)})"):Lift(Op("-",Ex.Add));
            case SyntaxKind.MultiplyExpression:return wild&&Whole(t)?new($"R.mul({p1},{p2})"):Lift(Op("*",Ex.Mul));
            case SyntaxKind.DivideExpression:return Whole(l)&&Whole(r)?new($"R.div({p1},{p2})",10,busy):Lift(Op("/",Ex.Mul));
            case SyntaxKind.ModuloExpression:return new($"math.fmod({p1},{p2})",10,busy);
            case SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression:{
                bool eq=kind==SyntaxKind.EqualsExpression;
                if(Alike(Bare(l))&&Alike(Bare(r))&&p1.S!="nil"&&p2.S!="nil")return new($"{(eq?"":"not ")}R.same({p1},{p2})",eq?10:Ex.Unary,busy);
                return Op(eq?"==":"~=",Ex.Compare) with{S=$"{p1.At(Ex.Join)}{(eq?"==":"~=")}{p2.At(Ex.Join)}"};}
            case SyntaxKind.LessThanExpression or SyntaxKind.GreaterThanExpression or SyntaxKind.LessThanOrEqualExpression or SyntaxKind.GreaterThanOrEqualExpression:{
                string s=b.OperatorToken.Text;var c=new Ex($"{p1.At(Ex.Join)}{s}{p2.At(Ex.Join)}",Ex.Compare,busy);if(!Maybe(l)&&!Maybe(r))return c;
                var q1=Maybe(l)?Hold(p1):p1;var q2=Maybe(r)?Hold(p2):p2;return new((Maybe(l)?$"{q1}~=nil and ":"")+(Maybe(r)?$"{q2}~=nil and ":"")+$"{q1.At(Ex.Join)}{s}{q2.At(Ex.Join)}",Ex.And,busy);}
            case SyntaxKind.BitwiseAndExpression when t.SpecialType==SpecialType.System_Boolean:return Op(" and ",Ex.And);
            case SyntaxKind.BitwiseOrExpression when t.SpecialType==SpecialType.System_Boolean:return Op(" or ",Ex.Or);
            case SyntaxKind.ExclusiveOrExpression when t.SpecialType==SpecialType.System_Boolean:return Op("~=",Ex.Compare);
            case SyntaxKind.ExclusiveOrExpression:return new($"R.xor({p1},{p2})");
            case SyntaxKind.LeftShiftExpression:return new($"{p1.At(Ex.Mul)}*2^{p2.At(Ex.Whole)}",Ex.Mul);
            case SyntaxKind.BitwiseAndExpression:return new($"R.band({p1},{p2})");
        }
        return Fail(b,"operator "+b.OperatorToken.Text);
        Ex Lift(Ex e){if(!Maybe(l)&&!Maybe(r))return e;var a=Hold(p1);var c=Hold(p2);return new($"if {(Maybe(l)?a+"==nil":"")}{(Maybe(l)&&Maybe(r)?" or ":"")}{(Maybe(r)?c+"==nil":"")} then nil else {a}{b.OperatorToken.Text}{c.At(Ex.Unary)}",Ex.If);}
    }
    Ex Choose(ConditionalExpressionSyntax c,ITypeSymbol to){
        var q=Value(c.Condition);var (la,a)=Probe(()=>Value(c.WhenTrue,to));var (lb,b)=Probe(()=>Value(c.WhenFalse,to));
        if(la.Count+lb.Count==0)return new($"if {q} then {a} else {b}",Ex.If,q.Busy||a.Busy||b.Busy);
        string t=Temp();o.Add("local "+t);o.Add($"if {q} then");Paste(la,1);o.Add($"\t{t}={a}");o.Add("else");Paste(lb,1);if(c.WhenFalse is not ThrowExpressionSyntax)o.Add($"\t{t}={b}");o.Add("end");return new(t);
    }
    Ex Cast(CastExpressionSyntax c){
        var from=T(c.Expression);var to=T(c);var v=Value(c.Expression,to);
        if(Whole(to)&&Real(from)){
            if(Maybe(from)||Maybe(to))return Fail(c,"cast of a missing number");
            if(c.Expression is InvocationExpressionSyntax i&&M(i).GetSymbolInfo(i).Symbol is IMethodSymbol {ContainingType.Name:"Math",Name:"Floor" or "Ceiling"})return v;
            if(c.Expression is InvocationExpressionSyntax {ArgumentList.Arguments.Count:1} j&&M(j).GetSymbolInfo(j).Symbol is IMethodSymbol {ContainingType.Name:"Math",Name:"Round"})return v;
            return new($"R.trunc({v})",10,v.Busy);
        }
        return v;
    }
    Ex Interpolate(InterpolatedStringExpressionSyntax s){
        var parts=s.Contents.Select(p=>(Func<Ex>)(()=>{
            if(p is InterpolatedStringTextSyntax t)return new(Quote(t.TextToken.ValueText));
            var i=(InterpolationSyntax)p;if(i.AlignmentClause!=null)w.Fault(i,"alignment");var v=Value(i.Expression);return new(Word(i.Expression,v,i.FormatClause?.FormatStringToken.ValueText),Ex.Add,v.Busy);
        })).ToArray();
        var all=Seq(parts);return all.Length==0?new("\"\""):all.Length==1?new($"\"\"..{all[0]}",Ex.Join):new(string.Join("..",all.Select(x=>x.S)),Ex.Join,all.Any(x=>x.Busy));
    }
    Ex Pick(SwitchExpressionSyntax s,ITypeSymbol to){
        to??=M(s).GetTypeInfo(s).ConvertedType;var subject=s.GoverningExpression;Ex on;
        // A tuple made only to be compared does not have to exist.
        on=Hold(Value(subject));
        var arms=s.Arms.Select(a=>{var c=Probe(()=>{var t=Test(on,T(subject),a.Pattern);if(a.WhenClause!=null){var g=Value(a.WhenClause.Condition);t=t.S==""?g:new($"{t.At(Ex.And)} and {g.At(Ex.Compare)}",Ex.And);}return t;});return (Test:c,Value:Probe(()=>Value(a.Expression,to)),Throws:a.Expression is ThrowExpressionSyntax);}).ToArray();
        if(arms.All(a=>a.Test.Lines.Count+a.Value.Lines.Count==0)){
            if(arms.Length==1)return arms[0].Value.Value;
            var text=new StringBuilder();bool closed=false;
            for(int i=0;i<arms.Length&&!closed;i++){string c=arms[i].Test.Value.S;if(c==""){text.Append($" else {arms[i].Value.Value}");closed=true;}else text.Append($"{(i==0?"if ":" elseif ")}{c} then {arms[i].Value.Value}");}
            if(!closed)text.Append(" else nil");return new(text.ToString(),Ex.If,true);
        }
        string r=Temp();o.Add("local "+r);int open=0;
        foreach(var a in arms){
            Paste(a.Test.Lines,open);string c=a.Test.Value.S;
            if(c==""){Paste(a.Value.Lines,open);if(!a.Throws)o.Add(new string('\t',open)+$"{r}={a.Value.Value}");break;}
            o.Add(new string('\t',open)+$"if {c} then");Paste(a.Value.Lines,open+1);o.Add(new string('\t',open+1)+$"{r}={a.Value.Value}");o.Add(new string('\t',open)+"else");open++;
        }
        while(open>0)o.Add(new string('\t',--open)+"end");return new(r);
    }
    // Does a value fit a pattern? An empty answer means always.
    Ex Test(Ex on,ITypeSymbol type,PatternSyntax p){
        bool gone=type==null||!type.IsValueType||Maybe(type);
        void Bind(VariableDesignationSyntax d){
            if(d is SingleVariableDesignationSyntax s){string n=Local(M(d).GetDeclaredSymbol(s)!);Hoist(n);o.Add($"{n}={on}");}
            else if(d is ParenthesizedVariableDesignationSyntax q){for(int i=0;i<q.Variables.Count;i++)if(q.Variables[i] is SingleVariableDesignationSyntax v){string n=Local(M(v).GetDeclaredSymbol(v)!);Hoist(n);o.Add($"{n}={Part(on,type,i,d)}");}}
        }
        switch(p){
            case DiscardPatternSyntax:return new("");
            case ConstantPatternSyntax c:{var v=Value(c.Expression);return new($"{on.At(Ex.Join)}=={v.At(Ex.Join)}",Ex.Compare);}
            case RelationalPatternSyntax r:{var v=Value(r.Expression);if(gone)on=Hold(on);var x=$"{on.At(Ex.Join)}{r.OperatorToken.Text}{v.At(Ex.Join)}";return gone?new($"{on}~=nil and {x}",Ex.And):new(x,Ex.Compare);}
            case ParenthesizedPatternSyntax q:return Test(on,type,q.Pattern);
            case UnaryPatternSyntax n:{var x=Test(on,type,n.Pattern);return x.S==""?new("false"):n.Pattern is ConstantPatternSyntax?new(x.S.Replace("==","~="),Ex.Compare):new("not "+x.At(Ex.Unary),Ex.Unary);}
            case BinaryPatternSyntax b:{var x=Test(on,type,b.Left);var y=Test(on,type,b.Right);bool and=b.IsKind(SyntaxKind.AndPattern);if(x.S=="")return and?y:x;if(y.S=="")return and?x:y;int rank=and?Ex.And:Ex.Or;return new($"{x.At(rank)} {(and?"and":"or")} {y.At(rank)}",rank);}
            case VarPatternSyntax v:Bind(v.Designation);return new("");
            case DeclarationPatternSyntax d:Bind(d.Designation);return gone?new($"{on}~=nil",Ex.Compare):new("");
            case RecursivePatternSyntax r:{
                if(r.Designation!=null)Bind(r.Designation);var tests=new List<Ex>();type=Bare(type);if(gone)tests.Add(new($"{on}~=nil",Ex.Compare));
                void Sub(Func<Ex> read,ITypeSymbol t,PatternSyntax q){
                    bool names=q.DescendantNodesAndSelf().Any(x=>x is VariableDesignationSyntax),twice=names||q is BinaryPatternSyntax or RecursivePatternSyntax;
                    var x=read();if(twice&&!x.S.All(c=>char.IsLetterOrDigit(c)||c=='_')){string h=Temp();o.Add(gone?$"local {h}=if {on}~=nil then {x} else nil":$"local {h}={x}");x=new(h);}
                    var c=Test(x,t,q);if(c.S!="")tests.Add(c);
                }
                if(r.PositionalPatternClause!=null)for(int i=0;i<r.PositionalPatternClause.Subpatterns.Count;i++){int k=i;Sub(()=>Part(on,type,k,r),PartType(type,i)??(type as INamedTypeSymbol)?.InstanceConstructors.First(c=>c.DeclaringSyntaxReferences.Length>0).Parameters[i].Type,r.PositionalPatternClause.Subpatterns[i].Pattern);}
                foreach(var q in r.PropertyPatternClause?.Subpatterns??[]){
                    var chain=q.ExpressionColon!.Expression;var s=M(chain).GetSymbolInfo(chain).Symbol!;
                    Ex Read(ExpressionSyntax e)=>e is MemberAccessExpressionSyntax a?Point(Read(a.Expression),M(a).GetSymbolInfo(a).Symbol,a):Point(on,M(e).GetSymbolInfo(e).Symbol,e);
                    Sub(()=>Read(chain),s is IPropertySymbol f?f.Type:((IFieldSymbol)s).Type,q.Pattern);
                }
                return tests.Count==0?new(""):tests.Count==1?tests[0]:new(string.Join(" and ",tests.Select(t=>t.At(Ex.And))),Ex.And);}
        }
        return Fail(p,"pattern "+p.Kind());
    }
    Ex Lambda(AnonymousFunctionExpressionSyntax f){
        var s=(IMethodSymbol)M(f).GetSymbolInfo(f).Symbol!;var args=s.Parameters.Select(p=>Local(p)).ToArray();string head=$"({string.Join(",",args)})";
        var keep=o;var mine=hoisted.ToArray();hoisted.Clear();o=new(){Deep=keep.Deep+1};
        Run(f.Body as BlockSyntax,f.Body as ExpressionSyntax,!s.ReturnsVoid);var lines=o.All;o=keep;hoisted.AddRange(mine);
        if(lines.Count==1)return new($"function{head} {lines[0].Trim()} end",Ex.If);
        string name=Temp("f");o.Add($"local function {name}{head}");o.All.AddRange(lines);o.Add("end");return new(name);
    }
    Ex Room(ArrayCreationExpressionSyntax a){
        var type=(IArrayTypeSymbol)T(a);if(a.Initializer!=null)return Listed(a.Initializer.Expressions,type.ElementType,a);
        var n=Value(a.Type.RankSpecifiers[0].Sizes[0]);if(!type.ElementType.IsValueType||Maybe(type.ElementType))return new($"R.room({n})");
        string zero=w.Zero(type.ElementType);return zero[0]=='{'?new($"R.tuples({n},function() return {zero} end)"):new($"table.create({n},{zero})");
    }
    // {a,b,..c}
    Ex Listed(IEnumerable<CSharpSyntaxNode> items,ITypeSymbol element,SyntaxNode at){
        var all=items.ToArray();
        if(all.All(x=>x is not SpreadElementSyntax)){
            var v=Seq(all.Select(x=>(Func<Ex>)(()=>Value(x is ExpressionElementSyntax e?e.Expression:(ExpressionSyntax)x,element))).ToArray());
            for(int i=0;i<v.Length-1;i++)if(v[i].S=="nil")w.Fault(at,"nothing inside a list");
            return new("{"+string.Join(",",v)+"}",Ex.Unary,v.Any(x=>x.Busy));
        }
        if(all.Length==1&&all[0] is SpreadElementSyntax only)return Value1(only.Expression);
        string t=Temp("list");o.Add($"local {t}={{}}");
        foreach(var x in all){
            if(x is SpreadElementSyntax s)Walk(s.Expression,item=>o.Add($"{t}[#{t}+1]={item}"),null);
            else o.Add($"{t}[#{t}+1]={Value(((ExpressionElementSyntax)x).Expression,element)}");
        }
        return new(t);
        Ex Value1(ExpressionSyntax e)=>Copy(e);
    }
    Ex Create(BaseObjectCreationExpressionSyntax n,INamedTypeSymbol t){
        Ex made;var args=n.ArgumentList?.Arguments;
        if(w.Ours(t)&&!t.IsTupleType){
            var s=(IMethodSymbol)M(n).GetSymbolInfo(n).Symbol!;made=new($"{w.Global(t)}.new({Args(s,args)})",10,true);
        }else switch(t.Name){
            case "List":made=args is {Count:1} a&&T(a[0].Expression) is {} from&&!Whole(from)?Copy(a[0].Expression):new("{}");break;
            case "Dictionary" or "SortedDictionary":made=new("R.dict()");break;
            case "HashSet":made=args is {Count:1} h?new($"R.set({List(h[0].Expression)})",10,true):new("R.dict()");break;
            case "Vector2" or "Vector2I":{var v=Seq(args.Value.Select(x=>(Func<Ex>)(()=>Value(x.Expression))).ToArray());made=new($"R.v2({string.Join(",",v)})",10,v.Any(x=>x.Busy));break;}
            case "Rect2" or "Color":{
                // A rectangle is made of four numbers, of two points or of a point and two numbers. A colour is made of numbers or of a colour and how much it covers.
                var v=Seq(args.Value.Select(x=>(Func<Ex>)(()=>Value(x.Expression))).ToArray());string kinds=string.Concat(args.Value.Select(x=>T(x.Expression) is INamedTypeSymbol {TypeKind:TypeKind.Struct} q&&!Numeric(q)?"v":"n"));
                string how=t.Name=="Color"?kinds switch{"vn"=>"R.veil",_ when kinds.All(k=>k=='n')&&kinds.Length>=3=>"R.color",_=>""}:kinds switch{"nnnn"=>"R.rect","vv"=>"R.rectOf","vnn"=>"R.rectAt","nnv"=>"R.rectTo",_=>""};
                made=how==""?Fail(n,"new "+t.Name+" of "+kinds):new($"{how}({string.Join(",",v)})",10,v.Any(x=>x.Busy));break;}
            case "Random":made=new($"R.random({Value(args.Value[0].Expression)})",10,true);break;
            case "String":{var v=Seq(()=>Value(args.Value[0].Expression),()=>Value(args.Value[1].Expression));made=new($"string.rep(utf8.char({v[0]}),{v[1]})");break;}
            default:made=Fail(n,"new "+t);break;
        }
        if(n.Initializer==null||n.Initializer.Expressions.Count==0)return made;
        string x=Temp("o");o.Add($"local {x}={made}");Fill(new(x),n.Initializer,t);return new(x);
    }
    void Fill(Ex x,InitializerExpressionSyntax init,ITypeSymbol t){
        foreach(var i in init.Expressions){
            if(i is AssignmentExpressionSyntax {Left:ImplicitElementAccessSyntax k} p)o.Add($"R.put({x},{Value(k.ArgumentList.Arguments[0].Expression)},{Value(p.Right)})");
            else if(i is AssignmentExpressionSyntax {Left:IdentifierNameSyntax f} a){
                if(a.Right is InitializerExpressionSyntax inner){Fill(new($"{x}.{Writer.Safe(f.Identifier.Text)}"),inner,T(f));continue;}
                var v=Value(a.Right,T(f));o.Add($"{x}.{Writer.Safe(f.Identifier.Text)}={v}");
            }else o.Add($"{x}[#{x}+1]={Value(i)}");
        }
    }
    string Args(IMethodSymbol m,SeparatedSyntaxList<ArgumentSyntax>? given){
        var p=m.Parameters;var slots=new string[p.Length];var list=given??default;var order=new List<int>();var rest=new List<int>();int at=0;
        foreach(var a in list){int i=a.NameColon!=null?p.IndexOf(p.First(x=>x.Name==a.NameColon.Name.Identifier.Text)):at;at++;if(i>=p.Length-1&&p[^1].IsParams&&(list.Count!=p.Length||!(T(a.Expression) is IArrayTypeSymbol||a.Expression is CollectionExpressionSyntax)))i=-1;order.Add(i);}
        var v=Seq(list.Select((a,k)=>(Func<Ex>)(()=>Value(a.Expression,order[k]<0?((IArrayTypeSymbol)p[^1].Type).ElementType:p[order[k]].Type))).ToArray());
        for(int k=0;k<v.Length;k++)if(order[k]>=0)slots[order[k]]=v[k].S;
        if(p.Length>0&&p[^1].IsParams&&slots[^1]==null)slots[^1]="{"+string.Join(",",v.Where((_,k)=>order[k]<0))+"}";
        int last=Array.FindLastIndex(slots,s=>s!=null);return string.Join(",",slots.Take(last+1).Select(s=>s??"nil"));
    }
    Ex Call(InvocationExpressionSyntax i){
        var s=M(i).GetSymbolInfo(i).Symbol as IMethodSymbol;if(s==null)return Fail(i,"unknown call");
        if(s.ContainingType.Name=="Enumerable")return Linq(i,s);
        var access=i.Expression as MemberAccessExpressionSyntax;var given=i.ArgumentList.Arguments;
        Func<Ex> self=()=>access!=null?Value(access.Expression):i.Expression is MemberBindingExpressionSyntax?holes.Peek():new("self");
        if(s.MethodKind==MethodKind.DelegateInvoke){
            Ex f=default;string a=null;var q=Seq(()=>s.Name=="Invoke"&&(access!=null||i.Expression is MemberBindingExpressionSyntax)&&M(i.Expression).GetSymbolInfo(i.Expression).Symbol is IMethodSymbol?self():Value(i.Expression),()=>{a=Args(s,given);return new("");});f=q[0];
            return new($"{f.At(10)}({a})",10,true);
        }
        if(s.MethodKind==MethodKind.LocalFunction)return new($"{Local(s.OriginalDefinition)}({Args(s,given)})",10,true);
        if(w.Ours(s)){
            if(w.Skip(s.ReducedFrom??s)&&!w.Screens){
                if(s.Name=="Copy")return new($"R.deep({self()})",10,true);
                return Fail(i,"a member that Roblox does not have");
            }
            if(s.Name=="Go"&&s.ContainingType.Name=="Main"||s.Name=="Firm"&&s.ContainingType.Name=="Main")return Order(i,s);
            if(s.Name=="Copy"&&s.ContainingType.Name=="Rulebook"||w.Screens&&s is {Name:"Copy",ContainingType.Name:"Policy"}&&w.Skip(s))return new($"R.deep({self()})",10,true);
            if(s.ReducedFrom!=null){string rest="";var q=Seq(self,()=>{rest=Args(s,given);return new("");});return new($"{w.Global(s.ContainingType)}.{w.Name(s)}({q[0]}{(rest==""?"":","+rest)})",10,true);}
            if(s.IsStatic)return new($"{w.Global(s.ContainingType)}.{w.Name(s)}({Args(s,given)})",10,true);
            string args="";var on=Seq(self,()=>{args=Args(s,given);return new("");});return new($"{on[0].At(10)}:{w.Name(s)}({args})",10,true);
        }
        Ex[] V(params Func<Ex>[] first)=>Seq([..first,..given.Select(a=>(Func<Ex>)(()=>Value(a.Expression)))]);
        string owner=s.ContainingType.Name;string id=owner+"."+s.Name;
        // The engine: points, rectangles and colours have the same methods in Luau, drawing is a method of the screen.
        if(owner is "Vector2" or "Rect2" or "Color"&&!s.IsStatic){var v=V(self);return new($"{v[0].At(10)}:{s.Name}({string.Join(",",v.Skip(1))})",10,v.Any(x=>x.Busy));}
        if(owner=="CanvasItem"&&s.Name.StartsWith("Draw"))return new($"self:{s.Name}({Args(s,given)})",10,true);
        if(owner=="Math"){
            var v=V();string all=string.Join(",",v);bool busy=v.Any(x=>x.Busy);
            return s.Name switch{"Sign"=>new($"math.sign({all})",10,busy),"Cos"=>new($"math.cos({all})",10,busy),"Max"=>new($"math.max({all})",10,busy),"Min"=>new($"math.min({all})",10,busy),"Clamp"=>new($"math.clamp({all})",10,busy),"Abs"=>new($"math.abs({all})",10,busy),"Floor"=>new($"math.floor({all})",10,busy),
                "Ceiling"=>new($"math.ceil({all})",10,busy),"Sqrt"=>new($"math.sqrt({all})",10,busy),"Exp"=>new($"math.exp({all})",10,busy),"Log"=>new($"math.log({all})",10,busy),"Log10"=>new($"math.log10({all})",10,busy),"Log2"=>new($"math.log({all},2)",10,busy),
                "Pow"=>new($"math.pow({all})",10,busy),"Sin"=>new($"math.sin({all})",10,busy),"Round"=>new($"R.round({all})",10,busy),_=>Fail(i,"no translation of Math."+s.Name)};
        }
        switch(id){
            case "Double.IsFinite":{var v=Hold(V()[0]);return new($"{v}-{v}==0",Ex.Compare);}
            case "Double.IsNaN":{var v=Hold(V()[0]);return new($"{v}~={v}",Ex.Compare);}
            case "Double.IsInfinity":return new($"math.abs({V()[0]})==math.huge",Ex.Compare);
            case "Double.IsNegativeInfinity":return new($"{V()[0].At(Ex.Join)}==-math.huge",Ex.Compare);
            case "Double.ToString":return given.Count==0?new($"R.text({self()})"):new($"R.format({self()},{Value(given[0].Expression)})");
            case "Object.ReferenceEquals":{var v=V();return new($"rawequal({v[0]},{v[1]})");}
            case "JsonSerializer.Serialize":return new($"R.mark({Value(given[0].Expression)})");
            case "HashSet.Contains":{var v=V(self);return new($"{v[0].At(10)}.m[{v[1]}]~=nil",Ex.Compare);}
            case "HashSet.Add":{var v=V(self);return new($"R.join({v[0]},{v[1]})",10,true);}
            case "HashSet.Clear":return new($"R.wipe({self()})",10,true);
            case "HashSet.RemoveWhere":{var v=V(self);return new($"R.dropWhere({v[0]},{v[1]})",10,true);}
            case "IEnumerable.Contains":{var v=V(self);return new($"R.find({v[0]},{v[1]})>0",Ex.Compare);}
            case "MemoryExtensions.IndexOf":{var v=access!=null&&s.ReducedFrom!=null?Seq(()=>Value(access.Expression),()=>Value(given[0].Expression)):V();return Shifted($"(table.find({v[0]},{v[1]}) or 0)");}
            case "List.FindLastIndex" when given.Count==1:return Search(access?.Expression,given[0].Expression,2);
            case "List.Reverse" when given.Count==0:return new($"R.turn({self()})",10,true);
            case "List.GetRange":{var v=V(self);return new($"R.slice({v[0]},{v[1]},{v[1]}+{v[2]})");}
            case "List.InsertRange":{var v=V(self);return new($"R.insert({v[0]},{v[1]},{v[2]})",10,true);}
            case "Int32.Parse":return new($"tonumber({V()[0]})");
            case "String.Replace":{var v=V(self);return Whole(T(given[0].Expression))?new($"R.replace({v[0]},utf8.char({v[1]}),utf8.char({v[2]}))"):new($"R.replace({v[0]},{v[1]},{v[2]})");}
            case "String.TrimEnd":{var v=V(self);return new($"R.trimEnd({string.Join(",",v)})");}
            case "String.TrimStart" when given.Count==0:return new($"R.trimStart({self()})");
            case "String.IsNullOrEmpty":{var v=Hold(V()[0]);return new($"{v}==nil or {v}==\"\"",Ex.Or);}
            case "String.IndexOf" when given.Count==1&&!Whole(T(given[0].Expression)):{var v=V(self);return new($"R.indexOf({v[0]},{v[1]})");}
            case "Char.ToUpper":return new($"R.upperChar({V()[0]})");
            case "Char.IsUpper":return new($"R.isUpper({V()[0]})");
            case "Char.IsDigit":{var v=Hold(V()[0]);return new($"{v}>=48 and {v}<=57",Ex.And);}
            case "Char.ToString":return new($"utf8.char({self()})");
            case "Random.Next":{var v=V();return new($"math.random({v[0]},{Shift(v[1],-1)})",10,true);}
            case "Regex.Replace":return new($"R.swapWord({Value(given[0].Expression)},{Value(((InvocationExpressionSyntax)given[1].Expression.DescendantNodes().OfType<InvocationExpressionSyntax>().First()).ArgumentList.Arguments[0].Expression)},{Value((ExpressionSyntax)((LambdaExpressionSyntax)given[2].Expression).Body)})");
            case "DisplayServer.ClipboardSet":return new($"self:Clip({V()[0]})",10,true);
            case "FileAccess.FileExists":return new("false"); // Roblox has no files from older versions
            case "CultureInfo.GetCultureInfo":return new("\"ru\"");
            case "Mathf.Sqrt" or "Mathf.Sin" or "Mathf.Cos":return new($"math.{s.Name.ToLower()}({V()[0]})");
            case "MathF.Round":return new($"R.round({V()[0]})");
            case "Mathf.PosMod":{var v=V();return new($"{v[0].At(Ex.Mul)}%{v[1].At(Ex.Unary)}",Ex.Mul);}
            case "Geometry2D.IsPointInPolygon":{var v=V();return new($"R.within({v[0]},{v[1]})");}
            case "Int32.ToString" or "Int64.ToString" when given.Count>0:return new($"R.format({self()},{Value(given[0].Expression)})");
            case "Int32.ToString" or "Int64.ToString":return new($"R.whole({self()})");
            case "Char.ToLower":return new($"R.lowerChar({V()[0]})");
            case "Char.IsLower":return new($"R.isLower({V()[0]})");
            case "Char.IsWhiteSpace":return new($"R.white({V()[0]})");
            case "String.IsNullOrWhiteSpace":return new($"R.blank({V()[0]})");
            case "String.Join":{var v=V();return new($"table.concat({v[1]},{v[0]})");}
            case "String.Concat":return new(Element(T(given[0].Expression))?.SpecialType==SpecialType.System_Char?$"R.word({V()[0]})":$"table.concat({V()[0]})");
            case "String.ToLower" or "String.ToLowerInvariant":return new($"R.lower({self()})");
            case "String.Trim" when given.Count==0:return new($"R.trim({self()})");
            case "String.StartsWith":{var v=V(self);return new($"R.starts({v[0]},{v[1]})");}
            case "String.Contains":{var v=V(self);return Whole(T(given[0].Expression))?new($"R.holds({v[0]},utf8.char({v[1]}))"):new($"R.holds({v[0]},{v[1]})");}
            case "String.Equals" when given.Count==2:{var v=Seq(self,()=>Value(given[0].Expression));return new($"R.lower({v[0]})==R.lower({v[1]})",Ex.Compare);}
            case "String.Split":{var v=Seq(self,()=>Value(given[0].Expression));string by=Whole(T(given[0].Expression))?$"utf8.char({v[1]})":v[1].ToString();return new($"{(given.Count>1?"R.split":"string.split")}({v[0]},{by})");}
            case "Random.NextDouble":return new($"{self().At(10)}:NextDouble()",10,true);
            case "Enum.GetValues":{var t=s.TypeArguments[0];return new("{"+string.Join(",",t.GetMembers().OfType<IFieldSymbol>().Select(f=>f.ConstantValue))+"}",Ex.Unary);}
            case "Enum.IsDefined":{var v=Hold(V()[0]);var t=s.TypeArguments[0].GetMembers().OfType<IFieldSymbol>().Select(f=>Convert.ToInt64(f.ConstantValue)).ToArray();return new($"{v}>={t.Min()} and {v}<={t.Max()}",Ex.And);}
            case "MemoryExtensions.AsSpan" when given.Count==0:return self();
            case "Object.MemberwiseClone":return new("table.clone(self)");
            case "Array.Clone":return new($"table.clone({self()})");
            case "Array.IndexOf":{var v=V();return Shifted(Alike(s.TypeArguments[0])?$"R.find({v[0]},{v[1]})":$"(table.find({v[0]},{v[1]}) or 0)");}
            case "Array.Find" or "Array.FindIndex" or "Array.FindLastIndex":return Search(given[0].Expression,given[1].Expression,s.Name=="Find"?0:s.Name=="FindIndex"?1:2);
            case "List.Find" or "List.FindLast" or "List.FindIndex" when given.Count==1:return Search(access?.Expression,given[0].Expression,s.Name=="Find"?0:s.Name=="FindIndex"?1:3);
            case "List.FindIndex":{var v=Seq(self,()=>Value(given[0].Expression),()=>Value(given[1].Expression));return new($"R.findIndex({v[0]},{v[1]},{v[2]})");}
            case "List.Add":{var v=Seq(()=>Hold(self()),()=>Value(given[0].Expression,s.Parameters[0].Type));return new($"table.insert({v[0]},{v[1]})",10,true);}
            case "List.AddRange":{var l=Hold(self());Walk(given[0].Expression,x=>o.Add($"table.insert({l},{x})"),null);return new("nil");}
            case "List.Insert":{var v=V(self);return new($"table.insert({v[0]},{Shift(v[1],1)},{v[2]})",10,true);}
            case "List.Clear":return new($"table.clear({self()})",10,true);
            case "List.RemoveAt":{var v=V(self);return new($"table.remove({v[0]},{Shift(v[1],1)})",10,true);}
            case "List.Remove":{var v=V(self);return new($"R.remove{(Alike(s.ContainingType.TypeArguments[0])?"Same":"")}({v[0]},{v[1]})",10,true);}
            case "List.RemoveAll":{var v=V(self);return new($"R.removeAll({v[0]},{v[1]})",10,true);}
            case "List.RemoveRange":{var v=V(self);return new($"R.cut({v[0]},{v[1]},{v[2]})",10,true);}
            case "List.IndexOf":{var v=V(self);return Shifted(Alike(s.ContainingType.TypeArguments[0])?$"R.find({v[0]},{v[1]})":$"(table.find({v[0]},{v[1]}) or 0)");}
            case "List.Contains":{var v=V(self);return new(Alike(s.ContainingType.TypeArguments[0])?$"R.find({v[0]},{v[1]})>0":$"table.find({v[0]},{v[1]})~=nil",Ex.Compare);}
            case "List.ToArray":return new($"table.clone({self()})");
            case "MemoryExtensions.Contains":{var v=access!=null&&s.ReducedFrom!=null?Seq(()=>Value(access.Expression),()=>Value(given[0].Expression)):V();return new($"table.find({v[0]},{v[1]})~=nil",Ex.Compare);}
            case "MemoryExtensions.SequenceEqual":{var v=access!=null&&s.ReducedFrom!=null?Seq(()=>Value(access.Expression),()=>Value(given[0].Expression)):V();return new($"R.sameList({v[0]},{v[1]})");}
            case "Dictionary.ContainsKey" or "SortedDictionary.ContainsKey":{var v=V(self);return new($"{v[0].At(10)}.m[{v[1]}]~=nil",Ex.Compare);}
            case "Dictionary.Clear":return new($"R.wipe({self()})",10,true);
            case "Dictionary.Remove" or "SortedDictionary.Remove":{var v=V(self);return new($"R.drop({v[0]},{v[1]})",10,true);}
            case "Dictionary.TryGetValue" or "SortedDictionary.TryGetValue":{
                var v=Seq(self,()=>Keyed(Value(given[0].Expression),T(given[0].Expression)));var x=given[1].Expression;string name;
                if(x is DeclarationExpressionSyntax {Designation:SingleVariableDesignationSyntax d}){name=Local(M(d).GetDeclaredSymbol(d)!);Hoist(name);}else if(x is DeclarationExpressionSyntax or IdentifierNameSyntax{Identifier.Text:"_"})return new($"{v[0].At(10)}.m[{v[1]}]~=nil",Ex.Compare);else name=Place(x);
                o.Add($"{name}={v[0].At(10)}.m[{v[1]}]");string zero=w.Zero(s.Parameters[1].Type);if(zero=="nil")return new($"{name}~=nil",Ex.Compare);
                string h=Temp();o.Add($"local {h}={name}~=nil");o.Add($"if not {h} then {name}={zero} end");return new(h);}
            case "CollectionExtensions.GetValueOrDefault":{var v=Seq([()=>Value(access?.Expression??given[0].Expression),..given.Skip(access!=null&&s.ReducedFrom!=null?0:1).Select(a=>(Func<Ex>)(()=>Value(a.Expression)))]);string zero=v.Length>2?v[2].At(Ex.And):w.Zero(s.TypeArguments[1]);return zero=="nil"?new($"{v[0].At(10)}.m[{v[1]}]"):new($"{v[0].At(10)}.m[{v[1]}] or {zero}",Ex.Or);}
        }
        return Fail(i,"no translation of "+s.ToDisplayString());
    }
    // Go(()=>g.Hire(Us,5)) sends the name of the rule and what it takes to the server.
    Ex Order(InvocationExpressionSyntax i,IMethodSymbol s){
        var args=i.ArgumentList.Arguments;var parts=new List<string>();
        foreach(var a in args){
            var e=a.Expression;if(e is ParenthesizedLambdaExpressionSyntax {Body:InvocationExpressionSyntax c}&&M(c).GetSymbolInfo(c).Symbol is IMethodSymbol {ContainingType.Name:"World"} m&&s.Parameters[parts.Count].Type.Name=="Expression")
                parts.Add($"function() return \"{m.Name}\",{Args(m,c.ArgumentList.Arguments)} end");
            else parts.Add(Value(e,s.Parameters[parts.Count].Type).S);
        }
        return new($"self:{s.Name}({string.Join(",",parts)})",10,true);
    }
    // Equal tuples have to find the same place of a dictionary, so they become a text.
    static Ex Keyed(Ex e,ITypeSymbol t)=>Bare(t) is INamedTypeSymbol {IsTupleType:true}?new($"R.key({e})"):e;
    static Ex Shifted(string s)=>new(s+"-1",Ex.Add);
}
