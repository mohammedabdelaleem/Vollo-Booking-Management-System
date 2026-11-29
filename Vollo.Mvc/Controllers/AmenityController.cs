using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Controllers;
public class AmenityController(IUnitOfWork unitOfWork) : Controller
{
	private readonly IUnitOfWork _unitOfWork = unitOfWork;

	public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
	{
		var amenity = await _unitOfWork.Amenity.GetAsync(x => x.Id == id,include:q=>q.Include(x=>x.Villa), cancellationToken: cancellationToken);
		return amenity is null ? NotFound() : View(amenity); // #LEARN-18
	}
}
