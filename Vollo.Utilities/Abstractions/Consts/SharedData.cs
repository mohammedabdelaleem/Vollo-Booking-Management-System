using Vollo.Domain.Entities;

namespace Vollo.Utilities.Abstractions.Consts;

public static class SharedData
    {
	public enum SettingsPhotoes
	{
		Logo = 1 , 
		MiddleBanner = 2,          
		LastBanner = 3
	} 

	public const string StateManagementKey = "Cart";
	public const string MainTitle = "Dashboard_X";

  public const string WebsiteTitle = "Vollo - Booking System";


	public class Status
	{
		public const string Pending = "Pending";
		public const string Approved = "Approved";
		public const string CheckedIn = "CheckedIn";
		public const string Completed = "Completed";
		public const string Cancelled = "Cancelled";
		public const string Refunded = "Refunded";

		// The payment was received and the booking wasn't cancelled or refunded.
		// Keep this rule in one place, so pages can't disagree about it. #LEARN-06
		public static bool IsConfirmed(string? status) =>
			status is Approved or CheckedIn or Completed;

	}


  // Question it answers:
  // --- “For a given villa, how many rooms are available for the entire stay
  // (check-in date + number of nights), considering existing bookings?”
  /*
    public static int VillaRoomsAvailableCount(int villaId,
        List<VillaNumber> villaNumberList, DateOnly checkInDate, int nights,
       List<Booking> bookings)
  {


    List<int> bookingInDate = [];
    int finalAvailableRoomForAllNights = int.MaxValue;
    var roomsInVilla = villaNumberList.Where(x => x.VillaId == villaId).Count();


    for (int n = 0; n < nights; n++)
    {
      // if i need to make a book from 16 feb for 3 nights
      // here means : please check day 16, 17, 18, 19, 20 ==> check evey night
       
      var villasBooked = bookings.Where(u => u.CheckInDate <= checkInDate.AddDays(n)
      && u.CheckOutDate > checkInDate.AddDays(n) && u.VillaId == villaId);

      foreach (var booking in villasBooked)
      {
        if (!bookingInDate.Contains(booking.Id))
        {
          bookingInDate.Add(booking.Id);
        }
      }

      var totalAvailableRooms = roomsInVilla - bookingInDate.Count;
      if (totalAvailableRooms <= 0)
      {
        return 0;
      }
      else
      {
        if (finalAvailableRoomForAllNights > totalAvailableRooms)
        {
          finalAvailableRoomForAllNights = totalAvailableRooms;
        }
      }
    }

    return finalAvailableRoomForAllNights;
  }
  */

  public static int VillaRoomsAvailableCountXX(
    int villaId,
    int roomsCount,
    DateOnly checkInDate,
    int nights,
    List<Booking> bookings)
  {
    int minAvailable = int.MaxValue;

    //the guest needs the same room for all nights.
    //
    for (int n = 0; n < nights; n++)
    {
      var date = checkInDate.AddDays(n);

      int bookedCount = bookings.Count(b =>
          b.VillaId == villaId &&
          b.CheckInDate <= date &&
          b.CheckOutDate > date);

      int available = roomsCount - bookedCount;

      if (available <= 0)
        return 0;

      if (available < minAvailable)
        minAvailable = available;
    }

    return minAvailable;
  }



  public static VillaNumber? FindAvailableRoomForAllNights(
    int villaId,
    List<VillaNumber> rooms,
    List<Booking> bookings,
    DateOnly checkIn,
    int nights)
  {
    var villaRooms = rooms.Where(r => r.VillaId == villaId);

    foreach (var room in villaRooms)
    {
      bool roomBusy = false;

      for (int n = 0; n < nights; n++)
      {
        var date = checkIn.AddDays(n);

        bool bookedThisNight = bookings.Any(b =>
            b.VillaId == villaId &&
            b.VillaNumber == room.VillaNo &&
            b.CheckInDate <= date &&
            b.CheckOutDate > date);

        if (bookedThisNight)
        {
          roomBusy = true;
          break;
        }
      }

      if (!roomBusy)
        return room; // room for all nights
    }

    return null;
  }

}
