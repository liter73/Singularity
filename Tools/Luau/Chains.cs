using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
namespace Singularity.Luau;

// LINQ becomes plain loops: studios.Where(a).Select(b).Sum(c) is one loop without a single call of a function.
sealed partial class Body {
    readonly record struct Stage(string Op,ExpressionSyntax Give);
    IMethodSymbol Query(ExpressionSyntax e)=>e is InvocationExpressionSyntax i&&M(i).GetSymbolInfo(i).Symbol is IMethodSymbol {ContainingType.Name:"Enumerable"} s?s:null;
    static ExpressionSyntax Bare(ExpressionSyntax e){while(e is ParenthesizedExpressionSyntax p)e=p.Expression;return e;}
    // What the query is asked of, and its arguments, for both ways to write a call of an extension.
    static (ExpressionSyntax On,ExpressionSyntax[] Give) Apart(InvocationExpressionSyntax i,IMethodSymbol s){
        var all=i.ArgumentList.Arguments.Select(a=>a.Expression).ToArray();
        return s.ReducedFrom!=null?((i.Expression as MemberAccessExpressionSyntax)?.Expression??i.Expression,all):(all.FirstOrDefault(),all.Skip(1).ToArray());
    }
    (ExpressionSyntax Root,List<Stage> Stages) Peel(ExpressionSyntax e){
        var stages=new List<Stage>();
        while(true){
            e=Bare(e);if(Query(e) is not {Name:"Where" or "Select" or "SelectMany" or "Cast"} s||e is InvocationExpressionSyntax {Expression:MemberBindingExpressionSyntax})break;
            var (on,give)=Apart((InvocationExpressionSyntax)e,s);stages.Insert(0,new(s.Name,give.FirstOrDefault()));e=on;
        }
        return (e,stages);
    }
    static ParameterSyntax[] Params(AnonymousFunctionExpressionSyntax f)=>f is SimpleLambdaExpressionSyntax s?[s.Parameter]:[..((ParenthesizedLambdaExpressionSyntax)f).ParameterList.Parameters];
    // The function of a stage put in place: its parameters become the values themselves.
    Ex Apply(ExpressionSyntax f,Dictionary<ExpressionSyntax,Ex> ready,params Ex[] give){
        f=Bare(f);
        if(f is AnonymousFunctionExpressionSyntax {Body:ExpressionSyntax body} l){Bind(l,give);return Value(body,((IMethodSymbol)M(l).GetSymbolInfo(l).Symbol!).ReturnType);}
        return new($"{ready[f].At(10)}({string.Join(",",give.Take(Arity(f)))})",10,true);
    }
    int Arity(ExpressionSyntax f)=>f is AnonymousFunctionExpressionSyntax l?Params(l).Length:(M(f).GetTypeInfo(f).ConvertedType as INamedTypeSymbol)?.DelegateInvokeMethod?.Parameters.Length??1;
    void Bind(AnonymousFunctionExpressionSyntax l,Ex[] give){
        var p=Params(l);
        for(int i=0;i<p.Length;i++){
            var s=M(l).GetDeclaredSymbol(p[i])!;var v=give[i];
            if(WrittenBy(s,l)||!Light(v)){string n=Fresh(s.Name);o.Add($"local {n}={v}");v=new(n);}
            locals[s]=v;
        }
    }
    static bool Light(Ex e)=>e.S.All(c=>char.IsLetterOrDigit(c)||c=='_')||e.Rank==Ex.Add&&e.S.EndsWith("-1")&&e.S[..^2].All(c=>char.IsLetterOrDigit(c)||c=='_');
    // Functions that cannot be put in place are made before the loop.
    void Prepare(IEnumerable<ExpressionSyntax> all,Dictionary<ExpressionSyntax,Ex> ready){
        foreach(var x in all){if(x==null)continue;var f=Bare(x);if(f is AnonymousFunctionExpressionSyntax {Body:ExpressionSyntax}||ready.ContainsKey(f))continue;var v=Value(f,M(f).GetTypeInfo(f).ConvertedType);if(v.Rank<10||!v.Simple&&!v.S.All(c=>char.IsLetterOrDigit(c)||c is '_' or '.')){string n=Temp("f");o.Add($"local {n}={v}");v=new(n);}ready[f]=v;}
    }
    string Hint(ExpressionSyntax f)=>f!=null&&Bare(f) is AnonymousFunctionExpressionSyntax l&&Params(l) is {Length:>0} p&&p[0].Identifier.Text.Trim('_')!=""?p[0].Identifier.Text:"x";

    // Goes through a chain and gives every item to somebody. Stop is a condition that ends all loops at once.
    void Walk(ExpressionSyntax source,Action<Ex> then,Func<string> stop,string hint=null){
        var (root,stages)=Peel(source);var ready=new Dictionary<ExpressionSyntax,Ex>();
        if(stages.Count==0&&root is CollectionExpressionSyntax or ConditionalExpressionSyntax){var v0=Value(root,M(root).GetTypeInfo(root).ConvertedType);string n0=Fresh(hint??"x");o.Add($"for _,{n0} in {v0} do");Nest(()=>then(new(n0)));o.Add("end");return;}
        var counts=new string[stages.Count];string head;Ex item;Ex? index=null;string name=Fresh(hint??(stages.Count>0?Hint(stages[0].Give):"x"));
        bool First(int k)=>stages[k].Op is "Where" or "Select" or "SelectMany"&&Arity(Bare(stages[k].Give))==2;
        if(Query(root) is {Name:"Range"}&&root is InvocationExpressionSyntax range){
            var a=range.ArgumentList.Arguments;var e=Seq(()=>Value(a[0].Expression),()=>Value(a[1].Expression));Prepare(stages.Select(s=>s.Give),ready);
            head=e[0].S=="0"?$"for {name}=0,{Shift(e[1],-1)} do":$"for {name}={e[0]},{e[0].At(Ex.Add)}+{e[1].At(Ex.Mul)}-1 do";item=new(name);index=e[0].S=="0"?item:new($"{name}-{e[0].At(Ex.Mul)}",Ex.Add);
        }else{
            var v=Value(root);var t=T(root);Prepare(stages.Select(s=>s.Give),ready);
            string list=Text(t)?$"R.chars({v})":Bare(t) is INamedTypeSymbol {Name:"Dictionary"}?$"R.pairs({v})":Bare(t) is INamedTypeSymbol {Name:"SortedDictionary"}?$"R.pairs({v},true)":v.S;
            bool counted=stages.Count>0&&First(0);string at=counted?Fresh("i"):"_";head=$"for {at},{name} in {list} do";item=new(name);index=new(at+"-1",Ex.Add);
        }
        for(int k=1;k<stages.Count;k++)if(First(k)){counts[k]=Temp("n");o.Add($"local {counts[k]}=-1");}
        o.Add(head);Nest(()=>Go(0,item));o.Add("end");
        void Go(int k,Ex x){
            if(k==stages.Count){then(x);return;}
            var s=stages[k];Ex at=k==0?index.Value:new(counts[k]??"0");if(counts[k]!=null)o.Add($"{counts[k]}+=1");
            if(s.Op=="Cast"){Go(k+1,x);return;}
            if(s.Op=="Where"){var c=Apply(s.Give,ready,x,at);if(c.S!="true")o.Add($"if {Not(c)} then continue end");Go(k+1,x);return;}
            if(s.Op=="Select"){
                // The next stage names the value, so the loop reads like the query.
                var v=Apply(s.Give,ready,x,at);if(!Light(v)&&(k+1<stages.Count)){string n=Fresh(Hint(stages[k+1].Give));o.Add($"local {n}={v}");v=new(n);}Go(k+1,v);return;}
            if(Bare(s.Give) is AnonymousFunctionExpressionSyntax {Body:ExpressionSyntax inner} l){Bind(l,[x,at]);Walk(inner,y=>Go(k+1,y),stop,k+1<stages.Count?Hint(stages[k+1].Give):null);}
            else{string n=Fresh("x");o.Add($"for _,{n} in {Apply(s.Give,ready,x,at)} do");Nest(()=>Go(k+1,new(n)));o.Add("end");}
            if(stop!=null)o.Add($"if {stop()} then break end");
        }
    }
    static string Not(Ex c)=>c.Rank==Ex.Compare&&c.S.Split("==").Length==2&&!c.S.Contains("~=")?c.S.Replace("==","~="):c.Rank==Ex.Compare&&c.S.Split("~=").Length==2&&!c.S.Contains("==")?c.S.Replace("~=","=="):c.Rank==Ex.Unary&&c.S.StartsWith("not ")?c.S[4..]:"not "+c.At(Ex.Unary);
    // foreach over a chain
    void Chain(ExpressionSyntax source,Func<Ex,int,string> body,bool jumps){
        var (_,stages)=Peel(source);string hint=null;
        if(source.Parent is ForEachStatementSyntax f)hint=f.Identifier.Text;
        if(jumps&&stages.Any(s=>s.Op=="SelectMany")||stages.Count>0&&source.Parent is CommonForEachStatementSyntax {Statement:var b}&&Changes(b,source)){var v=Hold(Value(source));string n=Fresh(hint??"x");o.Add($"for _,{n} in {v} do");Nest(()=>body(new(n),1));o.Add("end");return;}
        Walk(source,x=>{if(!Light(x)&&hint!=null){string n=Fresh(hint);o.Add($"local {n}={x}");x=new(n);}body(x,1);},null,stages.Count==0?hint:null);
    }
    static bool Changes(StatementSyntax body,ExpressionSyntax source)=>false;

    // The list a chain makes. A chain without stages is the list itself.
    Ex List(ExpressionSyntax e){
        var (root,stages)=Peel(e);
        if(stages.Count==0&&!(Query(root) is {Name:"Range"})){
            var v=Value(root);var t=T(root);return Text(t)?new($"R.chars({v})"):Bare(t) is INamedTypeSymbol {Name:"Dictionary"}?new($"R.pairs({v})"):Bare(t) is INamedTypeSymbol {Name:"SortedDictionary"}?new($"R.pairs({v},true)"):Bare(t) is INamedTypeSymbol {Name:"HashSet"}?new($"{v}.o"):v;}
        string r=Temp("list");o.Add($"local {r}={{}}");Walk(e,x=>o.Add($"{r}[#{r}+1]={x}"),null);return new(r,10);
    }
    // A list that nobody else holds.
    Ex Copy(ExpressionSyntax e){
        var (root,stages)=Peel(e);if(stages.Count>0||Query(root)!=null)return List(e);
        var v=List(e);var t=T(root);if(Text(t)||Bare(t) is INamedTypeSymbol {Name:"Dictionary" or "SortedDictionary"})return v;
        if(root is InvocationExpressionSyntax or CollectionExpressionSyntax&&T(root) is not INamedTypeSymbol {Name:"List"})return v;
        return new($"table.clone({v})");
    }
    Ex Search(ExpressionSyntax list,ExpressionSyntax test,int kind){
        string r=Temp("found");var ready=new Dictionary<ExpressionSyntax,Ex>();var on=list==null?new Ex("self"):Hold(Value(list));Prepare([test],ready);string x=Fresh(Hint(test)),i=Fresh("i");
        o.Add($"local {r}{(kind is 1 or 2?"=-1":"")}");bool back=kind>=2;
        o.Add(back?$"for {i}=#{on},1,-1 do":$"for {(kind==1?i:"_")},{x} in {on} do");
        Nest(()=>{if(back)o.Add($"local {x}={on}[{i}]");var c=Apply(test,ready,new Ex(x));o.Add($"if {c} then {r}={(kind is 1 or 2?i+"-1":x)} break end");});o.Add("end");return new(r);
    }
    Ex Linq(InvocationExpressionSyntax i,IMethodSymbol s){
        var (on,give)=Apart(i,s);var ready=new Dictionary<ExpressionSyntax,Ex>();var f=give.FirstOrDefault();
        bool lambda=f!=null&&s.Parameters.Any(p=>p.Type.TypeKind==TypeKind.Delegate);var item=s.TypeArguments.Length>0?s.TypeArguments[0]:Element(T(on));
        // Every item of the chain, after the function of the last step.
        void All(Action<Ex> then,Func<string> stop=null){if(lambda)Prepare([f],ready);Walk(on,x=>then(lambda?Apply(f,ready,x):x),stop,Peel(on).Stages.Count==0&&lambda?Hint(f):null);}
        // .DefaultIfEmpty(value) before a figure only says what an empty list gives.
        Ex? empty=null;
        if(s.Name is "Max" or "Min" or "Average"&&Query(Bare(on)) is {Name:"DefaultIfEmpty"} d&&Bare(on) is InvocationExpressionSyntax di){var (before,value)=Apart(di,d);if(!lambda&&M(value[0]).GetConstantValue(value[0]) is {HasValue:true}||!lambda&&value[0] is IdentifierNameSyntax){empty=Value(value[0]);on=before;}}
        switch(s.Name){
            case "Where" or "Select" or "SelectMany" or "Cast" or "Range":return List(i);
            case "ToArray" or "ToList":return Copy(on);
            case "Sum":{string r=Temp("sum");o.Add($"local {r}=0");All(x=>o.Add($"{r}+={x}"));return new(r);}
            case "Average":{string r=Temp("sum"),n=Temp("n");o.Add($"local {r},{n}=0,0");All(x=>{o.Add($"{r}+={x}");o.Add($"{n}+=1");});return empty is {} z?new($"if {n}==0 then {z} else {r}/{n}",Ex.If):new($"{r}/{n}",Ex.Mul);}
            case "Max" or "Min":{
                if(!Numeric(Bare(lambda?s.ReturnType:item)))return s.Name=="Min"&&!lambda&&item.IsTupleType?new($"R.least({List(on)})"):Fail(i,"the largest of what is not a number");
                bool max=s.Name=="Max",missing=Maybe(s.ReturnType);string r=Temp(max?"most":"least"),sign=max?">":"<";
                if(empty is {} z){string any=Temp("any");o.Add($"local {r},{any}={(max?"-math.huge":"math.huge")},false");All(x=>{var v=Hold(x);o.Add($"if {v}{sign}{r} then {r}={v} end");o.Add($"{any}=true");});o.Add($"if not {any} then {r}={z} end");return new(r);}
                o.Add($"local {r}{(missing?"":max?"=-math.huge":"=math.huge")}");All(x=>{var v=Hold(x);o.Add(missing?$"if {v}~=nil and ({r}==nil or {v}{sign}{r}) then {r}={v} end":$"if {v}{sign}{r} then {r}={v} end");});return new(r);}
            case "MaxBy" or "MinBy":{
                var key=((INamedTypeSymbol)s.Parameters[0].Type).TypeArguments.Last();if(!Numeric(Bare(key))||Maybe(key)){return Fail(i,"the largest by something that is not a number");}
                string r=Temp("best"),t=Temp("top");o.Add($"local {r},{t}=nil,nil");Prepare([f],ready);
                Walk(on,x=>{if(!Light(x)){string n=Fresh(Hint(f));o.Add($"local {n}={x}");x=new(n);}var k=Hold(Apply(f,ready,x));o.Add($"if {t}==nil or {k}{(s.Name=="MaxBy"?">":"<")}{t} then {r},{t}={x},{k} end");},null,Peel(on).Stages.Count==0?Hint(f):null);
                string zero=w.Zero(item);if(zero!="nil")o.Add($"if {t}==nil then {r}={zero} end");return new(r);}
            case "Count":{if(!lambda&&Peel(on).Stages.Count==0&&!Text(T(on)))return new("#"+Hold(List(on)),Ex.Unary);string r=Temp("n");o.Add($"local {r}=0");All(x=>o.Add(lambda?$"if {x} then {r}+=1 end":$"{r}+=1"));return new(r);}
            case "Any":{if(!lambda&&Peel(on).Stages.Count==0)return new($"#{Hold(List(on))}>0",Ex.Compare);string r=Temp("any");o.Add($"local {r}=false");All(x=>o.Add(lambda?$"if {x} then {r}=true break end":$"do {r}=true break end"),()=>r);return new(r);}
            case "All":{string r=Temp("all");o.Add($"local {r}=true");All(x=>o.Add($"if {Not(x)} then {r}=false break end"),()=>"not "+r);return new(r);}
            case "First" or "FirstOrDefault" or "Last" or "LastOrDefault":{
                bool last=s.Name.StartsWith("Last");string zero=s.Name.EndsWith("Default")?w.Zero(item):"nil";
                if(!lambda&&Peel(on).Stages.Count==0){var l=Hold(List(on));string e=last?$"{l}[#{l}]":$"{l}[1]";return zero=="nil"?new(e):new($"{e} or {zero}",Ex.Or);}
                string r=Temp("found");o.Add("local "+r);if(lambda)Prepare([f],ready);
                Walk(on,x=>{if(!lambda){o.Add(last?$"{r}={x}":$"do {r}={x} break end");return;}if(!Light(x)){string n=Fresh(Hint(f));o.Add($"local {n}={x}");x=new(n);}var c=Apply(f,ready,x);o.Add($"if {c} then {r}={x} {(last?"":"break ")}end");},last?null:()=>r+"~=nil",Peel(on).Stages.Count==0&&lambda?Hint(f):null);
                if(zero!="nil")o.Add($"if {r}==nil then {r}={zero} end");return new(r);}
            case "Contains":{var v=Seq(()=>List(on),()=>Value(f));return new(Alike(item)?$"R.find({v[0]},{v[1]})>0":$"table.find({v[0]},{v[1]})~=nil",Ex.Compare);}
            case "ElementAtOrDefault":{var v=Seq(()=>List(on),()=>Value(f));string zero=w.Zero(item),e=$"{v[0].At(10)}[{Shift(v[1],1)}]";return zero=="nil"?new(e):new($"{e} or {zero}",Ex.Or);}
            case "DefaultIfEmpty":{var v=Seq(()=>List(on),()=>Value(f));return new($"if #{Hold(v[0])}==0 then {{{v[1]}}} else {Hold(v[0])}",Ex.If);}
            case "ToDictionary":{
                string r=Temp("dict");o.Add($"local {r}=R.dict()");Prepare(give,ready);
                Walk(on,x=>{if(!Light(x)){string n=Fresh(Hint(f));o.Add($"local {n}={x}");x=new(n);}var k=Hold(Apply(give[0],ready,x));var v=give.Length>1?Apply(give[1],ready,x):x;o.Add($"R.put({r},{k},{v})");},null,Peel(on).Stages.Count==0?Hint(f):null);return new(r);}
            case "GroupBy" or "ToLookup":{var v=Seq(()=>List(on),()=>Value(f,s.Parameters[0].Type));return new($"R.group({v[0]},{v[1]})");}
            case "Distinct":return new($"R.distinct({List(on)}{(Alike(item)?",true":"")})");
            case "Take" or "Skip" or "TakeLast" or "Concat" or "Except" or "Zip" or "TakeWhile":{var v=Seq(()=>List(on),()=>s.Name is "Concat" or "Except" or "Zip"?List(f):Value(f,s.Parameters[0].Type));return new($"R.{char.ToLower(s.Name[0])+s.Name[1..]}({v[0]},{v[1]})",10,v[0].Busy||v[1].Busy);}
            case "Reverse":return new($"R.turned({List(on)})");
            case "AsEnumerable":return List(on);
            case "ToHashSet":return new($"R.set({List(on)})");
            case "Append" or "Prepend":{var v=Seq(()=>List(on),()=>Value(f));return new(s.Name=="Append"?$"R.concat({v[0]},{{{v[1]}}})":$"R.concat({{{v[1]}}},{v[0]})");}
            case "SequenceEqual":{var v=Seq(()=>List(on),()=>List(f));return new($"R.same({v[0]},{v[1]})");}
            case "Repeat":{var v=Seq(()=>Value(i.ArgumentList.Arguments[0].Expression),()=>Value(i.ArgumentList.Arguments[1].Expression));return new($"table.create({v[1]},{v[0]})");}
            case "OrderDescending" or "Order":return new($"R.orderBy({List(on)},R.same_,{(s.Name=="Order"?"false":"true")})");
            case "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending":{
                var keys=new List<(ExpressionSyntax F,bool Down)>();ExpressionSyntax e=i;var q=s;
                if(s.Name.StartsWith("ThenBy")&&Query(Bare(Apart(i,s).On))==null){var u=Seq(()=>Value(on),()=>Value(f,M(f).GetTypeInfo(f).ConvertedType));return new($"R.thenBy({u[0]},{u[1]},{(s.Name.EndsWith("Descending")?"true":"false")})");}
                while(true){var (x,g)=Apart((InvocationExpressionSyntax)Bare(e),q);keys.Insert(0,(g[0],q.Name.EndsWith("Descending")));e=x;if(q.Name.StartsWith("OrderBy"))break;q=Query(Bare(e));}
                var v=Seq([()=>List(e),..keys.Select(k=>(Func<Ex>)(()=>{var t=M(k.F).GetTypeInfo(k.F).ConvertedType as INamedTypeSymbol;if(t!.TypeArguments.Last() is INamedTypeSymbol {IsTupleType:true})w.Fault(k.F,"order by a tuple");return Value(k.F,t);}))]);
                return new($"R.orderBy({v[0]},{string.Join(",",keys.Select((k,n)=>$"{v[n+1]},{(k.Down?"true":"false")}"))})");}
        }
        return Fail(i,"no translation of "+s.Name);
    }
}
