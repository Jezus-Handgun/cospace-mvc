using System.ComponentModel.DataAnnotations;

namespace CoSpace.Models;

/// <summary>
/// Usługa do rezerwacji: sala konferencyjna, salka spotkań, biurko lub biuro.
/// </summary>
public class Room
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Nazwa")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    [Display(Name = "Opis")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Typ")]
    public RoomType Type { get; set; }

    [Range(1, 500)]
    [Display(Name = "Liczba miejsc")]
    public int Capacity { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Cena za godzinę")]
    public decimal PricePerHour { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Lokalizacja")]
    public string Location { get; set; } = string.Empty;

    [Required, StringLength(7)]
    [Display(Name = "Kolor w kalendarzu")]
    public string Color { get; set; } = "#4f46e5";

    [Display(Name = "Aktywna")]
    public bool IsActive { get; set; } = true;

    public ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
    public ICollection<Availability> Availabilities { get; set; } = new List<Availability>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
