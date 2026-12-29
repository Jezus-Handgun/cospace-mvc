using System.ComponentModel.DataAnnotations;
using CoSpace.Models;

namespace CoSpace.ViewModels;

/// <summary>Filtry listy sal.</summary>
public class RoomFilterViewModel
{
    [Display(Name = "Szukaj")]
    public string? Q { get; set; }

    [Display(Name = "Typ")]
    public RoomType? Type { get; set; }

    [Display(Name = "Min. liczba osób")]
    [Range(1, 500)]
    public int? MinCapacity { get; set; }

    [Display(Name = "Udogodnienia")]
    public List<int> AmenityIds { get; set; } = new();

    [Display(Name = "Sortuj")]
    public string Sort { get; set; } = "name";

    public List<Room> Rooms { get; set; } = new();
    public List<Amenity> AllAmenities { get; set; } = new();
}

public class RoomDetailsViewModel
{
    public Room Room { get; set; } = null!;
    public int UpcomingReservations { get; set; }
    public DateTime? NextFreeDay { get; set; }
}

/// <summary>Formularz dodawania/edycji sali w panelu admina.</summary>
public class RoomFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Podaj nazwę sali.")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "Nazwa musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Nazwa")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Dodaj opis sali.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "Opis musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Opis")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Typ")]
    public RoomType Type { get; set; }

    [Required(ErrorMessage = "Podaj liczbę miejsc.")]
    [Range(1, 500, ErrorMessage = "Liczba miejsc musi wynosić od {1} do {2}.")]
    [Display(Name = "Liczba miejsc")]
    public int? Capacity { get; set; }

    [Required(ErrorMessage = "Podaj cenę.")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Cena musi wynosić od {1} do {2} zł.")]
    [Display(Name = "Cena za godzinę (zł)")]
    public decimal? PricePerHour { get; set; }

    [Required(ErrorMessage = "Podaj lokalizację.")]
    [StringLength(100)]
    [Display(Name = "Lokalizacja")]
    public string Location { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Kolor w formacie #RRGGBB.")]
    [Display(Name = "Kolor w kalendarzu")]
    public string Color { get; set; } = "#4f46e5";

    [Display(Name = "Aktywna (widoczna i dostępna do rezerwacji)")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Udogodnienia")]
    public List<int> AmenityIds { get; set; } = new();

    public List<Amenity> AllAmenities { get; set; } = new();
}

public class HomeViewModel
{
    public List<Room> Featured { get; set; } = new();
    public int RoomCount { get; set; }
    public int TotalSeats { get; set; }
    public int ApprovedReservations { get; set; }
    public Reservation? NextReservation { get; set; }
    /// <summary>Dzisiejsze aktywne rezerwacje (bez danych osobowych) – podgląd na stronie głównej.</summary>
    public List<Reservation> Today { get; set; } = new();
}
