using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    int section,region,sku,deal,appModel,fee=14,ads=1000;
    bool guide;
    string hint="";
    void Meter(int x,int y,int width,double value,double total,Color c){
        R(x,y,width,6,edge);R(x,y,(float)(width*Math.Clamp(value/Math.Max(1,total),0,1)),6,c);
    }
    void SyncApp(){
        var a=w.Me.App;appModel=a?.Model??0;fee=a?.Price??14;ads=a?.Ads??1000;
    }
    void Business(){
        string[] tabs={"01    Капитал","02    Дата-центры","03    Приложение"};
        for(int i=0;i<3;i++){int j=i;Button(tabs[i],32+i*230,151,221,41,()=>{section=j;confirm="";SyncApp();},section==i);}
        Fit("Резерв на месяц ≈ "+Cash(w.Me.Commitments()),746,178,310,16,dim);
        Button("До 1-го числа  ›",1065,151,183,41,()=>Move(Month(w.Period+1)),false,!w.Over);
        Panel(32,207,596,490);Panel(644,207,604,490,true);
        if(section==0)Capital();else if(section==1)CenterView();else Consumer();
    }
    void Commit(string code,string text,int x,int y,int width,Func<bool> action,bool enabled=true){
        Button(confirm==code?"Подтвердить  ·  "+text:text,x,y,width,43,()=>{
            if(confirm!=code){confirm=code;return;}
            confirm="";note=action()?"Изменения приняты":"Проверьте баланс, мощность и срок до финала";
        },true,enabled&&!w.Over);
    }
    void Capital(){
        var a=w.Me;var b=a.Books.LastOrDefault();
        T("Денежный поток",56,248,23,ink);
        T("ПОСЛЕДНИЕ 6 МЕС.",440,246,13,dim);
        var series=a.Books.TakeLast(6).ToArray();
        int max=series.Select(v=>Math.Max(v.Income,v.Expenses)).DefaultIfEmpty(1).Max();
        for(int i=0;i<6;i++){
            int x=62+i*90;R(x,360,78,1,edge);
            if(i>=series.Length)continue;
            var v=series[i];int h=86*v.Income/Math.Max(max,1),k=86*v.Expenses/Math.Max(max,1);
            R(x+12,360-h,24,h,cyan);R(x+39,360-k,24,k,gold);
            T(Origin.AddMonths(v.Month).ToString("MM.yy"),x+17,381,14,dim);
            Tip(x,257,80,130,"Поступления "+Cash(v.Income)+" • Расходы "+Cash(v.Expenses)+" • Остаток "+Cash(v.Cash));
        }
        if(b==null)T("Первый отчёт появится 1 февраля.",137,319,17,dim);
        T("Продажи   "+Cash(b?.Income??0),56,412,16,cyan);T("Расходы   "+Cash(b?.Expenses??0),332,412,16,gold);
        T("Вложения в активы   "+Cash(b?.Capex??0),56,443,15,dim);T("По долгу   "+Cash(b?.DebtService??0),332,443,15,dim);
        T("Привлечено   "+Cash(b?.Funding??0),56,474,15,dim);T("От работы   "+Cash(b?.Operating??0),332,474,15,ink);
        R(56,493,545,1,edge);
        DrawArc(new(128,576),51,0,Mathf.Tau,96,edge,11,true);
        DrawArc(new(128,576),51,-Mathf.Pi/2,(float)(Mathf.Tau*a.Ownership)-Mathf.Pi/2,96,cyan,11,true);
        T(a.Ownership.ToString("P0"),101,583,18,ink);
        T("Доля основателя",211,536,17,dim);T(Cash(a.FounderValue()),211,569,24,ink);
        Fit("Лучший соперник   "+Cash(w.Firms.Skip(1).Max(v=>v.FounderValue())),211,601,390,16,gold);
        Fit("Для победы обгоните всех по доле в $ и достигните 1,5 млн $.",56,646,548,15,ink);
        Fit("Последние 3 месяца работа должна приносить больше, чем стоит.",56,670,548,15,dim);
        T("Финансирование",669,248,23,ink);
        Button("Все операции",1030,222,193,38,()=>Go(1));
        string[] labels={"Раунд S","Раунд L","Банк 100 тыс.","Банк 250 тыс."};
        for(int i=0;i<4;i++){int j=i;Button(labels[i],669+i*140,278,134,40,()=>{deal=j;confirm="";},deal==i);}
        bool eq=deal<2;var q=w.Quote(a,eq,deal%2);
        T("+ "+Cash(q.Amount),669,362,28,cyan);
        T(eq?$"Инвестору {q.Share:P1}":$"{q.Rate:P1} годовых",974,361,18,gold);
        Fit(eq?$"У вас останется {a.Ownership*(1-q.Share):P1} компании. Возвращать деньги не нужно.":$"Платёж {Cash(q.Payment)} каждый месяц в течение 2 лет.",669,397,548,16,ink);
        Fit(eq?"Оценка до сделки   "+Cash(q.Valuation)+"   •   Раундов осталось "+(3-a.Rounds):"Проценты за весь срок ≈ "+Cash(q.Payment*24-q.Amount)+"   •   Доля сохранится",669,428,548,16,dim);
        T("Средние поступления за 3 месяца   "+Cash(a.MonthlySales()),669,466,16,dim);
        Fit(q.Block==""?"Предложение доступно. Проверьте условия перед сделкой.":q.Block,669,504,547,16,gold);
        Commit("fund","Получить "+Cash(q.Amount),669,520,554,()=>w.Finance(a,eq,deal%2),q.Block=="");
        R(669,582,550,1,edge);
        T("Остаток долга   "+Cash(a.Loan),669,615,17,ink);
        T("Через месяц   "+Cash(a.DebtDue())+"   •   "+a.Term+" мес.",669,652,15,dim);
        Commit("pay","Погасить",1010,614,212,()=>w.Repay(a),a.Loan>0&&a.Cash>=a.Loan);
    }
    void Plant(Site s){
        Vector2 Iso(int i,int j,int h=0)=>new(319+(i-j)*50,355+(i+j)*20-h);
        for(int i=0;i<5;i++)for(int j=0;j<5;j++){
            var a=Iso(i,j);var b=Iso(i+1,j);var c=Iso(i+1,j+1);var d=Iso(i,j+1);
            DrawColoredPolygon(new[]{a,b,c,d},new Color("1d344c"));
            DrawPolyline(new[]{a,b,c,d,a},new Color("32506c"),1.5f,true);
            if(i!=1&&i!=3)continue;
            a=a.Lerp(c,.09f);c=c.Lerp(a,.10f);b=b.Lerp(d,.14f);d=d.Lerp(b,.16f);
            int n=(i-1)/2+2*(4-j),count=s?.Servers.Count??0;
            bool live=n<count&&s.Servers[n].Due<=w.Now;
            var light=live?cyan:n<count?gold:edge;
            int h=s==null?14:s.Ready()?(n<count?86:24):14+35*s.Paid/(s.Zone().Months+1);
            var u=new Vector2(0,h);
            DrawColoredPolygon(new[]{d,c,c-u,d-u},new Color("132437"));
            DrawColoredPolygon(new[]{b,c,c-u,b-u},new Color("0a1726"));
            DrawColoredPolygon(new[]{a-u,b-u,c-u,d-u},live?new Color("427784"):new Color("34516c"));
            for(int k=7;k<h-4;k+=9){
                DrawLine(d+new Vector2(5,2-k),c+new Vector2(-5,-2-k),light,2,true);
                DrawCircle(c+new Vector2(7,-4-k),2,live&&Math.Sin(t*4+k)>.3?ink:light);
            }
        }
    }
    void CenterView(){
        var a=w.Me;var s=a.Sites.Find(x=>x.Region==region);var z=World.Zones[region];var l=s?.Bill;
        for(int i=0;i<3;i++){int j=i;Button(World.Zones[i].Name+(a.Sites.Any(x=>x.Region==j)?"  •":""),55+i*185,227,177,40,()=>{region=j;confirm="";},region==j);}
        T(s==null?"ПРОЕКТ  /  16 кВт":s.Ready()?"ЦОД  /  узлов "+s.Servers.Count:s.Paused?"СТРОЙКА НА ПАУЗЕ":"ИДЁТ МОНТАЖ",56,302,15,cyan);
        Plant(s);
        if(s!=null){
            Commit("exit",s.Closing?"Закрытие 1-го":confirm=="exit"?"выход":"Закрыть ЦОД",382,278,219,()=>w.ExitSite(a,s),!s.Closing&&s.Servers.All(d=>d.Due<=w.Now)&&w.Period<w.Months-1);
            if(confirm=="exit")Fit("За серверы ≈ "+Cash(s.Salvage(Month(w.Period+1))),410,344,198,15,gold);
        }
        Fit($"Энергия   {z.Cents:F2} ¢/кВт·ч     •     PUE   {z.Pue:F2}     •     Проект   {Cash(z.BuildCost)}",56,585,545,16,dim);
        T($"Питание   {s?.Reserved()??0:F1} / 16 кВт",56,624,16,ink);Meter(56,638,250,s?.Reserved()??0,16,gold);
        T($"Этапы   {s?.Paid??0} / {z.Months+1}",349,624,16,ink);Meter(349,638,252,s?.Paid??0,z.Months+1,cyan);
        Fit("Спрос на аренду   "+w.Demand(region)+" ч/мес.   •   Потолок   "+w.MaxBid()+" ¢/ч",56,676,548,15,dim);
        if(s==null||!s.Ready()){
            int draw=z.BuildCost/(z.Months+1);
            T("Строительство  /  "+z.Name,668,252,23,ink);
            T("01   Подготовка площадки",669,303,18,cyan);
            T("Аванс "+Cash(draw)+" входит в стоимость проекта.",669,332,16,dim);
            T("02   Питание, сеть и охлаждение",669,378,18,cyan);
            T(z.Months+" платежей по "+Cash(draw)+" в начале месяца.",669,407,16,dim);
            T("03   Запуск и поставка серверов",669,453,18,cyan);
            Fit("От 650 $/мес. за площадку. Серверы покупаются отдельно.",669,482,550,16,dim);
            Fit("От "+Cash(Hardware.Price(0,w.Now))+" за сервер. Доход начнётся после поставки.",669,511,550,16,dim);
            T("Осталось вложить   "+Cash(z.BuildCost-(s?.Invested??0)),669,565,18,gold);
            if(s==null)Commit("site","Внести аванс "+Cash(draw),669,587,550,()=>w.Construct(a,region),a.Cash>=draw&&w.Period+z.Months<w.Months);
            else Button(s.Paused?"Возобновить":"Заморозить стройку",669,587,550,43,()=>s.Paused=!s.Paused,true,!w.Over&&!s.Closing);
            Fit("При нехватке денег монтаж остановится. Аванс не возвращается.",669,663,550,15,dim);
            return;
        }
        var server=Hardware.Catalog[sku];int price=Hardware.Price(sku,w.Now);
        T("Оснащение",669,246,22,ink);
        Button("‹",858,219,46,38,()=>{sku=(sku+4)%5;confirm="";});
        T(server.Name,923,245,17,ink);Button("›",1175,219,46,38,()=>{sku=(sku+1)%5;confirm="";});
        Fit($"{server.Label}   •   {server.KW:F1} кВт   •   {Site.Hours(sku)} ч/мес.   •   {Hardware.Lead(sku,w.Now)} дн.",669,289,549,16,dim);
        string block=s.Closing?"Площадка закрывается":server.Release>w.Now?"С "+Date(server.Release):server.KW+s.Reserved()>16?"Не хватает питания":a.Cash<price?"Не хватает денег":w.Now+Hardware.Lead(sku,w.Now)*Day>Month(w.Months-1)?"Не успеет до финала":"";
        Commit("server",block==""?"Заказать за "+Cash(price):block,669,308,550,()=>w.Equip(a,s,sku),block=="");
        var waiting=s.Servers.Where(d=>d.Due>w.Now).OrderBy(d=>d.Due).FirstOrDefault();
        T(waiting!=null?"Ближайшая поставка   "+Date(waiting.Due):"Тариф следующего месяца",669,392,17,ink);
        Button("−",1010,366,47,38,()=>s.Bid-=5,false,s.Bid>5&&!w.Over);
        T(s.Bid+" ¢/ч",1073,392,16,s.Bid>w.MaxBid()?gold:cyan);
        Button("+",1172,366,47,38,()=>s.Bid+=5,false,s.Bid<300&&!w.Over);
        int cap=l?.Capacity??0,own=l?.Own??0,rent=l?.Rented??0;
        T("Распределение  /  "+cap+" экв. часов V100",669,445,18,ink);
        Meter(669,464,550,own+rent,cap,cyan);R(669,464,550f*own/Math.Max(1,cap),6,gold);
        T("Свои   "+own,669,501,16,gold);T("Сдано   "+rent,848,501,16,cyan);T("Простой   "+(cap-rent-own),1045,501,16,dim);
        T("Аренда   "+Cash(l?.Sales??0),669,545,18,cyan);T("Расходы   "+Cash(l?.Cost??0),946,545,18,gold);
        Fit($"Сеть и питание   {l?.Kwh??0} кВт·ч   •   Вложено   {Cash(s.Invested)}",669,581,545,16,dim);
        int rival=w.Firms.Where(v=>v!=a&&!v.Closed).SelectMany(v=>v.Sites).Where(v=>v.Region==region&&v.Bill?.Capacity>0).Select(v=>v.Bid).DefaultIfEmpty(0).Min();
        Fit(rival==0?"В регионе пока нет других поставщиков.":$"Лучшая ставка соперников  {rival} ¢/ч   •   Сначала берут дешёвые часы.",669,625,550,16,ink);
        Fit("Выше потолка свободные часы останутся без покупателей.",669,655,550,15,dim);
    }
    void Consumer(){
        var a=w.Me;var u=a.Usage;int count=a.Models.Count;
        T("Личная подписка",56,250,24,ink);
        T("Сортировка писем, новостей или карточек товаров.",56,285,16,dim);
        if(count==0){
            T("Сначала обучите модель для одного из рынков.",56,365,17,gold);
            Button("Получить первый заказ",56,401,546,47,()=>Go(0),true);
            Button("Разработать модель",56,461,546,47,()=>Go(4));
        }else{
            appModel=Math.Min(count-1,appModel);var m=a.Models[appModel];
            Button("‹",56,313,45,41,()=>{appModel=(appModel+count-1)%count;confirm="";});
            Fit($"{Areas[m.Field]}    /    {m.Spec.Label}    /    ≈ {m.AtMonth(w.Period):F1}%",121,340,415,17,ink);
            Button("›",556,313,45,41,()=>{appModel=(appModel+1)%count;confirm="";});
            T("Цена на человека в месяц",56,403,17,ink);
            Button("−",398,376,49,39,()=>{fee--;confirm="";},false,fee>4);
            T(Cash(fee),466,402,17,cyan);Button("+",552,376,49,39,()=>{fee++;confirm="";},false,fee<40);
            T("Продвижение в месяц",56,452,16,dim);
            int i=0;foreach(int cost in new[]{0,1000,4000})Button(Cash(cost),56+184*i++,469,176,39,()=>{ads=cost;confirm="";},cost==ads);
            bool start=a.App==null&&a.LiveApp==null;
            var plan=new Tariff(appModel,fee,ads);
            Fit("Для покрытия поддержки и рекламы нужно от "+Math.Ceiling((350+ads)/(.97*fee-2))+" подписчиков.",56,545,546,16,gold);
            Commit("app",start?"Запустить за 6 000 $":"Применить с 1-го числа",56,572,343,()=>w.Subscribe(a,plan),w.Period<w.Months-1&&plan!=a.App&&(!start||a.Cash>=6000));
            Commit("stop","Снять с рынка",411,572,190,()=>w.Subscribe(a,null),a.App!=null);
            Fit(a.App==null?"Со следующего месяца продажи отключены.":$"План на 1-е   •   {Areas[a.Models[a.App.Model].Field]}   •   {Cash(a.App.Price)}   •   реклама {Cash(a.App.Ads)}",56,653,545,16,dim);
        }
        T("Аудитория в этом месяце",669,249,22,ink);
        T((u?.Customers??0)+" платят",669,302,26,cyan);
        T("+ "+(u?.New??0)+" пришли",918,297,16,cyan);T("− "+(u?.Lost??0)+" ушли",1087,297,16,gold);
        int total=w.Firms.Where(v=>!v.Closed).Sum(v=>v.Users.Count)*10;
        Meter(669,326,550,u?.Customers??0,total,cyan);
        T("Всего платных мест на рынке   "+total,669,357,16,dim);
        void Row(string name,int amount,int y){T(name,669,y,17,dim);T(Cash(amount),1044,y,18,amount<0?gold:ink);}
        Row("Подписки",u?.Sales??0,407);Row("Поддержка и комиссия",-(u?.Support??0),445);
        Row("Внешние вычисления",-(u?.Cloud??0),483);Row("Продвижение",-(u?.Ads??0),521);
        R(669,541,550,1,edge);Row("Вклад до общих расходов",u?.Contribution??0,575);
        Fit("Реклама расширяет охват. Решение зависит от цены и качества.",669,623,550,15,dim);
        Fit("Начисления попадут на счёт при закрытии месяца.",669,654,550,15,dim);
    }
    void Tip(int x,int y,int width,int h,string text){
        if(new Rect2(x,y,width,h).HasPoint(pointer))hint=text;
    }
    static readonly string[] Lessons={
        "Тендеры|Клиент складывает вашу цену и стоимость ошибок. Сверьте итог с бюджетом.|Проверьте срок и минимальную точность. Расходы спишутся при подаче.",
        "Финансы|Ожидаемая оплата ещё не поступила. Сверьте её дату со списаниями.|Красный баланс после закрытия месяца означает банкротство.",
        "Итоги|Сначала отсеиваются заявки ниже порога точности или выше бюджета.|Среди оставшихся побеждает наименьшая общая стоимость для клиента.",
        "Рынок|Выберите путь к победе через продажи, корпоративные продукты или капитал.|Откройте журнал, чтобы увидеть решения конкурентов.",
        "Продукты|API оплачивают за объём, подписку за месяц, лицензию ставят у клиента.|Проверка снижает ошибки, но стоит денег. Смотрите прибыль после затрат.",
        "Лаборатория|Слои обрабатывают текст по очереди. Токены — части слов обучающей выборки.|Начните с малого опыта. Сравните схемы на одинаковых данных и бюджете.",
        "Серверная|Здесь обучают сети. GPU — ускоритель, его память ограничивает размер модели.|В облаке платите за часы. Свой сервер требует закупки, питания и времени.",
        "Студия|Откройте первый тендер, проверьте заявку и нажмите «К событию».|После обучения откройте «Бизнес» и предложите модель частным клиентам.",
        "Наука|Наймите специалиста и задайте вопрос для исследования. Зарплата идёт каждый месяц.|Серия опытов уточняет прогноз. Публикация раскрывает результат конкурентам.",
        "Журнал решений|Сравните решения компаний по месяцам и их положение на рынке.|События кампании зависят от действий компаний.",
        "Эпоха|Публикация метода открывает возможность внедрения. На это нужны время и деньги.|Проверьте совместимость метода с вашим оборудованием.",
        "Бизнес|Раунд продаёт часть компании. Кредит сохраняет долю, но требует платежей.|В дата-центре свои продукты обслуживаются первыми. Остаток часов идёт в аренду."
    };
    void Hint(Rect2 rect,string name){
        if(!rect.HasPoint(pointer))return;
        var item=Lessons.FirstOrDefault(x=>x.StartsWith(name+"|"));
        hint=item?.Split('|')[1]??name switch{
            "Пауза"=>"Пробел останавливает или возобновляет время.",
            "К событию"=>"Перейти к следующей поставке, проверке, выплате или новости.",
            "До новостей"=>"Пропустить промежуточные события до новости или начала месяца.",
            "Новая игра"=>"Кампания или песочница с увеличенным капиталом на те же шесть лет.",
            "До 1-го числа  ›"=>"Закрыть текущий месяц и рассчитать счета. Тендеры могут закончиться.",
            _=>""};
    }
    void Tooltips(){
        Tip(240,0,168,70,"Доступные деньги. Ориентир ежемесячных обязательств "+Cash(w.Me.Commitments()));
        Tip(411,0,187,70,"Клиенты приняли работу, но ещё не заплатили. Даты есть в финансах.");
        if(page==0){
            Tip(50,275,445,87,"Бюджет покрывает работу и последствия ошибок. Если сумма выше лимита, заявку отклонят.");
            Tip(550,219,670,52,"Точность — доля правильных ответов. Прогноз может отличаться от теста клиента.");
        }
        if(page==5){
            Tip(760,208,465,65,"Ширина и число слоёв определяют размер сети. Токены измеряют объём текста для обучения.");
            Tip(760,269,455,36,"M — миллионы параметров. ГБ на карту — объём памяти, нужный каждой видеокарте.");
            Tip(760,425,453,105,"Лимит ограничивает траты на опыт. Автопилот продолжает работу до цели или исчерпания бюджета.");
        }
        if(page==7){
            Tip(877,513,345,84,"Это разные пути к победе. Подробные требования смотрите на рынке.");
            Tip(56,575,748,96,"Местные серверы обучают модели. Нажмите на слот, чтобы изменить оборудование.");
        }
        if(page==11){
            Tip(730,149,325,45,"Резерв включает штат, долг, площадки и рекламу. Переменные расходы считаются отдельно.");
            if(section==0){
                Tip(50,503,540,119,"Стоимость вашей доли зависит от кассы, долга, поступлений и активов ЦОД.");
                Tip(656,315,559,187,"Банк смотрит на оплаченные продажи. Раунд снижает вашу долю при каждой сделке.");
            }else if(section==1){
                Tip(382,278,219,43,"После расчёта за месяц серверы уйдут на вторичный рынок. Вложения в помещение сгорят.");
                Tip(44,555,565,45,"PUE показывает затраты энергии с охлаждением. При 1,5 на 1 кВт серверов нужно 1,5 кВт.");
                Tip(44,602,565,50,"Питание резервируется уже при заказе. Мощность для аренды появится с месяца после поставки.");
                Tip(654,415,568,99,"Часы разных карт приведены к скорости одной V100. Часть времени отведена под обслуживание.");
            }else{
                Tip(655,260,560,109,"Полоса показывает вашу долю всех платных мест. Пользователи могут перейти к конкурентам.");
                Tip(655,412,560,55,"В месяц уходит 350 $ плюс 2 $ за клиента и 3% выручки за приём платежей.");
            }
        }
        if(hint=="")return;
        int x=Math.Clamp((int)pointer.X-235,18,599),y=(int)pointer.Y+(pointer.Y>673?-57:22);
        Box(x,y,663,44,navy,cyan);Fit(hint,x+13,y+28,637,15,ink);
    }
    void DeskGuide(){
        hit.Clear();overlay=true;R(0,0,1280,768,new Color(0,0,0,.79f));Panel(209,163,862,440);
        var lines=Lessons[page].Split('|');
        T("СПРАВКА    /    "+lines[0],241,212,22,cyan);
        Fit(lines[1],241,262,798,18,ink);Fit(lines[2],241,298,798,18,ink);
        R(241,329,790,1,edge);
        T("Что важно в первый месяц",241,373,20,gold);
        Fit("Оставьте деньги на зарплаты и офис. Обязательства сейчас ≈ "+Cash(w.Me.Commitments())+".",241,413,797,17,ink);
        Fit("Наведите мышь на вкладки, суммы в шапке и графики бизнеса для пояснений.",241,450,797,17,dim);
        T("Пробел   •   пауза        F1   •   помощь        Esc   •   назад",241,541,16,dim);
        Button("Понятно",839,511,198,45,()=>guide=false,true);
    }
}
