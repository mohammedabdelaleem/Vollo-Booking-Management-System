namespace Vollo.Infrastructure.Repository;
public class AmenityRepository : GenericRepository<Amenity>, IAmenityRepository
{
	private readonly AppDbContext _context;

	public AmenityRepository(AppDbContext context) : base(context)
	{
		this._context = context;
	}

	// custome for this service 



}
