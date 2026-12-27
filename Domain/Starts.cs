namespace Singularity;

// How a campaign begins and what is different in it. The number goes into saves and into the codes of worlds, so new ones are added at the end.
public enum Mode{Usual,Open,Devices,Alone,Late}
// About tells what the campaign is about, Rule what is forbidden or given. From is the month when the player comes.
public record Begin(Mode Mode,string Name,string About,string Rule,int From,long[] Purses);
public static class Starts {
    public static readonly Begin[] All=[
        new(Mode.Usual,"Обычный старт","Январь 2019 года, офис в Калифорнии и один сервер. Всё остальное решаете вы.","Без особых правил.",0,[1_600_000,2_500_000,6_000_000]),
        new(Mode.Open,"Открытая лаборатория","Каждая ваша модель достаётся всем. Зарабатывают на поддержке, своём облаке и на тех, кто строит на ваших моделях.","Модель выходит только с лицензией «С условиями» или «Свободная».",0,[1_600_000,2_500_000,6_000_000]),
        new(Mode.Devices,"Студия устройств","Ваши модели живут в телефонах, ноутбуках, очках и роботах. За ответы никто не платит серверам, но и места там мало.","Облачную модель продавать нельзя, она может только учить маленькие.",0,[1_600_000,2_500_000,6_000_000]),
        new(Mode.Alone,"Без инвесторов","Студия целиком принадлежит основателям и растёт только на то, что сама заработала.","Продать долю нельзя. Место всех студий считают по полной стоимости, а не по доле основателей.",0,[1_200_000,1_600_000,2_500_000]),
        new(Mode.Late,"После ChatGPT","Ноябрь 2022 года. Соперники работают уже почти четыре года, и весь мир только что узнал о чат-ботах.","Партия короче, около часа. Первая модель уже готова к выпуску, денег много, а времени мало.",Dates.At(2022,11),[2_000_000_000,5_000_000_000,10_000_000_000])];
    public static Begin Of(Mode mode)=>All[(int)mode];
}
public sealed partial class World {
    public Mode Mode {get;set;}
    // The rules of a start bind the player, the rivals live as they always do.
    public bool Bound(Studio s,Mode mode)=>Mode==mode&&s.Human;
}
