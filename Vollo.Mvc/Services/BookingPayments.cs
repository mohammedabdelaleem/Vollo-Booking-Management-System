using Stripe.Checkout;
using System.Data;
using System.Data.Common;

namespace Vollo.Mvc.Services;

public interface IBookingPayments
{
	Task ApplySessionAsync(Booking booking, Session session, CancellationToken cancellationToken = default);
	Task CancelIfPendingAsync(int bookingId, CancellationToken cancellationToken = default);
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

	// "DbException" is the database's own error. EF Core sometimes wraps it. #LEARN-11
	public static bool IsDatabaseConflict(Exception ex) =>
		ex is DbException or DbUpdateException || ex.InnerException is DbException or DbUpdateException;

	public async Task ApplySessionAsync(Booking booking, Session session, CancellationToken cancellationToken = default)
	{
		if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
			return;

		// CONCURRENCY - The webhook, the success page and an admin can act on the same
		// booking at the same moment. The copy passed in may already be old: for example,
		// the success page read it BEFORE waiting for Stripe. So start a serializable
		// transaction and read the booking again inside it. If two requests still collide,
		// the database stops one of them and nothing of it is saved. #LEARN-12
		using var transaction = await unitOfWork.DbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

		var current = await unitOfWork.Booking.GetAsync(x => x.Id == booking.Id, cancellationToken: cancellationToken);
		if (current is null)
			return;

		var status = current.Status;
		var roomNumber = current.VillaNumber;
		string? refundReason = null;

		if (!current.IsPaymentSuccessful)
		{
			if (status == SharedData.Status.Pending)
			{
				// Some payment methods finish late, after the hold has ended. Check the room
				// again before confirming, and move the guest if somebody else has it. #LEARN-11
				var room = await FindRoomForAsync(current, cancellationToken);

				if (room is null)
				{
					// We have the money but no room. A person has to decide what happens.
					status = SharedData.Status.Cancelled;
					refundReason = "no room is free";
					await unitOfWork.Booking.UpdateStatus(current.Id, status, cancellationToken: cancellationToken);
				}
				else
				{
					status = SharedData.Status.Approved;
					roomNumber = room.Value;
					await unitOfWork.Booking.UpdateStatus(current.Id, status, cancellationToken: cancellationToken);
					await unitOfWork.Booking.AssignRoom(current.Id, roomNumber, cancellationToken);
				}
			}
			else if (status == SharedData.Status.Cancelled)
			{
				refundReason = "the booking was already cancelled";
			}

			await unitOfWork.Booking.MarkAsPaid(current.Id, session.PaymentIntentId, cancellationToken);
			await unitOfWork.CompleteAsync(cancellationToken);
			await transaction.CommitAsync(cancellationToken);

			if (refundReason is not null)
				logger.LogCritical("Booking {BookingId} was paid but {Reason}. Refund it in Stripe.", current.Id, refundReason);
		}

		// Tell the caller what is really stored now.
		booking.Status = status;
		booking.VillaNumber = roomNumber;
		booking.IsPaymentSuccessful = true;
	}

	// Cancels only a booking that is STILL pending, so a payment that has just been saved is
	// never overwritten. #LEARN-12
	public async Task CancelIfPendingAsync(int bookingId, CancellationToken cancellationToken = default)
	{
		using var transaction = await unitOfWork.DbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

		var current = await unitOfWork.Booking.GetAsync(x => x.Id == bookingId, cancellationToken: cancellationToken);
		if (current?.Status != SharedData.Status.Pending)
			return;

		await unitOfWork.Booking.UpdateStatus(bookingId, SharedData.Status.Cancelled, cancellationToken: cancellationToken);
		await unitOfWork.CompleteAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);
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
