using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Controllers;
public class VillaNumberController(IUnitOfWork unitOfWork) : Controller
{
	private readonly IUnitOfWork _unitOfWork = unitOfWork;

	// This searched the "Id" column, which isn't the key. Use both key parts:
	// /VillaNumber/Details/101?villaId=2 #LEARN-08
	public async Task<IActionResult> Details(int id, int villaId, CancellationToken cancellationToken = default)
	{
		var villaNumber = await _unitOfWork.VillaNumber.GetAsync(x => x.VillaNo == id && x.VillaId == villaId, include: q => q.Include(x => x.Villa), cancellationToken: cancellationToken);
		return villaNumber is null ? NotFound() : View(villaNumber);
	}
}
