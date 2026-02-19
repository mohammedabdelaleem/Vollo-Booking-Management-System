namespace Vollo.Mvc.Services;

public interface IEmailService
{
	Task SendEmailAsync(string toEmail, string subject, string body);
}
