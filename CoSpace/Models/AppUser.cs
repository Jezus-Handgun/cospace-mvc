using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace CoSpace.Models;

/// <summary>
/// Użytkownik systemu (rozszerzenie IdentityUser o dane osobowe).
/// </summary>
public class AppUser : IdentityUser
{
    [Required, StringLength(50)]
    [Display(Name = "Imię")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    [Display(Name = "Nazwisko")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Firma")]
    public string? Company { get; set; }

    [Display(Name = "Data rejestracji")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
