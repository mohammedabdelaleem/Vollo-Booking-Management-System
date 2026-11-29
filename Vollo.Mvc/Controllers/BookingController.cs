using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using System.Data;
using System.Data.Common;
using Tickify.Utilities.Extensions;

namespace Vollo.Mvc.Controllers;


[Authorize]
public class BookingController(IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager,
        IBookingPayments payments,
        IAppLinks links,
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

    // The room list is needed only when an admin is about to check a guest in. #LEARN-15
    if (User.IsInRole(DefaultRoles.Admin) && BookingRules.CanCheckIn(booking.Status))
      booking.VillaNumbers = await GetRoomsForCheckInAsync(booking, cancellationToken);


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

    if (!BookingRules.IsValidStay(checkInDate, nights))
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
    if (!ModelState.IsValid || !BookingRules.IsValidStay(request.CheckInDate, request.Nights))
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

    var retryValues = new
    {
      villaId = villa.Id,
      nights = booking.Nights,
      checkInDate = booking.CheckInDate.ToString("yyyy-MM-dd")
    };

    try
    {
      // If this guest went back from Stripe and is trying again, free their old hold first,
      // or they could block themselves out of the last room. #LEARN-11
      await ReleaseOwnHoldsAsync(booking, cancellationToken);

      // BUG - Double booking (a "race condition").
      // Problem: only PAID bookings made a room busy. Two guests could both see the last
      // room as free, both pay, and get the same room.
      // Fix, part 1: a Pending booking now holds its room for a short time.
      // Fix, part 2: "check, then insert" must happen as one step. A SERIALIZABLE
      // transaction tells SQL Server that no other request may change what we just read
      // until we commit. A normal transaction (Read Committed) doesn't promise that.
      // If two requests collide, SQL Server stops one of them with an error. #LEARN-11
      using var transaction = await _unitOfWork.DbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

      // One account must not be able to hold every room without paying. The count is inside
      // the transaction, so many requests sent at once can't all pass it. #LEARN-11
      var userId = booking.UserId;
      var holdCutoff = DateTime.UtcNow.AddMinutes(-BookingRules.HoldMinutes);
      var unpaidHolds = await _unitOfWork.Booking.CountAsync(
          x => x.UserId == userId && x.Status == SharedData.Status.Pending && x.BookingDate > holdCutoff, cancellationToken);

      if (unpaidHolds >= BookingRules.MaxUnpaidHoldsPerUser)
      {
        TempData["error"] = "You have several unpaid bookings. Pay for one, or wait a little and try again.";
        return RedirectToAction(nameof(MyBookings));
      }

      var villaRooms = await _unitOfWork.VillaNumber.GetAllAsync(x => x.VillaId == villa.Id, cancellationToken: cancellationToken);
      var busyBookings = await _unitOfWork.Booking.GetAllAsync(
          BookingRules.HoldingRooms(DateTime.UtcNow, villa.Id), cancellationToken: cancellationToken);

      // check availability
      var availableRoom = SharedData.FindAvailableRoomForAllNights(
          villa.Id, villaRooms, busyBookings, booking.CheckInDate, booking.Nights);

      if (availableRoom == null)
      {
        TempData["error"] = "Rooms Have Been Sold Out!";
        return RedirectToAction(nameof(FinalizeBooking), retryValues);
      }

      booking.VillaNumber = availableRoom.VillaNo;

      // save booking inside transaction
      await _unitOfWork.Booking.SaveAsync(booking, User?.Identity?.Name ?? "system", cancellationToken);
      await _unitOfWork.CompleteAsync(cancellationToken);

      await transaction.CommitAsync(cancellationToken);
    }
    catch (Exception ex) when (BookingPayments.IsDatabaseConflict(ex))
    {
      logger.LogWarning(ex, "Booking for villa {VillaId} collided with another request or failed to save", villa.Id);
      TempData["error"] = "We couldn't reserve the room just now. Please try again.";
      return RedirectToAction(nameof(FinalizeBooking), retryValues);
    }

    // Stripe payment
    // The return addresses come from our configuration, not from the Host header. #LEARN-10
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
      // Checkout closes before the room hold ends. #LEARN-11
      ExpiresAt = DateTime.UtcNow.AddMinutes(BookingRules.CheckoutMinutes),
      SuccessUrl = links.Absolute(Request, $"Booking/BookingConfirmation?bookingId={booking.Id}"),
      CancelUrl = links.Absolute(Request, $"Booking/FinalizeBooking?villaId={booking.VillaId}&nights={booking.Nights}&checkInDate={booking.CheckInDate:yyyy-MM-dd}")
    };

    Session session;
    try
    {
      session = await new SessionService().CreateAsync(options, cancellationToken: cancellationToken);
    }
    catch (Exception ex) when (BookingPayments.IsStripeFailure(ex, cancellationToken))
    {
      // Without a payment page the guest can't pay, so give the room back at once. #LEARN-11
      logger.LogError(ex, "Couldn't start checkout for booking {BookingId}", booking.Id);
      await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Cancelled, cancellationToken: cancellationToken);
      await _unitOfWork.CompleteAsync(cancellationToken);

      TempData["error"] = "We couldn't open the payment page. You haven't been charged. Please try again.";
      return RedirectToAction(nameof(FinalizeBooking), retryValues);
    }

    // The booking could have been cancelled while we waited for Stripe (a second tab, or an
    // admin). Never send the guest to pay for a cancelled booking. #LEARN-11
    var saved = false;
    try
    {
      saved = await SaveCheckoutIdsAsync(booking.Id, session, cancellationToken);
    }
    catch (Exception ex) when (BookingPayments.IsDatabaseConflict(ex))
    {
      logger.LogWarning(ex, "Couldn't save the checkout of booking {BookingId}", booking.Id);
    }

    if (!saved)
    {
      await payments.TryCloseCheckoutAsync(session.Id, cancellationToken);
      TempData["error"] = "We couldn't finish your booking. You haven't been charged. Please try again.";
      return RedirectToAction(nameof(FinalizeBooking), retryValues);
    }

    Response.Headers.Location = session.Url;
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

        // The same code runs when the Stripe webhook reports the payment. #LEARN-12
        await payments.ApplySessionAsync(booking, session, cancellationToken);
      }
      // Stripe.net throws StripeException when Stripe answers with an error. If Stripe
      // can't be reached at all, you can get HttpRequestException, or TaskCanceledException
      // on a timeout. A request the visitor cancelled is allowed to stop normally. #LEARN-06
      catch (Exception ex) when (BookingPayments.IsStripeFailure(ex, cancellationToken))
      {
        // If Stripe can't be reached, we don't know the result, so we don't claim
        // success. The booking stays Pending. #LEARN-06
        logger.LogError(ex, "Couldn't check the payment for booking {BookingId}", booking.Id);
      }
      catch (Exception ex) when (BookingPayments.IsDatabaseConflict(ex))
      {
        // Usually the webhook is saving the same payment right now. The guest sees
        // "pending" and can refresh. #LEARN-12
        logger.LogWarning(ex, "Payment of booking {BookingId} was being saved by another request", booking.Id);
      }
    }

    // Only these statuses mean "paid and confirmed". #LEARN-06
    if (SharedData.Status.IsConfirmed(booking.Status))
      return View(bookingId);

    if (booking.Status == SharedData.Status.Pending)
      return View("PaymentPending", bookingId);

    // Rare case: the money arrived, but the room was no longer free. #LEARN-11
    if (booking.Status == SharedData.Status.Cancelled && booking.IsPaymentSuccessful)
      TempData["error"] = "Your payment arrived, but this booking is cancelled. Please contact us about a refund.";

    return RedirectToAction(nameof(Details), new { id = bookingId });
  }


  
  // One place for the rule "who may see this booking?". #LEARN-04
  private bool CanAccess(Booking booking) =>
      User.IsInRole(DefaultRoles.Admin) || booking.UserId == User.GetUserId();


  // Saves Stripe's ids only if the booking is still waiting for payment. #LEARN-11
  private async Task<bool> SaveCheckoutIdsAsync(int bookingId, Session session, CancellationToken cancellationToken)
  {
    using var transaction = await _unitOfWork.DbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

    var current = await _unitOfWork.Booking.GetAsync(x => x.Id == bookingId, cancellationToken: cancellationToken);
    if (current?.Status != SharedData.Status.Pending)
      return false;

    await _unitOfWork.Booking.UpdateStipePaymentIDs(bookingId, session.Id, session.PaymentIntentId, cancellationToken);
    await _unitOfWork.CompleteAsync(cancellationToken);
    await transaction.CommitAsync(cancellationToken);
    return true;
  }


  private async Task ReleaseOwnHoldsAsync(Booking next, CancellationToken cancellationToken)
  {
    var mine = await _unitOfWork.Booking.GetAllAsync(
        x => x.UserId == next.UserId && x.VillaId == next.VillaId && x.Status == SharedData.Status.Pending,
        cancellationToken: cancellationToken);

    foreach (var old in mine.Where(x => x.CheckInDate < next.CheckOutDate && x.CheckOutDate > next.CheckInDate))
    {
      // Cancel only after Stripe confirms the old payment page is closed. #LEARN-11
      if (await payments.TryCloseCheckoutAsync(old.StripeSessionId, cancellationToken))
        await payments.CancelIfPendingAsync(old.Id, cancellationToken);
    }
  }


  // Rooms of this villa that no other guest is using, is due to use on these dates, or is
  // paying for right now. #LEARN-15
  private async Task<List<VillaNumber>> GetRoomsForCheckInAsync(Booking booking, CancellationToken cancellationToken)
  {
    var rooms = await _unitOfWork.VillaNumber.GetAllAsync(x => x.VillaId == booking.VillaId, cancellationToken: cancellationToken);

    var others = (await _unitOfWork.Booking.GetAllAsync(
            BookingRules.HoldingRooms(DateTime.UtcNow, booking.VillaId), cancellationToken: cancellationToken))
        .Where(x => x.Id != booking.Id)
        .ToList();

    return rooms.Where(room => !others.Any(other =>
        other.VillaNumber == room.VillaNo &&
        (other.Status == SharedData.Status.CheckedIn ||
         (other.CheckInDate < booking.CheckOutDate && other.CheckOutDate > booking.CheckInDate))))
      .ToList();
  }


  // [HttpPost] alone doesn't stop forged forms. The token check does. #LEARN-05
  // These actions take only the values they need. The old code accepted a whole Booking. #LEARN-02
  [HttpPost]
  [ValidateAntiForgeryToken]
  [Authorize(Roles = DefaultRoles.Admin)]
  public Task<IActionResult> CheckIn(int id, int villaNumber, CancellationToken cancellationToken = default) =>
    ChangeStatusAsync(id, async booking =>
    {
      // Check the status stored in the database before changing it. #LEARN-15
      if (!BookingRules.CanCheckIn(booking.Status))
        return Refuse(id, "Only a confirmed booking can be checked in.");

      // The room must belong to this villa and be free. The posted number isn't trusted. #LEARN-15
      if (!(await GetRoomsForCheckInAsync(booking, cancellationToken)).Any(x => x.VillaNo == villaNumber))
        return Refuse(id, "Villa Number Is Not Valid");

      await _unitOfWork.Booking.UpdateStatus(id, SharedData.Status.CheckedIn, villaNumber, cancellationToken: cancellationToken);
      TempData["success"] = "Booking Updated Successfuly";
      return null;
    }, cancellationToken);



  // [HttpPost] alone doesn't stop forged forms. The token check does. #LEARN-05
  [HttpPost]
  [ValidateAntiForgeryToken]
  [Authorize(Roles = DefaultRoles.Admin)]
  public Task<IActionResult> CheckOut(int id, CancellationToken cancellationToken = default) =>
    ChangeStatusAsync(id, async booking =>
    {
      if (!BookingRules.CanCheckOut(booking.Status))
        return Refuse(id, "Only a checked-in booking can be checked out.");

      await _unitOfWork.Booking.UpdateStatus(id, SharedData.Status.Completed, cancellationToken: cancellationToken);
      TempData["success"] = "Booking Completed Successfuly";
      return null;
    }, cancellationToken);


  // [HttpPost] alone doesn't stop forged forms. The token check does. #LEARN-05
  [HttpPost]
  [ValidateAntiForgeryToken]
  [Authorize(Roles = DefaultRoles.Admin)]
  public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken = default)
  {
    var seen = await _unitOfWork.Booking.GetAsync(x => x.Id == id, cancellationToken: cancellationToken);
    if (seen is null)
      return NotFound();

    // An unpaid checkout page must be closed, or the guest could still pay it. We do this
    // BEFORE the transaction: never keep database locks while waiting for another
    // company's server. #LEARN-11
    if (!seen.IsPaymentSuccessful && seen.Status == SharedData.Status.Pending &&
        !await payments.TryCloseCheckoutAsync(seen.StripeSessionId, cancellationToken))
      return Refuse(id, "Stripe couldn't close this checkout. Check the payment in Stripe, then try again.");

    return await ChangeStatusAsync(id, async booking =>
    {
      if (!BookingRules.CanCancel(booking.Status))
        return Refuse(id, "This booking can't be cancelled.");

      await _unitOfWork.Booking.UpdateStatus(id, SharedData.Status.Cancelled, cancellationToken: cancellationToken);

      // Refunds move real money and depend on your refund policy, so a person does them.
      TempData["success"] = booking.IsPaymentSuccessful
          ? "Booking cancelled. It was paid: issue the refund in your Stripe dashboard."
          : "Booking Cancelled Successfuly";
      return null;
    }, cancellationToken);
  }


  // CONCURRENCY - "Read, check the rule, then write" must be one step. Otherwise two
  // requests can both pass the check, and the later one silently overwrites the first.
  // `change` returns a result to stop without saving, or null to save. #LEARN-15
  private async Task<IActionResult> ChangeStatusAsync(
      int id, Func<Booking, Task<IActionResult?>> change, CancellationToken cancellationToken)
  {
    try
    {
      using var transaction = await _unitOfWork.DbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

      var booking = await _unitOfWork.Booking.GetAsync(x => x.Id == id, cancellationToken: cancellationToken);
      if (booking is null)
        return NotFound();

      if (await change(booking) is { } stopped)
        return stopped;

      await _unitOfWork.CompleteAsync(cancellationToken);
      await transaction.CommitAsync(cancellationToken);
    }
    catch (Exception ex) when (BookingPayments.IsDatabaseConflict(ex))
    {
      logger.LogWarning(ex, "Booking {BookingId} was changed by another request", id);
      TempData.Remove("success");
      return Refuse(id, "Someone else changed this booking at the same moment. Check it and try again.");
    }

    return RedirectToAction(nameof(Details), new { id });
  }


  private IActionResult Refuse(int id, string message)
  {
    TempData["error"] = message;
    return RedirectToAction(nameof(Details), new { id });
  }



}

