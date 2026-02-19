using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Controllers;
public class VillaNumberController(IUnitOfWork unitOfWork) : Controller
{
	private readonly IUnitOfWork _unitOfWork = unitOfWork;

	public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
	{
		return View(await _unitOfWork.VillaNumber.GetAsync(x => x.Id == id, include: q => q.Include(x => x.Villa), cancellationToken: cancellationToken));
	}
}
