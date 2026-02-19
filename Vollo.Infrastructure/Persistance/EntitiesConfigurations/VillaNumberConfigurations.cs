using Vollo.Domain.Entities;

namespace Vollo.Infrastructure.Persistance.EntitiesConfigurations;

public class VillaNumberConfigurations : IEntityTypeConfiguration<VillaNumber>
{
	public void Configure(EntityTypeBuilder<VillaNumber> builder)
	{
		builder.HasKey(x=>new { x.VillaNo, x.VillaId });
	}


};
