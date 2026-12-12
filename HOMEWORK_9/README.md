# ДЗ №9 — своя ORM

Сайт показывает пользователей и товары из PostgreSQL. На обеих страницах можно добавить запись, изменить её и удалить.

## Как запустить

Нужны .NET SDK 10 и Docker Desktop. Из папки `HOMEWORK_9`:

```powershell
docker compose up -d postgres
dotnet run --project ServerOris
```

При первом запуске база `oris_hw9` создаётся на порту 5439 и заполняется примерами из [init.sql](ServerOris/Database/init.sql).

- [Пользователи](http://127.0.0.1:2329/user/list)
- [Товары](http://127.0.0.1:2329/product/list)

## Как это работает

Контроллер передаёт модель в `OrmContext`. `SqlBuilder` собирает SQL и его параметры, а `EntityMapper` превращает строки из базы в объекты C#. Эти же методы работают с пользователями и товарами.

Для показа добавь товар, поменяй цену и удали эту запись. Затем открой [OrmContext.cs](ServerOris.ORM/OrmContext.cs) и [SqlBuilder.cs](ServerOris.ORM/SqlBuilder.cs).

Тесты — `dotnet test ServerOris.sln`. Для тестов на реальной базе задай строку подключения к отдельной тестовой PostgreSQL в `ORIS_TEST_DB`.
