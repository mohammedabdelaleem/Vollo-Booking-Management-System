
namespace Vollo.Mvc.ViewModels;

public class LoginRequestVm
{
	[Required]
	[EmailAddress]
	public string Email { get; set; }

	[Required]
	[RegularExpression(RegexPatterns.Password)]
	public string Password { get; set; }

	
}
