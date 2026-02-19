using Mapster;
using Vollo.Application.Interfaces;
using Vollo.Domain.Entities;
using Vollo.Infrastructure.Persistance;

namespace Vollo.Infrastructure.Repository;
public class VillaRepository :GenericRepository<Villa>, IVillaRepository
{
	private readonly AppDbContext _context ;

	public VillaRepository(AppDbContext context):base(context)
	{
		this._context = context;
	}
	
	// custome for this service 

	public async Task<string> GetImageFileAsync(int id, CancellationToken cancellationToken)
	{
		var item = await GetAsync(x => x.Id == id, cancellationToken: cancellationToken);

		return (item != null && !string.IsNullOrEmpty(item.ImageUrl)) ?
					 item.ImageUrl : "x.png";

	}


}
