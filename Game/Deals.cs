using Godot;
using Singularity;
using System;
using System.Linq;
using System.Collections.Generic;

// The hall of a match: people, agreements, what can be done against others, the talk and the rules.
public partial class Main {
    int mateAt=-1; // the player that the hall is about
    Studio Mate(){if(mateAt<0||mateAt>=g.Match.Players||mateAt==g.Seat)mateAt=Enumerable.Range(0,g.Match.Players).First(i=>i!=g.Seat);return g.Studios[mateAt];}
    string NickAt(int seat)=>seat>=0&&seat<(party?.Room?.Chairs.Length??0)?party.Room.Chairs[seat].Nick:seat>=0&&seat<(g?.Match?.Nicks.Length??0)?g.Match.Nicks[seat]:"Игрок";
    // Who is meant when a studio of a player is named.
    string Whose(int seat)=>seat==g.Seat?"вы":NickAt(seat);
    int[] Others()=>Enumerable.Range(0,g.Match.Players).Where(i=>i!=g.Seat).ToArray();
    bool Bare(Studio s)=>g.Match==null||g.Match.Charter.Open||s==Us||!s.Human||g.Mates(s,Us); // whose books may be read

    int peopleAt=-1;
    void StudioPlayers(){
        if(peopleAt<0||peopleAt>=g.Match.Players)peopleAt=Mate()==null?0:mateAt;List("Игроки");
        for(int i=0;i<g.Match.Players;i++){
            int k=i,x=ListX+14,w=ListW-28;var s=g.Studios[i];var c=party.Room.Chairs[i];var box=new Rect2(x,listY,w,66);bool on=i==peopleAt,hover=box.HasPoint(pointer);Box(x,listY,w,66,on?pick:hover?over:panel,on||hover?copper:edge,10);Box(x,listY+10,4,46,FirmTint(i),FirmTint(i),2);
            string right=s.Closed?"закрыта":g.Place(s)+"-е";Put(bold,Cut(bold,c.Nick+(i==g.Seat?", вы":""),w-40-Len(bold,right,15),16),x+16,listY+27,16,ink);Put(bold,right,x+w-14-Len(bold,right,15),listY+27,15,i==g.Seat?copper:dim);
            string state=!c.Here?"не в сети":s.Closed?"":i<party.Ready.Length&&party.Ready[i]?"готов":"";Put(sans,Cut(sans,s.Name,w-40-Len(sans,state,14),15),x+16,listY+50,15,dim);Put(sans,state,x+w-14-Len(sans,state,14),listY+50,14,!c.Here?gold:cyan);
            Link(box,"Игрок: "+c.Nick,()=>{peopleAt=k;if(k!=g.Seat)mateAt=k;confirm="";});listY+=74;
        }
        var ch=g.Match.Charter;
        if(ch.Goal==Goal.Together){var all=g.Results();Facts("Вместе против соперников",("В среднем у вас",Usd(all.First(r=>r.People).Sum)),("Сильнейший соперник",Usd(all.Where(r=>!r.People).Select(r=>r.Sum).DefaultIfEmpty(0).Max())),("Последний год",Dates.Year(ch.Last-1).ToString()));}
        else Facts("Партия",("Победа",ch.Goal==Goal.Teams?"команды":"каждый сам"),("Последний год",Dates.Year(ch.Last-1).ToString()),("Нападать",!(ch.Poach||ch.Distil||ch.Push||ch.Accuse)?"нельзя":g.Month<ch.Peace?"с "+From(ch.Peace):"можно"));
        if(peopleAt==g.Seat)OwnCard();else MateCard(g.Studios[peopleAt],peopleAt);
    }
    void MateCard(Studio x,int seat){
        var c=party.Room.Chairs[seat];bool mates=g.Mates(Us,x),bare=Bare(x);
        int y=Mid(x.Name,$"{c.Nick}. "+(x.Closed?"Студия закрылась.":$"{g.Place(x)}-е место за последний год."+(mates?" Вы в одной команде.":"")+(x.Away?" Игрок вышел, студией управляет автоматика.":"")))+8;
        // Two studios side by side. The better figure is bold.
        int a=midW-240,b=midW-20;Heads(y,("",0,false),("Вы",a,true),(Cut(sans,c.Nick,200,14),b,true));
        void Line(string name,double mine,double theirs,Func<double,string> show,bool seen=true){y+=31;bool more=mine>theirs,less=mine<theirs;Cell(name,0,y,false,dim);Cell(show(mine),a,y,true,ink,more&&seen);Cell(seen?show(theirs):"книги закрыты",b,y,true,seen?ink:faint,less&&seen);R(midX,y+9,midW,1,rule);}
        Line("Доля основателей за год",g.Standing(Us),g.Standing(x),Usd);Line("Клиентов",Us.Offers.Sum(o=>o.Clients),x.Offers.Sum(o=>o.Clients),Dates.Short);Line("Моделей в продаже",Us.Models.Count(m=>m.Live),x.Models.Count(m=>m.Live),v=>Num((int)v));Line("Доверие",Us.Trust,x.Trust,Pct);
        Line("Мощность",Us.PF(),x.PF(),Petas);Line("Выручка за месяц",Us.Sales(1),x.Sales(1),Usd);Line("Деньги",Us.Cash,x.Cash,Usd,bare);Line("Сотрудники",Us.Crew.Engineers+Us.Crew.Researchers,x.Crew.Engineers+x.Crew.Researchers,v=>Num((int)Math.Round(v)),bare);
        y+=48;Put(bold,"Между вами",midX,y,17,ink);y+=10;var news=Between(seat);if(news.Count==0){Put(sans,"Пока ничего: ни договоров, ни ссор.",midX,y+22,15,dim);}
        foreach(var (text,good) in news.Take((Top+High-20-y)/27)){y+=27;Dot(midX+5,y-5,4,good==null?mark:good.Value?cyan:gold);Put(sans,Cut(sans,text,midW-20,15),midX+18,y,15,ink);}
        Live("Что можно сделать");bool alive=!g.Over&&!x.Closed&&!Us.Closed;
        LiveButton(("Предложить сделку",()=>{mateAt=seat;NewDeal();},alive&&g.Match.Charter.Deals));
        var none=new Terms();string calm_=g.Truce(Us,x)!=null?"Перемирие уже действует":g.OfferBlock(Us,x,none,none,12,true);LiveButton(("Перемирие на год",()=>{note=Go(()=>g.Offer(Us,x,none,none,12,true))?$"{c.Nick} получит предложение о перемирии.":"Сейчас это невозможно.";},alive&&!mates&&calm_==""));
        LiveButton(("Написать",()=>{talkTo=c.Id;OpenHall(PartyHall,3);Fill("Сообщение");},true));LiveButton(("Все числа студии",()=>ShowStudio(seat),true));
        if(!mates){double left=g.AidLeft(Us);Rows("Подарить за год можно",("От вас",double.IsInfinity(left)?"без предела":Usd(left),null),("Вам",double.IsInfinity(g.AidLeft(x))?"без предела":Usd(g.AidLeft(x)),null));}
        if(calm_!=""&&alive&&!mates&&g.Match.Charter.Deals)Say(calm_+".");
        if(party is Host h&&!c.Here&&!g.Over){Say(c.Free?"Место отдано: его займёт первый, кто войдёт по коду.":"Игрок вышел. Он вернётся по тому же коду, или место можно отдать другому.");LiveButton((c.Free?"Оставить место за ним":"Отдать место другому",()=>h.Free(seat),true));}
        Foot(Status(),!Poor(),("Предложить сделку",()=>{mateAt=seat;NewDeal();},alive&&g.Match.Charter.Deals));
    }
    // Agreements, licences, shares and attacks between two studios, the freshest attacks first.
    List<(string Text,bool? Good)> Between(int seat){
        var all=new List<(string,bool?)>();var m=g.Match;int me=g.Seat;string nick=NickAt(seat);
        foreach(var p in m.Pacts.Where(p=>p.Between(me,seat)&&p.Signed))all.Add((Capital(Summary(p))+$", до {From(p.Until)}",true));
        foreach(var x in m.Grants.Where(x=>x.From==me&&x.To==seat||x.From==seat&&x.To==me))all.Add((x.From==me?$"{nick} продаёт вашу «{x.Model}», вам {Pct(x.Fee)} дохода":$"Вы продаёте «{x.Model}», {nick} получает {Pct(x.Fee)} дохода",true));
        if(Us.Holdings.GetValueOrDefault(seat) is >0 and var own)all.Add(($"Вам принадлежит {Pct(own)} студии «{g.Studios[seat].Name}»",true));if(g.Studios[seat].Holdings.GetValueOrDefault(me) is >0 and var part)all.Add(($"{nick} владеет {Pct(part)} вашей студии",null));
        foreach(var d in m.Deeds.Where(d=>d.From==me&&d.To==seat||d.Known&&d.From==seat&&d.To==me).OrderByDescending(d=>d.Month)){
            bool mine=d.From==me;string when=In(d.Month);
            all.Add((d.Kind switch{Strike.Poach=>mine?$"Вы переманили людей: {d.Count}, {when}":$"{nick} переманивает ваших людей: {d.Count}, {when}",Strike.Distil=>mine?$"Ваша модель училась на «{d.Model}», {when}":$"{nick} тайно учит модель на вашей «{d.Model}», {when}",_=>mine?$"Вы подписали жалобу, {when}":$"{nick} подписывает жалобу на вас, {when}"},mine?null:false));
        }
        return all;
    }
    // What this player gives and gets, in one line.
    string Summary(Pact p)=>g.Say(p.Give,p.Take,p.Months,p.Peace,p.From==g.Seat,false);
    void OwnCard(){
        int y=Mid(Us.Name,Us.Closed?"Студия закрылась. Можно досмотреть партию вместе со всеми.":$"Ваша студия, {g.Place(Us)}-е место за последний год."+(Us.Curbed>g.Month?$" Антимонопольная проверка до {From(Us.Curbed)}.":""))+6;
        Put(bold,"Защита",midX,y+14,17,ink);y+=26;
        void Guard_(string name,string say,bool now,Action<bool> set){Panel(midX,y,midW,88);Put(bold,name,midX+18,y+32,16,ink);Para(say,midX+18,y+56,midW-190,14,dim);Answers(name,midX+midW-158,y+22,140,38,YesNo,now?1:0,i=>set(i==1),!g.Over&&!Us.Closed);y+=98;}
        Guard_("Удержание людей","Зарплаты выше на 12 %. Переманить смогут втрое меньше.",Us.Loyal,v=>{bool guard=Us.Guard;Go(()=>g.Shield(Us,v,guard));});
        Guard_("Защита ответов","Ответы займут на 5 % больше мощности. Чужих учеников заметят в 80 % случаев, а не в 35 %.",Us.Guard,v=>{bool loyal=Us.Loyal;Go(()=>g.Shield(Us,loyal,v));});
        y+=26;Put(bold,"Ваши договоры",midX,y,17,ink);y+=10;var all=g.PactsOf(Us).Where(p=>p.Signed).ToArray();if(all.Length==0)Put(sans,"Действующих договоров нет.",midX,y+22,15,dim);
        foreach(var p in all.Take(6)){y+=27;int other=p.From==g.Seat?p.To:p.From;Dot(midX+5,y-5,4,FirmTint(other));Put(sans,Cut(sans,$"{NickAt(other)}: {Summary(p)}, до {From(p.Until)}",midW-20,15),midX+18,y,15,ink);}
        Live("Гонка игроков");var order=g.Results();Rows("Доля основателей за год",order.Where(r=>r.People||g.Match.Charter.Goal==Goal.Together).Take(8).Select((r,i)=>($"{i+1}. {(r.Studios.Length==1&&r.People?NickAt(g.Id(r.Studios[0])):r.Name)}",Usd(r.Sum),r.Studios.Contains(Us)?glow:(Color?)null)).ToArray());
        Rows("Подарить за год можно",("Любому игроку",double.IsInfinity(g.AidLeft(Us))?"без предела":Usd(g.AidLeft(Us)),null));
        if(party is Host){Say("Код для тех, кто потерял связь или ещё не вошёл:");Button(note=="Код скопирован."?"Код скопирован":"Скопировать код",LiveX+18,liveY+4,LiveW-36,38,()=>{DisplayServer.ClipboardSet(Code());note="Код скопирован.";});liveY+=52;}
        Foot(Status(),!Poor());
    }

    // Agreements. The list holds what waits for an answer and what is in force, the first line begins a new one.
    int pactAt; // the number of the agreement on the screen, nothing for a new one
    sealed class Half{public long Cash,Monthly;public double PF,Fee=.2,Share;public string Study,Model;public Terms Terms=>new(Cash,Monthly,PF,Study==null?null:[Study],Model,Model==null?0:Fee,Share);}
    Half giving=new(),taking=new();int termMonths=12;bool peaceDraft;
    int answerTo; // the offer that the new one answers, it goes away with it
    void NewDeal(){pactAt=answerTo=0;OpenHall(PartyHall,1);}
    void StudioDeals(){
        var m=g.Match;if(pactAt>0&&m.Pacts.All(p=>p.Id!=pactAt))pactAt=0;List("Сделки");
        Item("Новая сделка","","Что дать и что получить",pactAt==0,()=>pactAt=0,null,m.Charter.Deals);
        var all=g.PactsOf(Us).OrderBy(p=>p.Signed?2:p.To==g.Seat?0:1).ThenByDescending(p=>p.Made).ToArray();int per=6,first=Turn(all.Length,per,ListX+16,Top+High-50);
        foreach(var p in all.Skip(first).Take(per)){int other=p.From==g.Seat?p.To:p.From;bool asks=!p.Signed&&p.To==g.Seat;Item(NickAt(other),p.Signed?"до "+Dates.Name(p.Until)[..3]+" "+Dates.Year(p.Until):asks?"ответить":"ждёт",Summary(p),p.Id==pactAt,()=>pactAt=p.Id,asks?gold:p.Signed?cyan:dim,true,$"Сделка: {NickAt(other)} {p.Id}");}
        if(pactAt==0)DealDesk();else DealCard(m.Pacts.First(p=>p.Id==pactAt));
    }
    void DealCard(Pact p){
        bool mine=p.From==g.Seat;int other=mine?p.To:p.From;var x=g.Studios[other];var (ours,theirs)=mine?(p.Give,p.Take):(p.Take,p.Give);
        int y=Mid(p.Signed?$"Договор: {NickAt(other)}":mine?$"Ваше предложение: {NickAt(other)}":$"{NickAt(other)} предлагает сделку",p.Signed?$"Подписан в {In(p.Made)}, действует до {From(p.Until)}.":$"Сделано в {In(p.Made)}. Если не ответить, исчезнет через {Count(Math.Max(1,World.Waiting-(g.Month-p.Made)),"месяц","месяца","месяцев")}.")+14;
        int w=(midW-20)/2,tall=Math.Max(116,70+34*Math.Max(TermLines(ours,p.Months).Count,TermLines(theirs,p.Months).Count));
        void Side(int sx,string head,Terms h){Panel(sx,y,w,tall);Put(bold,head,sx+18,y+34,18,ink);int ty=y+68;var parts=TermLines(h,p.Months);if(parts.Count==0)Put(sans,"Ничего",sx+18,ty,16,dim);foreach(string s in parts)ty=Para(s,sx+18,ty,w-36,16,ink)+10;}
        Side(midX,"Вы даёте",ours);Side(midX+w+20,"Вы получаете",theirs);y+=tall+36;
        if(p.Peace)Put(bold,p.Signed?$"Перемирие до {From(p.Until)}: нападать друг на друга нельзя.":$"Перемирие на {Count(p.Months,"месяц","месяца","месяцев")}: нападать друг на друга нельзя.",midX,y,16,cyan);y+=34;
        if(p.Tired.Count>0)Para(p.Tired.Contains(g.Seat)?"Вы предложили закончить раньше срока. Договор закончится, если согласится и второй игрок.":$"{NickAt(other)} предлагает закончить раньше срока.",midX,y,midW,16,gold);
        Live("Во что это оценить");Worth(p.Signed?null:x,ours,theirs,p.Months);
        if(p.Signed){bool asked=p.Tired.Contains(g.Seat);Foot(p.Tired.Count>0&&!asked?"Второй игрок хочет закончить договор раньше.":"Договор исполняется сам.",true,(asked?"Передумать":"Закончить раньше",()=>{int id=p.Id;note=Go(()=>g.Undo(Us,id))?"Готово.":"Сейчас это невозможно.";},!g.Over));return;}
        if(mine){Foot("Ждём ответа.",true,("Забрать предложение",()=>{int id=p.Id;note=Go(()=>g.Decline(Us,id))?"Предложение снято.":"Его уже нет.";},!g.Over));return;}
        string no=g.AgreeBlock(Us,p.Id);Foot(no==""?"Ответ за вами.":no+".",no=="",("Принять",()=>{int id=p.Id;note=Go(()=>g.Agree(Us,id))?"Сделка подписана.":"Сейчас это невозможно.";},no==""&&!g.Over),("Отказаться",()=>{int id=p.Id;note=Go(()=>g.Decline(Us,id))?"Вы отказались.":"Его уже нет.";},!g.Over),("Ответить своим",()=>{giving=HalfOf(ours);taking=HalfOf(theirs);termMonths=Math.Max(1,p.Months);peaceDraft=p.Peace;mateAt=other;pactAt=0;answerTo=p.Id;},!g.Over));
    }
    static Half HalfOf(Terms h)=>new(){Cash=h.Cash,Monthly=h.Monthly,PF=h.PF,Study=h.Studies?.FirstOrDefault(),Model=h.Model,Fee=h.Model==null?.2:h.Fee,Share=h.Share};
    static List<string> TermLines(Terms h,int months){
        var all=new List<string>();if(h.Cash>0)all.Add(Usd(h.Cash)+" сразу");if(h.Monthly>0)all.Add(Usd(h.Monthly)+$" в месяц, всего {Usd((double)h.Monthly*months)}");if(h.PF>0)all.Add($"{Petas(h.PF)} мощности на {Count(months,"месяц","месяца","месяцев")}");
        foreach(string code in h.Studies??[])all.Add($"Открытие «{Science.Get(code).Name}»");if(h.Model!=null)all.Add($"Право продавать «{h.Model}»"+(h.Fee>0?$" за {Pct(h.Fee)} дохода от неё":""));if(h.Share>0)all.Add($"{Pct(h.Share)} студии навсегда");return all;
    }
    // Both halves in dollars, as the rules see them.
    void Worth(Studio to,Terms ours,Terms theirs,int months){
        if(to==null){Say("Договор уже действует. Платежи и сроки игра соблюдает сама.");return;}
        var (a,b,there,back)=Memo("deal",$"{g.Seed}|{g.Month}|{mateAt}|{System.Text.Json.JsonSerializer.Serialize(ours)}|{System.Text.Json.JsonSerializer.Serialize(theirs)}|{months}|{Us.Cash/100000}",()=>{var h=g.Help(Us,to,ours,theirs,months);return (g.Price(Us,to,ours,months),g.Price(to,Us,theirs,months),h.There,h.Back);});
        Rows("",("Вы отдаёте",Usd(a),null),("Вы получаете",Usd(b),b>=a*.95?mint:peach));
        if(g.Mates(Us,to)){Say("Вы в одной команде: помогать друг другу можно без предела.");return;}
        if(there>0){Rows("Это помощь от вас",("Подарок",Usd(there),there>g.AidLeft(Us)?peach:null),("Можно ещё за год",double.IsInfinity(g.AidLeft(Us))?"без предела":Usd(g.AidLeft(Us)),null));Say("Обмен далёк от равного, поэтому разница считается подарком.");}
        else if(back>0){Rows("Это помощь вам",("Подарок",Usd(back),back>g.AidLeft(to)?peach:null),("Ему можно ещё за год",double.IsInfinity(g.AidLeft(to))?"без предела":Usd(g.AidLeft(to)),null));Say("Обмен далёк от равного, поэтому разница считается подарком.");}
        else if(a>0||b>0)Say("Обмен близок к равному, пределы помощи он не тратит.");
    }
    // Round figures on a stretched scale: small sums get as much room as large ones.
    static double Round_(double v){if(v<=0)return 0;double unit=Math.Pow(10,Math.Floor(Math.Log10(v)))/2;return Math.Round(v/unit)*unit;}
    static double Rise(int at,double high)=>at<=0?0:at>=40?high:Math.Min(high,Round_(high*Math.Pow(at/40.0,2.6)));
    static int Fall(double v,double high)=>v<=0||high<=0?0:v>=high?40:(int)Math.Clamp(Math.Round(40*Math.Pow(v/high,1/2.6)),1,40);
    // How much money the sliders reckon with. Whose books are closed is not betrayed by the length of a slider.
    double Depth(Studio s)=>Bare(s)?s.Purse:2*Math.Max(1_000_000,Us.Purse);
    // Deals that people think of first. Each one fills both halves with a fair price, then everything can be changed.
    void FirstDeals(Studio to){
        double rent=g.RentPrice()*.8;long lent=(long)Round_(Us.Purse*.1),asked=(long)Round_(Depth(to)*.1);double mine=Math.Floor(g.Lendable(Us)/2),theirs=Math.Floor(g.Lendable(to)/2);
        string Best(Studio a,Studio b)=>Science.Studies.Where(s=>a.Has(s.Code)&&g.StudyBlock(b,s)=="").OrderByDescending(s=>s.Cost).FirstOrDefault()?.Code;
        string give=Best(Us,to),take=Best(to,Us);var model=Us.Models.Where(m=>m.Own&&m.Live&&m.Open<Licence.Terms).MaxBy(m=>m.Scores.Average());
        double part=Math.Round(Us.Purse*.15/Math.Max(1,g.Valuation(to)),2);long help=(long)Round_(Math.Min(g.AidLeft(Us)*.9,Us.Purse*.1));
        void Start(Half ours,Half back){giving=ours;taking=back;termMonths=12;}
        void One(string name,string say,bool can,Action fill){Tip(LiveX+18,liveY,LiveW-36,32,say);Button(name,LiveX+18,liveY,LiveW-36,32,fill,false,can);liveY+=38;}
        Say("Соберите сделку сами или начните с готовой. Потом в ней можно поменять что угодно.");liveY+=8;
        One("Дать в долг","Деньги сразу, а обратно частями за год и на 12 % больше.",lent>0,()=>Start(new(){Cash=lent},new(){Monthly=(long)(lent*1.12/12)}));
        One("Взять в долг","То же самое, но занимаете вы.",asked>0,()=>Start(new(){Monthly=(long)(asked*1.12/12)},new(){Cash=asked}));
        One("Сдать мощность","Половина ваших свободных серверов год работает на другого и приносит вам плату.",mine>0,()=>Start(new(){PF=mine},new(){Monthly=(long)Round_(mine*rent)}));
        One("Арендовать мощность","Дешевле облака, если у другого игрока серверы простаивают.",theirs>0,()=>Start(new(){Monthly=(long)Round_(theirs*rent)},new(){PF=theirs}));
        One("Обменяться открытиями","Каждый узнаёт то, чего у него нет, и доучивает остальное сам.",give!=null&&take!=null,()=>Start(new(){Study=give},new(){Study=take}));
        One("Продать лицензию","Другой продаёт вашу лучшую модель и отдаёт вам часть дохода.",model!=null,()=>Start(new(){Model=model.Name,Fee=.4},new()));
        One("Вложить в студию","Деньги за долю: чужой успех войдёт и в ваш итог.",part is >=.01 and <=World.MostShare&&to.Owned-part>=World.Core,()=>Start(new(){Cash=(long)Round_(part*g.Valuation(to))},new(){Share=part}));
        One("Помочь деньгами","Подарок в пределах, которые заданы правилами партии.",help>0,()=>Start(new(){Cash=help},new()));
    }
    void DealDesk(){
        var to=Mate();int y=Mid("Новая сделка","")+4;var others=Others();Put(sans,"Кому",midX,y+10,15,dim);Answers("Кому",midX+60,y-14,midW-60,38,others.Select(NickAt).ToArray(),Array.IndexOf(others,mateAt),i=>mateAt=others[i]);y+=42;
        int w=(midW-20)/2;void Side(int sx,string head,Half h,Studio a,Studio b,string who){
            Panel(sx,y,w,402);Put(bold,head,sx+16,y+30,17,ink);int ty=y+40,wide=w-32,left=sx+16;
            void Bar(string name,string value,double now,double high,Action<double> set){Put(sans,name,left,ty+20,14,dim);Put(bold,value,left+wide-Len(bold,value,15),ty+20,15,now>0?ink:faint);if(high>0)Slider(left+8,ty+38,wide-16,0,40,1,Fall(now,high),v=>set(Rise(v,high)));else R(left,ty+37,wide,2,track);ty+=58;}
            Bar("Деньги сразу",h.Cash>0?Usd(h.Cash):"нет",h.Cash,Depth(a),v=>h.Cash=(long)v);
            Bar("Деньги каждый месяц",h.Monthly>0?Usd(h.Monthly):"нет",h.Monthly,Math.Max(20_000,Math.Max(a.Sales(3),Depth(a)/12)),v=>h.Monthly=(long)v);
            Bar("Мощность на срок",h.PF>0?Petas(h.PF):"нет",h.PF,g.Lendable(a),v=>h.PF=v);
            Bar("Доля в студии",h.Share>0?Pct(h.Share):"нет",h.Share,Math.Clamp(a.Owned-World.Core,0,World.MostShare),v=>h.Share=Math.Round(v,2));
            // A discovery and a model are chosen by turning over what there is.
            void Turner(string name,string[] codes,string now,Func<string,string> show,Action<string> set){
                Put(sans,name,left,ty+20,14,dim);int at=now==null?-1:Array.IndexOf(codes,now);string text=at<0?codes.Length==0?"нечего":"нет":show(now);Put(bold,Cut(bold,text,wide-78,15),left,ty+42,15,at<0?faint:ink);
                Button("‹",left+wide-70,ty+20,33,30,()=>{int k=at-1;set(k<-1?codes[^1]:k<0?null:codes[k]);},false,codes.Length>0);Button("›",left+wide-33,ty+20,33,30,()=>{int k=at+1;set(k>=codes.Length?null:codes[k]);},false,codes.Length>0);ty+=60;}
            Turner("Открытие",Science.Studies.Where(s=>a.Has(s.Code)&&g.StudyBlock(b,s)=="").Select(s=>s.Code).ToArray(),h.Study,c=>Science.Get(c).Name,c=>h.Study=c);
            Turner(h.Model==null?"Право продавать модель":$"Право продавать, за {Pct(h.Fee)} дохода",a.Models.Where(q=>q.Own&&q.Live&&q.Open<Licence.Terms).Select(q=>q.Name).ToArray(),h.Model,c=>c,c=>h.Model=c);
            if(h.Model!=null)Slider(left+8,ty+4,wide-16,0,50,5,(int)Math.Round(h.Fee*100),v=>h.Fee=v/100.0);
        }
        Side(midX,"Вы даёте",giving,Us,to,"");Side(midX+w+20,"Вы получаете",taking,to,Us,"");y+=428;
        Put(sans,"Срок",midX,y+8,15,dim);Slider(midX+70,y+3,midW-450,1,World.LongestPact,1,termMonths,v=>termMonths=v);string term=Count(termMonths,"месяц","месяца","месяцев");Put(bold,term,midX+midW-366,y+8,15,ink);
        Put(sans,"Перемирие",midX+midW-142-Len(sans,"Перемирие",15),y+8,15,dim);Answers("Перемирие",midX+midW-130,y-16,130,36,YesNo,peaceDraft?1:0,i=>peaceDraft=i==1);
        var (give,take)=(giving.Terms,taking.Terms);string no=g.OfferBlock(Us,to,give,take,termMonths,peaceDraft);bool blank=give.Empty&&take.Empty;Live(blank?"С чего начать":"Во что это оценить");if(blank)FirstDeals(to);else Worth(to,give,take,termMonths);if(answerTo>0&&g.Match.Pacts.Any(p=>p.Id==answerTo))Say("Это ваш ответ: прежнее предложение исчезнет, когда вы отправите своё.");
        if(!blank||peaceDraft)LiveLink("Начать заново  ›",()=>{giving=new();taking=new();peaceDraft=false;termMonths=12;});
        Foot(no==""?$"{NickAt(mateAt)} увидит предложение сразу и сможет ответить в течение трёх месяцев.":no+".",no=="",("Предложить",()=>{int months=termMonths;bool peace=peaceDraft;if(Go(()=>g.Offer(Us,to,give,take,months,peace))){int old=answerTo;answerTo=0;if(old>0)Go(()=>g.Decline(Us,old));note="Предложение отправлено.";giving=new();taking=new();peaceDraft=false;}else note="Сейчас это невозможно.";},no==""));
    }

    // What can be done against others: how it works, what it costs, how likely it is to be noticed and what the answer is.
    int strikeAt,pushAt=-1;bool minds_=true;string preyModel;
    static readonly (string Name,string Sub)[] Strikes_=[("Переманить людей","Пятая часть их команды"),("Чужие ответы","Догнать чужую модель"),("Наступление","Отобрать покупателей ниши"),("Жалоба","Придержать лидера вместе")];
    void StudioStrikes(){
        List("Действия");for(int i=0;i<Strikes_.Length;i++){int k=i;Item(Strikes_[i].Name,"",Strikes_[i].Sub,strikeAt==i,()=>{strikeAt=k;confirm="";});}
        var ch=g.Match.Charter;Facts("Сейчас",("Мирный срок",g.Month<ch.Peace?"до "+From(ch.Peace):"прошёл"),("Ваши наступления",g.Advances(Us).Count()+" из 2"),("Ваша защита",Us.Loyal&&Us.Guard?"полная":Us.Loyal||Us.Guard?"половина":"нет"));
        switch(strikeAt){case 0:PoachDesk();break;case 1:DistilDesk();break;case 2:PushDesk();break;default:AccuseDesk();break;}
    }
    // Against whom. Returns the line below.
    int Prey(int y,string name,Studio[] all,Studio now,Action<Studio> set){
        Put(sans,name,midX,y+10,15,dim);if(all.Length>0)Answers(name,midX+100,y-14,midW-100,38,all.Select(s=>s.Human?NickAt(g.Id(s)):s.Name).ToArray(),Array.IndexOf(all,now),i=>{set(all[i]);confirm="";});return y+50;
    }
    void Steps(int y,params (string Head,string Text)[] parts){foreach(var (head,text) in parts){Put(bold,head,midX,y,16,ink);y=Para(text,midX+150,y,midW-150,16,dim)+12;}}
    void PoachDesk(){
        var x=Mate();int y=Prey(Mid("Переманить людей","Часть чужой команды переходит к вам: новые люди работают с первого дня.")+14,"У кого",Others().Select(i=>g.Studios[i]).ToArray(),x,s=>mateAt=g.Id(s));
        Put(sans,"Кого",midX,y+10,15,dim);Answers("Кого",midX+100,y-14,midW-100,38,["Исследователей","Инженеров"],minds_?0:1,i=>{minds_=i==0;confirm="";});y+=66;
        bool who=minds_;Steps(y,who?("Что придёт","Пятая часть исследователей. Они расскажут половину открытия, о котором мир ещё не знает, и треть того, что та студия лучше вас знает о настройках."):("Что придёт",$"Пятая часть инженеров. Модель, которую они бросят, выйдет примерно на {World.About(World.Lag)} позже, но каждую модель так задерживают только раз. Ваша выйдет раньше, самое большее на {World.About(World.Lead)}."),
            ("Цена",$"Восемь зарплат каждому и премия: {Pct(World.Reward)} месячной выручки той студии."),("Ответ","Удержание: люди получают на 12 % больше, и всё это действует втрое слабее. Заплатить придётся столько же."),("Как часто","Одну студию можно трогать раз в полгода, вы можете переманивать раз в три месяца. Новые люди останутся не меньше чем на год."));
        var (count,cost,late,early)=g.PoachPlan(Us,x,who);string Sooner(double m)=>m<=0?"нет":World.About(m);
        Live("Если начать сейчас");Rows("",("Придут",$"до {Num(count)}",mint),("Стоит",Usd(cost),cost>Us.Purse?peach:null),("Останется денег",Usd(Us.Cash-cost),null));
        if(!who)Rows("Сроки моделей",("Ваша раньше на",Sooner(early),early>0?mint:null),("Их позже на",g.Match.Charter.Open?Sooner(late):"не видно",g.Match.Charter.Open&&late>0?mint:null));string no=g.PoachBlock(Us,x,who);
        Foot(no==""?"Вторая сторона узнает об этом сразу.":no+".",no=="",Firm("poach","Переманить за "+Usd(cost),()=>g.Poach(Us,x,who),no));
    }
    void DistilDesk(){
        var prey=Others().Select(i=>g.Studios[i]).Where(s=>!g.Mates(s,Us)).ToArray();int y=Mid("Учиться на чужих ответах","Ваша новая модель задаёт чужой много вопросов и перенимает четверть того, в чём та сильнее.")+14;if(prey.Length==0){Live("Нельзя");Foot("Все игроки в вашей команде.",false);return;}
        var x=prey.Contains(Mate())?Mate():prey[0];y=Prey(y,"У кого",prey,x,s=>{mateAt=g.Id(s);preyModel=null;});
        var models=x.Models.Where(m=>m.Live&&m.Home==0&&m.Own&&m.Open==Licence.Closed).OrderByDescending(m=>m.Scores.Average()).ToArray();var target=models.FirstOrDefault(m=>m.Name==preyModel)??models.FirstOrDefault();
        Put(sans,"Модель",midX,y+10,15,dim);if(models.Length==0)Put(sans,"Облачных закрытых моделей в продаже нет.",midX+100,y+10,15,dim);else{var shown_=models.Take(4).ToArray();Answers("Чья модель",midX+100,y-14,midW-100,38,shown_.Select(m=>m.Name).ToArray(),Array.IndexOf(shown_,target),i=>{preyModel=shown_[i].Name;confirm="";});}y+=66;
        Steps(y,("Нужна","Большая модель, которая ещё учится: "+(Us.Project is {} p?$"сейчас это «{p.Name}».":"сейчас её нет.")),("Риск","Через месяц станет ясно, заметили вас или нет. Обычно замечают каждый третий раз."),("Если заметят","Штраф, доверие покупателей падает, а новость прочтут все."),("Ответ","Защита ответов замечает четыре случая из пяти. Деньги за вопросы в любом случае получает хозяин модели."));
        long cost=g.DistilCost(Us);string no=g.DistilBlock(Us,x,target);Live("Если начать сейчас");Rows("",("Стоит",Usd(cost),cost>Us.Purse?peach:null),("Заметят","35 %",null),("Если есть защита","80 %",peach),("Станет ясно","в "+In(g.Month+1),null));
        if(target!=null&&Us.Project is {} pupil){
            var more=Memo("heard",$"{g.Seed}|{g.Month}|{pupil.Name}|{target.Name}|{mateAt}",()=>g.Overheard(pupil,target,g.Guess(Us)));
            Rows($"Перенимет «{pupil.Name}»",more.Sum()<=0?[("Ничего нового","",null)]:more.Select((v,i)=>(Gain:v,Trait:i)).Where(t=>t.Gain>0).OrderByDescending(t=>t.Gain).Take(6).Select(t=>(Traits.Names[t.Trait],"+"+t.Gain.ToString("0"),(Color?)mint)).ToArray());
        }
        Foot(no==""?"Вторая сторона узнает, только если заметит.":no+".",no=="",Firm("distil","Задать вопросы за "+Usd(cost),()=>g.Distil(Us,x,target),no));
    }
    void PushDesk(){
        int y=Mid("Наступление в нише",$"Полгода рекламы и помощи покупателям: для них ваша модель выгоднее на {Pct(World.Drive)} их бюджета.")+14;var mine=Us.Offers.Select(o=>o.Niche).Distinct().OrderByDescending(n=>Us.Income(n)).ToArray();
        if(pushAt<0||!mine.Contains(pushAt))pushAt=mine.Length>0?mine[0]:-1;var now=g.Advances(Us).ToArray();
        if(mine.Length==0)y=Para("Наступать можно там, где вы уже продаёте. Пока у вас нет покупателей.",midX,y+10,midW,16,gold)+10;
        else{
            Put(bold,"Ваши ниши",midX,y+6,16,ink);y+=20;int per=(midW-10)/2;
            for(int i=0;i<Math.Min(8,mine.Length);i++){int k=mine[i],bx=midX+i%2*(per+10),by=y+i/2*52;var box=new Rect2(bx,by,per,44);bool on=k==pushAt,hover=box.HasPoint(pointer),runs=now.Any(d=>d.Niche==k);Box(bx,by,per,44,on?pick:hover?over:panel,on||hover?copper:edge,8);string part=runs?"идёт":Pct(Us.Offers.Where(o=>o.Niche==k).Sum(o=>o.Clients)/Math.Max(1,g.Size(k,g.Month)));Put(bold,Cut(bold,Market.Niches[k].Name,per-40-Len(bold,part,14),15),bx+14,by+28,15,ink);Put(bold,part,bx+per-14-Len(bold,part,14),by+28,14,runs?copper:dim);Link(box,"Ниша: "+Market.Niches[k].Name,()=>{pushAt=k;confirm="";});}
            y+=(Math.Min(8,mine.Length)+1)/2*52+26;
        }
        Steps(y,("Сколько","Шесть месяцев, каждый стоит часть всей выручки ниши. Сразу можно вести два наступления."),("Ответ","Встречное наступление в той же нише гасит ваше: дальше решают сами модели и цены."),("Видно всем","О наступлении узнают все игроки в тот же месяц."));
        Live("Если начать сейчас");if(pushAt<0){Foot("Нужна модель, которую покупают.",false);return;}
        long cost=g.PushCost(pushAt);int at=pushAt;var run=now.FirstOrDefault(d=>d.Niche==at);var rival=g.Studios.SelectMany(s=>s==Us||g.Match.Deeds.All(d=>d.Kind!=Strike.Push||d.From!=g.Id(s)||d.Niche!=at||d.Until<=g.Month)?[]:new[]{s}).FirstOrDefault();
        Rows(Market.Niches[at].Name,("Стоит в месяц",Usd(cost),null),("За полгода",Usd(6.0*cost),6*cost>Us.Purse?peach:null),("Ваша выручка",Usd(Us.Income(at)),null));if(rival!=null)Say($"Здесь уже наступает {Called(rival)}. Ваше наступление погасит его.",peach);
        if(run!=null){Say($"Идёт до {From(run.Until)}.");Foot("Наступление идёт.",true,("Остановить",()=>note=Go(()=>g.Halt(Us,at))?"Наступление остановлено.":"Его уже нет.",!g.Over));return;}
        string no=g.PushBlock(Us,at);Foot(no==""?"Начнётся со следующего месяца.":no+".",no=="",Firm("push","Наступать за "+Usd(cost)+" в месяц",()=>g.Push(Us,at),no));
    }
    void AccuseDesk(){
        int y=Mid("Жалоба на монополию","Если кто-то ушёл далеко вперёд, остальные игроки могут вместе попросить проверку.")+14;var m=g.Match;var giant=m.Accused>=0?g.Studios[m.Accused]:g.Giant();
        if(giant==null)Para("Сейчас жаловаться не на кого: никто не обошёл второго хотя бы в полтора раза.",midX,y+8,midW,17,ink);
        else{Panel(midX,y-6,midW,86);Box(midX,y+4,4,66,FirmTint(g.Id(giant)),FirmTint(g.Id(giant)),2);Put(bold,giant==Us?"Вы ушли далеко вперёд":giant.Name+(giant.Human?", "+NickAt(g.Id(giant)):""),midX+20,y+26,20,ink);var top=g.Studios.Where(s=>!s.Closed&&s!=giant).Select(g.Stake).DefaultIfEmpty(1).Max();Put(sans,$"Доля основателей больше, чем у второго, в {(g.Stake(giant)/Math.Max(1,top)).ToString("0.0",Ru)} раза.",midX+20,y+54,16,dim);}
        y+=116;Steps(y,("Подписи","Нужно большинство игроков, которые не в команде с обвиняемым. На сбор есть три месяца."),("Проверка","Год он получает половину новых серверов и облака, не может нападать, его наступления прекращаются."),("Цена","Каждая подпись стоит юристам половину месячной выручки, даже если большинства не наберётся."),("Повтор","На одного и того же жалуются не чаще раза в два года."));
        Live("Подписи");
        if(giant==null){var top=g.Studios.Where(s=>!s.Closed).OrderByDescending(g.Stake).Take(2).ToArray();
            if(top.Length==2)Rows("Кто впереди",(top[0].Human?NickAt(g.Id(top[0])):top[0].Name,Usd(g.Stake(top[0])),null),(top[1].Human?NickAt(g.Id(top[1])):top[1].Name,Usd(g.Stake(top[1])),null),("Отрыв","в "+(g.Stake(top[0])/Math.Max(1,g.Stake(top[1]))).ToString("0.0#",Ru)+" раза",null),("Жалуются с отрыва","в "+World.Runaway.ToString("0.0#",Ru)+" раза",null));
            Say(g.Month<12?"Первый год партии жаловаться нельзя.":"Жалоба не даёт одному уйти так далеко, что остальным уже не догнать.");}
        if(giant!=null){int need=g.Votes(giant),have=m.Accused==g.Id(giant)?m.Signed.Count:0;Rows("",("Собрано",$"{have} из {need}",have>0?mint:null),("Ваша подпись",Usd(g.AccuseCost(Us)),null));foreach(int s in m.Accused==g.Id(giant)?m.Signed:[])Say(NickAt(s)+" уже подписывает.");if(m.Accused==g.Id(giant))Say("Подписи собирают до "+From(m.Drawn+World.Ink)+".");}
        string no=giant==null?"Жаловаться не на кого":giant==Us?"На себя не жалуются":g.AccuseBlock(Us,giant);Foot(no==""?"Подпись увидят все.":no+".",no=="",Firm("accuse","Подписать жалобу",()=>g.Accuse(Us,giant),no));
    }

    // The talk, with lines for those who have no time to type.
    static readonly string[] Quick=["Всем привет!","Нужна минута, поставлю паузу","Готов, можно дальше","Давайте объединимся против лидера","Отличный релиз!","Спасибо за помощь"];
    void StudioTalk(){
        List("Кому писать");var room=party.Room;Item("Всем","","",talkTo==Party.Everybody,()=>talkTo=Party.Everybody);if(g.Match.Charter.Goal!=Goal.Alone&&g.Match.Players>2)Item("Своей команде","","",talkTo==Party.Team,()=>talkTo=Party.Team);
        foreach(int i in Others()){int id=room.Chairs[i].Id;Item(room.Chairs[i].Nick,room.Chairs[i].Here?"":"не в сети",g.Studios[i].Name,talkTo==id,()=>talkTo=id,gold);}
        int x=ListX+ListW+16;midX=x+22;midW=LiveX-16-x-44;DrawTalk(x,Top,LiveX-16-x,High,44);Live("Быстрые слова");foreach(string s in Quick)LiveButton((s,()=>party.Say(s,talkTo),true));
        Foot(talkTo==Party.Everybody?"Сообщение увидят все.":talkTo==Party.Team?"Сообщение увидит только ваша команда.":$"Сообщение увидит только {NickOf(talkTo)}.",true);
    }
    void StudioRules(){
        int x=ListX,w=LiveX-16-x;Panel(x,Top,w,High);DrawRules(x+26,Top+4,w-52,High-10,g.Match.Charter,null,g.Match.Players);Live("Партия");
        Rows("",("Название",party.Room.Title,null),("Игроков",g.Match.Players.ToString(),null),("Хозяин",NickAt(party.Room.Host),null),("Месяцев до конца",Num(Math.Max(0,g.Last-g.Month)),null));Say("Правила выбирают до начала партии, во время неё они не меняются.");
        if(party is Host){Say("Код для тех, кто потерял связь или ещё не вошёл:");liveY+=4;LiveButton((note=="Код скопирован."?"Код скопирован":"Скопировать код",()=>{DisplayServer.ClipboardSet(Code());note="Код скопирован.";},true));}
        Foot(Status(),!Poor());
    }
}
