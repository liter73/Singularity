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
    void Coach(){
        var a=w.Me;var pending=w.Market.FirstOrDefault(Open);
        void Card(int step,string title,string body,string next,Action act){
            string[] lines=body.Split('|');
            T(step>0?$"ОБУЧЕНИЕ   /   {step} ИЗ 6":"ПЛАН ДЕЙСТВИЙ",877,189,14,gold);
            if(step>0)Meter(877,202,344,step,6,cyan);
            Fit(title,877,241,344,23,ink);
            for(int i=0;i<lines.Length;i++)Fit(lines[i],877,277+26*i,344,16,dim);
            Button(next,877,384,344,48,act,true);
        }
        if(w.Over||w.Period>=w.Months){
            Card(0,w.Over?"Партия завершена":"Последние платежи","Откройте рынок, чтобы сравнить|продажи и узнать результат сезона.", "Посмотреть результаты",()=>Go(3));return;
        }
        int cash=a.Forecast(w.Period);
        if(cash<0){
            Card(0,"Риск банкротства",$"После выплат останется ≈ {Cash(cash)}.|Приостановите стройку или|привлеките деньги до конца месяца.|Будущие победы ещё не учтены.","Проверить финансирование",()=>OpenBusiness(0));return;
        }
        var issue=a.Clients.Find(c=>c.Bill?.Credit>0&&c.End()>w.Period);
        if(issue!=null&&issue.Misses==0){
            Card(0,"Риск потери клиента",issue.Order.Client+" требует более высокой|точности. Смените модель или|включите ручную проверку до|начала следующего месяца.","Проверить договор",()=>{OpenBusiness(3);dealView=0;clientSlot=a.Clients.IndexOf(issue);});return;
        }
        if(a.Tutorial){
            if(a.Models.Count==0){
                if(a.Jobs.Count>0||a.Research.Count>0){
                    Card(2,"Дождитесь обучения","Сервер уже работает. Перейдите|к ближайшему событию. Когда модель|будет готова, она останется у вас|даже при проигрыше в торгах.","К следующему событию",()=>Move(-2));return;
                }
                if(pending!=null){
                    Card(1,"Обучите первую модель","Возьмите заказ. Сравните точность|с порогом клиента и проверьте срок.|Цена плюс ущерб от ошибок должны|уложиться в бюджет.","Подготовить первую заявку",()=>Go(0));return;
                }
                Card(1,"Дождитесь новых заказов","Тендеры открываются 1-го числа.|Для старта хватит своей серверной.","К началу месяца",()=>Move(Month(w.Period+1)));return;
            }
            if(a.Jobs.Count>0&&!w.Results.Any(r=>r.Bids.Any(b=>b.Name==a.Name))){
                Card(3,"Сравните предложения","Модель готова. Дождитесь решения|клиента. Во вкладке итогов видно,|сколько стоили ошибки каждой сети|и какое предложение победило.","К решению первого клиента",()=>{Move(w.Market.Where(o=>a.Jobs.Any(j=>j.Plan.RequestId==o.Id)).Min(o=>o.Due));if(!w.Over)Go(2);});return;
            }
            if(a.App==null&&a.Products.Count==0){
                Card(4,"Получайте оплату каждый месяц",$"Запустите приложение за {Cash(a.AppFee())}.|Выберите цену и рекламный бюджет.|Два нажатия подтверждают запуск.|Можно начать и с продаж компаниям.","Настроить подписку",()=>OpenBusiness(2));return;
            }
            if(a.Previous==null&&a.Reports.Count==0){
                Card(5,"Проверьте продажи","В начале месяца клиенты выбирают|поставщика. Деньги поступают|после месяца обслуживания.|Сравните доход с расходами.","Перейти к следующему месяцу",()=>Move(Month(w.Period+1)));return;
            }
            if(a.Sites.Count==0){
                Card(6,"Сравните площадки","На карте проверьте спрос и тарифы.|Зал и сервер оплачиваются отдельно.|Если денег мало, отложите стройку.|Обучение можно отключить в F1.","Открыть карту США",()=>OpenBusiness(1));return;
            }
        }
        var loss=w.Transfers.Where(t=>t.Month==w.Period&&t.From==0&&t.To>0).OrderByDescending(t=>t.Count).FirstOrDefault();
        if(loss!=null&&loss.Count>=5&&a.Products.Any(p=>p.Key==loss.OldKey)&&a.NextIntro==null){
            Card(0,"Клиенты сменили поставщика",$"К {w.Firms[loss.To].Name} ушли клиенты ({loss.Count}).|Сравните цены и предложите скидку|на первый месяц. Можно поручить|это отделу продаж.","Открыть отдел продаж",()=>{Go(4);OpenSales(loss.OldKey);poach=true;});return;
        }
        var site=a.Sites.FirstOrDefault(s=>!s.Closing&&(s.Paused||s.Ready()&&s.Servers.Count==0));
        if(site!=null){
            Card(0,site.Zone().Name,site.Paused?"Работы остановлены. Проверьте|остаток денег перед возобновлением.":"Площадка уже требует расходов.|Купите сервер, чтобы обслуживать|клиентов и продавать свободные часы.","Управлять площадкой",()=>{OpenBusiness(1);SelectState(site.Region);managing=site.Ready();facilityTab=site.Paused?2:1;});return;
        }
        Card(0,pending==null?"Проверьте расходы":"Есть открытые заказы",
            $"Остаток к 1-му числу ≈ {Cash(cash)}.|Учтены известные платежи и расходы.|Новые заказы могут изменить прогноз.|Детали доступны в финансах.",
            pending==null?"Посмотреть операции":"Выбрать заказ",()=>Go(pending==null?1:0));
    }
}
