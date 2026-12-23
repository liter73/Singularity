using Godot;
using Singularity.Race;
using System;

// One small dialog for typing a name. While it is open, all keys go to the text.
public partial class Main {
    string askTitle="",askText="",askHint="";
    int askLimit;
    Func<string,string> askWrong;
    Action<string> askDone;
    bool Asking=>askDone!=null;
    void Ask(string title,string text,int limit,string hint,Func<string,string> wrong,Action<string> done){
        askTitle=title;askText=text;askLimit=limit;askHint=hint;askWrong=wrong;askDone=done;pace=0;
    }
    void AskCompany()=>Ask("Как назвать компанию?",w.Me.Name=="Ваша студия"?"":w.Me.Name,20,"Имя видно в таблицах, заказах и новостях. Сменить его можно в любой момент.",World.NameBlock,s=>{
        if(w.Rename(s))note="Теперь ваша компания называется «"+w.Me.Name+"».";});
    void AskAccept(){
        if(askWrong(askText)!="")return;
        var done=askDone;askDone=null;done(askText);Save();
    }
    void AskKey(InputEventKey key){
        if(!key.Pressed)return;
        if(key.Keycode==Key.Escape)askDone=null;
        else if(key.Keycode is Key.Enter or Key.KpEnter)AskAccept();
        else if(key.Keycode==Key.Backspace){if(askText.Length>0)askText=askText[..^1];}
        else if(key.Unicode>=32&&key.Unicode<0x10000&&askText.Length<askLimit)askText+=(char)key.Unicode;
    }
    void AskBox(){
        overlay=true;hit.Clear();named.Clear();hint="";
        R(-192,0,1472,768,new Color(.13f,.09f,.07f,.62f));Box(332,248,616,250,panel,edge);
        T(askTitle,361,298,25,ink);
        Box(360,318,560,50,navy,cyan);
        T(askText,376,351,22,ink);
        if((int)(t*2)%2==0||preview)R(378+Wide(askText,22),330,2,26,cyan);
        if(askText==""){DrawString(bold,new(384,351),"Введите название",HorizontalAlignment.Left,-1,20,new("a5998b"));}
        string wrong=askText==""?"":askWrong(askText);
        Fit(wrong!=""?wrong+".":askHint,361,398,560,15,wrong!=""?gold:dim);
        Button("Отмена",360,424,150,50,()=>askDone=null);
        Button("Сохранить",690,424,230,50,AskAccept,true,askText!=""&&wrong=="");
    }
}
