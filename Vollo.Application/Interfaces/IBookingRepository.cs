
namespace Vollo.Application.Interfaces;
public interface IBookingRepository : IGenericRepository<Booking>{


	public Task UpdateStatus(int bookingId, string status, int VillaNumber=0,CancellationToken cancellationToken=default);
	public Task AssignRoom(int bookingId, int villaNumber, CancellationToken cancellationToken = default);
	// Call this only after Stripe reports the payment as "paid". #LEARN-06
	public Task MarkAsPaid(int bookingId, string? paymentIntentId, CancellationToken cancellationToken = default);
	public Task UpdateStipePaymentIDs(int bookingId, string sessionId=null, string paymentIntentId=null, CancellationToken cancellationToken = default);


}
