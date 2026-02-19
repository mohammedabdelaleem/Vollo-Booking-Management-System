using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Areas.Admin.Controllers;

[Area(DefaultRoles.Admin)]
[Authorize(Roles = DefaultRoles.Admin)]
public class HomeController(IDashboardService dashboardService) : Controller
{
  private readonly IDashboardService _dashboardService = dashboardService;

  public IActionResult Index()
  {
    return View();
  }

  public IActionResult Error()
  {
    return View();
  }

  public async Task<IActionResult> GetTotalBookingsRadialChartData()
  {
    return Json(await _dashboardService.GetTotalBookingsRadialChartData());
  }


  public async Task<IActionResult> GetTotalUsersRadialChartData()
  {
    return Json(await _dashboardService.GetTotalUsersRadialChartData());
  }

  public async Task<IActionResult> GetTotalRevenueRadialChartData()
  {
    return Json(await _dashboardService.GetTotalRevenueRadialChartData());
  }

  public async Task<IActionResult> GetCustomerBookingsPieChartData()
  {
    return Json(await _dashboardService.GetCustomerBookingsPieChartData());
  }

  public async Task<IActionResult> GetCustomerAndBookingsLineChartData()
  {
    return Json(await _dashboardService.GetCustomerAndBookingsLineChartData());
  }
}
