namespace ServerOris.Services;

public interface IEmailService
{
    bool IsValidAddress(string? address);
    string SendHomework(string to);
}
