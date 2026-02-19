namespace Vollo.Domain.Entities;
public class Villa : BaseEntity
{

	[Required, MaxLength(100)]
	public string Name { get; set; } = string.Empty;

	[Required, MaxLength(500)]
	public string Description { get; set; } = string.Empty;

	[Required]
	[Column(TypeName = "decimal(18,2)")]
	[Display(Name = "Price Per Night")]

	public decimal PricePerNight { get; set; }

	[MaxLength(255)]
	[Display(Name = "Image Url")]
	[ValidateNever]
	public string? ImageUrl { get; set; }

	[MaxLength(100)]
	public string? Location { get; set; }

	public int Occupancy { get; set; }
	public int Sqft { get; set; }

	// Navigation property
	[ValidateNever]
	public ICollection<VillaNumber>? VillaNumbers { get; set; } = [];
	[ValidateNever]
	public ICollection<Amenity>? Amenities { get; set; } = [];

   
    [NotMapped]
    public bool IsAvailable { get; set; } = true;

}