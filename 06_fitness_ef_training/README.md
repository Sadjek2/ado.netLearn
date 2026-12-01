# FitnessEf — Практическая работа по EF Core + PostgreSQL

**Студент:** Зыков  
**Учебная база:** `FitnessEfTraining`  
**Переменная окружения:** `FITNESS_EF_CONNECTION`

## Задания
1. Подготовка окружения и создание проекта (`Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`)
2. Модель `Client` и контекст `FitnessContext` (Fluent API)
3. Миграция `InitialCreate` и первичная база
4. Чтение, сортировка и проекция (`ToListAsync`, `OrderBy`, `Select`)
5. Фильтрация, поиск и агрегаты (`Where`, `FindAsync`, `CountAsync`, `AnyAsync`, пагинация)
6. Добавление записей и проверка ввода (`Add`, `SaveChangesAsync`, `DbUpdateException`)
7. Изменение и удаление отслеживаемых сущностей
8. `NULL`, типы данных и Fluent API
9. Связь один-ко-многим `Client — Visit` и `Include`
10. Миграции и подключение к существующей базе (`scaffold`)
11. Ошибки, `async`, `AsNoTracking` и диагностика `ToQueryString()`
12. Итоговое консольное CRUD-приложение
