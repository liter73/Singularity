using Godot;
using Singularity;
using System;
using System.Linq;
using System.Threading.Tasks;

// One of several real copies of the game that play with each other. Tools/match-test.sh starts them, every copy presses its own buttons.
// They meet through a folder: the host puts the code of the room there, and everybody writes what the world looks like at the start of every month.
// Months go by, a guest dies and comes back, the host dies and opens the match again, at last the host dies for good and a guest goes on.
public partial class Main {
    const int GuestDies=3,HostDies=6,HostGone=9,EveningEnds=12;
    async void Evening(string[] args){
        int seat=int.Parse(args[0]),people=int.Parse(args[1]);string folder=args[2];bool back=args.Contains("back");const string title="Вечер четверга";
        string At(string name)=>System.IO.Path.Combine(folder,name);void Log(string text)=>System.IO.File.AppendAllText(At("log."+seat),$"{t,6:0.0} {text}\n");
        async Task Until(Func<bool> done,string what,double seconds=60){
            for(double end=Time.GetTicksMsec()+seconds*1000;Time.GetTicksMsec()<end&&!done();)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if(done()){Log(what);return;}
            Log("Failed: waiting: "+what+$" ({party?.Stand} {party?.Trouble} {netTrouble} {shut})");GetTree().Quit(1);throw new TimeoutException(what);
        }
        async Task Click(string name,double seconds=60){double end=Time.GetTicksMsec()+seconds*1000;while(!await Sees(name))if(Time.GetTicksMsec()>end){Log("Failed: no button: "+name);GetTree().Quit(1);throw new TimeoutException(name);}await Press(name);}
        void Die(){Log("dies in "+g.Month);OS.Kill(OS.GetProcessId());}
        // Everything goes through orders like the buttons of the screens.
        var dice=new Random(seat*7+(back?1:0));var taste=Enumerable.Range(0,Skills.Count).Select(k=>.7+.6*new Random(seat*31+k).NextDouble()).ToArray();
        void Move(){
            var s=Us;if(g.Over||s.Closed)return;
            if(s.Cash<10*g.Running(s)&&s.Sales()<g.Running(s))Go(()=>g.Raise(s,.12));
            foreach(var m in s.Models.Where(m=>m.Out<0&&!World.Waits(s,m)).ToArray())Go(()=>g.Launch(s,m,0L,0));
            if(s.Project==null&&s.Models.All(m=>m.Out>=0)&&Bot.Plan(g,s,taste) is {} plan){var line=Bot.Family(g,s,taste,.4);string brand=g.Brand(s);Go(()=>g.Start(s,plan,brand,null,line));}
            var x=g.Studios[(seat+1+dice.Next(people-1))%people];long sum=Math.Max(1000,s.Purse/50);double minds=s.Crew.WantResearchers+dice.Next(-1,3),hands=s.Crew.WantEngineers+dice.Next(-1,3);bool on=dice.Next(2)==0;
            Go(()=>g.Hire(s,minds,hands,true));if(x!=s){Go(()=>g.Offer(s,x,new Terms(sum,0,0,null,null,0,0),new Terms(sum,0,0,null,null,0,0),3,on));Go(()=>g.Poach(s,x,on));}
            foreach(var o in Incoming()){int id=o.Id;Go(()=>g.Agree(s,id));}
        }
        async Task Play(int until){
            // Who has just come in sees the middle of a month, so the first one is not compared.
            for(int month=-1;Online&&party.Stand==Stand.Playing&&g.Month<until;await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame)){
                if(month==g.Month)continue;
                if(month>=0)System.IO.File.AppendAllText(At("months."+seat),$"{g.Month} {World.Print(party.Copy)}\n");month=g.Month;Move();
                await Drawn();if(named.FindIndex(b=>b.name.StartsWith("Готов?")) is >=0 and var at)ClickAt(named[at].box.GetCenter());
            }
        }
        async Task Together_(string how)=>await Until(()=>Online&&party.Stand==Stand.Playing,how);
        preview=false;gate=false;Engine.MaxFps=60;RenderingServer.RenderLoopEnabled=false;
        try{
            Welcome();await Press("Сетевая игра");
            if(!back){
                await Write("Имя игрока","Игрок "+(seat+1));await Write("Ваша студия",new[]{"Первый свет","Северный ветер","Нейроцех","Орбита"}[seat]);
                if(seat==0){
                    await Write("Название партии",title);await Press("Открыть комнату");await Drawn();var host=(Host)party;host.SetRules(host.Room.Rules with{Seconds=20,Prepare=0,Peace=0,Seats=people});
                    System.IO.File.WriteAllText(At("code.part"),Code());System.IO.File.Move(At("code.part"),At("code"));
                    await Until(()=>host.Room.Chairs.Length==people&&host.BeginBlock()=="","everybody is here and ready");await Press("Начать партию");
                }else{
                    await Until(()=>System.IO.File.Exists(At("code")),"a code");await Write("Код приглашения",System.IO.File.ReadAllText(At("code")));await Press("Войти");await Until(()=>party?.Stand==Stand.Table,"in the room");
                    await Click("Старт: "+new[]{"","Техас","Вашингтон","Виргиния"}[seat]);await Click("Готов");
                }
            }else if(seat==0){
                await Click("Открыть: "+title);await Until(()=>party is Host&&party.Room.Chairs.All(c=>c.Here),"everybody has come back by himself");await Press("Продолжить партию");
            }else await Click("Вернуться: "+title);
            await Together_("the match goes");
            if(seat==people-1&&!back){await Play(GuestDies);Die();return;}
            if(seat==0){await Play(back?HostGone:HostDies);Die();return;}
            // The host goes away twice: once he comes back, then he does not.
            await Play(EveningEnds);await Until(()=>party.Stand!=Stand.Playing,"the host is gone");await Together_("the host is here again");
            await Play(EveningEnds);await Until(()=>party.Stand==Stand.Returning,"the host is gone again");
            if(seat==1){await Click("Продолжить как хозяин");await Until(()=>party is Host&&party.Room.Chairs.Count(c=>c.Here)==people-1,"the others have followed");await Press("Продолжить партию");}
            // On one computer the heir answers at the address of the first host, so the others come back without a click. In a network they would have to press one button.
            else await Until(()=>{if(party.Stand==Stand.Returning&&named.FindIndex(b=>b.name=="Войти") is >=0 and var at)ClickAt(named[at].box.GetCenter());return party.Stand is Stand.Table or Stand.Playing;},"a new host is found");
            await Together_("the match goes on without its first host");await Play(EveningEnds);
            Log($"done in {g.Month}, the world was sent again {(party as Guest)?.Slips??0} times");System.IO.File.WriteAllText(At("done."+seat),"");
            await Until(()=>Enumerable.Range(1,people-1).All(i=>System.IO.File.Exists(At("done."+i))),"everybody is done");GetTree().Quit();
        }catch(Exception e){Log("Failed: "+e.Message);GetTree().Quit(1);}
    }
}
