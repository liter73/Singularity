namespace Singularity.Next;

// Budget is dollars a client is ready to pay a month for a model that does everything needed.
// Haste says how much slow answers annoy, Home is the place where the model has to work.
// Buyers get used to good models, so the floor rises by Rise points a year.
// Floor is the score from which a model is useful at all, Span is how many points make it perfect.
public record Niche(string Name,string Buyers,int From,double[] Needs,double Floor,double Span,double Budget,double Crowd,double Peak,double Usage,double Rise,double Haste=.12,int Home=0);
public sealed partial class Offer {
    public int Niche {get;set;}
    public int Model {get;set;}
    public double Price {get;set;}
    public double Share {get;set;}
    public double Clients {get;set;}
    public double Income {get;set;}
    public int Mate {get;set;}=-1; // a small model on the device of the client
}
public static class Market {
    static double[] Need(double facts=0,double text=0,double talk=0,double code=0,double reason=0,double sight=0,double docs=0,double draw=0,double voice=0,double video=0,double act=0)=>[facts,text,talk,code,reason,sight,docs,draw,voice,video,act];
    public static readonly Niche[] Niches={
        new("Поиск и разбор","Компании, которым нужно находить нужное в текстах",0,Need(facts:1),230,190,26,14_000,900_000,.7,60),
        new("Подсказки при наборе","Почта, клавиатуры и редакторы",0,Need(text:.8,talk:.2),210,190,6,60_000,60_000_000,.3,60),
        new("Перевод","Магазины, издательства и путешественники",Dates.At(2019,9),Need(text:.5,facts:.5),240,190,11,40_000,20_000_000,.4,60),
        new("Реклама и статьи","Маркетинг и редакции",Dates.At(2020,8),Need(text:1),340,190,32,30_000,6_000_000,.8,58),
        new("Поддержка клиентов","Банки, связь и магазины",Dates.At(2021,3),Need(talk:.6,facts:.4),360,190,60,20_000,4_000_000,1.4,56),
        new("Помощник программиста","Разработчики",Dates.At(2021,7),Need(code:1),420,200,42,30_000,30_000_000,1.8,62),
        new("Чат-помощник","Все, у кого есть телефон",Dates.At(2022,12),Need(facts:.3,text:.2,talk:.3,reason:.2),500,190,14,4_000_000,1_500_000_000,.5,48),
        new("Учёба","Школьники, студенты и учителя",Dates.At(2023,3),Need(reason:.5,talk:.3,facts:.2),520,190,12,1_000_000,300_000_000,.6,50),
        new("Агенты в разработке","Команды, которые отдают задачи целиком",Dates.At(2024,10),Need(code:.45,act:.3,reason:.25),740,200,260,150_000,40_000_000,14,40),
        new("Наука и медицина","Лаборатории и клиники",Dates.At(2025,3),Need(reason:.7,facts:.3),760,200,500,60_000,6_000_000,18,36),
        new("Автопилот компании","Отделы, которые работают без людей",Dates.At(2027,1),Need(act:.5,reason:.3,facts:.2),840,220,1_400,80_000,30_000_000,45,30),
        new("Каталоги магазинов","Магазины и площадки объявлений",Dates.At(2021,6),Need(sight:.6,text:.4),350,190,30,30_000,3_000_000,.8,54),
        new("Реклама и дизайн","Дизайнеры, издательства и рекламные студии",Dates.At(2022,9),Need(draw:.8,text:.2),420,190,24,200_000,40_000_000,1.6,52),
        new("Субтитры и звонки","Колл-центры, радио и онлайн-курсы",Dates.At(2022,11),Need(voice:.7,text:.3),460,190,26,60_000,12_000_000,.7,50,.3),
        new("Банки и архивы","Банки, юристы и архивы",Dates.At(2023,6),Need(docs:.7,facts:.3),490,190,140,30_000,4_000_000,3,48),
        new("Медицинские снимки","Клиники и лаборатории",Dates.At(2023,10),Need(sight:.5,facts:.3,reason:.2),530,190,260,15_000,1_200_000,3,44),
        new("Голосовой помощник","Водители, пожилые люди и все, у кого заняты руки",Dates.At(2024,6),Need(voice:.6,talk:.4),650,190,13,1_500_000,400_000_000,.9,32,.9),
        new("Кино и ролики","Студии, блогеры и охрана",Dates.At(2025,1),Need(video:.8,draw:.2),540,200,140,100_000,20_000_000,9,42),
        new("Закрытые данные","Компании, которым нельзя отдавать данные наружу",Dates.At(2023,7),Need(docs:.4,facts:.3,text:.3),470,190,110,15_000,2_500_000,0,34,.4,1),
        new("Код без сети","Разработчики со своей видеокартой",Dates.At(2023,9),Need(code:.8,reason:.2),480,190,18,60_000,8_000_000,0,28,.6,2),
        new("Ноутбук с помощником","Производители ноутбуков",Dates.At(2024,2),Need(text:.5,talk:.3,facts:.2),430,180,3.2,2_000_000,250_000_000,0,10,.7,3),
        new("Телефон с помощником","Производители телефонов",Dates.At(2024,6),Need(talk:.5,voice:.3,text:.2),400,180,1.6,5_000_000,1_200_000_000,0,10,.8,4),
        new("Разбор видео","Охрана, спорт и учебные курсы",Dates.At(2024,4),Need(video:.7,sight:.3),450,190,120,60_000,9_000_000,2.5,44),
        new("Ответы вместо поиска","Все, кто ищет в интернете",Dates.At(2023,5),Need(facts:.4,act:.35,text:.25),500,190,9,2_000_000,900_000_000,.4,46),
        new("Переводчик в наушнике","Путешественники и международные команды",Dates.At(2025,5),Need(voice:.6,text:.4),640,190,11,800_000,250_000_000,.6,34,.9),
        // From here on everything is a guess of the game.
        new("Домашний помощник","Семьи, которым нужен один помощник для всех дел",Dates.At(2027,9),Need(talk:.35,act:.35,facts:.3),860,210,30,1_000_000,400_000_000,2,30),
        new("Очки с помощником","Производители умных очков",Dates.At(2027,4),Need(sight:.5,voice:.3,talk:.2),520,180,4,1_000_000,300_000_000,0,16,.8,4),
        new("Мозг для роботов","Склады и заводы: компьютер стоит рядом с роботом",Dates.At(2028,2),Need(act:.5,sight:.35,reason:.15),640,190,420,20_000,6_000_000,0,22,.6,2),
        new("Новые лекарства","Институты и фармкомпании",Dates.At(2028,9),Need(reason:.6,facts:.25,act:.15),1_000,200,9_000,3_000,400_000,160,30),
        new("Кино по сценарию","Киностудии и писатели",Dates.At(2029,1),Need(video:.55,voice:.25,text:.2),860,200,90,200_000,60_000_000,9,34),
        new("Управление городом","Города: транспорт, свет и вода",Dates.At(2029,8),Need(act:.4,reason:.35,sight:.25),1_020,200,60_000,1_500,60_000,900,26)};
    public static readonly string[] Where={"в облаке","на сервере компании","на рабочей станции","на ноутбуке","на телефоне"};
    // Slow answers scare people away, care brings a little trust.
    public static double Ease(Niche n,double speed,int care)=>(1-n.Haste*Math.Max(0,1-speed/45))*(1.1-.0042*(care-6)*(care-6));
    public static double Points(Niche n,double[] scores){double sum=0;for(int i=0;i<scores.Length;i++)sum+=n.Needs[i]*scores[i];return sum;}
    // Niches that wait for an ability or a device open earlier when somebody builds the right model.
    public static bool Waits(int niche)=>Niches[niche].Home>0||Niches[niche].Needs.Skip(Skills.Written).Any(v=>v>0);
}
public sealed partial class Studio {
    public List<Offer> Offers {get;set;}=new();
    public double Trust {get;set;}=.3;
    public double Busy {get;set;} // PF that clients asked for last month
}
public sealed partial class World {
    // The month when every niche opens in this campaign.
    public int[] Dawns {get;set;}=Market.Niches.Select(n=>n.From).ToArray();
    public const int Hurry=12;
    public int Dawn(int niche)=>Dawns[niche];
    // Clients of a niche: a slow start, fast growth and a calm end.
    public double Size(int niche,int month){
        var n=Market.Niches[niche];if(month<Dawns[niche])return 0;
        double years=(month-Dawns[niche])/12d;
        return n.Crowd*n.Peak/(n.Crowd+(n.Peak-n.Crowd)*Math.Exp(-1.15*years));
    }
    public double Floor(int niche,int month)=>Market.Niches[niche].Floor+Market.Niches[niche].Rise*Math.Max(0,month-Dawns[niche])/12;
    public double Fit(int niche,double[] scores,int month)=>Math.Clamp((Market.Points(Market.Niches[niche],scores)-Floor(niche,month))/Market.Niches[niche].Span,0,1.5);
    // Points that make buyers come before their time.
    public static double Wake(int niche)=>Market.Niches[niche].Floor+.2*Market.Niches[niche].Span;
    // A niche worth preparing for: it opens soon, or the studio knows enough to open it.
    public bool Near(Studio s,int niche)=>Dawns[niche]<=Month+6||Early(niche)&&s.Can(Knobs.Home,Market.Niches[niche].Home)&&Engineer.Abilities.All(a=>Market.Niches[niche].Needs[a.Skill]<=0||s.Can(a.Knob,a.Level));
    bool Early(int niche)=>Market.Waits(niche)&&Market.Niches[niche].From-Hurry<=Month+2;
    void Awaken(Studio s,Model m){
        for(int i=0;i<Market.Niches.Length;i++){
            var n=Market.Niches[i];if(Dawns[i]<=Month+2||!Early(i)||m.Home!=n.Home||Market.Points(n,m.Scores)<Wake(i)||n.Needs.Where((v,k)=>v>0&&m.Scores[k]<=0).Any())continue;
            Notes.Add(new(Month,"",$"Модель «{m.Name}» удивила мир. Ниша «{n.Name}» откроется раньше: {Dates.Name(Month+2)}."));Dawns[i]=Month+2;
        }
    }
    public double Worth(int niche,Model m,double trust,int later=0,List<string> kit=null){
        var n=Market.Niches[niche];if(m.Home!=n.Home)return 0;
        return n.Budget*Fit(niche,m.Scores,Month+later)*Market.Ease(n,m.Speed*Tools.Drag(kit?.Count??0),m.Design.Set[Knobs.Care])*(.8+.4*trust)*Borrowed(m)*(kit==null?1:KitWorth(niche,m,kit));
    }
    public string OfferBlock(Studio s,int niche,int model,double price)=>!Trading(s)?"Партия завершена":
        niche<0||niche>=Market.Niches.Length||Dawns[niche]>Month?"Ниша ещё не открылась":
        model<0||model>=s.Models.Count?"Выберите модель":s.Models[model].Home!=Market.Niches[niche].Home?"Этой нише нужна модель, которая работает "+Market.Where[Market.Niches[niche].Home]:!(price>0)?"Назначьте цену":
        Fit(niche,s.Models[model].Scores,Month)<=0?"Модель слишком слаба для этой ниши":"";
    public bool Offer(Studio s,int niche,int model,double price){
        if(OfferBlock(s,niche,model,price)!="")return false;
        var o=s.Offers.Find(x=>x.Niche==niche);
        if(o==null)s.Offers.Add(o=new(){Niche=niche});
        o.Model=model;o.Price=price;Check(s,o);return true;
    }
    // The same with tools and a helper chosen by the player.
    public bool Offer(Studio s,int niche,int model,double price,List<string> kit,bool hand,int mate){
        if(!Offer(s,niche,model,price))return false;
        var o=s.Offers.Find(x=>x.Niche==niche);o.Hand=hand;if(hand)o.Kit=kit.ToList();Check(s,o);o.Mate=-1;if(mate>=0)Pair(s,niche,mate);return true;
    }
    public bool Leave(Studio s,int niche)=>s.Offers.RemoveAll(o=>o.Niche==niche)>0;
    // How buyers would split between offers, with the choice to buy nothing.
    static double[] Split(double[] gains,double budget,double aside){
        double heat=.16*budget;var e=gains.Select(g=>double.IsNegativeInfinity(g)?0:Math.Exp(g/heat)).ToArray();
        double all=e.Sum()+aside;
        return e.Select(x=>x/all).ToArray();
    }
    // What an offer would bring: clients after a month and after the habit has settled. Rival prices are public.
    public (double Soon,double Later) Outlook(Studio s,int niche,Model m,double price,List<string> kit=null){
        var n=Market.Niches[niche];var mine=s.Offers.Find(o=>o.Niche==niche);kit??=mine!=null&&(mine.Hand||s.Models[mine.Model]==m)?mine.Kit:BestKit(niche,m);
        double Part(int later){
            double Gain(Studio x,Model y,double p,List<string> k){double worth=Worth(niche,y,x.Trust,later,k);return worth<=0?double.NegativeInfinity:worth-p;}
            var rivals=Studios.Where(x=>x!=s&&!x.Closed).SelectMany(x=>x.Offers.Where(o=>o.Niche==niche).Select(o=>Gain(x,x.Models[o.Model],o.Price,o.Kit)));
            return Split(rivals.Prepend(Gain(s,m,price,kit)).ToArray(),n.Budget,Aside(niche))[0];
        }
        double held=mine?.Share??0,soon=0;
        for(int k=1;k<=12;k++){held+=Habit*(Part(k)-held);if(k==1)soon=held;}
        return (Math.Floor(Size(niche,Month+1)*soon),Math.Floor(Size(niche,Month+12)*held));
    }
    // This part of the buyers reconsiders every month.
    const double Habit=.3;
    public double LoadOf(Studio s,Offer o)=>o.Clients/1000*s.Models[o.Model].Load*Market.Niches[o.Niche].Usage*(1-Spared(s,o))*KitLoad(o.Kit);
    // Below one, some clients wait for answers and part of them leaves.
    public static double Service(double have,double need)=>need<=0?1:Math.Min(1,have/need);
    void RunMarket(){
        var live=Studios.Where(s=>!s.Closed).ToArray();foreach(var s in live)foreach(var o in s.Offers)Check(s,o);
        for(int i=0;i<Market.Niches.Length;i++){
            double crowd=Size(i,Month);if(crowd<=0)continue;
            var offers=live.SelectMany(s=>s.Offers.Where(o=>o.Niche==i).Select(o=>(Studio:s,Offer:o))).ToArray();
            var target=Split(offers.Select(x=>{
                double worth=Worth(i,x.Studio.Models[x.Offer.Model],x.Studio.Trust,0,x.Offer.Kit);
                return worth<=0?double.NegativeInfinity:worth-x.Offer.Price;}).ToArray(),Market.Niches[i].Budget,Aside(i));
            FreePart[i]=FreeAt(i).Gain>0?(1-target.Sum())*(1-Math.Exp(.22/.16)/Aside(i)):0;
            for(int k=0;k<offers.Length;k++){
                var o=offers[k].Offer;o.Share+=Habit*(target[k]-o.Share);o.Clients=Math.Floor(crowd*o.Share);
            }
        }
        foreach(var s in live){
            s.Busy=s.Offers.Sum(o=>LoadOf(s,o));
            double service=Service(s.PF()*s.Serve,s.Busy);long income=0;
            foreach(var o in s.Offers){
                if(service<1){o.Clients=Math.Floor(o.Clients*service);o.Share*=.5+.5*service;}
                o.Income=o.Clients*o.Price;income+=(long)o.Income;
            }
            foreach(var o in s.Offers)income-=(long)FeeOf(s,o);
            income+=(long)Royalty(s);
            Pay(s,income,Costs.Clients);
            s.Trust=Math.Clamp(s.Trust+(s.Offers.Count==0?0:service<.9?-.04:.01),0,1);
        }
    }
}
