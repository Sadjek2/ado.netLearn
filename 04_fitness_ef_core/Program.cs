using System.Text;
using FitnessEfCore;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = Encoding.UTF8;
string cs = Environment.GetEnvironmentVariable("FITNES_CS")
    ?? "Host=localhost;Port=5432;Database=Fitnes;Username=postgres;Password=postgres";

using var db = new FitnessContext(cs);

Console.WriteLine("1. Все клиенты:");
var allClients = await db.Clients.AsNoTracking().OrderBy(c => c.ClientId).ToListAsync();
foreach (var c in allClients)
{
    Console.WriteLine($"ID={c.ClientId}: {c.FirstName} {c.LastName} | Статус: {c.Status}");
}

Console.WriteLine("\n2. Активные клиенты (по фамилии):");
var activeClients = await db.Clients
    .AsNoTracking()
    .Where(c => c.Status.ToLower() == "active" || c.Status.ToLower() == "активный")
    .OrderBy(c => c.LastName)
    .ToListAsync();
foreach (var c in activeClients)
{
    Console.WriteLine($"ID={c.ClientId}: {c.LastName} {c.FirstName} | Статус: {c.Status}");
}

Console.Write("\n3. Введите ID клиента для поиска: ");
if (int.TryParse(Console.ReadLine(), out int searchId))
{
    var found = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.ClientId == searchId);
    if (found is null)
        Console.WriteLine($"Клиент с ID={searchId} не найден.");
    else
        Console.WriteLine($"Найден: ID={found.ClientId}, {found.FirstName} {found.LastName}, статус: {found.Status}");
}
else
{
    Console.WriteLine("Некорректный ID.");
}
