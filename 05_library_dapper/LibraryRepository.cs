using Dapper;
using Npgsql;

namespace LibraryDapper;

public class LibraryRepository
{
    private readonly string _cs;
    public LibraryRepository(string connectionString) => _cs = connectionString;

    private NpgsqlConnection Conn() => new(_cs);

    public async Task<int> AddAuthorAsync(Author author)
    {
        using var c = Conn();
        const string sql = """
            INSERT INTO authors (name, country)
            VALUES (@Name, @Country)
            RETURNING id;
            """;
        return await c.ExecuteScalarAsync<int>(sql, author);
    }

    public async Task<int> AddBookAsync(Book book)
    {
        using var c = Conn();
        const string sql = """
            INSERT INTO books (title, year, author_id)
            VALUES (@Title, @Year, @AuthorId)
            RETURNING id;
            """;
        return await c.ExecuteScalarAsync<int>(sql, book);
    }

    // 1. Жанры через QueryMultiple (несколько SELECT в одном запросе)
    public async Task<List<Book>> GetBooksWithGenresAsync()
    {
        using var c = Conn();
        const string sql = """
            SELECT id, title, year, author_id AS AuthorId FROM books ORDER BY id;
            SELECT id, name FROM genres ORDER BY id;
            SELECT book_id AS BookId, genre_id AS GenreId FROM book_genres;
            """;
        using var multi = await c.QueryMultipleAsync(sql);
        var books = (await multi.ReadAsync<Book>()).ToList();
        var genres = (await multi.ReadAsync<Genre>()).ToDictionary(g => g.Id);
        var links = await multi.ReadAsync<BookGenreLink>();

        var bookMap = books.ToDictionary(b => b.Id);
        foreach (var link in links)
        {
            if (bookMap.TryGetValue(link.BookId, out var book) && genres.TryGetValue(link.GenreId, out var genre))
                book.Genres.Add(genre);
        }
        return books;
    }

    // 2. Поиск по title через ILIKE
    public async Task<IEnumerable<Book>> SearchBooksAsync(string term)
    {
        using var c = Conn();
        const string sql = "SELECT id, title, year, author_id AS AuthorId FROM books WHERE title ILIKE @pattern ORDER BY id";
        return await c.QueryAsync<Book>(sql, new { pattern = $"%{term}%" });
    }

    // 3. Пагинация с LIMIT @size OFFSET @offset
    public async Task<IEnumerable<Book>> GetBooksPagedAsync(int page, int pageSize)
    {
        using var c = Conn();
        int offset = Math.Max(0, (page - 1) * pageSize);
        const string sql = "SELECT id, title, year, author_id AS AuthorId FROM books ORDER BY id LIMIT @size OFFSET @offset";
        return await c.QueryAsync<Book>(sql, new { size = pageSize, offset });
    }

    // 4. Транзакция с conn.BeginTransaction()
    public async Task TransferBookAsync(int bookId, int newAuthorId)
    {
        await using var c = Conn();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        try
        {
            int exists = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM authors WHERE id = @newAuthorId", new { newAuthorId }, tx);
            if (exists == 0)
                throw new InvalidOperationException("Новый автор не найден.");

            await c.ExecuteAsync("UPDATE books SET author_id = @newAuthorId WHERE id = @bookId", new { bookId, newAuthorId }, tx);
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // 5. Демонстрация защиты от SQL-инъекции (конкатенация vs параметры)
    public string UnsafeSqlExample(string userInput) =>
        "SELECT * FROM books WHERE title = '" + userInput + "'"; // ОПАСНО: при "' OR '1'='1" вернёт все строки

    public async Task<IEnumerable<Book>> SafeParameterizedQueryAsync(string userInput)
    {
        using var c = Conn();
        return await c.QueryAsync<Book>("SELECT id, title, year, author_id AS AuthorId FROM books WHERE title = @title", new { title = userInput });
    }

    // 6. Вызов хранимой функции PostgreSQL через Dapper
    public async Task<IEnumerable<Book>> GetBooksByAuthorFunctionAsync(int authorId)
    {
        using var c = Conn();
        return await c.QueryAsync<Book>("SELECT id, title, year, author_id AS AuthorId FROM get_books_by_author(@p_author_id)", new { p_author_id = authorId });
    }
}
