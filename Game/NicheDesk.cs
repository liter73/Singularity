using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

// The niche market: cards of niches, one niche with the player's offer, own models and the model maker.
public partial class Main {
    bool documents,making;
    int niche=-1,offerNet,offerPrice;
    NetPlan draft=new(1,Niches.Talk);
    static readonly string[] Heavy={"почти неважно","немного важно","заметно","важно","решает всё"};
    static string SkillList(int skills)=>string.Join(", ",Niches.Bits(skills).Select(s=>Niches.SkillName(s).ToLower()));
    static string NetName(NetPlan p)=>(p.Kind==1?"Лёгкая ":p.Kind==2?"Открытая ":"")+(p.Kind==0?Niches.Sizes[p.Size].Name:Niches.Sizes[p.Size].Name.ToLower())+": "+SkillList(p.Skills);
    static string Called(string name,NetPlan p)=>name==null?NetName(p):name+", "+NetName(p).ToLower();
    string NicheNames(int[] ids)=>string.Join(", ",ids.Select(i=>Niches.All[i].Name.ToLower()));
    static string Dollars(double sum)=>sum.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+"\u00a0$";
    static bool Awaits(World w)=>w.Me.Run is {Rest:>0} r&&w.Period>=r.Check;
    void ShowNiches(int id=-1){
        Go(3);standings=false;documents=w.Era()==0;niche=-1;
        if(w.Era()>0)OpenNiche(id>=0?id:BestNiche());
    }
    void OpenNiche(int id){
        niche=id;var old=w.Me.Listings.Find(l=>l.Niche==id);
        // The strongest candidate comes first.
        offerNet=old?.Net??Enumerable.Range(0,w.Me.Nets.Count).OrderByDescending(i=>w.WorthTo(w.Me,id,i)-w.Serving(w.Me,Niches.All[id],w.Me.Nets[i])).FirstOrDefault();
        offerPrice=old?.Price??(w.Me.Nets.Count==0?0:Suggested());
    }
    int Suggested(){
        double cost=w.Serving(w.Me,Niches.All[niche],w.Me.Nets[offerNet]),worth=w.WorthTo(w.Me,niche,offerNet);
        return Math.Max(1,(int)Math.Round(cost+Math.Max(0,worth-cost)*.42));
    }
    void Make(NetPlan plan){if(w.Labs){StartMaker(ForDocs);quick=false;draft=w.Advise(w.Me,plan);return;}Go(12);making=true;draft=plan;}
    void MakeFor(int id){if(w.Labs)StartMaker(id);else MakeOld(id);}
    void MakeOld(int id)=>Make(new(id==2?0:id>=5?2:1,Niches.All[id].Skills,w.Liked(id)));

    void ModelMaker(){
        var a=w.Me;
        Panel(32,151,776,546);Panel(824,151,424,546);
        T("Размер",57,188,19,ink);
        string[] pace={"отвечает быстро","средняя скорость","отвечает медленно"};
        for(int i=0;i<3;i++){
            int size=i,x=57+i*244;bool on=draft.Size==i;var box=new Rect2(x,202,234,92);
            Box(x,202,234,92,on?pick:box.HasPoint(pointer)?over:coal,on?cyan:edge);
            T(Niches.Sizes[i].Name,x+16,230,18,on?cyan:ink);
            T("от "+Cash(w.TrainingCost(new(i,Niches.Talk))),x+16,256,15,dim);T(pace[i],x+16,280,15,dim);
            Link(box,Niches.Sizes[i].Name,()=>draft=draft with{Size=size,Kind=0});
        }
        T("Умения",57,331,19,ink);Fit("Каждое добавляет четверть цены и немного ослабляет остальные.",150,331,630,15,dim);
        for(int i=0;i<Niches.Skills.Length;i++){
            int bit=1<<i,x=57+i%3*244,y=346+i/3*54;bool on=(draft.Skills&bit)!=0,open=Niches.SkillEra[i]<=w.Era();
            Button(open?(on?"✓  ":"")+Niches.Skills[i]:Niches.Skills[i]+": позже",x,y,234,46,()=>{if(draft.Skills!=bit)draft=draft with{Skills=draft.Skills^bit};},on,open);
        }
        bool tone=(draft.Skills&Niches.Talk)!=0;
        T("Характер",57,489,19,ink);
        if(tone)for(int i=0;i<3;i++){int t=i;Button(Niches.Tones[i],57+i*244,503,234,46,()=>draft=draft with{Tone=t},draft.Tone==i);}
        else T("Нужен только моделям для общения.",57,520,16,dim);
        bool Way(NetPlan p)=>w.TrainingBlock(a,p) is ""or"Не хватает средств";
        var ways=new[]{(Name:"С нуля",Plan:draft with{Kind=0}),(Name:"Из своей большой",Plan:draft with{Kind=1}),(Name:"Из открытой",Plan:draft with{Kind=2})};
        var shown=ways.Where(v=>v.Plan.Kind==0||v.Plan.Kind==draft.Kind||Way(v.Plan)).ToArray();
        if(shown.Length>1){
            T("Способ",57,586,19,ink);
            for(int i=0;i<shown.Length;i++){var way=shown[i];Button(way.Name,57+i*244,600,234,46,()=>draft=way.Plan,draft.Kind==way.Plan.Kind);}
            Fit(draft.Kind==1?"Половина обычной цены.":draft.Kind==2?"40 % обычной цены, но качество чуть ниже.":"Готовую основу взять дешевле, чем учить с нуля.",57,672,725,15,dim);
        }
        int cost=w.TrainingCost(draft),first=draft.Size==2?cost*3/10:cost;string block=w.TrainingBlock(a,draft);
        T("Обучение",849,188,16,dim);T(Cash(cost),849,224,30,ink);
        int line=Para(draft.Size==2?$"Сейчас {Cash(first)}. Через месяц увидите прогноз и решите, платить ли остальное.":"Без неожиданностей: качество известно заранее.",849,256,375,16,dim);
        T("Готова "+LongDate(Month(w.Period+w.TrainingMonths(draft))),849,line+8,16,ink);
        var suits=w.Suits(draft);
        T("Подойдёт для",849,line+48,16,dim);
        int end=Para(suits.Length>0?NicheNames(suits):"Ни одной нише не хватит качества или умений. Измените размер или умения.",849,line+75,375,17,suits.Length>0?cyan:gold);
        int left=a.Cash-cost,months=left/Math.Max(1,a.Commitments());
        if(left>=0&&months<3)Para(months==0?"После обучения денег не хватит даже на месяц расходов. Компания может обанкротиться.":$"После обучения денег хватит только на {Count(months,"месяц","месяца","месяцев")} расходов.",849,Math.Max(end+14,480),375,16,gold);
        if(block!="")Para(block+(block=="Не хватает средств"?$". Нужно {Cash(cost)}, у вас {Cash(a.Cash)}.":"."),849,582,375,16,gold);
        Button(draft.Size==2?"Начать за "+Cash(first):"Обучить за "+Cash(cost),849,628,374,52,()=>{
            if(!w.Train(a,draft))return;
            making=false;note="Обучение началось.";},true,block=="");
    }
    // The next step on the home screen while the niche market matters most.
    bool NicheCoach(Action<string,string,string,Action> card){
        var a=w.Me;
        if(w.Era()==0||w.Period>=w.Months-1)return false;
        if(Awaits(w)){card("Готов прогноз по большой модели","Можно заплатить вторую часть и закончить обучение или остановиться и сохранить деньги.","Посмотреть прогноз",()=>Go(12));return true;}
        if(Enumerable.Range(0,w.Lots.Count).Any(i=>w.LotBlock(a,i)==""&&w.Serves(w.Lots[i].Net).Length>0)){
            card($"{w.Lots[^1].Seller} закрывается",$"Клиенты этой студии ищут замену, а её модели продаются за полцены до {DayOf(Month(w.Lots[^1].Until))}.","Посмотреть модели",()=>{Go(12);bargains=true;});return true;
        }
        int idle=Enumerable.Range(0,a.Nets.Count).Where(i=>a.Listings.All(l=>l.Net!=i)&&w.Serves(a.Nets[i]).Any(k=>a.Listings.All(l=>l.Niche!=k))).DefaultIfEmpty(-1).Last();
        if(idle>=0&&a.Listings.Count<2){
            int target=w.Serves(a.Nets[idle]).First(k=>a.Listings.All(l=>l.Niche!=k));
            card("Модель готова. Кому её продавать?",$"Она подойдёт для ниши «{Niches.All[target].Name}». Назначьте цену, и клиенты начнут приходить с 1-го числа.","Открыть нишу",()=>{ShowNiches(target);offerNet=idle;offerPrice=Suggested();});return true;
        }
        var bad=a.Listings.Where(l=>l.Bill?.Profit<0&&w.Estimate(a,l.Niche,l.Net,l.Price).Profit<0).OrderBy(l=>l.Bill.Profit).FirstOrDefault();
        if(bad!=null){card($"Ниша «{Niches.All[bad.Niche].Name}» приносит убыток",w.Why(a,bad.Niche,bad.Net,bad.Price) is {Length:>0} why?why:"Клиентов не хватает, чтобы окупить отдел продаж.","Изменить условия",()=>ShowNiches(bad.Niche));return true;}
        bool fresh=w.Now-Niches.EraStart[w.Era()]<365*Day;
        if(fresh&&a.Run==null&&a.Nets.All(n=>n.Era<w.Era())&&a.Cash>=w.TrainingCost(new(0,Niches.Talk))+3*a.Commitments()){
            card($"Началась эпоха «{Niches.EraNames[w.Era()]}»",$"Открылись ниши: {NicheNames(Enumerable.Range(0,Niches.All.Length).Where(i=>Niches.All[i].Era==w.Era()).ToArray())}. Прежний спрос будет слабеть.","Создать модель",()=>MakeFor(Array.FindIndex(Niches.All,n=>n.Era==w.Era())));return true;
        }
        return false;
    }
}
