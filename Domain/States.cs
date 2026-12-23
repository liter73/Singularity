namespace Singularity;

// A state where a studio can keep its servers. Tariffs are real averages for industry in 2025 in cents for a kilowatt-hour (EIA),
// temperatures are rounded yearly means. Grid (free megawatts in 2019), Wait (months until the grid is connected) and Build
// (how dear construction is) are the rules of a game.
public record State(string Code,string Name,double Tariff,double Mean,double Grid,int Wait,double Build);
public static class States {
    public static readonly State[] All=[
        new("AL","Алабама",7.73,17.1,85,6,.95),new("AZ","Аризона",8.05,15.7,145,8,1),new("AR","Арканзас",6.69,15.8,55,5,.95),
        new("CA","Калифорния",20.96,15.2,70,12,1.25),new("CO","Колорадо",9.02,7.3,55,7,1.05),new("CT","Коннектикут",18.43,9.4,17,9,1.2),
        new("DE","Делавэр",9.62,12.9,17,7,1.1),new("FL","Флорида",8.91,21.5,100,6,1),new("GA","Джорджия",7.88,17.5,145,6,.95),
        new("ID","Айдахо",7.88,6.9,30,6,1),new("IL","Иллинойс",9.63,11,130,8,1.1),new("IN","Индиана",8.66,10.9,115,6,1),
        new("IA","Айова",7.15,8.8,115,5,1),new("KS","Канзас",8.04,12.4,55,5,.95),new("KY","Кентукки",6.78,13.1,70,5,.95),
        new("LA","Луизиана",6.18,19,100,5,.95),new("ME","Мэн",14.88,5,14,10,1.1),new("MD","Мэриленд",12.52,12.3,45,9,1.1),
        new("MA","Массачусетс",19.04,8.8,25,11,1.25),new("MI","Мичиган",8.51,6.9,70,7,1.05),new("MN","Миннесота",9.31,5.1,55,6,1.05),
        new("MS","Миссисипи",7.28,17.4,55,5,.9),new("MO","Миссури",8.25,12.5,70,5,.98),new("MT","Монтана",7.03,5.9,30,7,1),
        new("NE","Небраска",8.05,9.3,55,5,.97),new("NV","Невада",8.09,9.9,70,6,1.05),new("NH","Нью-Гэмпшир",16.82,6.6,11,9,1.15),
        new("NJ","Нью-Джерси",13.79,11.5,45,10,1.2),new("NM","Нью-Мексико",5.85,11.9,55,7,1),new("NY","Нью-Йорк",9.87,7.4,70,11,1.2),
        new("NC","Северная Каролина",7.79,15,100,6,.95),new("ND","Северная Дакота",7.59,4.7,70,6,1.05),new("OH","Огайо",8.39,10.4,145,7,1),
        new("OK","Оклахома",6.14,15.3,100,5,.93),new("OR","Орегон",8.20,9.1,100,8,1.08),new("PA","Пенсильвания",9.34,9.3,130,8,1.08),
        new("RI","Род-Айленд",21.40,10.1,6,9,1.2),new("SC","Южная Каролина",7.26,16.9,70,6,.95),new("SD","Южная Дакота",8.65,7.3,30,5,1),
        new("TN","Теннесси",6.59,14.2,85,5,.95),new("TX","Техас",6.35,18.3,345,4,.93),new("UT","Юта",8.45,9.2,55,6,1),
        new("VT","Вермонт",12.23,6.1,9,9,1.1),new("VA","Виргиния",9.49,12.8,255,9,1.02),new("WA","Вашингтон",7,9.1,85,8,1.1),
        new("WV","Западная Виргиния",8.11,11,45,6,1),new("WI","Висконсин",8.94,6.2,70,6,1.05),new("WY","Вайоминг",8.65,5.6,55,6,1.02)];
    static readonly Dictionary<string,State> codes=All.ToDictionary(s=>s.Code);
    public static State Get(string code)=>codes[code];
    // Power companies add lines every year, and everybody who builds wants them.
    public static double Grid(State s,int month)=>Math.Round(s.Grid*(1+.12*month/12));
    // The queue to the grid grows: in 2019 it is months, ten years later it is years.
    public static int Wait(State s,int month)=>(int)Math.Round(s.Wait*(1+.09*month/12));
}
