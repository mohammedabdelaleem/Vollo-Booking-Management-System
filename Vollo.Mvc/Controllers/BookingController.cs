using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using Tickify.Utilities.Extensions;

namespace Vollo.Mvc.Controllers;


[Authorize]
public class BookingController(IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager,
        ILogger<BookingController> logger) : Controller
{
  private readonly IUnitOfWork _unitOfWork = unitOfWork;
  private readonly UserManager<ApplicationUser> _userManager = userManager;


  public async Task<IActionResult> MyBookings(CancellationToken cancellationToken = default)
  {
    var userId = User.GetUserId();

    var bookings = await _unitOfWork.Booking.GetAllAsync(
        x => x.UserId == userId,
        include: q => q.Include(x => x.Villa),
        cancellationToken: cancellationToken);

    return View(bookings.OrderByDescending(x => x.BookingDate).ToList());
  }


  public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
  {
    if (await _unitOfWork.Booking.GetAsync(x => x.Id == id,
          include: q => q.Include(x => x.Villa),
          cancellationToken: cancellationToken) is not { } booking)
      return NotFound();

    // SECURITY - Check ownership, not only sign-in.
    // Problem: [Authorize] proves WHO you are, not WHAT you may see. By changing the number
    // in /Booking/Details/5, any user could read other guests' names, emails and phones.
    // This is an "IDOR" (Insecure Direct Object Reference).
    // Fix: after loading the record, check that it belongs to this user (or that the user
    // is an admin). We answer "not found", so nobody learns which booking ids exist. #LEARN-04
    if (!CanAccess(booking))
      return NotFound();

    // todo : recheck the condition
    if (booking.VillaNumber != 0 && booking.Status == SharedData.Status.Approved)
    {

      var availableVillaNumbersIds = await AssignAvailableVillaNumberByVilla(booking.VillaId, cancellationToken);

      booking.VillaNumbers = await _unitOfWork.VillaNumber.GetAllAsync(
        x => x.VillaId == booking.VillaId && availableVillaNumbersIds.Any(a => a == x.VillaNo)
      );
    }


    return View(booking);
  }


  public async Task<IActionResult> FinalizeBooking(int villaId, int nights, DateOnly checkInDate, CancellationToken cancellationToken = default)
  {

    if (await _userManager.FindByIdAsync(User.GetUserId()) is not { } user)
    {
      return BadRequest(new { message = "User Not Found - Not Logged In User" });
    }


    var villa = await _unitOfWork.Villa.GetAsync(x => x.Id == villaId, include: q => q.Include(x => x.Amenities), cancellationToken: cancellationToken);

    // SECURITY - Query string values (?villaId=..&nights=..) are user input too. #LEARN-02
    if (villa is null)
      return NotFound();

    if (!IsValidStay(checkInDate, nights))
    {
      TempData["error"] = "Please choose your dates again.";
      return RedirectToAction("Index", "Home");
    }

    Booking booking = new()
    {
      VillaId = villaId,
      Villa = villa,
      Nights = nights,
      PricePerNight = villa.PricePerNight,
      CheckInDate = checkInDate,
      CheckOutDate = checkInDate.AddDays(nights),
      User = user,
      UserId = user.Id,
      Name = user.FullName,
      Phone = user.PhoneNumber,
      Email = user.Email,

    };

    booking.TotalCost = booking.Villa.PricePerNight * nights;

    return View(booking);
  }


  // Creating a booking also needs the anti-forgery token. #LEARN-05
  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> FinalizeBooking(
      BookingRequestVm request,
      CancellationToken cancellationToken = default)
  {
    // SECURITY - Re-check everything on the server. The browser's checks can be skipped. #LEARN-02
    if (!ModelState.IsValid || !IsValidStay(request.CheckInDate, request.Nights))
    {
      TempData["error"] = "Please check your details and dates, then try again.";
      return RedirectToAction("Index", "Home");
    }

    // The price comes from OUR database, never from the request. #LEARN-02
    var villa = await _unitOfWork.Villa.GetAsync(x => x.Id == request.VillaId, cancellationToken: cancellationToken);
    if (villa is null)
      return NotFound();

    // SECURITY - Build the entity ourselves. Only five values are copied from the guest.
    // The owner comes from the login cookie, and money, status and the check-out date are
    // calculated here. Id stays 0, so a request can't overwrite an existing booking. #LEARN-02
    Booking booking = new()
    {
      VillaId = villa.Id,
      CheckInDate = request.CheckInDate,
      Nights = request.Nights,
      CheckOutDate = request.CheckInDate.AddDays(request.Nights),
      Name = request.Name,
      Email = request.Email,
      Phone = request.Phone,
      UserId = User.GetUserId()!,
      PricePerNight = villa.PricePerNight,
      TotalCost = villa.PricePerNight * request.Nights,
      BookingDate = DateTime.UtcNow,
      Status = SharedData.Status.Pending
    };

    using var transaction = await _unitOfWork.DbContext.Database.BeginTransactionAsync(cancellationToken);

    var villaRooms = await _unitOfWork.VillaNumber.GetAllAsync(x => x.VillaId == villa.Id, cancellationToken: cancellationToken);
    var bookedVillas = await _unitOfWork.Booking.GetAllAsync(
        x => x.Status == SharedData.Status.CheckedIn || x.Status == SharedData.Status.Approved,
        cancellationToken: cancellationToken);

    // check availability
    var availableRoom = SharedData.FindAvailableRoomForAllNights(
        villa.Id, villaRooms, bookedVillas, booking.CheckInDate, booking.Nights);

    if (availableRoom == null)
    {
      TempData["error"] = "Rooms Have Been Sold Out!";
      return RedirectToAction(nameof(FinalizeBooking), new
      {
        villaId = villa.Id,
        nights = booking.Nights,
        checkInDate = booking.CheckInDate.ToString("yyyy-MM-dd")
      });
    }

    booking.VillaNumber = availableRoom.VillaNo;

    // save booking inside transaction
    await _unitOfWork.Booking.SaveAsync(booking, User?.Identity?.Name ?? "system", cancellationToken);
    await _unitOfWork.CompleteAsync(cancellationToken);

    await transaction.CommitAsync(cancellationToken);

    // Stripe payment
    var domain = $"{Request.Scheme}://{Request.Host.Value}/";

    var options = new SessionCreateOptions
    {
      LineItems = new List<SessionLineItemOptions>
        {
            new SessionLineItemOptions
            {
                PriceData = new SessionLineItemPriceDataOptions
                {
                    // Stripe counts in cents. TotalCost was calculated above from the
                    // database price, so the guest can't change what they are charged. #LEARN-02
                    UnitAmount = (long)(booking.TotalCost * 100),
                    Currency = "usd",
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = villa.Name
                    }
                },
                Quantity = 1
            }
        },
      Mode = "payment",
      SuccessUrl = domain + $"Booking/BookingConfirmation?bookingId={booking.Id}",
      CancelUrl = domain + $"Booking/FinalizeBooking?villaId={booking.VillaId}&nights={booking.Nights}&checkInDate={booking.CheckInDate:yyyy-MM-dd}"
    };

    var service = new SessionService();
    var session = service.Create(options);

    await _unitOfWork.Booking.UpdateStipePaymentIDs(
        booking.Id, session.Id, session.PaymentIntentId);

    await _unitOfWork.CompleteAsync(cancellationToken);

    Response.Headers.Add("Location", session.Url);
    return new StatusCodeResult(303);
  }


  public async Task<IActionResult> BookingConfirmation(int bookingId, CancellationToken cancellationToken = default)
  {
    var booking = await _unitOfWork.Booking.GetAsync(x => x.Id == bookingId, cancellationToken: cancellationToken);

    // The same ownership rule applies to every action that takes an id from the URL. #LEARN-04
    if (booking is null || !CanAccess(booking))
      return NotFound();

    // SECURITY - Reaching the "success" URL doesn't prove that money arrived.
    // Problem: anyone can type /Booking/BookingConfirmation?bookingId=5 by hand, and the
    // page always said "confirmed", even when nothing was paid.
    // Fix: ask Stripe for the payment status, then choose the page from the booking's
    // real status. #LEARN-06
    if (booking.Status == SharedData.Status.Pending && !string.IsNullOrEmpty(booking.StripeSessionId))
    {
      try
      {
        // The session id is read from OUR database, not from the URL, so a guest can't
        // point us at another payment. #LEARN-06
        var service = new SessionService();
        Session session = await service.GetAsync(booking.StripeSessionId, cancellationToken: cancellationToken);

        if (string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
        {
          await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Approved, cancellationToken: cancellationToken);
          await _unitOfWork.Booking.MarkAsPaid(booking.Id, session.PaymentIntentId, cancellationToken);
          await _unitOfWork.CompleteAsync(cancellationToken);
          booking.Status = SharedData.Status.Approved;
        }
      }
      // Stripe.net throws StripeException when Stripe answers with an error. If Stripe
      // can't be reached at all, you can get HttpRequestException, or TaskCanceledException
      // on a timeout. The last check lets a request the visitor cancelled stop normally. #LEARN-06
      catch (Exception ex) when (ex is Stripe.StripeException or HttpRequestException or TaskCanceledException
          && !cancellationToken.IsCancellationRequested)
      {
        // If Stripe can't be reached, we don't know the result, so we don't claim
        // success. The booking stays Pending. #LEARN-06
        logger.LogError(ex, "Couldn't check the payment for booking {BookingId}", booking.Id);
      }
    }

    // Only these statuses mean "paid and confirmed". #LEARN-06
    if (SharedData.Status.IsConfirmed(booking.Status))
      return View(bookingId);

    if (booking.Status == SharedData.Status.Pending)
      return View("PaymentPending", bookingId);

    return RedirectToAction(nameof(Details), new { id = bookingId });
  }


  
  // One place for the rule "who may see this booking?". #LEARN-04
  private bool CanAccess(Booking booking) =>
      User.IsInRole(DefaultRoles.Admin) || booking.UserId == User.GetUserId();


  // One shared rule for both the GET and POST actions, so they can't drift apart. #LEARN-02
  // The latest date matters too: AddDays on 31 Dec 9999 throws an exception. #LEARN-02
  private static bool IsValidStay(DateOnly checkInDate, int nights) =>
      checkInDate >= DateOnly.FromDateTime(DateTime.Today) &&
      checkInDate <= DateOnly.FromDateTime(DateTime.Today).AddYears(2) &&
      nights is >= 1 and <= BookingRequestVm.MaxNights;


  // A public method on a controller is reachable by URL. This one is only a helper,
  // so it is private: users can't call it to list a villa's free rooms. #LEARN-04
  private async Task<List<int>> AssignAvailableVillaNumberByVilla(int villaId, CancellationToken cancellationToken = default)
  {

    var villaNumbersIds = (await _unitOfWork.VillaNumber.GetAllAsync(x => x.VillaId == villaId, cancellationToken: cancellationToken)).Select(x => x.VillaNo).ToList();

    var checkedInVillaNumbersIds = (await _unitOfWork.Booking.GetAllAsync(
        x => x.VillaId == villaId && x.Status == SharedData.Status.CheckedIn && x.VillaNumber != 0))
        .Select(x => x.VillaNumber).ToList();

    List<int> availableVillaNumbers = [];

    foreach (var id in villaNumbersIds)
    {
      if (!checkedInVillaNumbersIds.Contains(id))
      {
        availableVillaNumbers.Add(id);
      }
    }
    return availableVillaNumbers;
  }


  // [HttpPost] alone doesn't stop forged forms. The token check does. #LEARN-05
  [HttpPost]
  [ValidateAntiForgeryToken]
  [Authorize(Roles = DefaultRoles.Admin)]
  public async Task<IActionResult> CheckIn(Booking booking, CancellationToken cancellationToken = default)
  {
    if (booking.VillaNumber == 0)
    {
      TempData["error"] = "Villa Number Is Not Valid";
      return RedirectToAction(nameof(Details), new { id = booking.Id });
    }

    await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.CheckedIn, booking.VillaNumber, cancellationToken: cancellationToken);
    await _unitOfWork.CompleteAsync(cancellationToken);

    TempData["success"] = "Booking Updated Successfuly";
    return RedirectToAction(nameof(Details), new { id = booking.Id });
  }



  // [HttpPost] alone doesn't stop forged forms. The token check does. #LEARN-05
  [HttpPost]
  [ValidateAntiForgeryToken]
  [Authorize(Roles = DefaultRoles.Admin)]
  public async Task<IActionResult> CheckOut(Booking booking, CancellationToken cancellationToken = default)
  {
    await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Completed, booking.VillaNumber, cancellationToken: cancellationToken);
    await _unitOfWork.CompleteAsync(cancellationToken);

    TempData["success"] = "Booking Completed Successfuly";
    return RedirectToAction(nameof(Details), new { id = booking.Id });
  }


  // [HttpPost] alone doesn't stop forged forms. The token check does. #LEARN-05
  [HttpPost]
  [ValidateAntiForgeryToken]
  [Authorize(Roles = DefaultRoles.Admin)]
  public async Task<IActionResult> Cancel(Booking booking, CancellationToken cancellationToken = default)
  {
    await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Cancelled, default, cancellationToken: cancellationToken);
    await _unitOfWork.CompleteAsync(cancellationToken);

    TempData["success"] = "Booking Cancelled Successfuly";
    return RedirectToAction(nameof(Details), new { id = booking.Id });
  }



}

