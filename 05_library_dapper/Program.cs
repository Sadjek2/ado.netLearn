using System.Text;
using LibraryDapper;

Console.OutputEncoding = Encoding.UTF8;
string cs = Environment.GetEnvironmentVariable("LIBRARY_CS")
    ?? "Host=localhost;Port=5432;Database=library_db;Username=postgres;Password=postgres";

var repo = new LibraryRepository(cs);
Console.WriteLine("Уязвимый SQL при конкатенации: " + repo.UnsafeSqlExample("' OR '1'='1"));

try
{
    var books = await repo.GetBooksWithGenresAsync();
    Console.WriteLine($"Загружено книг: {books.Count}");
    var paged = await repo.GetBooksPagedAsync(1, 5);
    Console.WriteLine($"Страница 1: {paged.Count()} книг");
}
catch (Exception ex)
{
    Console.WriteLine($"Проверьте подключение к PostgreSQL и схему schema.sql: {ex.Message}");
}
