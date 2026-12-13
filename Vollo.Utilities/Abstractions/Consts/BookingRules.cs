using Vollo.Domain.Entities;

namespace Vollo.Utilities.Abstractions.Consts;

// DESIGN - Business rules live in ONE place. When the same rule is copied into several
// controllers, the copies slowly become different, and that creates bugs. #LEARN-11
public static class BookingRules
{
	public const int MaxNights = 10;
	public const int MaxUnpaidHoldsPerUser = 3;

	// Stripe requires a checkout page to stay open for at least 30 minutes.
	public const int CheckoutMinutes = 31;

	// The room is held a little LONGER than the guest has to pay, so checkout closes
	// before anyone else can take the room. #LEARN-11
	public const int HoldMinutes = 35;

	public static bool IsValidStay(DateOnly checkInDate, int nights)
	{
		var today = DateOnly.FromDateTime(DateTime.Today);

		// The latest date matters too: AddDays on 31 Dec 9999 throws an exception. #LEARN-02
		return checkInDate >= today && checkInDate <= today.AddYears(2) && nights is >= 1 and <= MaxNights;
	}

	// Which bookings make a room busy? Paid ones, plus unpaid ones that are still inside
	// their hold time. It is an Expression, so EF Core can turn it into SQL. Give a villaId
	// to read (and, inside a serializable transaction, lock) only that villa. #LEARN-11
	public static System.Linq.Expressions.Expression<Func<Booking, bool>> HoldingRooms(DateTime utcNow, int? villaId = null)
	{
		var cutoff = utcNow.AddMinutes(-HoldMinutes);

		return x => (villaId == null || x.VillaId == villaId) &&
					(x.Status == SharedData.Status.Approved ||
					 x.Status == SharedData.Status.CheckedIn ||
					 (x.Status == SharedData.Status.Pending && x.BookingDate > cutoff));
	}

	// A "state machine": each action is allowed only from certain statuses. Hiding a button
	// isn't enough, because anyone with the right role can send the POST directly. #LEARN-15
	public static bool CanCheckIn(string? status) => status == SharedData.Status.Approved;

	public static bool CanCheckOut(string? status) => status == SharedData.Status.CheckedIn;

	public static bool CanCancel(string? status) => status is SharedData.Status.Pending or SharedData.Status.Approved;
}
