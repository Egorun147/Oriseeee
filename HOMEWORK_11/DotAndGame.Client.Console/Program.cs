using System.Net.Sockets;
using System.Text;
using DotAndGame.Services;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;
string host = "127.0.0.1";
if (args.Length > 0)
{
    host = args[0];
}

Console.WriteLine("Введите имя:");
string? userName = Console.ReadLine();
if (string.IsNullOrWhiteSpace(userName))
{
    Console.Error.WriteLine("Имя не может быть пустым.");
    return 1;
}

using var client = new TcpChatClient();
client.MessageReceived += ShowMessage;

try
{
    await client.ConnectAsync(host, TcpChatClient.Port, userName.Trim());
    Console.WriteLine("Подключено. Введите сообщение и нажмите Enter. Ctrl+C завершает работу.");

    Task receiving = client.ReceiveMessagesAsync();
    // В консоли чтение ввода блокирует поток. Сетевая задача продолжает получать сообщения.
    Task sending = Task.Run(SendMessagesAsync);
    Task finished = await Task.WhenAny(receiving, sending);
    await finished;

    if (finished == receiving)
    {
        Console.WriteLine("Соединение с сервером закрыто.");
    }
}
catch (Exception error) when (error is SocketException || error is IOException || error is ArgumentException)
{
    Console.Error.WriteLine("Ошибка сети: " + error.Message);
    return 1;
}

return 0;

void ShowMessage(string message)
{
    Console.WriteLine(message);
}

async Task SendMessagesAsync()
{
    while (true)
    {
        string? input = Console.ReadLine();
        if (input == null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(input))
        {
            await client.SendMessageAsync(input);
        }
    }
}
