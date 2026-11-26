namespace DemoMVC.Services;

public interface IAppEmailSender
{
    Task SendAsync(string email, string subject, string htmlMessage);
}
