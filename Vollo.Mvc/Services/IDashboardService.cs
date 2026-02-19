namespace Vollo.Mvc.Services
{
    public interface IDashboardService
    {
    public Task<RadialBarChartVM> GetTotalBookingsRadialChartData();	
    public Task<RadialBarChartVM> GetTotalUsersRadialChartData();	
    public Task<RadialBarChartVM> GetTotalRevenueRadialChartData();	
    public Task<PieChartVM> GetCustomerBookingsPieChartData();	
    public Task<LineChartVM> GetCustomerAndBookingsLineChartData();	
    }
}
