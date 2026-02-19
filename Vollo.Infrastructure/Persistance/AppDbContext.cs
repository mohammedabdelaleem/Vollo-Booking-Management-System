using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Vollo.Infrastructure.Persistance
{
	public class AppDbContext : IdentityDbContext<ApplicationUser>
	{
		public AppDbContext(DbContextOptions<AppDbContext> options)
			: base(options)
		{
		}

		public DbSet<Villa> Villas { get; set; }
		public DbSet<VillaNumber> VillaNumbers { get; set; }
		public DbSet<Amenity> Amenities { get; set; }
        public DbSet<Booking> Bookings { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
		{
			builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

			// change on delete behaviour
			var cascadeFKs = builder.Model
				.GetEntityTypes().SelectMany(e => e.GetForeignKeys())
				.Where(fk => fk.DeleteBehavior == DeleteBehavior.Cascade && !fk.IsOwnership);

			foreach (var relationship in cascadeFKs)
			{
				relationship.DeleteBehavior = DeleteBehavior.Restrict;
			}


			builder.Entity<Villa>()
				.HasMany(v => v.VillaNumbers)
				.WithOne(vn => vn.Villa)
				.HasForeignKey(vn => vn.VillaId)
				.OnDelete(DeleteBehavior.Cascade);

			base.OnModelCreating(builder);
		}
	}
}
