using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vollo.Mvc.ViewModels;

public class VillaNumberVM
{
	public VillaNumber VillaNumber { get; set; }

	// Tells Save() whether the form edits an existing room or creates a new one. The old
	// code guessed this from VillaNumber.Id, but that column is not the key here and is
	// always 0, so every edit looked like a new record. #LEARN-08
	public bool IsEdit { get; set; }

	public IEnumerable<SelectListItem>? VillaList { get; set; } 
}
