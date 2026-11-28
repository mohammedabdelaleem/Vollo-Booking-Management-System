using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using Tickify.Utilities.Extensions;

namespace Vollo.Mvc.Controllers;


[Authorize]
public class BookingController(IUnitOfWork unitOfWork,
        UserManager<ApplicationUser> userManager) : Controller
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
      return View("NotFound");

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


  [HttpPost]
  public async Task<IActionResult> FinalizeBooking(
      Booking booking,
      CancellationToken cancellationToken = default)
  {
    booking.BookingDate = DateTime.UtcNow;
    booking.Status = SharedData.Status.Pending;

    using var transaction = await _unitOfWork.DbContext.Database.BeginTransactionAsync(cancellationToken);

    var villa = await _unitOfWork.Villa.GetAsync(x => x.Id == booking.VillaId, cancellationToken: cancellationToken);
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
        checkInDate = booking.CheckInDate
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
      CancelUrl = domain + $"Booking/FinalizeBooking?villaId={booking.VillaId}&nights={booking.Nights}&checkInDate={booking.CheckInDate}"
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
    var booking = await _unitOfWork.Booking.GetAsync(x => x.Id == bookingId);

    if (booking.Status == SharedData.Status.Pending)
    {
      // this is a pending order we need to confirm if the payment is successful

      // Stripe Config
      var service = new SessionService();
      Session session = service.Get(booking.StripeSessionId);

      if (session.PaymentStatus.ToLower() == "paid")
      {
        await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Approved, cancellationToken: cancellationToken);
        await _unitOfWork.Booking.UpdateStipePaymentIDs(booking.Id, session.Id, session.PaymentIntentId);
        await _unitOfWork.CompleteAsync();
      }
    }

    return View(bookingId);
  }


  
  public async Task<List<int>> AssignAvailableVillaNumberByVilla(int villaId, CancellationToken cancellationToken = default)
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


  [HttpPost]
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



  [HttpPost]
  [Authorize(Roles = DefaultRoles.Admin)]
  public async Task<IActionResult> CheckOut(Booking booking, CancellationToken cancellationToken = default)
  {
    await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Completed, booking.VillaNumber, cancellationToken: cancellationToken);
    await _unitOfWork.CompleteAsync(cancellationToken);

    TempData["success"] = "Booking Completed Successfuly";
    return RedirectToAction(nameof(Details), new { id = booking.Id });
  }


  [HttpPost]
  [Authorize(Roles = DefaultRoles.Admin)]
  public async Task<IActionResult> Cancel(Booking booking, CancellationToken cancellationToken = default)
  {
    await _unitOfWork.Booking.UpdateStatus(booking.Id, SharedData.Status.Cancelled, default, cancellationToken: cancellationToken);
    await _unitOfWork.CompleteAsync(cancellationToken);

    TempData["success"] = "Booking Cancelled Successfuly";
    return RedirectToAction(nameof(Details), new { id = booking.Id });
  }



}

