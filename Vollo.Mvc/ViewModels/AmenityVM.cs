using Microsoft.AspNetCore.Mvc.Rendering;

namespace Vollo.Mvc.ViewModels;

public class AmenityVM
{
	public Amenity Amenity { get; set; }
	public IEnumerable<SelectListItem>? VillaList { get; set; } 
}
