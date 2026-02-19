using Mapster;
using Microsoft.EntityFrameworkCore;
using Vollo.Application.Interfaces;
using Vollo.Domain.Entities;
using Vollo.Infrastructure.Persistance;

namespace Vollo.Infrastructure.Repository;
public class VillaNumberRepository : GenericRepository<VillaNumber>, IVillaNumberRepository
{
	private readonly AppDbContext _context ;

	public VillaNumberRepository(AppDbContext context):base(context)
	{
		this._context = context;
	}

	// custome for this service 


	// because of no identity id
	public async Task SaveAsyncV2(VillaNumber entity, bool exists, string username, CancellationToken cancellationToken = default)
	{
		if (!exists)
		{
			entity.CreatedDate = DateTime.UtcNow;
			entity.CreatedBy = username;
			await _context.VillaNumbers.AddAsync(entity, cancellationToken);
		}
		else
		{
			var entityDb = await _context.VillaNumbers.FirstOrDefaultAsync(x => x.VillaNo == entity.VillaNo, cancellationToken);

			if (entityDb is null)
				throw new InvalidOperationException($"Entity with Id {entity.VillaNo} not found.");


			entity.Adapt(entityDb);

			entityDb.UpdatedDate = DateTime.UtcNow;
			entityDb.UpdatedBy = username;

		}
	}


}
