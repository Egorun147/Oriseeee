# ДЗ №10 — Cookie и сессии

Есть вход, выход и личный кабинет. Пароль проверяется по хэшу PBKDF2. В Cookie хранится ID сессии, а сама сессия хранится на сервере.

## Как запустить

Нужен .NET SDK 10. Из папки `HOMEWORK_10`:

```powershell
dotnet run --project ServerOris
```

Открой [сайт](http://127.0.0.1:2330/). Учебный логин — `student`, пароль — `test123`. Для входа база не нужна. Для страниц пользователей и товаров сначала запусти Docker Desktop и выполни `docker compose up -d postgres`.

## Что проверить

1. Открой [личный кабинет](http://127.0.0.1:2330/user/profile) без входа. Сервер вернёт 401.
2. Войди и после ответа об успешном входе снова открой кабинет. Теперь он доступен.
3. Нажми «Выйти». При следующей попытке открыть кабинет сервер снова вернёт 401.
4. Для проверки обычной Cookie открой `/cookie/set`, `/cookie/get`, `/cookie/delete`, затем ещё раз `/cookie/get`. После удаления значение будет `null`.

В [AuthController.cs](ServerOris/Controllers/AuthController.cs) находятся вход и выход. В [UserSessionService.cs](ServerOris/Services/Authentication/UserSessionService.cs) видно, как создаётся сессия и проверяется её срок.

Тесты — `dotnet test ServerOris.sln`.
