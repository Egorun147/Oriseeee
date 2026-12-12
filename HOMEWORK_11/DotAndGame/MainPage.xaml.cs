using System.Collections.ObjectModel;
using System.Net.Sockets;
using DotAndGame.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly ObservableCollection<string> messages = new ObservableCollection<string>();
    private TcpChatClient? client;
    private bool closing;

    public MainPage()
    {
        InitializeComponent();
        MessagesCollectionView.ItemsSource = messages;
    }

    private async void ConnectButton_Clicked(object? sender, EventArgs args)
    {
        string? userName = UserNameEntry.Text;
        if (string.IsNullOrWhiteSpace(userName))
        {
            await DisplayAlertAsync("Ошибка", "Введите имя пользователя.", "OK");
            return;
        }

        ConnectButton.IsEnabled = false;
        var connection = new TcpChatClient();
        client = connection;
        connection.MessageReceived += OnMessageReceived;

        try
        {
            await connection.ConnectAsync("127.0.0.1", TcpChatClient.Port, userName.Trim());
            if (!closing)
            {
                UserNameLabel.Text = "Пользователь: " + userName.Trim();
                ConnectionStatusLabel.Text = "Подключено";
                LoginLayout.IsVisible = false;
                ChatLayout.IsVisible = true;
                _ = ReceiveAsync(connection);
            }
        }
        catch (Exception error) when (error is SocketException || error is IOException ||
                                      error is ArgumentException || error is ObjectDisposedException)
        {
            CloseConnection();
            if (!closing)
            {
                await DisplayAlertAsync("Ошибка подключения", error.Message, "OK");
            }
        }
        finally
        {
            ConnectButton.IsEnabled = !closing;
        }
    }

    private async void SendButton_Clicked(object? sender, EventArgs args)
    {
        TcpChatClient? connection = client;
        string? message = MessageEntry.Text;
        if (connection == null || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        SendButton.IsEnabled = false;
        try
        {
            await connection.SendMessageAsync(message.Trim());
            MessageEntry.Text = string.Empty;
        }
        catch (Exception error) when (error is SocketException || error is IOException ||
                                      error is ArgumentException || error is ObjectDisposedException)
        {
            if (!closing)
            {
                await DisplayAlertAsync("Ошибка отправки", error.Message, "OK");
            }
        }
        finally
        {
            SendButton.IsEnabled = client != null && !closing;
        }
    }

    private async Task ReceiveAsync(TcpChatClient connection)
    {
        try
        {
            await connection.ReceiveMessagesAsync();
        }
        catch (Exception error) when (error is IOException || error is SocketException ||
                                      error is ObjectDisposedException)
        {
        }
        finally
        {
            CloseConnection();
            if (!closing)
            {
                ConnectionStatusLabel.Text = "Соединение с сервером потеряно.";
                SendButton.IsEnabled = false;
                MessageEntry.IsEnabled = false;
            }
        }
    }

    private void OnMessageReceived(string message)
    {
        // Сетевое событие может прийти из другого потока. Список меняем в потоке интерфейса.
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!closing)
            {
                messages.Add(message);
            }
        });
    }

    internal void OnWindowDestroying(object? sender, EventArgs args)
    {
        closing = true;
        CloseConnection();
    }

    private void CloseConnection()
    {
        if (client != null)
        {
            client.MessageReceived -= OnMessageReceived;
            client.Dispose();
            client = null;
        }
    }
}
