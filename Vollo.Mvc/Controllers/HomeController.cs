using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Controllers
{
  public class HomeController(IUnitOfWork unitOfWork, IConfiguration configuration) : Controller
  {
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IConfiguration _configuration = configuration;

    [HttpGet]
    public IActionResult Test()
    {
      //return Json(_configuration.GetSection("StripeKeys:SecretKey").Value);
      //return Json(_configuration["StripeKeys:SecretKey"]);
      return Json(new { key = "_configuration.GetValue<string>(\"StripeKeys:SecretKey\")", value = _configuration.GetValue<string>("StripeKeys:SecretKey") });

    }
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

      if (nights <= 0)
        return BadRequest("Nights must be positive");

      if (checkInDate < DateOnly.FromDateTime(DateTime.Today))
        return BadRequest("Invalid date");

      var villas = await _unitOfWork.Villa.GetAllAsync(
          include: q => q.Include(x => x.Amenities),
          cancellationToken: cancellationToken);

      var villaNumbers = await _unitOfWork.VillaNumber.GetAllAsync(cancellationToken: cancellationToken);

      var bookings = await _unitOfWork.Booking.GetAllAsync(
          x => x.Status == SharedData.Status.CheckedIn ||
               x.Status == SharedData.Status.Approved,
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

  }
}
