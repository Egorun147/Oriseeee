# ДЗ №8 — модульные тесты

В проекте проверяются две части своего сервера: обработка HTTP-запросов и HTML-шаблонизатор. Тесты написаны на MSTest.

## Что проверяется

- HTTP: выбор контроллера и метода, чтение параметров, обработка неверного ввода, ответы HTML и JSON.
- Шаблоны: подстановка значений, условия, циклы и ошибки в шаблонах.
- Отдельные интеграционные тесты запускают локальный сервер и проверяют настоящий HTTP-запрос.

## Как запустить

Нужен .NET SDK 10. Из папки `HOMEWORK_8`:

```powershell
dotnet test ServerOris.sln
```

Модульные тесты работают без базы. Интеграции с PostgreSQL пропускаются, если не задана переменная `ORIS_TEST_DB`.

Чтобы открыть сайт, запусти `dotnet run --project ServerOris` и перейди на [127.0.0.1:2323](http://127.0.0.1:2323/).

Для показа открой [FrameworkTests.cs](MiniHttpServer.Framework.UnitTests/FrameworkTests.cs) и [ConditionsAndLoopsTests.cs](MiniHttpServer.HtmlTemplating.UnitTests/ConditionsAndLoopsTests.cs).
