using System.ComponentModel.DataAnnotations;

namespace CoSpace.Models;

public class Reservation
{
    public int Id { get; set; }

    [Display(Name = "Sala")]
    public int RoomId { get; set; }
    public Room? Room { get; set; }

    public string UserId { get; set; } = string.Empty;
    public AppUser? User { get; set; }

    [Display(Name = "Początek")]
    public DateTime Start { get; set; }

    [Display(Name = "Koniec")]
    public DateTime End { get; set; }

    [Range(1, 500)]
    [Display(Name = "Liczba osób")]
    public int Attendees { get; set; } = 1;

    [Required, StringLength(100)]
    [Display(Name = "Cel / nazwa spotkania")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Uwagi")]
    public string? Notes { get; set; }

    [Display(Name = "Status")]
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    [Display(Name = "Koszt")]
    public decimal TotalPrice { get; set; }

    [StringLength(500)]
    [Display(Name = "Komentarz administratora")]
    public string? AdminComment { get; set; }

    [Display(Name = "Utworzona")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Display(Name = "Zmieniona")]
    public DateTime? UpdatedAt { get; set; }

    public double Hours => (End - Start).TotalHours;

    /// <summary>Rezerwacja blokuje salę (oczekuje lub zatwierdzona).</summary>
    public bool IsActive => Status is ReservationStatus.Pending or ReservationStatus.Approved;

    /// <summary>Użytkownik może ją edytować/anulować tylko przed rozpoczęciem.</summary>
    public bool CanBeChangedByUser => IsActive && Start > DateTime.Now;
}
