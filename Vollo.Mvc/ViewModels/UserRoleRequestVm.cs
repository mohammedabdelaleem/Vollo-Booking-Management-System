using System.Runtime.InteropServices;

namespace Vollo.Mvc.ViewModels;

public class UserRoleRequestVm
{
	[Required]
	[Display(Name = "User Id")]
	public string UserId { get; set; }


	[Required]
	[Display(Name = "Role Name")]
	public string RoleName { get; set; }

}
