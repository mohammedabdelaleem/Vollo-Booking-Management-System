namespace Vollo.Mvc.ViewModels;

public class ChangePasswordVm
{
	[Required, EmailAddress]
	public string Email { get; set; }


	[Required]
	public string Token { get; set; }

	[Required,Length( 7,40),DataType(DataType.Password),Display(Name ="New Password")]

	public string NewPassword { get; set; }


	[Required,Compare(nameof(NewPassword)), Display(Name = "Confirm New Password")]
	public string ConfirmedPassword { get; set; }
}
