
namespace Vollo.Infrastructure.Persistance.EntitiesConfigurations;

public class VillaConfigurations : IEntityTypeConfiguration<Villa>
{
	public void Configure(EntityTypeBuilder<Villa> builder)
	{
		//builder
		//	.HasMany(v => v.VillaNumbers)
		//	.WithOne(vn => vn.Villa)
		//	.HasForeignKey(vn => vn.VillaId)
		//	.OnDelete(DeleteBehavior.Cascade);

		List<Villa> villas = new() {

			new Villa
			{
				Id = 1,
				Name = "Luxury Beachfront Villa",
				Description = "A stunning beachfront villa with private pool and ocean views.",
				PricePerNight = 1200.00m,
				ImageUrl = "1.jpg",
				Location = "Malibu, California",
				Occupancy = 8,
				Sqft=5,
				CreatedDate = new DateTime(2025, 10, 9),
				CreatedBy = "Admin"
			},
			new Villa
			{
				Id = 2,
				Name = "Mountain View Retreat",
				Description = "Cozy retreat with breathtaking mountain views and outdoor hot tub.",
				PricePerNight = 750.00m,
				ImageUrl = "2.jpg",
				Location = "Aspen, Colorado",
				Occupancy = 6,
				Sqft=5,
				CreatedDate = new DateTime(2025, 10, 9),
				CreatedBy = "Admin"
			},
			new Villa
			{
				Id = 3,
				Name = "Desert Oasis Villa",
				Description = "Modern villa located in the heart of the desert, with private garden and pool.",
				PricePerNight = 950.00m,
				ImageUrl = "3.jpg",
				Location = "Dubai, UAE",
				Occupancy = 10,
				Sqft=5,
				CreatedDate = new DateTime(2025, 10, 9),
				CreatedBy = "Admin"
			},
			new Villa
			{
				Id = 4,
				Name = "Tropical Paradise Villa",
				Description = "A tropical-style villa surrounded by lush greenery and palm trees.",
				PricePerNight = 600.00m,
				ImageUrl = "4.avif",
				Location = "Bali, Indonesia",
				Occupancy = 5,
				Sqft=5,CreatedDate = new DateTime(2025, 10, 9),
				CreatedBy = "Admin"
			},
			new Villa
			{
				Id = 5,
				Name = "City Lights Villa",
				Description = "Elegant villa overlooking the city skyline, perfect for business or leisure stays.",
				PricePerNight = 850.00m,
				ImageUrl = "5.jpg",
				Location = "New York, USA",
				Occupancy = 4,
				Sqft=5,CreatedDate = new DateTime(2025, 10, 9),
				CreatedBy = "Admin"
			}

			};

		builder.HasData(villas);

	}


};
