
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Vollo.Domain.Entities;

public class ApplicationUser : IdentityUser
{
	public ApplicationUser()
	{
		Id = Guid.CreateVersion7().ToString();
		ConcurrencyStamp = Guid.CreateVersion7().ToString();
	}
	[Required, MaxLength(300)]
	[Display(Name = "Full Name")]
	public string FullName { get; set; } = string.Empty;


	[Display(Name = "Image Name")]
	public string ImageName { get; set; } = string.Empty;

	public bool IsDisabled { get; set; }

	public DateTime CreatedAt { get; set; }
}
