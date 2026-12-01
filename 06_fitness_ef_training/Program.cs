using System.Text;
using FitnessEf;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = Encoding.UTF8;

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1. Список клиентов");
    Console.WriteLine("2. Найти клиента по ID");
    Console.WriteLine("3. Поиск по фрагменту фамилии");
    Console.WriteLine("4. Добавить клиента");
    Console.WriteLine("5. Изменить телефон / статус");
    Console.WriteLine("6. Удалить клиента");
    Console.WriteLine("7. Добавить посещение клиенту");
    Console.WriteLine("8. Клиенты с посещениями (Include)");
    Console.WriteLine("9. Статистика и диагностика SQL");
    Console.WriteLine("0. Выход");
    Console.Write("Выбор: ");

    string choice = Console.ReadLine()?.Trim() ?? string.Empty;
    if (choice == "0") break;

    try
    {
        switch (choice)
        {
            case "1": await ListClientsAsync(); break;
            case "2": await FindClientAsync(); break;
            case "3": await SearchClientsAsync(); break;
            case "4": await AddClientAsync(); break;
            case "5": await UpdateClientAsync(); break;
            case "6": await DeleteClientAsync(); break;
            case "7": await AddVisitAsync(); break;
            case "8": await ListClientsWithVisitsAsync(); break;
            case "9": await ShowStatisticsAsync(); break;
            default: Console.WriteLine("Неизвестный пункт меню."); break;
        }
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"Ошибка конфигурации: {ex.Message}");
    }
    catch (DbUpdateException ex)
    {
        Console.WriteLine($"Ошибка БД: {ex.GetBaseException().Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Непредвиденная ошибка: {ex.Message}");
    }
}

static async Task ListClientsAsync()
{
    await using var db = new FitnessContext();
    var clients = await db.Clients
        .AsNoTracking()
        .OrderBy(c => c.LastName)
        .ThenBy(c => c.FirstName)
        .Select(c => new { c.ClientId, c.FirstName, c.LastName, c.Phone, c.Status })
        .ToListAsync();

    foreach (var c in clients)
        Console.WriteLine($"{c.ClientId}: {c.LastName} {c.FirstName} | тел.: {c.Phone ?? "не указан"} | {c.Status}");
}

static async Task FindClientAsync()
{
    Console.Write("ID клиента: ");
    if (!int.TryParse(Console.ReadLine(), out int id) || id <= 0)
    {
        Console.WriteLine("ID должен быть положительным целым числом.");
        return;
    }
    await using var db = new FitnessContext();
    var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.ClientId == id);
    if (client is null)
        Console.WriteLine("Клиент не найден.");
    else
        Console.WriteLine($"{client.ClientId}: {client.FirstName} {client.LastName} ({client.Status})");
}

static async Task SearchClientsAsync()
{
    Console.Write("Фрагмент фамилии: ");
    string term = Console.ReadLine()?.Trim() ?? string.Empty;
    if (term.Length == 0)
    {
        Console.WriteLine("Строка поиска не задана.");
        return;
    }
    await using var db = new FitnessContext();
    var found = await db.Clients
        .AsNoTracking()
        .Where(c => EF.Functions.ILike(c.LastName, $"%{term}%"))
        .OrderBy(c => c.LastName)
        .ToListAsync();

    foreach (var c in found)
        Console.WriteLine($"{c.ClientId}: {c.FirstName} {c.LastName}");
}

static async Task AddClientAsync()
{
    Console.Write("Имя: ");
    string firstName = Console.ReadLine()?.Trim() ?? string.Empty;
    Console.Write("Фамилия: ");
    string lastName = Console.ReadLine()?.Trim() ?? string.Empty;
    if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
    {
        Console.WriteLine("Имя и фамилия обязательны.");
        return;
    }
    Console.Write("Телефон (необязательно): ");
    string? phone = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(phone)) phone = null;

    await using var db = new FitnessContext();
    var client = new Client
    {
        FirstName = firstName,
        LastName = lastName,
        Phone = phone,
        RegistrationDate = DateOnly.FromDateTime(DateTime.Today),
        Status = "active"
    };
    db.Clients.Add(client);
    await db.SaveChangesAsync();
    Console.WriteLine($"Клиент добавлен. ID: {client.ClientId}");
}

static async Task UpdateClientAsync()
{
    Console.Write("ID клиента: ");
    if (!int.TryParse(Console.ReadLine(), out int id) || id <= 0)
    {
        Console.WriteLine("Некорректный ID.");
        return;
    }
    await using var db = new FitnessContext();
    var client = await db.Clients.FirstOrDefaultAsync(c => c.ClientId == id);
    if (client is null)
    {
        Console.WriteLine("Клиент не найден.");
        return;
    }
    Console.Write($"Новый телефон (Enter — оставить '{client.Phone ?? "нет"}'): ");
    string? phone = Console.ReadLine()?.Trim();
    if (!string.IsNullOrEmpty(phone)) client.Phone = phone;

    Console.Write($"Новый статус (Enter — оставить '{client.Status}'): ");
    string? status = Console.ReadLine()?.Trim();
    if (!string.IsNullOrEmpty(status)) client.Status = status;

    await db.SaveChangesAsync();
    Console.WriteLine("Данные клиента обновлены.");
}

static async Task DeleteClientAsync()
{
    Console.Write("ID клиента: ");
    if (!int.TryParse(Console.ReadLine(), out int id) || id <= 0)
    {
        Console.WriteLine("Некорректный ID.");
        return;
    }
    await using var db = new FitnessContext();
    var client = await db.Clients.FindAsync(id);
    if (client is null)
    {
        Console.WriteLine("Клиент не найден.");
        return;
    }
    db.Clients.Remove(client);
    await db.SaveChangesAsync();
    Console.WriteLine("Клиент удалён.");
}

static async Task AddVisitAsync()
{
    Console.Write("ID клиента: ");
    if (!int.TryParse(Console.ReadLine(), out int clientId) || clientId <= 0)
    {
        Console.WriteLine("Некорректный ID.");
        return;
    }
    await using var db = new FitnessContext();
    if (!await db.Clients.AnyAsync(c => c.ClientId == clientId))
    {
        Console.WriteLine("Клиента с таким ID нет.");
        return;
    }
    Console.Write("Заметка к посещению: ");
    string? note = Console.ReadLine()?.Trim();
    db.Visits.Add(new Visit
    {
        ClientId = clientId,
        VisitDate = DateOnly.FromDateTime(DateTime.Today),
        Note = string.IsNullOrEmpty(note) ? null : note
    });
    await db.SaveChangesAsync();
    Console.WriteLine("Посещение сохранено.");
}

static async Task ListClientsWithVisitsAsync()
{
    await using var db = new FitnessContext();
    var clients = await db.Clients
        .AsNoTracking()
        .Include(c => c.Visits)
        .OrderBy(c => c.ClientId)
        .ToListAsync();

    foreach (var c in clients)
    {
        Console.WriteLine($"{c.FirstName} {c.LastName} (посещений: {c.Visits.Count})");
        foreach (var v in c.Visits)
            Console.WriteLine($"  - {v.VisitDate}: {v.Note ?? "без заметки"}");
    }
}

static async Task ShowStatisticsAsync()
{
    await using var db = new FitnessContext();
    int total = await db.Clients.CountAsync();
    int active = await db.Clients.CountAsync(c => c.Status == "active");
    Console.WriteLine($"Всего клиентов: {total}; активных: {active}");

    var query = db.Clients.Where(c => c.Status == "active").OrderBy(c => c.LastName);
    Console.WriteLine("SQL-запрос:\n" + query.ToQueryString());
}
