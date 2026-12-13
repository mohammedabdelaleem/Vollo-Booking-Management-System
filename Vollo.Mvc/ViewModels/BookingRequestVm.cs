namespace Vollo.Mvc.ViewModels;

// SECURITY - An "input model" lists ONLY what the guest is allowed to send.
// Problem: the POST action used to accept the whole Booking entity, so the browser could set
// any column: TotalCost, PricePerNight, UserId, Status, IsPaymentSuccessful, even Id.
// Hidden inputs are not protected. A user can edit them in dev tools before submitting.
// Fix: bind to this small class. A value with no property here is simply ignored, and the
// server calculates everything else. #LEARN-02
public class BookingRequestVm
{
	public const int MaxNights = BookingRules.MaxNights; // same limit as the "Nights" list on the home page

	[Required]
	public int VillaId { get; set; }

	[Required]
	public DateOnly CheckInDate { get; set; }

	// Without a range, a negative number of nights would produce a negative price. #LEARN-02
	[Range(1, MaxNights)]
	public int Nights { get; set; }

	[Required]
	public string Name { get; set; } = string.Empty;

	[Required, EmailAddress]
	public string Email { get; set; } = string.Empty;

	[Required]
	public string Phone { get; set; } = string.Empty;
}
