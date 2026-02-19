using Microsoft.AspNetCore.Mvc;
using Rotativa.AspNetCore;

namespace Vollo.Mvc.Controllers;
public class VillaController(IUnitOfWork unitOfWork) : Controller
{
	private readonly IUnitOfWork _unitOfWork = unitOfWork;

	public async Task<IActionResult> Details(int id,CancellationToken cancellationToken=default)
	{
		return View(await _unitOfWork.Villa.GetAsync(x=>x.Id == id, cancellationToken:cancellationToken));
	}

  public  async Task<IActionResult> GenerateVillaViewAsPdf(int id, CancellationToken cancellationToken=default)
  {
	if (await _unitOfWork.Villa.GetAsync(x => x.Id == id,include:q=>q.Include(x=>x.Amenities), cancellationToken: cancellationToken) is not { } villa)
	  return View("NotFound");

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
