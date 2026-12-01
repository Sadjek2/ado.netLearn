# Конспект: Введение в ADO.NET

## 1. Что такое ADO.NET
**ADO.NET** — технология доступа к данным в платформе .NET, позволяющая подключаться к реляционным базам данных (PostgreSQL, MS SQL Server, SQLite и др.), выполнять SQL-запросы, вызывать хранимые процедуры и обрабатывать результаты.

## 2. Два режима работы ADO.NET
1. **Присоединённый режим (Connected):**
   - Подключение к БД открыто на время чтения/записи данных.
   - Основные классы: `Connection` (`NpgsqlConnection`), `Command` (`NpgsqlCommand`), `DataReader` (`NpgsqlDataReader`), `Transaction` (`NpgsqlTransaction`).
   - Плюсы: высокая скорость, минимальный расход памяти (потоковое чтение).
2. **Отсоединённый режим (Disconnected):**
   - Данные загружаются в память (`DataSet`, `DataTable`), после чего соединение закрывается.
   - Основной класс-посредник: `DataAdapter` (`NpgsqlDataAdapter`).
   - Плюсы: меньше нагрузки на соединение с БД при работе с таблицами в памяти.

## 3. Основные объекты и примеры
- `NpgsqlConnection` — управление соединением (`await using var conn = new NpgsqlConnection(cs);`).
- `NpgsqlCommand` — выполнение SQL-команды (`ExecuteReaderAsync`, `ExecuteNonQueryAsync`, `ExecuteScalarAsync`).
- `NpgsqlParameter` — защита от SQL-инъекций (`cmd.Parameters.AddWithValue("id", id)`).
- `NpgsqlDataReader` — построчное чтение результата `SELECT`.
- `NpgsqlTransaction` — атомарное выполнение нескольких операций (`CommitAsync` / `RollbackAsync`).
