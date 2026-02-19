namespace Vollo.Mvc.ViewModels;

public class HomeVm
{
	public int Nights { get; set; }
	public DateOnly CheckInDate { get; set; }
	public DateOnly? CheckOutDate { get; set; }

	public List<Villa> Villas { get; set; } = [];
}
