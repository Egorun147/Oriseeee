using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using ServerOris.Framework.Attributes;

namespace ServerOris.Controllers;

[HttpController("home-work")]
public class HomeworkController
{
    [Get("send")]
    public string Send(string? to)
    {
        if (string.IsNullOrWhiteSpace(to) ||
            !MailboxAddress.TryParse(to, out var recipient))
        {
            return "Укажи корректную почту через ?to=адрес";
        }

        string from = "svechnikovoris@mail.ru";
        string fullName = "Свечников Егор Алексеевич";
        string group = "11-541";
        string zipPath = @"D:\Oris\HOMEWORK_5.zip";
        
        if (!File.Exists(zipPath))
            return "ZIP-архив проекта не найден";

        try
        {
            string passwordPath = @"D:\orispochta.txt";

            if (!File.Exists(passwordPath))
                return "Не найден файл с паролем.";

            string password = File.ReadAllText(passwordPath).Trim();

            if (string.IsNullOrWhiteSpace(password))
                return "Файл с паролем пуст.";
            using var message = new MimeMessage();

            message.From.Add(new MailboxAddress(fullName, from));
            message.To.Add(recipient);
            message.Subject = "Домашнее задание";

            var body = new BodyBuilder
            {
                TextBody = $"Группа: {group}\nФИО: {fullName}"
            };

            body.Attachments.Add(zipPath);
            message.Body = body.ToMessageBody();

            using var client = new SmtpClient();
            
            client.CheckCertificateRevocation = false;
            client.Connect(
                "smtp.mail.ru",
                465,
                SecureSocketOptions.SslOnConnect);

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