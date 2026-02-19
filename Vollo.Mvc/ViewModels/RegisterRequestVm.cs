namespace Vollo.Mvc.ViewModels;

public class RegisterRequestVm
{
	[Required, Length(8, 225)]
	public string FullName { get; set; }


	[Required, Length(2, 225), EmailAddress]
	public string Email { get; set; }    // email is the username in my app , if not append the username


	[Required, Length(2, 225)]
	[RegularExpression(RegexPatterns.Password)]
	public string Password { get; set; } // we can recive the confirmed email also , but we will let this to the frontend 


	[Required, Length(2, 225)]
	public string Phone { get; set; }


	[ValidateNever]
	public string Role { get; set; }

	//[Required]
	//public string ImageUrl { get; set; }
}
