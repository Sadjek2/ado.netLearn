using Npgsql;

namespace CinemaAdoNet;

public class CinemaService
{
    private readonly string _cs;

    public CinemaService(string connectionString) => _cs = connectionString;

    public async Task<bool> CheckConnectionAsync()
    {
        try
        {
            await using var conn = new NpgsqlConnection(_cs);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT CURRENT_TIMESTAMP", conn);
            var ts = await cmd.ExecuteScalarAsync();
            Console.WriteLine($"Подключение к cinema_training успешно! Время сервера: {ts}");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка подключения: {ex.Message}");
            return false;
        }
    }

    public async Task ShowFilmsAsync(string? titleFilter = null)
    {
        await using var conn = new NpgsqlConnection(_cs);
        await conn.OpenAsync();
        string sql = string.IsNullOrWhiteSpace(titleFilter)
            ? "SELECT film_id, title, genre, duration_minutes, age_rating, release_year FROM films ORDER BY film_id"
            : "SELECT film_id, title, genre, duration_minutes, age_rating, release_year FROM films WHERE title ILIKE @term ORDER BY film_id";

        await using var cmd = new NpgsqlCommand(sql, conn);
        if (!string.IsNullOrWhiteSpace(titleFilter))
            cmd.Parameters.AddWithValue("term", $"%{titleFilter.Trim()}%");

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Console.WriteLine($"[{reader.GetInt32(0)}] {reader.GetString(1)} ({reader.GetString(2)}, {reader.GetInt32(3)} мин, {reader.GetInt32(4)}+, {reader.GetInt32(5)})");
        }
    }

    public async Task ShowScreeningsAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        await using var conn = new NpgsqlConnection(_cs);
        await conn.OpenAsync();
        const string sql = """
            SELECT s.screening_id, f.title, f.genre, s.starts_at, h.hall_name, s.ticket_price, h.seat_count,
                   h.seat_count - COUNT(t.ticket_id) FILTER (WHERE t.status = 'Purchased') AS free_seats
            FROM screenings s
            JOIN films f ON f.film_id = s.film_id
            JOIN halls h ON h.hall_id = s.hall_id
            LEFT JOIN tickets t ON t.screening_id = s.screening_id
            WHERE (@from IS NULL OR s.starts_at >= @from)
              AND (@to IS NULL OR s.starts_at <= @to)
            GROUP BY s.screening_id, f.title, f.genre, s.starts_at, h.hall_name, s.ticket_price, h.seat_count
            ORDER BY s.starts_at;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("from", (object?)fromDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("to", (object?)toDate ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Console.WriteLine($"Сеанс #{reader.GetInt32(0)}: {reader.GetString(1)} ({reader.GetString(2)}) | {reader.GetDateTime(3):g} | Зал: {reader.GetString(4)} | Цена: {reader.GetDecimal(5):F2} | Свободно: {reader.GetInt64(7)}/{reader.GetInt32(6)}");
        }
    }

    public async Task FindCustomerTicketsAsync(string email)
    {
        await using var conn = new NpgsqlConnection(_cs);
        await conn.OpenAsync();

        await using var findCmd = new NpgsqlCommand("SELECT customer_id, first_name, last_name FROM customers WHERE email = @email", conn);
        findCmd.Parameters.AddWithValue("email", email.Trim());

        int? customerId = null;
        string fullName = "";
        await using (var r = await findCmd.ExecuteReaderAsync())
        {
            if (await r.ReadAsync())
            {
                customerId = r.GetInt32(0);
                fullName = $"{r.GetString(1)} {r.GetString(2)}";
            }
        }
        if (customerId is null)
        {
            Console.WriteLine("Клиент с таким email не найден.");
            return;
        }

        Console.WriteLine($"Клиент: {fullName} (id={customerId})");
        const string sql = """
            SELECT f.title, s.starts_at, h.hall_name, st.seat_number, s.ticket_price, t.status
            FROM tickets t
            JOIN screenings s ON s.screening_id = t.screening_id
            JOIN films f ON f.film_id = s.film_id
            JOIN halls h ON h.hall_id = t.hall_id
            JOIN seats st ON st.seat_id = t.seat_id
            WHERE t.customer_id = @cid
            ORDER BY s.starts_at;
            """;
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("cid", customerId.Value);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            Console.WriteLine($"  • {reader.GetString(0)} | {reader.GetDateTime(1):g} | {reader.GetString(2)} | место {reader.GetInt32(3)} | {reader.GetDecimal(4):F2} | {reader.GetString(5)}");
        }
    }

    public async Task RegisterCustomerAsync(string firstName, string lastName, string email, string phone)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email))
        {
            Console.WriteLine("Имя, фамилия и email обязательны.");
            return;
        }
        await using var conn = new NpgsqlConnection(_cs);
        await conn.OpenAsync();
        try
        {
            const string sql = """
                INSERT INTO customers (first_name, last_name, email, phone)
                VALUES (@fn, @ln, @em, @ph)
                RETURNING customer_id;
                """;
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("fn", firstName.Trim());
            cmd.Parameters.AddWithValue("ln", lastName.Trim());
            cmd.Parameters.AddWithValue("em", email.Trim());
            cmd.Parameters.AddWithValue("ph", phone.Trim());
            var id = await cmd.ExecuteScalarAsync();
            Console.WriteLine($"Клиент зарегистрирован, customer_id = {id}");
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            Console.WriteLine("Ошибка: клиент с таким email уже существует.");
        }
    }

    public async Task BuyTicketAsync(int screeningId, int customerId, int seatNumber)
    {
        await using var conn = new NpgsqlConnection(_cs);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            int? hallId = null;
            await using (var sCmd = new NpgsqlCommand("SELECT hall_id FROM screenings WHERE screening_id = @sid", conn, tx))
            {
                sCmd.Parameters.AddWithValue("sid", screeningId);
                var res = await sCmd.ExecuteScalarAsync();
                if (res is int h) hallId = h;
            }
            if (hallId is null)
            {
                Console.WriteLine("Сеанс не найден.");
                await tx.RollbackAsync();
                return;
            }

            await using (var cCmd = new NpgsqlCommand("SELECT 1 FROM customers WHERE customer_id = @cid", conn, tx))
            {
                cCmd.Parameters.AddWithValue("cid", customerId);
                if (await cCmd.ExecuteScalarAsync() is null)
                {
                    Console.WriteLine("Клиент не найден.");
                    await tx.RollbackAsync();
                    return;
                }
            }

            int? seatId = null;
            await using (var stCmd = new NpgsqlCommand("SELECT seat_id FROM seats WHERE hall_id = @hid AND seat_number = @num", conn, tx))
            {
                stCmd.Parameters.AddWithValue("hid", hallId.Value);
                stCmd.Parameters.AddWithValue("num", seatNumber);
                var res = await stCmd.ExecuteScalarAsync();
                if (res is int st) seatId = st;
            }
            if (seatId is null)
            {
                Console.WriteLine("Место с таким номером отсутствует в зале.");
                await tx.RollbackAsync();
                return;
            }

            await using (var chkCmd = new NpgsqlCommand("SELECT 1 FROM tickets WHERE screening_id = @sid AND seat_id = @stid AND status = 'Purchased'", conn, tx))
            {
                chkCmd.Parameters.AddWithValue("sid", screeningId);
                chkCmd.Parameters.AddWithValue("stid", seatId.Value);
                if (await chkCmd.ExecuteScalarAsync() is not null)
                {
                    Console.WriteLine("Это место уже занято.");
                    await tx.RollbackAsync();
                    return;
                }
            }

            const string ins = """
                INSERT INTO tickets (screening_id, hall_id, seat_id, customer_id, status, purchased_at)
                VALUES (@sid, @hid, @stid, @cid, 'Purchased', CURRENT_TIMESTAMP)
                RETURNING ticket_id;
                """;
            await using var insCmd = new NpgsqlCommand(ins, conn, tx);
            insCmd.Parameters.AddWithValue("sid", screeningId);
            insCmd.Parameters.AddWithValue("hid", hallId.Value);
            insCmd.Parameters.AddWithValue("stid", seatId.Value);
            insCmd.Parameters.AddWithValue("cid", customerId);
            var ticketId = await insCmd.ExecuteScalarAsync();

            await tx.CommitAsync();
            Console.WriteLine($"Билет успешно оформлен! ticket_id = {ticketId}");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            Console.WriteLine($"Ошибка покупки билета: {ex.Message}");
        }
    }
}
