using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vollo.Mvc.ViewModels;

public class VillaNumberVM
{
	public VillaNumber VillaNumber { get; set; }
	public IEnumerable<SelectListItem>? VillaList { get; set; } 
}
