using Microsoft.AspNetCore.Mvc;
using Rotativa.AspNetCore;

namespace Vollo.Mvc.Controllers;
public class VillaController(IUnitOfWork unitOfWork, IWebHostEnvironment environment) : Controller
{
	private readonly IUnitOfWork _unitOfWork = unitOfWork;

	public async Task<IActionResult> Details(int id,CancellationToken cancellationToken=default)
	{
		var villa = await _unitOfWork.Villa.GetAsync(x=>x.Id == id, cancellationToken:cancellationToken);
		return villa is null ? NotFound() : View(villa); // #LEARN-18
	}

  public  async Task<IActionResult> GenerateVillaViewAsPdf(int id, CancellationToken cancellationToken=default)
  {
	if (await _unitOfWork.Villa.GetAsync(x => x.Id == id,include:q=>q.Include(x=>x.Amenities), cancellationToken: cancellationToken) is not { } villa)
	  return NotFound();

	// DEPLOYMENT - PDF export starts an external program, "wkhtmltopdf". It isn't a NuGet
	// package, so a new server may not have it. Explain that, instead of crashing.
	// To turn PDFs on, see README.md. #LEARN-19
	var toolFolder = Path.Combine(environment.WebRootPath, "Rotativa");
	if (!Directory.Exists(toolFolder) || !Directory.EnumerateFiles(toolFolder, "wkhtmltopdf*").Any())
	{
	  TempData["error"] = "PDF download isn't available right now.";
	  return RedirectToAction(nameof(Details), new { id });
	}

    return new ViewAsPdf("VillaPdf", villa, ViewData)
    {
      PageMargins = new Rotativa.AspNetCore.Options.Margins
      {
        Top = 0,
        Right = 0,
        Bottom = 0,
        Left = 0
      },
      PageHeight = 247, // A4 height in mm
      PageWidth = 210,  // A4 width in mm
      PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait,
      CustomSwitches = "--enable-local-file-access"
    };

  }
}
