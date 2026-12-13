namespace Vollo.Mvc.ViewModels;

public class ChangePasswordVm
{
	[Required, EmailAddress]
	public string Email { get; set; }


	[Required]
	public string Token { get; set; }

	// Same password rule as sign-up. Before, this form said "7 to 40 characters". #LEARN-17
	[Required, StringLength(225), RegularExpression(RegexPatterns.Password,
		ErrorMessage = "Use at least 8 characters, with an uppercase letter, a lowercase letter, a number and a symbol.")]
	[DataType(DataType.Password), Display(Name = "New Password")]

	public string NewPassword { get; set; }


	[Required,Compare(nameof(NewPassword)), Display(Name = "Confirm New Password")]
	public string ConfirmedPassword { get; set; }
}
