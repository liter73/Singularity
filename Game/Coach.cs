using Godot;
using Singularity.Race;
using static Singularity.Race.Calendar;
using System;
using System.Linq;

public partial class Main {
    AudioStreamPlayer feedback;
    AudioStreamWav clickTone,monthTone;
    static AudioStreamWav Tone(int hz,int ms){
        int n=22050*ms/1000;var bytes=new byte[n*2];
        for(int i=0;i<n;i++){
            short sample=(short)(Math.Sin(Math.PI*2*hz*i/22050)*Math.Sin(Math.PI*i/n)*2500);
            bytes[2*i]=(byte)sample;bytes[2*i+1]=(byte)(sample>>8);
        }
        return new(){Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=22050,Data=bytes};
    }
    void SoundCue(bool month){
        if(!w.Me.Sound||preview)return;
        if(feedback==null){
            feedback=new();AddChild(feedback);
            clickTone=Tone(620,54);monthTone=Tone(880,150);
        }
        feedback.Stream=month?monthTone:clickTone;feedback.Play();
    }
    void OpenBusiness(int tab){Go(11);section=tab;managing=false;layer=0;}
    static readonly string[] Does={"находит одинаковые вопросы клиентов","проверяет утверждения по документу","определяет тон отзыва"};
    // One card, one action. The first matching situation wins.
    void Coach(){
        var a=w.Me;var pending=Pending();
        void Card(string title,string body,string next,Action act){
            Fit(title,57,176,1160,30,ink);
            Para(body,57,215,860,18,dim);
            Primary(next,57,264,act);
        }
        if(w.Over||w.Period>=w.Months){
            Card(a.Closed?"Деньги закончились, компания закрыта":w.Over?"Партия завершена":"Остались последние платежи","Посмотрите, чем закончилась гонка и как вы выглядите рядом с соперниками.","Посмотреть результаты",()=>Go(3));return;
        }
        int cash=a.Forecast(w.Period);
        if(cash<0){
            Card("Деньги закончатся до конца месяца",$"После обязательных выплат останется {Cash(cash)}. Если ничего не сделать, компания обанкротится.","Найти деньги",()=>OpenBusiness(0));return;
        }
        var issue=a.Clients.Find(c=>c.Bill?.Credit>0&&c.End()>w.Period);
        if(issue!=null&&issue.Misses==0){
            Card("Клиент недоволен качеством",issue.Order.Client+" получает больше ошибок, чем обещано. Смените модель или включите ручную проверку до начала месяца.","Исправить договор",()=>{OpenBusiness(3);dealView=0;clientSlot=a.Clients.IndexOf(issue);});return;
        }
        var job=a.Jobs.OrderBy(j=>w.Tender(j.Plan.RequestId).Due).FirstOrDefault();
        bool sells=a.Products.Count>0||a.App!=null||a.Reports.Count>0;
        if(job!=null&&!sells){
            int due=w.Tender(job.Plan.RequestId).Due;
            bool ready=w.Now>=job.Quote.Finish;
            Card(ready?"Модель готова":"Модель учится",(ready?"":$"Обучение закончится {DayOf(job.Quote.Finish)}. ")+$"Клиент выберет победителя {DayOf(due)}. Можно просто подождать.","Дождаться решения",()=>Move(due));return;
        }
        if(Opened>=2||w.Era()>0){if(LabCoach(Card))return;}
        if(NicheCoach(Card))return;
        if(a.Models.Count==0){
            if(a.Research.Count>0){
                int end=a.Research.Min(r=>r.End);
                Card("Модель учится",$"Обучение закончится {DayOf(end)}. Можно просто подождать.","Дождаться модели",()=>Move(end));return;
            }
            if(pending!=null){
                Card(w.Results.Any(r=>r.Winner==a.Name)?"Возьмите новый заказ":"Возьмите первый заказ",$"Компания {Client(pending)} ищет модель, которая {Does[pending.Field]}. Платит до {Cash(pending.Limit)}.","Посмотреть заказ",()=>Go(0));return;
            }
            Card("Новые заказы появятся 1-го числа","Сейчас все заказы разобраны. Дождитесь начала месяца.","К началу месяца",NextMonth);return;
        }
        if(Opened==0&&a.Pending.Count>0){
            var pay=a.Pending.OrderBy(i=>i.Due).First();
            Card("Вы выиграли заказ",$"Клиент заплатит {Cash(pay.Amount)}, деньги придут {DayOf(pay.Due)}. После первой оплаты откроются новые разделы.","Дождаться оплаты",()=>Move(pay.Due));return;
        }
        if(!sells&&w.Period<w.Months-1&&a.Cash>=a.SetupFee(0)+Upkeep()){
            var last=w.Results.LastOrDefault(r=>r.Bids.Any(b=>b.Name==a.Name));
            bool lost=last!=null&&last.Winner!=a.Name;
            Card(lost?"Заказ достался другому, но модель осталась у вас":last==null?"Начните продавать модель":"Заказ выигран. Продайте модель ещё раз",
                "Та же модель может работать у других компаний и приносить деньги каждый месяц.","Запустить продукт",()=>Go(4));return;
        }
        if(sells&&a.Reports.Count==0&&a.Previous==null&&a.Products.All(p=>p.Bill==null)&&a.Usage==null){
            Card("Продукт запущен",$"Первые клиенты придут {DayOf(Month(w.Period+1))}. Деньги начнут поступать после первого месяца работы.","К началу месяца",NextMonth);return;
        }
        var loss=w.Transfers.Where(t=>t.Month==w.Period&&t.From==0&&t.To>0).OrderByDescending(t=>t.Count).FirstOrDefault();
        if(loss!=null&&loss.Count>=5&&a.Products.Any(p=>p.Key==loss.OldKey)&&a.NextIntro==null){
            Card("Клиенты уходят к сопернику",$"К {w.Firms[loss.To].Name} ушли {Count(loss.Count,"клиент","клиента","клиентов")}. Сравните цены или предложите скидку на первый месяц.","Предложить скидку",()=>{Go(4);OpenSales(loss.OldKey);poach=true;});return;
        }
        var site=a.Sites.FirstOrDefault(s=>!s.Closing&&(s.Paused||s.Ready()&&s.Servers.Count==0));
        if(site!=null){
            Card("Дата-центр ждёт вас",site.Paused?"Стройка остановлена. Проверьте, хватит ли денег, и продолжите работы.":"Зал построен и уже требует расходов. Поставьте в него сервер, чтобы он начал зарабатывать.","Открыть дата-центр",()=>{OpenBusiness(1);SelectState(site.Region);managing=site.Ready();facilityTab=site.Paused?2:1;});return;
        }
        if(sells){
            int profit=a.Products.Sum(p=>p.Bill?.Profit??0)+(a.Usage?.Contribution??0),office=Upkeep();
            if(profit<=0&&a.Products.Count>0){
                Card("Продукт пока не окупается",$"За месяц он принёс {Cash(profit)}. Попробуйте другую цену или модель поточнее.","Изменить цену",()=>Go(4));return;
            }
            if(profit<office){
                Card("Продукт приносит прибыль. Пора вырасти",$"Он зарабатывает {Cash(profit)} в месяц, а офис стоит {Cash(office)}. Нужен второй продукт или новый заказ.",pending!=null?"Найти новый заказ":"К началу месяца",()=>{if(pending!=null)Go(0);else NextMonth();});return;
            }
            if(a.Tutorial&&a.Sites.Count==0&&a.Cash>20*office){
                Card("Компания зарабатывает",$"Продукты приносят {Cash(profit)} в месяц, офис стоит {Cash(office)}. Денег хватает, чтобы присмотреть место для дата-центра.","Открыть карту",()=>OpenBusiness(1));return;
            }
        }
        Card(pending!=null?"Есть новые заказы":"Заказов пока нет",
            $"К 1-му числу на счёте будет примерно {Cash(cash)}. "+(pending!=null?$"Компания {Client(pending)} платит до {Cash(pending.Limit)}.":"Новые заказы появятся в начале месяца."),
            pending!=null?"Посмотреть заказ":"К началу месяца",()=>{if(pending!=null)Go(0);else NextMonth();});
    }
}
