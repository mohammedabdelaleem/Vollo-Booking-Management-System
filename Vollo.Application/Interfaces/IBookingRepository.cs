
namespace Vollo.Application.Interfaces;
public interface IBookingRepository : IGenericRepository<Booking>{


	public Task UpdateStatus(int bookingId, string status, int VillaNumber=0,CancellationToken cancellationToken=default);
	public Task UpdateStipePaymentIDs(int bookingId, string sessionId=null, string paymentIntentId=null, CancellationToken cancellationToken = default);


}
