using System.Text;
using CinemaAdoNet;

Console.OutputEncoding = Encoding.UTF8;
string cs = Environment.GetEnvironmentVariable("CINEMA_CS")
    ?? "Host=localhost;Port=5432;Database=cinema_training;Username=postgres;Password=postgres";

var service = new CinemaService(cs);
await service.CheckConnectionAsync();

while (true)
{
    Console.WriteLine("\n1. Фильмы\n2. Поиск фильма\n3. Расписание и свободные места\n4. Билеты клиента по email\n5. Регистрация клиента\n6. Купить билет\n0. Выход");
    Console.Write("Выбор: ");
    var choice = Console.ReadLine()?.Trim();
    if (choice == "0") break;

    switch (choice)
    {
        case "1":
            await service.ShowFilmsAsync();
            break;
        case "2":
            Console.Write("Часть названия: ");
            await service.ShowFilmsAsync(Console.ReadLine());
            break;
        case "3":
            await service.ShowScreeningsAsync();
            break;
        case "4":
            Console.Write("Email: ");
            await service.FindCustomerTicketsAsync(Console.ReadLine() ?? "");
            break;
        case "5":
            Console.Write("Имя: "); var fn = Console.ReadLine() ?? "";
            Console.Write("Фамилия: "); var ln = Console.ReadLine() ?? "";
            Console.Write("Email: "); var em = Console.ReadLine() ?? "";
            Console.Write("Телефон: "); var ph = Console.ReadLine() ?? "";
            await service.RegisterCustomerAsync(fn, ln, em, ph);
            break;
        case "6":
            Console.Write("ID сеанса: "); int sid = int.Parse(Console.ReadLine() ?? "0");
            Console.Write("ID клиента: "); int cid = int.Parse(Console.ReadLine() ?? "0");
            Console.Write("Номер места: "); int seat = int.Parse(Console.ReadLine() ?? "0");
            await service.BuyTicketAsync(sid, cid, seat);
            break;
        default:
            Console.WriteLine("Неизвестный пункт.");
            break;
    }
}
