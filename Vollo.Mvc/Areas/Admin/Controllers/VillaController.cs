using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vollo.Application.Interfaces;


namespace Vollo.Mvc.Areas.Admin.Controllers;

[Authorize(Roles = DefaultRoles.Admin)]
[Area(DefaultRoles.Admin)]
public class VillaController(
	IUnitOfWork unitIfWork,
	IFileService fileService) : Controller
{
	private readonly IUnitOfWork _unitIfWork = unitIfWork;
	private readonly IFileService _fileService = fileService;

	[HttpGet]
	public async Task<IActionResult> Index(CancellationToken cancellationToken=default)
	{
		var villas = await _unitIfWork.Villa.GetAllAsync(cancellationToken:cancellationToken);
		return View(villas);
	}

	[HttpGet]
	public async Task<IActionResult> Edit(int? id , CancellationToken cancellationToken=default)
	{
		if(id == null)
		{
			return View(new Villa());
		}else
		{
			var villa = await _unitIfWork.Villa.GetAsync(x=>x.Id==id, cancellationToken:cancellationToken);
			return villa is null ? NotFound() : View(villa); // #LEARN-18
		}		
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> Save(Villa item, IFormFile? file, CancellationToken cancellationToken = default)
	{
		// Admin uploads are checked too: an admin account can be stolen or tricked. #LEARN-03
		if (file != null && await ImageRules.DetectExtensionAsync(file, cancellationToken) is null)
			ModelState.AddModelError("file", ImageRules.ErrorMessage);

		if (!ModelState.IsValid)
		{
			return View(nameof(Edit), item);
		}

		else
		{
			if (item.Id == 0) // create
			{
				if (file != null)
				{
					item.ImageUrl = await _fileService.UploadImageAsync(file, "Villa", cancellationToken: cancellationToken);
				}
				else
				{
					item.ImageUrl = "x.png";
				}
				TempData["success"] = "Item Has Created Successfuly";
			}
			else  // update
			{
				// SECURITY - The current image name comes from the DATABASE. The posted
				// hidden "ImageUrl" field can be edited, and was used to delete files. #LEARN-03
				var currentImage = await _unitIfWork.Villa.GetImageFileAsync(item.Id, cancellationToken);

				if (file != null)
				{
					item.ImageUrl = await _fileService.UploadImageAsync(file, "Villa", currentImage, cancellationToken);
				}
				else
				{
					item.ImageUrl = currentImage;
				}
				TempData["success"] = "Villa Has Updated Successfuly";
			}

			await _unitIfWork.Villa.SaveAsync(item, User.Identity.Name, cancellationToken: cancellationToken);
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
		var item = await _unitIfWork.Villa.GetAsync(x => x.Id == id, cancellationToken: cancellationToken);

		if (item is null)
			return Json(new { success = false, message = "Villa not found." });

		// The database refuses to delete a villa that other rows still point to (a "foreign
		// key"). Check first, so the admin gets an explanation and not a crash. #LEARN-18
		if (await _unitIfWork.Booking.IsExistsAsync(x => x.VillaId == id, cancellationToken))
			return Json(new { success = false, message = "This villa has bookings, so it can't be deleted." });

		if (await _unitIfWork.Amenity.IsExistsAsync(x => x.VillaId == id, cancellationToken))
			return Json(new { success = false, message = "Delete this villa's amenities first." });

		string filename = await _unitIfWork.Villa.GetImageFileAsync(item.Id, cancellationToken);

		_unitIfWork.Villa.Remove(item);
		try
		{
			await _unitIfWork.CompleteAsync(cancellationToken);
		}
		catch (DbUpdateException) // something started using it after our check
		{
			return Json(new { success = false, message = "This villa is in use, so it can't be deleted." });
		}

		// Delete the file LAST. A database delete can fail and be undone; a deleted file is
		// gone. The old order left villas with a missing picture. #LEARN-18
		_fileService.DeleteImage("Villa", filename);

		return Json(new { success = true, message = "Item Deleted Successfully" });
	}
}
