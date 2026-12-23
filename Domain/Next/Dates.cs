using System.Globalization;
namespace Singularity.Next;

// The new rules count whole months from January 2019 to December 2030.
public static class Dates {
    public const int Last=144;
    static readonly string[] Names={"январь","февраль","март","апрель","май","июнь","июль","август","сентябрь","октябрь","ноябрь","декабрь"};
    public static int At(int year,int month)=>(year-2019)*12+month-1;
    public static int Year(int month)=>2019+(int)Math.Floor(month/12d);
    public static string Name(int month)=>Names[(month%12+12)%12]+" "+Year(month);
    // 950, 12 тыс., 3,4 млн, 1,2 млрд, 5 трлн
    public static string Short(double value){
        double v=Math.Abs(value);string sign=value<0?"−":"";
        foreach(var (step,name) in new[]{(1e12," трлн"),(1e9," млрд"),(1e6," млн"),(1e4," тыс.")})if(v>=step*.9995){
            double unit=step==1e4?1e3:step;return sign+Digits(v/unit)+name;
        }
        return sign+Digits(v);
    }
    static string Digits(double v)=>v.ToString(v>=100||v==Math.Floor(v)?"0":v>=10?"0.#":"0.##",CultureInfo.GetCultureInfo("ru-RU"));
}
