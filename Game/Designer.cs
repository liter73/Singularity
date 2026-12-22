using Godot;
using Singularity.Race;
using static Singularity.Race.CellGraph;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    void UseDesign(Spec s){
        Go(0);spec=s;node=D.Node;
        slot=Math.Max(0,Array.FindIndex(w.Market.ToArray(),o=>o.Field==D.Field&&Open(o)));
    }
    void Designer(Spec s){
        var error=Check(s.Graph);
        Panel(754,151,494,546,true);
        T("Паспорт модели",778,196,23,ink);
        Fit(Tasks[D.Field],778,233,449,17,cyan);
        string layout=s.Graph==null?"Базовая":s.Graph==Normal(Local)?"Окно 64":s.Graph==Normal(Parallel)?"Параллельная":s.Graph==Normal(Hybrid)?"Гибрид":"Своя схема";
        void Row(int y,string label,string value){
            T(label,778,y,16,dim);Fit(value,1010,y,212,17,ink);
        }
        Row(283,"Архитектура",layout);
        Row(322,"Слои × ширина",$"{s.Layers} × {s.Width}");
        Row(361,"Число параметров",s.Size+" млн");
        Row(400,"Обучающая выборка",s.Tokens+" млрд токенов");
        Row(439,"Охват / окно",$"{Span(s)} / {s.Context}");
        R(778,465,444,1,edge);
        var route=H.Get(D.Node,w.Now);
        var plan=w.PlanStage(w.Me,s,D.Field,D.Node);
        Fit(route.Name,778,500,442,18,ink);
        Fit($"Память на карту   {route.Memory(s):F1} из {route.GB} ГБ",778,535,442,16,dim);
        Meter(778,548,442,route.Memory(s),route.GB,route.Memory(s)>route.GB?gold:cyan);
        Fit(error!=""?error:plan.Block!=""?plan.Block:$"Полный цикл   ≈ {Cash(plan.Total)}",778,588,445,17,plan.Block!=""?gold:cyan);
        Button("‹  Назад",778,618,133,51,()=>step--,false,step>0);
        string[] next={"К архитектуре","К размеру сети","К данным","Проверить и запустить"};
        Button(next[step]+"  ›",924,618,299,51,()=>step++,true,step!=1||error=="");
        if(step==1){
            Canvas();Panel(32,461,711,236);
            T("Повторяемый слой",56,501,21,ink);
            Fit("Нажмите на блок для смены операции. Перетащите блок за центр.",56,541,657,17,dim);
            Fit("Соедините зелёный выход с жёлтым входом. Повтор удаляет связь.",56,573,657,17,dim);
            Fit(error==""?"Схема связана. Она повторится во всех слоях модели.":error,56,612,651,17,error==""?cyan:gold);
            Button("Базовая схема",55,635,227,39,()=>{graph=Standard;var d=new Draft();D.X=d.X;D.Y=d.Y;});
            Button("Как устроены блоки",296,635,286,39,()=>help=true);
            return;
        }
        Panel(32,151,711,546);
        if(step==0){
            T("Какую задачу решает сеть?",56,202,26,ink);
            Fit("Модель обучается на одном типе документов. Выбор влияет на рынок сбыта.",56,241,657,16,dim);
            string[] examples={"Распределять заявки между отделами поддержки","Назначать рубрики статьям для редакций","Относить товары интернет-магазинов к категориям"};
            for(int i=0;i<3;i++){
                int k=i,y=270+i*114;
                bool selected=D.Field==i;
                Box(55,y,662,101,selected?new("183635"):coal,selected?cyan:edge);
                DrawCircle(new(85,y+50),12,selected?cyan:edge);
                DrawCircle(new(85,y+50),6,selected?coal:dim);
                T(Tasks[i],114,y+36,20,ink);Fit(examples[i],114,y+72,477,16,dim);
                int open=w.Market.Count(o=>o.Field==k&&Open(o));
                T("Заказы  "+open,615,y+55,15,open>0?cyan:dim);
                hit.Add((new Rect2(55,y,662,101),()=>D.Field=k));
            }
            Fit("Черновик сохраняется. Обучение оплачивается только на последнем шаге.",55,651,657,16,gold);
            return;
        }
        void Options(int y,int[] values,int chosen,Action<int> set){
            int width=664/values.Length;
            for(int i=0;i<values.Length;i++){
                int v=values[i];Button(v.ToString(),56+i*width,y,width-7,44,()=>set(v),v==chosen);
            }
        }
        if(step==2){
            T("Глубина и ширина",56,200,26,ink);
            T("Количество слоёв",56,253,19,cyan);
            Fit("Каждый слой повторяет выбранную схему обработки.",56,285,660,16,dim);
            Options(304,new[]{8,12,16,20,24,28,32,36},D.Layers,v=>D.Layers=v);
            T("Ширина слоя",56,399,19,cyan);
            Fit("Больше признаков на токен требует больше памяти и вычислений.",56,432,657,16,dim);
            Options(451,new[]{768,1024,1280},D.Width,v=>D.Width=v);
            int width=D.Width/3;
            for(int i=0;i<D.Layers;i++)R(58+i*6,544+i*2,width,4,i%4==0?cyan:new("316664"));
            Fit($"{s.Layers} × {s.Width}   •   {s.Size} млн параметров",56,657,650,18,ink);
        }else{
            T("Контекст и объём обучения",56,202,25,ink);
            T("Окно контекста в токенах",56,256,19,cyan);
            Fit("Сколько текста подаётся за один раз. Для архивов нужно длинное окно.",56,289,655,16,dim);
            Options(309,new[]{1024,4096,8192},D.Context,v=>D.Context=v);
            T("Объём обучения в миллиардах токенов",56,406,19,cyan);
            Fit("Чем больше данных пройдёт сеть, тем дольше она занимает сервер.",56,439,656,16,dim);
            Options(458,new[]{5,10,15,20,22,25,30,35,40},D.Tokens,v=>D.Tokens=v);
            Fit(Span(s)<s.Context?"Схема видит только часть окна. Добавьте внимание или увеличьте глубину.":"Выбранная схема охватывает всё окно.",56,555,655,16,Span(s)<s.Context?gold:cyan);
            Fit("При пробном запуске сеть обработает "+(s.Tokens*.05).ToString("F2")+" млрд токенов.",56,603,654,18,ink);
            Fit("Сервер, лимит расходов и цель по точности выбираются на следующем шаге.",56,650,655,16,dim);
        }
    }
    async void HubTest(){
        if(OS.GetEnvironment("SINGULARITY_SANDBOX")!="isolated"){GetTree().Quit(1);return;}
        async System.Threading.Tasks.Task Click(int x,int y){
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            _Input(new InputEventMouseButton{Position=new(x+192,y),ButtonIndex=MouseButton.Left,Pressed=true});
        }
        await Click(320,400);bool ok=calendarView;
        await Click(858,115);await Click(170,425);ok&=D.Field==1;
        await Click(1010,642);await Click(297,177);ok&=step==1&&graph==Local;
        await Click(1030,642);await Click(335,322);ok&=D.Layers==20;
        await Click(1000,641);await Click(160,477);ok&=D.Tokens==10;
        await Click(1080,645);await Click(866,580);ok&=step==4&&w.Me.Research.Count==1;
        await Click(-110,94);ok&=page==7;
        GD.Print("Hub, sidebar, wizard, training: "+ok);
        GetTree().Quit(ok?0:1);
    }
}
