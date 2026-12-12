# «Цербер» — вики по настольной игре

Семестровая работа по ОРИС. Сайт-вики по настольной игре «Цербер»: правила по разделам, справочник карт
с AJAX-поиском, страницы карт, дополнения, регистрация и вход, админка с WYSIWYG-редактором.

Всё написано на собственном стеке из домашних заданий: HTTP-сервер на `HttpListener`, свой шаблонизатор и своя ORM
поверх PostgreSQL. ASP.NET, EF и jQuery не используются. Единственная JS-библиотека — Quill 1.3.7 (редактор в админке, с cdnjs).

## Стек

- .NET 10, C#
- `MiniHttpServer.Framework` — сервер, маршрутизация, фабрики контроллеров, cookie-сессии, `[Authorize(Role = ...)]`, страницы ошибок
- `MiniHttpServer.HtmlTemplating` — шаблонизатор (`${...}`, `$if/$else/$endif`, `$foreach/$endfor`)
- `MiniHttpServer.ORM` — ORM на Npgsql: CRUD, `FindAsync`, `WhereAsync`, `SearchAsync` (ILIKE), `LoadRelatedByIdsAsync` и `IncludeAsync` (связанные сущности), атрибуты валидации
- PostgreSQL 17 (Docker) / любой локальный PostgreSQL
- MSTest

## Структура

```
Cerberus.sln
├─ Cerberus.Web/                      приложение
│  ├─ Controllers/                    Home, Rules, Cards, Expansions, Auth, Admin
│  ├─ Services/                       валидация и логика (AuthService, CardService, RuleService, HtmlSanitizer)
│  ├─ Repositories/                   небольшие интерфейсы и репозитории поверх IOrmContext
│  ├─ Models/                         User, Expansion, Card, RuleSection (с атрибутами валидации)
│  ├─ Templates/                      Layout.html (общее меню), Error.html, страницы
│  ├─ static/                         css, js (валидация форм, AJAX-поиск, счётчик символов), картинки карт
│  ├─ data/                           cerberus_cards.csv / .json (иконки эффектов карт)
│  ├─ Database/init.sql               схема + начальные данные
│  └─ Settings.json
├─ MiniHttpServer.Framework/ (+ .UnitTests)
├─ MiniHttpServer.HtmlTemplating/ (+ .UnitTests)
├─ MiniHttpServer.ORM/ (+ .UnitTests)
├─ Cerberus.Web.UnitTests/            тесты сервисов на фейковых репозиториях
├─ Dockerfile
└─ docker-compose.yml
```

Сервисы проверяют ввод и выполняют операции сайта. Для простого чтения контроллер может обратиться к репозиторию напрямую.
В `Program.cs` явно создаются зависимости и регистрируются фабрики контроллеров. `ServiceContainer` вызывает нужную фабрику для каждого запроса.

## База данных

4 таблицы, связь карт и дополнений с `ON DELETE CASCADE`:

| Таблица        | Поля                                                                                         |
|----------------|----------------------------------------------------------------------------------------------|
| `Users`        | Login, Email, PasswordHash (PBKDF2-SHA256), Role, CreatedAt                                  |
| `Expansions`   | Name, Year, Description                                                                      |
| `Cards`        | Name, Kind, Copies, SimpleEffect, Cost, AdvancedEffect, ImageUrl, Description (HTML), ExpansionId → Expansions |
| `RuleSections` | Title, Content (HTML), SortOrder                                                             |

`Database/init.sql` создаёт таблицы и заполняет их: 2 дополнения, 26 карт, 7 разделов правил и 2 пользователя.

## Запуск через Docker (одна команда)

```
docker compose up --build
```

Сайт: http://localhost:8080. PostgreSQL снаружи доступен на `localhost:5433` (postgres / postgres, база `cerberusdb`).
`init.sql` выполняется автоматически при первом создании тома. Чтобы пересоздать базу с нуля:

```
docker compose down -v
docker compose up --build
```

## Запуск без Docker (Rider)

1. Нужен PostgreSQL. Проще всего поднять только базу из compose: `docker compose up -d postgres` (порт 5433).
   Либо создать базу `cerberusdb` в своём PostgreSQL и выполнить скрипт:
   `psql -U postgres -d cerberusdb -f Cerberus.Web/Database/init.sql`
2. Проверить строку подключения в `Cerberus.Web/Settings.json` (по умолчанию `localhost:5433`, postgres / postgres).
3. Открыть `Cerberus.sln` в Rider и запустить проект `Cerberus.Web`.
4. Открыть http://localhost:2323. Остановить сервер — `exit` в консоли или Ctrl+C.

Настройки можно переопределить переменными окружения:

| Переменная                   | Что задаёт                                   |
|------------------------------|----------------------------------------------|
| `ConnectionStrings__Default` | строка подключения к PostgreSQL              |
| `Server__Host`               | хост (`localhost`, в Docker — `+`)           |
| `Server__Port`               | порт                                         |

Хэш пароля для нового пользователя: `dotnet run --project Cerberus.Web -- --hash МойПароль1`.

## Учётные записи

| Логин     | Пароль     | Роль  |
|-----------|------------|-------|
| `admin`   | `admin123` | admin |
| `student` | `test123`  | user  |

## Маршруты

| Маршрут                                    | Что делает                                                   |
|--------------------------------------------|--------------------------------------------------------------|
| `/`                                        | главная: об игре и ссылки на разделы                         |
| `/rules/list`, `/rules/list#rule-1`         | правила на одной странице и ссылка на раздел                 |
| `/board`                                   | части игрового поля                                          |
| `/cards/list?q=&kind=`                     | справочник карт, фильтр по типу, поиск без перезагрузки      |
| `/cards/search?q=&kind=`                   | JSON для AJAX-поиска                                         |
| `/cards/view?id=`                          | сведения о карте и её эффектах                               |
| `/expansions/list`, `/expansions/view?id=` | дополнения и их карты                                        |
| `/auth/login`, `/auth/register`, `/auth/logout` | вход, регистрация, выход                                |
| `/admin`                                   | админка `[Authorize(Role = "admin")]`                        |
| `/admin/rules`, `/admin/rule-edit?id=`     | CRUD разделов правил (Quill)                                 |
| `/admin/cards`, `/admin/card-edit?id=`     | CRUD карт (статья о карте — в Quill)                         |
| `/admin/users`                             | пользователи                                                 |

Без входа защищённые страницы перенаправляют на `/auth/login?returnUrl=...`, без нужной роли — страница 403.

## Формы и валидация

В проекте есть формы входа, регистрации, поиска карт, редактирования карты и раздела правил. Проверка форм
работает в браузере (`static/js/validation.js`) и на сервере. При ошибке ввода поля сохраняют данные, рядом
появляются сообщения. В форме редактирования карты счётчик показывает остаток символов для усиленного эффекта.

Регулярные выражения (`Services/ValidationPatterns.cs`, те же — в атрибутах `data-pattern`):

- логин: `^[a-zA-Z0-9_]{3,20}$`
- email: `^[^\s@<>"']{1,64}@[A-Za-z0-9.-]{1,180}\.[A-Za-z]{2,24}$`
- пароль: `^(?=.*[A-Za-z])(?=.*\d)[A-Za-z\d]{6,64}$` — латинские буквы и цифры, от 6 символов
- путь к картинке карты: `^(/[A-Za-z0-9_\-./]*)?$`

HTML разделов правил и статей о картах очищается на сервере (`HtmlSanitizer`): удаляются `script`, `iframe`, `style`,
обработчики `on*`, ссылки `javascript:`. Всё остальное выводится с HTML-экранированием.

## Надёжность

- Любая ошибка обрабатывается в `ControllerHandler`: 400 (мусор в параметрах), 401→редирект на вход, 403, 404,
  500 (исключение или ошибка шаблона), 503 (база недоступна). Ответ — страница `Templates/Error.html` со ссылкой «На главную».
  Если сломан сам шаблон ошибки, отдаётся встроенная HTML-страница.
- Каждый запрос обрабатывается в отдельной задаче, исключения не роняют цикл приёма запросов.
- Все значения в SQL передаются параметрами; имена таблиц и колонок проверяются регуляркой.

## Тесты

```
dotnet test Cerberus.sln
```

База для тестов не нужна. Покрыто: маршрутизация, авторизация и роли, коды ошибок (в том числе через настоящий
`HttpListener` на свободном порту), сессии, хэширование паролей, фабрики контроллеров; ORM — SQL-билдер, поиск ILIKE,
загрузка связанных сущностей, валидация; шаблонизатор; сервисы — регулярки регистрации, карты, правила, санитайзер.

Интеграционный тест ORM на настоящей базе запускается, если задана переменная `ORIS_TEST_DB`
(например `Host=localhost;Port=5433;Database=cerberusdb;Username=postgres;Password=postgres`), иначе он пропускается.
