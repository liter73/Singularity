namespace Singularity;

// The place of a model in its generation. The large one opens it, the others are made of it and live on other buyers.
public enum Tier{Flagship,Middle,Small,Server,Station,Laptop,Phone}
// Part is the size next to the flagship, Home the place where the model works, Load the power for its answers next to the flagship, Mix the money it should bring from thrifty, plain and keen buyers.
public record Place(string Name,string Suffix,string About,double Part,int Home,double Load,double[] Mix);
public static class Tiers {
    public static readonly Place[] All={
        new("Флагман","","Самая большая модель поколения. Её берут те, кому нужен лучший ответ, и по ней судят обо всей студии.",1,0,1,[.05,.35,.6]),
        new("Средняя","Миди","Раз в шесть меньше флагмана. Отвечает немного хуже, зато намного дешевле.",1/6d,0,.36,[.25,.6,.15]),
        new("Малая","Мини","Раз в сорок меньше флагмана. Дешёвые ответы на простые и частые вопросы.",1/40d,0,.12,[.75,.25,0]),
        new("Для компаний","Сервер","Стоит на сервере покупателя, и данные никуда не уходят.",.5,1,1,[.4,.4,.2]),
        new("Для видеокарты","Студио","Работает на одной мощной видеокарте без сети.",.5,2,1,[.4,.4,.2]),
        new("Для ноутбука","Лайт","Помещается в память ноутбука, за ответы никому не нужно платить.",.5,3,1,[.4,.4,.2]),
        new("Для телефона","Нано","Самая маленькая. Отвечает прямо в телефоне.",.5,4,1,[.4,.4,.2])};
    public static Place Of(Tier t)=>All[(int)t];
    public static bool Cloud(Tier t)=>t<=Tier.Small;
    public static Tier At(int home)=>(Tier)(2+home);
    // Rivals name their models in their own way.
    static readonly Dictionary<string,string[]> words=new(){
        ["OpenAI"]=["","mini","nano","Enterprise","Studio","Lite","Pocket"],["Google"]=["Ultra","Pro","Flash","Enterprise","Studio","Lite","Nano"],["Anthropic"]=["Opus","Sonnet","Haiku","Enterprise","Studio","Lite","Nano"],
        ["Mistral AI"]=["Large","Medium","Small","Server","Studio","Edge","Edge mini"],["Cohere"]=["Plus","Base","Light","Private","Studio","Lite","Nano"],["AI21"]=["Jumbo","Grande","Mini","Private","Studio","Lite","Nano"],["DeepSeek"]=["Pro","Flash","Lite","Server","Studio","Edge","Nano"],
        ["Meta"]=["","Scout","Mini","Private","Studio","Lite","Lens"],["xAI"]=["","Fast","Mini","Server","Studio","Lite","Nano"]};
    public static string Word(string studio,Tier t)=>words.TryGetValue(studio,out var own)?own[(int)t]:Of(t).Suffix;
}
