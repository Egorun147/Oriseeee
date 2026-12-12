using System.Net;
using System.Runtime.InteropServices;
using Cerberus.Web.Controllers;
using Cerberus.Web.Repositories;
using Cerberus.Web.Services;
using MiniHttpServer.Framework;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.ORM;

var passwordHasher = new Pbkdf2PasswordHasher();
if (args.Length == 2 && args[0] == "--hash")
{
    Console.WriteLine(passwordHasher.Hash(args[1]));
    return 0;
}

Settings settings = Settings.Load();
if (string.IsNullOrWhiteSpace(settings.ConnectionString))
{
    Console.WriteLine("Не задана строка подключения (Settings.json или ConnectionStrings__Default)");
    return 1;
}

var sessions = new InMemorySessionService();
var orm = new OrmContext(settings.ConnectionString);
var users = new UserRepository(orm);
var expansions = new ExpansionRepository(orm);
var cards = new CardRepository(orm);
var rules = new RuleSectionRepository(orm);

var authService = new AuthService(users, passwordHasher);
var cardService = new CardService(cards, expansions, new JsonCardIconProvider());
var ruleService = new RuleService(rules);
var heroActions = new JsonHeroActionProvider();

var controllers = new ServiceContainer();
controllers.Register(() => new HomeController());
controllers.Register(() => new BoardController());
controllers.Register(() => new AuthController(authService));
controllers.Register(() => new CardsController(cardService, heroActions));
controllers.Register(() => new RulesController(ruleService));
controllers.Register(() => new ExpansionsController(expansions, cardService));
controllers.Register(() => new AdminController(ruleService, cardService, users, expansions));

string urlPrefix = settings.BuildUrlPrefix();
var handler = new ControllerHandler(typeof(Program).Assembly, controllers, sessions);
var server = new HttpServer(urlPrefix, handler);

try
{
    server.Start();
}
catch (HttpListenerException exception)
{
    Console.WriteLine($"Не удалось запустить сервер на {urlPrefix}: {exception.Message}");
    Console.WriteLine("Проверьте, что порт свободен. Для Host \"+\" на Windows нужны права администратора (или используйте localhost).");
    return 1;
}

string browserUrl = urlPrefix.Replace("://+", "://localhost").Replace("://*", "://localhost");
Console.WriteLine("Сайт «Цербер» работает: " + browserUrl);

await RunUntilStoppedAsync(server);
return 0;

static async Task RunUntilStoppedAsync(HttpServer server)
{
    var stopSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    Console.CancelKeyPress += OnCancelKeyPress;
    AppDomain.CurrentDomain.ProcessExit += OnProcessExit;

    using PosixSignalRegistration? dockerStop = RegisterDockerStop();
    if (!Console.IsInputRedirected)
    {
        Console.WriteLine("Для остановки введите exit или нажмите Ctrl+C");
        _ = Task.Run(WaitForExitCommand);
    }

    Task listenTask = server.ListenAsync();
    try
    {
        await Task.WhenAny(stopSignal.Task, listenTask);
    }
    finally
    {
        server.Stop();
        Console.CancelKeyPress -= OnCancelKeyPress;
        AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;
    }

    await listenTask;

    void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs eventArgs)
    {
        eventArgs.Cancel = true;
        stopSignal.TrySetResult();
    }

    void OnProcessExit(object? sender, EventArgs eventArgs)
    {
        stopSignal.TrySetResult();
    }

    PosixSignalRegistration? RegisterDockerStop()
    {
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        return PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnDockerStop);
    }

    void OnDockerStop(PosixSignalContext context)
    {
        context.Cancel = true;
        stopSignal.TrySetResult();
    }

    void WaitForExitCommand()
    {
        string? command = Console.ReadLine();
        while (command != null)
        {
            if (command.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                stopSignal.TrySetResult();
                return;
            }

            command = Console.ReadLine();
        }
    }
}

public partial class Program
{
}
