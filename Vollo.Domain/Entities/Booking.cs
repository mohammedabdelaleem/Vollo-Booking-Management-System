
namespace Vollo.Domain.Entities
{
  public class Booking : BaseEntity
  {

    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public int VillaId { get; set; }
    public Villa Villa { get; set; }

    [Display(Name= "Villa Number")]
    public int VillaNumber { get; set; }

    [NotMapped]
    public List<VillaNumber> VillaNumbers { get; set; } = []; // Available


    [Required]
      public string Name { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Required]
    public string Phone { get; set; }

    [Required]
    public DateOnly CheckInDate { get; set; }
    [Required]
    public DateOnly CheckOutDate { get; set; }

    public DateTime BookingDate { get; set; }
    public DateTime ActualCheckInDate { get; set; }
    public DateTime ActualCheckOutDate { get; set; }


    public bool IsPaymentSuccessful { get; set; } = false;
    public DateTime PaymentDate { get; set; }

    [Required]
    public int Nights { get; set; }


    [Required]
    public decimal PricePerNight { get; set; }


    public string Status { get; set; }

    // payment
    public string? StripeSessionId { get; set; }
    public string? StripePaymentIntentId { get; set; } // if we need to make a refund we can use this property directly


    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Total Cost")]
    public decimal TotalCost { get; set; }


  }
}
