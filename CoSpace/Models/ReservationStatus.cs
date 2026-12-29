using System.ComponentModel.DataAnnotations;

namespace CoSpace.Models;

public enum ReservationStatus
{
    [Display(Name = "Oczekuje")]
    Pending = 0,

    [Display(Name = "Zatwierdzona")]
    Approved = 1,

    [Display(Name = "Odrzucona")]
    Rejected = 2,

    [Display(Name = "Anulowana")]
    Cancelled = 3
}
