using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace ServerOris.Services;

public class EmailService : IEmailService
{
    private string from = "svechnikovoris@mail.ru";
    private string fullName = "Свечников Егор Алексеевич";
    private string group = "11-541";
    private string zipPath = @"D:\Oris\HOMEWORK_5.zip";
    private string passwordPath = @"D:\orispochta.txt";

    public bool IsValidAddress(string? address)
    {
        return !string.IsNullOrWhiteSpace(address) && MailboxAddress.TryParse(address, out _);
    }

    public string SendHomework(string to)
    {
        if (!File.Exists(zipPath))
            return "ZIP-архив проекта не найден";

        if (!File.Exists(passwordPath))
            return "Не найден файл с паролем.";

        string password = File.ReadAllText(passwordPath).Trim();

        if (string.IsNullOrWhiteSpace(password))
            return "Файл с паролем пуст.";

        try
        {
            using var message = new MimeMessage();

            message.From.Add(new MailboxAddress(fullName, from));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = "Домашнее задание";

            var body = new BodyBuilder
            {
                TextBody = $"Группа: {group}\nФИО: {fullName}"
            };

            body.Attachments.Add(zipPath);
            message.Body = body.ToMessageBody();

            using var client = new SmtpClient();

            client.CheckCertificateRevocation = false;
            client.Connect("smtp.mail.ru", 465, SecureSocketOptions.SslOnConnect);
            client.Authenticate(from, password);
            client.Send(message);
            client.Disconnect(true);

            return "Письмо с домашним заданием отправлено!";
        }
        catch (Exception exception)
        {
            Console.WriteLine("Ошибка SMTP: " + exception.GetType().Name);
            return "Не удалось отправить письмо.";
        }
    }
}
