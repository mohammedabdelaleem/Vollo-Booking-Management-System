namespace Vollo.Domain.Entities;
public class Amenity : BaseEntity
{
	[Required, MaxLength(100)]
	public string Name { get; set; }

	public string? Description { get; set; }

	public int VillaId { get; set; }

	// Navigation property
	[ValidateNever]
	public Villa Villa { get; set; }
}