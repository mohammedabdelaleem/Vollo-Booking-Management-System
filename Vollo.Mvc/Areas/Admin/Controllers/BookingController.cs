using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace Vollo.Mvc.Areas.Admin.Controllers
{
    [Area(DefaultRoles.Admin)]
    [Authorize(Roles = DefaultRoles.Admin)]
    public class BookingController(IUnitOfWork unitOfWork) : Controller
    {
		private readonly IUnitOfWork _unitOfWork = unitOfWork;


		// invoke index page[view]
		// index view using DataTable Plugin which call api to get data ==> /Admin/Booking/GetAllJson?status=....,
		// mvc has a built-in structure to call and deal with api 
		// index has a table which fill up with data comming from api 

		// Remember :  these two snippets are doing the same job, just on different sides of a web app , Get Variable Value From Query String
		// 	(1) Server Side
		// 	    string status = Context.Request.Query["status"].ToString();

		//  (2) Client Side
		/* 
		   var urlParams = new URLSearchParams(window.location.search)
	       var status = urlParams.get('status') 
        */

		

		public IActionResult Index()
        {
            return View();
        }

        #region Api Calls

        [HttpGet]
		// Admin/Booking/GetAllJson?status=Pending
		public async Task<IActionResult> GetAllJson(string status = SharedData.Status.Approved,CancellationToken cancellationToken=default)
        {
            IEnumerable<Booking> bookings = await _unitOfWork.Booking.GetAllAsync
                        (
                            cancellationToken: cancellationToken
                        );

			if (!string.IsNullOrEmpty(status))
				bookings = bookings.Where(x => x.Status.ToLower().Equals(status.ToLower()));

			// Send only the columns the table shows. Serializing the entity also sent the related user record.
			var rows = bookings.Select(x => new
			{
				x.Id, x.Name, x.Phone, x.Email, x.Status, x.CheckInDate, x.Nights, x.TotalCost
			});

			return Json(new {data=rows});
        }
		#endregion

	}
}
