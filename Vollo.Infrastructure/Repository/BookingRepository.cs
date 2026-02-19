namespace Vollo.Infrastructure.Repository;

public class BookingRepository : GenericRepository<Booking>, IBookingRepository
{
  private readonly AppDbContext _context;

  public BookingRepository(AppDbContext context) : base(context)
  {
    this._context = context;
  }

  // custome for this service
  public async Task UpdateStatus(int bookingId, string status, int villaNumber = 0, CancellationToken cancellationToken = default)
  {

    if (await _context.Bookings.FirstOrDefaultAsync(x => x.Id == bookingId, cancellationToken) is { } bookingDb)
    {
      bookingDb.Status = status;

      // user came to the place and checked in 
      if (status == SharedData.Status.CheckedIn)
      {
        bookingDb.ActualCheckInDate = DateTime.UtcNow;

        if(villaNumber !=0)
          bookingDb.VillaNumber = villaNumber;
      }


      // 
      if (status == SharedData.Status.Completed)
        bookingDb.ActualCheckOutDate = DateTime.UtcNow;
    }
  }


  public async Task UpdateStipePaymentIDs(int bookingId, string sessionId = null, string paymentIntentId = null, CancellationToken cancellationToken = default)
  {
    if (await _context.Bookings.FirstOrDefaultAsync(x => x.Id == bookingId, cancellationToken) is { } bookingDb)
    {
      if (!string.IsNullOrEmpty(sessionId))
        bookingDb.StripeSessionId = sessionId;

      if (!string.IsNullOrEmpty(paymentIntentId))
      {
        bookingDb.StripePaymentIntentId = paymentIntentId;
        bookingDb.PaymentDate = DateTime.UtcNow;
        bookingDb.IsPaymentSuccessful = true;
      }

    }
  }


}
