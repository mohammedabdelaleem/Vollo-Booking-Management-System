using Stripe.Checkout;

namespace Vollo.Mvc.Services;

public interface IBookingPayments
{
	Task ApplySessionAsync(Booking booking, Session session, CancellationToken cancellationToken = default);
	Task<bool> TryCloseCheckoutAsync(string? sessionId, CancellationToken cancellationToken = default);
}

// DESIGN - Two things can tell us a guest paid: the success page and the Stripe webhook.
// Both call this one service, so the rule is written (and fixed) only once. It is also
// "idempotent": running it twice for the same payment changes nothing the second time.
// That matters because Stripe can send the same event more than once. #LEARN-12
public class BookingPayments(IUnitOfWork unitOfWork, ILogger<BookingPayments> logger) : IBookingPayments
{
	public static bool IsStripeFailure(Exception ex, CancellationToken cancellationToken) =>
		ex is Stripe.StripeException or HttpRequestException ||
		(ex is TaskCanceledException && !cancellationToken.IsCancellationRequested);

	public async Task ApplySessionAsync(Booking booking, Session session, CancellationToken cancellationToken = default)
	{
		if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase) || booking.IsPaymentSuccessful)
			return;

		if (booking.Status == SharedData.Status.Pending)
		{
			// Some payment methods finish late, after the hold has ended. Check the room
			// again before confirming, and move the guest if somebody else has it. #LEARN-11
			var room = await FindRoomForAsync(booking, cancellationToken);

			if (room is null)
			{
				// We have the money but no room. A person has to decide what happens.
				await unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Cancelled, cancellationToken: cancellationToken);
				booking.Status = SharedData.Status.Cancelled;
				logger.LogCritical("Booking {BookingId} was paid but no room is free. Refund it in Stripe.", booking.Id);
			}
			else
			{
				await unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Approved, cancellationToken: cancellationToken);
				await unitOfWork.Booking.AssignRoom(booking.Id, room.Value, cancellationToken);
				booking.Status = SharedData.Status.Approved;
				booking.VillaNumber = room.Value;
			}
		}
		else if (booking.Status == SharedData.Status.Cancelled)
		{
			logger.LogCritical("Payment arrived for cancelled booking {BookingId}. Refund it in Stripe.", booking.Id);
		}

		await unitOfWork.Booking.MarkAsPaid(booking.Id, session.PaymentIntentId, cancellationToken);
		await unitOfWork.CompleteAsync(cancellationToken);
		booking.IsPaymentSuccessful = true;
	}

	// Closes an unpaid checkout page, so it can't be paid later. Returns true when the page
	// is closed, and false when it was already paid or Stripe can't be reached. #LEARN-11
	public async Task<bool> TryCloseCheckoutAsync(string? sessionId, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrEmpty(sessionId))
			return true;

		var service = new SessionService();
		try
		{
			await service.ExpireAsync(sessionId, cancellationToken: cancellationToken);
			return true;
		}
		catch (Exception ex) when (IsStripeFailure(ex, cancellationToken))
		{
			logger.LogWarning(ex, "Couldn't close Stripe checkout {SessionId}", sessionId);
		}

		// Stripe also refuses to expire a page that has already expired. That page is
		// closed, so ask for its status before giving up. #LEARN-11
		try
		{
			var session = await service.GetAsync(sessionId, cancellationToken: cancellationToken);
			return session.Status == "expired";
		}
		catch (Exception ex) when (IsStripeFailure(ex, cancellationToken))
		{
			return false;
		}
	}

	private async Task<int?> FindRoomForAsync(Booking booking, CancellationToken cancellationToken)
	{
		var rooms = await unitOfWork.VillaNumber.GetAllAsync(x => x.VillaId == booking.VillaId, cancellationToken: cancellationToken);
		var others = (await unitOfWork.Booking.GetAllAsync(BookingRules.HoldingRooms(DateTime.UtcNow, booking.VillaId), cancellationToken: cancellationToken))
			.Where(x => x.Id != booking.Id)
			.ToList();

		// Prefer the room chosen at checkout.
		var preferred = rooms.OrderByDescending(r => r.VillaNo == booking.VillaNumber).ToList();

		return SharedData.FindAvailableRoomForAllNights(booking.VillaId, preferred, others, booking.CheckInDate, booking.Nights)?.VillaNo;
	}
}
