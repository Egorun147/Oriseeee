ДЗ 9. HTTP сервер с шаблонизатором и своей ORM для PostgreSQL.

Проекты:
ServerOris - сам сервер (контроллеры, модели, шаблоны)
MiniTemplateEngine - шаблонизатор
ServerOris.ORM - ORM
ServerOris.Tests, MiniTemplateEngine.Tests, ServerOris.ORM.Tests - тесты

Запуск:
1. docker compose up -d (база поднимается на порту 5433, таблицы создаются из ServerOris/Database/init.sql)
2. запустить ServerOris
3. открыть http://127.0.0.1:2323/user/list или http://127.0.0.1:2323/product/list

Тесты:
dotnet test

Тесты ORM с базой запускаются только если задана переменная ORIS_TEST_DB, например
Host=localhost;Port=5433;Database=orisdb;Username=postgres;Password=postgres
