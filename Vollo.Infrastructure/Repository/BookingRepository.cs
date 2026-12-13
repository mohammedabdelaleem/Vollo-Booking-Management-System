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

      // Saving Stripe's ids is NOT proof of payment. This method runs when checkout is
      // created, before the guest has paid, so it no longer marks the booking as paid.
      // MarkAsPaid below does that. #LEARN-06
      if (!string.IsNullOrEmpty(paymentIntentId))
        bookingDb.StripePaymentIntentId = paymentIntentId;

    }
  }


  public async Task AssignRoom(int bookingId, int villaNumber, CancellationToken cancellationToken = default)
  {
    if (await _context.Bookings.FirstOrDefaultAsync(x => x.Id == bookingId, cancellationToken) is { } bookingDb)
      bookingDb.VillaNumber = villaNumber;
  }


  // One method, one meaning: "the money arrived". #LEARN-06
  public async Task MarkAsPaid(int bookingId, string? paymentIntentId, CancellationToken cancellationToken = default)
  {
    if (await _context.Bookings.FirstOrDefaultAsync(x => x.Id == bookingId, cancellationToken) is { } bookingDb)
    {
      if (!string.IsNullOrEmpty(paymentIntentId))
        bookingDb.StripePaymentIntentId = paymentIntentId;

      bookingDb.IsPaymentSuccessful = true;
      bookingDb.PaymentDate = DateTime.UtcNow;
    }
  }


}
