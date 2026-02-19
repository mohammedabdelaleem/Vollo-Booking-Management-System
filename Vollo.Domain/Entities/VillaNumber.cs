

namespace Vollo.Domain.Entities;
public class VillaNumber : BaseEntity
{
	[Required,Range(1,999999)]
	public int VillaNo { get; set; } // physical unit number

	[Required]
	public int VillaId { get; set; }

	[MaxLength(200)]
	[Display(Name = "Special Details")]
	public string? SpecialDetails { get; set; }

	[Display(Name = "Is Available")]
	public bool IsAvailable { get; set; } = true;


	// Navigation property
	[ValidateNever]
	public Villa? Villa { get; set; }
}