
namespace Vollo.Infrastructure.Persistance.EntitiesConfigurations;

//If EF tries to insert into AspNetUserRoles but the user/role doesn’t exist yet, it may skip or cause migration failure.
public class UserRoleConfigurations : IEntityTypeConfiguration<IdentityUserRole<string>>
{
	public void Configure(EntityTypeBuilder<IdentityUserRole<string>> builder)
	{
		builder.HasData(
		new IdentityUserRole<string>
		{
			UserId = DefaultUsers.AdminId,
			RoleId = DefaultRoles.AdminRoleId
		},
		new IdentityUserRole<string>
		{
			UserId = DefaultUsers.UserId,
			RoleId = DefaultRoles.MemberRoleId
		}

		);
	}
}
