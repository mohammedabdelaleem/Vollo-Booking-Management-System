
using Microsoft.EntityFrameworkCore;

namespace Vollo.Application.Interfaces;


public interface IUnitOfWork : IDisposable
    {
  DbContext DbContext { get; } // for transactions 

  IVillaRepository Villa { get; set; }
		IVillaNumberRepository VillaNumber { get; set; }
		IAmenityRepository Amenity { get; set; }
    IBookingRepository Booking { get; set; }




    Task<int> CompleteAsync(CancellationToken cancellationToken = default); // save changes
    }

