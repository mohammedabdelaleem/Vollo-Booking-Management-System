
using Microsoft.AspNetCore.Identity;
using Vollo.Infrastructure.Repository;

namespace Vollo.Mvc.Services
{
  public class DashboardService(IUnitOfWork unitOfWork,
  UserManager<ApplicationUser> userManager) : IDashboardService
  {

    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager = userManager;


    // 13/1/2025
    // previous month : 12 , previous year : 2024

    static int _previousMonth = DateTime.UtcNow.Month == 1 ? 12 : DateTime.UtcNow.Month - 1;
    static int _previousYear = _previousMonth == 12 ? DateTime.UtcNow.Year - 1 : DateTime.UtcNow.Year;

    private readonly DateTime _previouMonthStartDay = new(_previousYear, _previousMonth, 1);
    private readonly DateTime _currentMonthStartDay = new(DateTime.UtcNow.Year, DateTime.Now.Month, 1);


    public async Task<RadialBarChartVM> GetTotalBookingsRadialChartData()
    {
      // Get all bookings except Pending & Cancelled
      var bookings = await _unitOfWork.Booking.GetAllAsync(
          x => x.Status != SharedData.Status.Pending ||
               x.Status != SharedData.Status.Cancelled
      );

      // Count bookings in current month (from 1st day until now)
      var totalBookingsByCurrentMonth = bookings.Count(
          x => x.BookingDate >= _currentMonthStartDay &&
               x.BookingDate <= DateTime.UtcNow
      );

      // Count bookings in previous month
      var totalBookingsByPreviousMonth = bookings.Count(
          x => x.BookingDate >= _previouMonthStartDay &&
               x.BookingDate < _currentMonthStartDay
      );

      /*
           {
              "totalCount": 120,
              "countInCurrentMonth": 35,
              "countInPreviousMonth": 15,
              "increasedRatio": 16.6,
              "hasRatioIncreased": true,
              "series":[45]
      }
        */

      return GetRadialBarChartVM(bookings.Count(), totalBookingsByCurrentMonth, totalBookingsByPreviousMonth);
    }

    public async Task<RadialBarChartVM> GetTotalUsersRadialChartData()
    {
      var users = await _userManager.Users.ToListAsync();

      var totalRegisteredUsersForCurrentMonth = users.Where(
          x => x.CreatedAt >= _currentMonthStartDay &&
          x.CreatedAt <= DateTime.UtcNow
          ).Count();

      var totalRegisteredUsersForPreviousMonth = users.Where(
          x => x.CreatedAt >= _previouMonthStartDay &&
          x.CreatedAt < _currentMonthStartDay
          ).Count();


      return GetRadialBarChartVM(users.Count(), totalRegisteredUsersForCurrentMonth, totalRegisteredUsersForPreviousMonth);
    }

    public async Task<RadialBarChartVM> GetTotalRevenueRadialChartData()
    {
      // Get all bookings except Pending & Cancelled
      var bookings = await _unitOfWork.Booking.GetAllAsync(
          x => x.Status != SharedData.Status.Pending ||
               x.Status != SharedData.Status.Cancelled
      );

      // Count bookings in current month (from 1st day until now)
      var totalRevenue = bookings.Sum(x => x.TotalCost);

      var totalRevenueForCurrentMonth = Convert.ToInt32(bookings.Where(
          x => x.BookingDate >= _currentMonthStartDay &&
          x.BookingDate <= DateTime.UtcNow
      ).Sum(x => x.TotalCost));

      var totalRevenueForPrevMonth = Convert.ToInt32(bookings.Where(
        x => x.BookingDate >= _previouMonthStartDay &&
        x.BookingDate < _currentMonthStartDay
    ).Sum(x => x.TotalCost));


      /*
           {
              "totalCount": 120,
              "countInCurrentMonth": 35,
              "countInPreviousMonth": 15,
              "increasedRatio": 16.6,
              "hasRatioIncreased": true,
              "series":[45]
      }
        */

      return GetRadialBarChartVM(Convert.ToInt32(totalRevenue), totalRevenueForCurrentMonth, totalRevenueForPrevMonth);

    }

    public async Task<LineChartVM> GetCustomerAndBookingsLineChartData()
    {
      // booking coresponding to the specific date 

      var bookingDate = (await _unitOfWork.Booking.GetAllAsync(
          x => x.BookingDate >= DateTime.UtcNow.AddDays(-40) &&
          x.BookingDate.Date <= DateTime.UtcNow.Date)
          ).GroupBy(x => x.BookingDate.Date)
          .Select(x => new
          {
            DateTime = x.Key,
            NewBookingsCount = x.Count()
          });


      var customerDate = await _userManager.Users.Where(
          x => x.CreatedAt >= DateTime.UtcNow.AddDays(-40) &&
          x.CreatedAt.Date <= DateTime.UtcNow.Date)
          .GroupBy(x => x.CreatedAt.Date)
          .Select(x => new
          {
            DateTime = x.Key,
            NewCustomersCount = x.Count()
          }).ToListAsync();

      var leftJoin = bookingDate.GroupJoin(customerDate,
          b => b.DateTime, c => c.DateTime,
          (booking, customer) => new
          {
            booking.DateTime,
            booking.NewBookingsCount,
            NewCustomersCount = customer.Select(x => x.NewCustomersCount).FirstOrDefault()
          });

      var rightJoin = customerDate.GroupJoin(bookingDate,
          c => c.DateTime, b => b.DateTime,
          (customer, booking) => new
          {
            customer.DateTime,
            NewBookingsCount = booking.Select(x => x.NewBookingsCount).FirstOrDefault(),
            customer.NewCustomersCount,
          });


      var mergeData = leftJoin.Union(rightJoin).OrderBy(x => x.DateTime).ToList();

      var newBookingData = mergeData.Select(x => x.NewBookingsCount).ToArray();
      var newCustomerData = mergeData.Select(x => x.NewCustomersCount).ToArray();
      var categories = mergeData.Select(x => x.DateTime.ToString("MM/dd/yyyy")).ToArray();

      var series = new List<ChartData>() {
            new ChartData {
                Name="New Bookings",
                Data=newBookingData
            },
            new ChartData {
                Name="New Customers",
                Data=newCustomerData
            },
            };

      LineChartVM lineChartVM = new()
      {
        Series = series,
        Categories = categories
      };

      return lineChartVM;
    }

    public async Task<PieChartVM> GetCustomerBookingsPieChartData()
    {
      // Get the whole Bookings [last 40 days]
      // Get All customers Who made 1 bookings 
      // calculate the returning customers bookings


      // Get all bookings except Pending & Cancelled
      var bookings = await _unitOfWork.Booking.GetAllAsync(
          x =>
          x.BookingDate >= DateTime.UtcNow.AddDays(-40)
          &&
          (x.Status != SharedData.Status.Pending ||
               x.Status != SharedData.Status.Cancelled)
      );

      var customersWithOneBooking = bookings
                  .GroupBy(x => x.UserId)
                  .Where(x => x.Count() == 1)
                  .Select(x => x.Key).ToList();

      var bookingsByNewCustomers = customersWithOneBooking.Count();
      var bookingsByReturningCustomers = bookings.Count() - bookingsByNewCustomers;

      var pieChartVM = new PieChartVM
      {
        Labels = ["New Customers Bookings", "Returning Customers Bookings"],
        Series = [bookingsByNewCustomers, bookingsByReturningCustomers],
      };

      return pieChartVM;
    }








    private static RadialBarChartVM GetRadialBarChartVM(int totalCount, int totalCurrentMonth, int totalPrevMonth)
    {
      var increaseDecreseRatio = 20;
      if (totalPrevMonth != 0)
      {
        increaseDecreseRatio =
                        (int)(((decimal)(totalCurrentMonth - totalPrevMonth)
                               / totalPrevMonth) * 100);
      }

      RadialBarChartVM radialBarChartVM = new RadialBarChartVM()
      {
        TotalCount = totalCount,
        CountInCurrentMonth = totalCurrentMonth,
        CountInPreviousMonth = totalPrevMonth,
        Series = new[] { Math.Abs(increaseDecreseRatio) },
        HasRatioIncreased = totalCurrentMonth > totalPrevMonth,

      };

      return radialBarChartVM;
    }

  }
}
