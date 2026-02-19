namespace Vollo.Infrastructure.Repository;

public class UnitOfWork : IUnitOfWork
{
	private readonly AppDbContext _context;

  public DbContext DbContext => _context;
	public IVillaRepository Villa { get; set; }
	public IVillaNumberRepository VillaNumber { get; set; }
	public IAmenityRepository Amenity { get; set; }

    public IBookingRepository Booking { get; set; }


    public UnitOfWork(AppDbContext context)
	{
		_context = context;

		Villa = new VillaRepository(context);
		VillaNumber = new VillaNumberRepository(context);
		Amenity = new AmenityRepository(context);
        Booking = new BookingRepository(context);

    }
    public async Task<int> CompleteAsync(CancellationToken cancellationToken = default)
	{
		return await _context.SaveChangesAsync(cancellationToken);
	}

	public void Dispose()
	{
		_context.Dispose();
	}


}
