using Godot;
using Singularity.Race;
using static Singularity.Race.CellGraph;
using static Singularity.Race.Calendar;
using System;
using System.Linq;
public partial class Main {
    Draft D=>w.Me.Blueprint;
    string graph {get=>D.Layout;set=>D.Layout=value;}
    Spec Blueprint=>new(D.Layers,D.Width,D.Tokens,false,Normal(graph),D.Context,D.Corpus);
    Trial Selected=>w.Me.Trials.Find(x=>(D.Corpus!=null||x.Field==D.Field)&&x.Model==Blueprint);
    int moving=-1,wire=-1,metric,compareId,historyIndex;
    bool history;
    Vector2 origin,offset;
    void RestoreBench(){history=help=false;moving=wire=-1;metric=compareId=historyIndex=0;}
    Vector2 Center(int id)=>new(D.X[id],D.Y[id]);
    float Half(int id)=>id==0||id==5?44:68;
    Vector2 Port(int id,int side)=>Center(id)+new Vector2(side*Half(id),0);
    bool GraphInput(InputEvent e){
        if(history||help||guided)return false;
        if(e is InputEventMouseMotion motion&&moving>=0){
            var v=motion.Position+offset;
            D.X[moving]=Math.Clamp(v.X,52+Half(moving),722-Half(moving));
            D.Y[moving]=Math.Clamp(v.Y,236,385);return true;
        }
        if(e is not InputEventMouseButton b||b.ButtonIndex!=MouseButton.Left)return false;
        var pos=b.Position;
        if(!b.Pressed){
            if(wire>=0){
                int to=Enumerable.Range(1,5).FirstOrDefault(i=>Port(i,-1).DistanceTo(pos)<20,-1);
                if(to>wire&&(wire==0||graph[wire-1]!='-')&&(to==5||graph[to-1]!='-')){
                    graph=Toggle(graph,wire,to);note="Связь изменена. Повторите тот же жест для удаления.";
                }else note="Соедините правый порт с левым портом активного блока большего номера.";
                wire=-1;Save();return true;
            }
            if(moving>=0){
                if(moving is >0 and <5&&pos.DistanceTo(origin)<5){
                    blockIndex=moving;note="Выберите операцию и входы блока в панели снизу.";
                }
                moving=-1;Save();return true;
            }
            return false;
        }
        for(int i=0;i<5;i++)if(pos.DistanceTo(Port(i,1))<14){
            wire=i;pointer=pos;pace=0;return true;
        }
        for(int i=1;i<5;i++)if(Math.Abs(pos.X-D.X[i])<Half(i)&&Math.Abs(pos.Y-D.Y[i])<24){
            moving=i;origin=pos;offset=Center(i)-pos;pace=0;return true;
        }
        return false;
    }
    void Cable(Vector2 a,Vector2 b,Color color,int start,int end){
        var prev=a;
        var c1=a+new Vector2(44,0);var c2=b-new Vector2(44,0);
        if(start==0&&end==5){c1=new(205,449);c2=new(559,449);}
        else if(end-start>1&&end!=5){c1.Y-=80;c2.Y-=58;}
        else if(end==5&&start<2){c1.Y-=74;c2.Y-=74;}
        for(int n=1;n<=28;n++){
            Vector2 v=a.BezierInterpolate(c1,c2,b,n/28f);
            DrawLine(prev,v,color,2,true);prev=v;
        }
    }
    void Canvas(){
        R(32,151,711,299,panel);
        var normalized=Normal(graph);
        string[] labels={"Базовая","Окно 64","Параллельная","Гибрид"};
        string[] values={Standard,Local,Parallel,Hybrid};
        for(int i=0;i<4;i++){int n=i;Button(labels[i],46+i*173,162,165,36,()=>{
            graph=values[n];var fresh=new Draft();D.X=fresh.X;D.Y=fresh.Y;note="";
        },normalized==Normal(values[i]));}
        for(int x=49;x<730;x+=18)for(int y=215;y<421;y+=18)R(x,y,2,2,edge);
        foreach(var (a,b) in Edges)if(Has(graph,a,b))Cable(Port(a,1),Port(b,-1),b==5?gold:cyan,a,b);
        if(wire>=0)Cable(Port(wire,1),pointer,ink,wire,wire);
        for(int i=0;i<6;i++){
            int ix=i is 0 or 5?0:Ops.IndexOf(graph[i-1]);
            bool empty=i is >0 and <5&&ix==0;
            var center=Center(i);float half=Half(i);
            Color tint=empty?navy:i is 0 or 5?new("203249"):graph[i-1] switch{'A'=>new("17403c"),'L'=>new("21394d"),'F'=>new("433226"),_=>new("373050")};
            if(i==blockIndex)Box(center.X-half-4,center.Y-25,half*2+8,50,coal,gold,7);
            Box(center.X-half,center.Y-21,half*2,42,tint,empty?edge:i is 0 or 5?dim:graph[i-1]=='F'?gold:cyan,6);
            string label=i==0?"0 Вход":i==5?"5 Выход":i+"  "+(ix==0?"+ блок":Titles[ix]);
            Fit(label,(int)(center.X-half+12),(int)center.Y+5,(int)(half*2-21),16,empty?dim:ink);
            if(i>0)DrawCircle(Port(i,-1),5,empty?dim:gold);
            if(i<5)DrawCircle(Port(i,1),6,empty?dim:cyan);
        }
        string info="Щелчок выбирает блок   •   Тяните блок за центр. Соединяйте точки от меньшего номера к большему";
        for(int i=1;i<=4;i++)if(Math.Abs(pointer.X-D.X[i])<Half(i)&&Math.Abs(pointer.Y-D.Y[i])<23)
            info=graph[i-1] switch{
                'A'=>"Внимание · каждый токен видит предшествующую часть контекста.",
                'G'=>"GQA · одна пара ключей и значений на четыре головы запросов.",
                'L'=>"Окно 64 · один слой читает до 64 позиций, глубина расширяет охват.",
                'C'=>"Свёртка · читает текущий токен и два предыдущих.",
                'F'=>"FFN · расширяет признаки в 4 раза, не связывает позиции.",
                _=>"Кликните, чтобы добавить блок. Соедините его с входом и выходом."};
        Fit(info,49,439,685,14,dim);
    }
    void LoadTrial(Trial x){
        guided=false;step=4;graph=x.Model.Graph??Standard;D.Layers=x.Model.Layers;D.Width=x.Model.Width;
        D.Corpus=x.Model.Corpus??(x.Id==0?Science.Mix[0]:null);D.Tokens=x.Model.Tokens;D.Context=x.Model.Context;D.Field=x.Field;D.Node=x.Node;D.Budget=x.Limit;D.Target=x.Target;
        history=false;var resetPos=new Draft();D.X=resetPos.X;D.Y=resetPos.Y;
    }
    void Journal(){
        R(32,151,1216,546,panel);
        T("Журнал экспериментов",54,191,24,ink);
        T("Откройте опыт или добавьте его на график для сравнения.",54,223,16,dim);
        T("№",54,264,16,cyan);T("Проверка",100,264,16,cyan);T("Модель",269,264,16,cyan);T("Шаг",454,264,16,cyan);T("Расходы",533,264,16,cyan);T("Состояние",672,264,16,cyan);
        int y=281;
        var all=w.Me.Trials.AsEnumerable().Reverse().ToArray();
        foreach(var x in all.Skip(historyIndex*6).Take(6)){
            var active=w.Me.Research.FirstOrDefault(r=>r.TrialId==x.Id);
            T(x.Id.ToString(),54,y+26,16,ink);T(Areas[x.Field],100,y+26,16,ink);
            T(x.Model.Label,269,y+26,16,ink);T(x.Percent+"%",454,y+26,16,dim);
            T(Cash(x.Paid),533,y+26,16,gold);
            Fit(active==null?x.Status:"До "+Stamp(active.End),672,y+26,202,15,dim);
            Button("Сравнить",884,y,159,40,()=>{step=4;compareId=compareId==x.Id?0:x.Id;history=false;},compareId==x.Id,x.Points.Count>0);
            Button("Открыть",1057,y,164,40,()=>LoadTrial(x));y+=54;
        }
        if(all.Length==0)T("Вернитесь к схеме модели и запустите пробное обучение.",54,333,17,dim);
        Button("‹ Новее",54,633,153,42,()=>historyIndex--,false,historyIndex>0);
        Button("Старее ›",224,633,153,42,()=>historyIndex++,false,(historyIndex+1)*6<all.Length);
        var pair=w.Me.Matches.LastOrDefault();
        if(pair!=null)Fit($"Сравнение №{pair.A} / №{pair.B}  ·  "+(pair.Active?"Идёт":pair.Message),404,659,798,17,cyan);
    }
    void Curve(Trial trial){
        R(32,461,711,236,panel);
        string[] metrics={"Точность","ln PPL","LAMBADA","PIQA"};
        for(int i=0;i<4;i++){int n=i;Button(metrics[i],46+i*128,472,120,33,()=>metric=n,metric==i);}
        var other=w.Me.Trials.Find(x=>x.Id==compareId);
        if(other==trial)other=null;
        if(compareId!=0)Button("№"+compareId+"  ×",570,472,154,33,()=>compareId=0);
        double Value(Checkpoint c)=>metric switch{1=>c.Tests.Loss,2=>c.Tests.Completion,3=>c.Tests.Reasoning,_=>c.Validation};
        var values=new[]{trial,other}.Where(x=>x!=null).SelectMany(x=>x.Points).Select(Value).ToList();
        if(values.Count==0){
            T("После 5% обучения здесь появится график.",56,557,20,ink);
            T("После пробного запуска можно продолжить с того же места.",56,601,16,dim);
            if(Blueprint.Graph==null)T("Чтобы сравнить две модели, измените схему выше.",56,642,16,cyan);
            else Button("Проверить схему в разделе «Наука»   ›",56,619,646,46,()=>{Go(8);scienceTab=2;useDraft=true;studyField=D.Field;studyNode=D.Node;});
            return;
        }
        double low=Math.Max(0,Math.Floor(values.Min())-1),high=Math.Ceiling(values.Max())+1;
        for(int i=0;i<3;i++){R(106,524+51*i,606,1,edge);T((high-(high-low)*i/2).ToString("F1"),51,530+51*i,14,dim);}
        for(int i=0;i<=4;i++)T((25*i)+"%",96+i*149,648,13,dim);
        string hover="";
        void Plot(Trial x,Color c){
            Vector2? prev=null;
            foreach(var p in x.Points){
                var pos=new Vector2(106+p.Percent*6.06f,626-(float)((Value(p)-low)/(high-low)*102));
                if(prev.HasValue)DrawLine(prev.Value,pos,c,2,true);
                DrawCircle(pos,4,c);prev=pos;
                if(pos.DistanceTo(pointer)<14){
                    DrawCircle(pos,6,c);
                    hover=$"№{x.Id}   ·   {p.Percent}%   ·   {x.Model.Tokens*p.Percent/100d:F2} млрд токенов   ·   {Value(p):F2}   ·   {Stamp(p.Clock)}";
                }
            }
        }
        if(other!=null)Plot(other,gold);
        if(trial!=null)Plot(trial,cyan);
        if(hover!=""){T(hover,50,680,16,ink);return;}
        string description=metric switch{1=>"LAMBADA · ниже лучше",2=>"Последнее слово, %",3=>"Бытовые задачи, %",_=>Tasks[D.Field]+", %"};
        string Show(Trial x)=>x?.Points.LastOrDefault() is Checkpoint c?$"№{x.Id}   {Value(c):F2}":"";
        T(description,50,680,16,dim);T(Show(trial),330,680,16,cyan);T(Show(other),531,680,16,gold);
    }
}
