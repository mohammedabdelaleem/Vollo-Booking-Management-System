using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Controllers
{
  public class HomeController(IUnitOfWork unitOfWork) : Controller
  {
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
      HomeVm homeVm = new()
      {
        Nights = 1,
        Villas = await _unitOfWork.Villa.GetAllAsync(include: q => q.Include(x => x.Amenities), cancellationToken: cancellationToken),
        CheckInDate = DateOnly.FromDateTime(DateTime.Now),
      };

      return View(homeVm);
    }

    [HttpPost]
    public async Task<IActionResult> GetVillaListByDate(
     DateOnly checkInDate,
     int nights,
     CancellationToken cancellationToken = default)
    {

      // PERFORMANCE and SECURITY - Limit every number that controls a loop. The room search
      // loops once per night, so "nights=2000000000" from an anonymous visitor would keep
      // the server's CPU busy. This is a "denial of service" attack. #LEARN-16
      if (!BookingRules.IsValidStay(checkInDate, nights))
        return BadRequest("Invalid date or number of nights");

      var villas = await _unitOfWork.Villa.GetAllAsync(
          include: q => q.Include(x => x.Amenities),
          cancellationToken: cancellationToken);

      var villaNumbers = await _unitOfWork.VillaNumber.GetAllAsync(cancellationToken: cancellationToken);

      // The search uses the same "busy room" rule as checkout, so they agree. #LEARN-11
      var bookings = await _unitOfWork.Booking.GetAllAsync(
          BookingRules.HoldingRooms(DateTime.UtcNow),
          cancellationToken: cancellationToken);

      //  group once - super
      var roomsByVilla = villaNumbers.GroupBy(x=>x.VillaId).ToDictionary(g=>g.Key, g=>g.ToList());


      var bookingsByVilla = bookings.GroupBy(x => x.VillaId)
                                    .ToDictionary(g => g.Key, g => g.ToList());

      foreach (var villa in villas)
      {
        roomsByVilla.TryGetValue(villa.Id, out List<VillaNumber> rooms);
        rooms ??= new List<VillaNumber>();

        bookingsByVilla.TryGetValue(villa.Id, out var villaBookings);
        villaBookings ??= new List<Booking>();

        var availableRoomForAllNights = SharedData.FindAvailableRoomForAllNights(
            villa.Id,
            rooms,
            villaBookings,
            checkInDate,
            nights

           );

        villa.IsAvailable = availableRoomForAllNights != null;
      }

      var model = new HomeVm
      {
        Villas = villas,
        Nights = nights,
        CheckInDate = checkInDate
      };

      return PartialView("_VillaList", model);
    }



    public IActionResult NotFound() => View();

    // Target of app.UseExceptionHandler("/Home/Error") in production
    public IActionResult Error() => View();

  }
}
