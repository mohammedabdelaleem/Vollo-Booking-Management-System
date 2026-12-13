using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vollo.Mvc.Areas.Admin.Controllers;

[Area(DefaultRoles.Admin)]
[Authorize(Roles = DefaultRoles.Admin)]
public class AmenityController(IUnitOfWork unitIfWork) : Controller
{
	private readonly IUnitOfWork _unitIfWork = unitIfWork;

	[HttpGet]
	public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
	{
		var amenities = await _unitIfWork.Amenity.GetAllAsync(include: q => q.Include(x => x.Villa!), cancellationToken: cancellationToken);
		return View(amenities);
	}

	[HttpGet]
	public async Task<IActionResult> Edit(int? id, CancellationToken cancellationToken = default)
	{

		AmenityVM amenityVM = new()
		{
			VillaList = (await _unitIfWork.Villa.GetAllAsync(cancellationToken: cancellationToken))
						.Select(v => new SelectListItem { Text = v.Name, Value = v.Id.ToString() }),
		};

		if (id == null)
		{
			amenityVM.Amenity = new();
			return View(amenityVM);
		}
		else
		{
			var amenity = await _unitIfWork.Amenity.GetAsync(x => x.Id == id, include: q => q.Include(x => x.Villa!), cancellationToken: cancellationToken);
			// An id from the URL may not exist. Answer 404 instead of crashing. #LEARN-18
			if (amenity is null)
				return NotFound();

			amenityVM.Amenity = amenity;
			return View(amenityVM);
		}
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Save(AmenityVM amenityVM, CancellationToken cancellationToken = default)
	{
		if (!ModelState.IsValid)
		{
			amenityVM.VillaList = (await _unitIfWork.Villa.GetAllAsync(cancellationToken: cancellationToken))
						.Select(u => new SelectListItem { Text = u.Name, Value = u.Id.ToString() });

			return View(nameof(Edit), amenityVM);
		}

		else
		{
			if (amenityVM.Amenity.Id == 0) // create
			{
				TempData["success"] = "Amenity Has Been Created Successfuly";
			}
			else  // update
			{
				TempData["success"] = "Amenity Has Been Updated Successfuly";
			}

			await _unitIfWork.Amenity.SaveAsync(amenityVM.Amenity, User.Identity.Name, cancellationToken: cancellationToken);
			await _unitIfWork.CompleteAsync(cancellationToken);

		}

		return RedirectToAction(nameof(Index));
	}


	[HttpPost]
	[ValidateAntiForgeryToken]
	#region Don't forget
	/* 
 * Don't forget
	  <form id="deleteForm">
		   ====>  @Html.AntiForgeryToken()
	  </form>
*/
	#endregion
	public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
	{
		var item = await _unitIfWork.Amenity.GetAsync(x => x.Id == id, cancellationToken: cancellationToken);

		if (item is null) // for example, already deleted in another tab #LEARN-18
			return Json(new { success = false, message = "Amenity not found." });

		bool successed = _unitIfWork.Amenity.Remove(item);
		await _unitIfWork.CompleteAsync(cancellationToken);
		if (successed)
			return Json(new { success = true, message = "Amenity Deleted Successfully" });

		return Json(new { success = false, message = "Error While Deleting The Amenity" });
	}
}

