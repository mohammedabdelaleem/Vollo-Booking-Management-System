
using Microsoft.AspNetCore.Identity;
using System.Linq.Expressions;
using Vollo.Infrastructure.Repository;

namespace Vollo.Mvc.Services
{
  public class DashboardService(IUnitOfWork unitOfWork,
  UserManager<ApplicationUser> userManager) : IDashboardService
  {

    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly UserManager<ApplicationUser> _userManager = userManager;


    // BUG - Month boundaries.
    // Problem 1: the previous month was kept in "static" fields. They are calculated once
    // for the whole application, so after the month changed, a running app kept comparing
    // with the old month until it restarted.
    // Problem 2: it mixed DateTime.UtcNow (year) with DateTime.Now (month). Near midnight
    // at the end of a month or year, these can disagree.
    // Fix: use UtcNow only, take the 1st of this month, and let AddMonths(-1) handle
    // January. These are instance fields, and the service is "Scoped" (new per request). #LEARN-07
    private readonly DateTime _currentMonthStartDay = new(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
    private DateTime _previouMonthStartDay => _currentMonthStartDay.AddMonths(-1);


    // BUG - "A != Pending || A != Cancelled" is ALWAYS true, because no value can equal
    // both. So every booking was counted, including unpaid and cancelled ones.
    // Fix: list the statuses we DO want. It also keeps out Refunded, and any status you
    // add later. It is an Expression (not a normal method), so EF Core can translate it
    // to SQL and filter inside the database. #LEARN-07
    private static readonly Expression<Func<Booking, bool>> IsConfirmedBooking =
        x => x.Status == SharedData.Status.Approved ||
             x.Status == SharedData.Status.CheckedIn ||
             x.Status == SharedData.Status.Completed;

    // The same statuses plus a start date, so SQL does BOTH filters and old rows are never
    // loaded into memory. SharedData.Status.IsConfirmed has the same list for C# code; EF
    // can't translate a call to that method. If you change one list, change all of them. #LEARN-07
    private static Expression<Func<Booking, bool>> ConfirmedSince(DateTime since) =>
        x => x.BookingDate >= since &&
             (x.Status == SharedData.Status.Approved ||
              x.Status == SharedData.Status.CheckedIn ||
              x.Status == SharedData.Status.Completed);


    public async Task<RadialBarChartVM> GetTotalBookingsRadialChartData()
    {
      // Only paid, active or finished bookings count. #LEARN-07
      var bookings = await _unitOfWork.Booking.GetAllAsync(IsConfirmedBooking);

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
      // Only paid, active or finished bookings count. #LEARN-07
      var bookings = await _unitOfWork.Booking.GetAllAsync(IsConfirmedBooking);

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

      // The line chart uses the same rule, so it agrees with the totals above it. #LEARN-07
      var since = DateTime.UtcNow.AddDays(-40);
      var confirmed = await _unitOfWork.Booking.GetAllAsync(ConfirmedSince(since));

      var bookingDate = confirmed
          .Where(x => x.BookingDate.Date <= DateTime.UtcNow.Date)
          .GroupBy(x => x.BookingDate.Date)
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


      // Confirmed bookings from the last 40 days, filtered in the database. #LEARN-07
      var bookings = await _unitOfWork.Booking.GetAllAsync(ConfirmedSince(DateTime.UtcNow.AddDays(-40)));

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
