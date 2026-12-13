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
			// BUG - A "composite key" is TWO columns together: (VillaNo, VillaId). See
			// VillaNumberConfigurations. Searching by VillaNo alone can return another
			// villa's room, so always search with the whole key. #LEARN-08
			var entityDb = await _context.VillaNumbers.FirstOrDefaultAsync(
				x => x.VillaNo == entity.VillaNo && x.VillaId == entity.VillaId, cancellationToken);

			if (entityDb is null)
				throw new InvalidOperationException($"Entity with Id {entity.VillaNo} not found.");


			// Copy only the editable columns. Adapt() copied everything, including the key
			// and the Created... columns, with whatever the form sent. #LEARN-08
			entityDb.SpecialDetails = entity.SpecialDetails;
			entityDb.IsAvailable = entity.IsAvailable;

			entityDb.UpdatedDate = DateTime.UtcNow;
			entityDb.UpdatedBy = username;

		}
	}


}
