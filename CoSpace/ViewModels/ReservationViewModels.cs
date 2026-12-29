using System.ComponentModel.DataAnnotations;
using CoSpace.Models;

namespace CoSpace.ViewModels;

/// <summary>Formularz rezerwacji (tworzenie i edycja).</summary>
public class ReservationFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Wybierz salę.")]
    [Display(Name = "Sala")]
    public int? RoomId { get; set; }

    [Required(ErrorMessage = "Wybierz datę.")]
    [DataType(DataType.Date)]
    [Display(Name = "Data")]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Wybierz godzinę rozpoczęcia.")]
    [RegularExpression(@"^([01]\d|2[0-3]):(00|30)$", ErrorMessage = "Godzina w formacie GG:MM (co 30 min).")]
    [Display(Name = "Od")]
    public string? StartTime { get; set; }

    [Required(ErrorMessage = "Wybierz godzinę zakończenia.")]
    [RegularExpression(@"^([01]\d|2[0-4]):(00|30)$", ErrorMessage = "Godzina w formacie GG:MM (co 30 min).")]
    [Display(Name = "Do")]
    public string? EndTime { get; set; }

    [Required(ErrorMessage = "Podaj liczbę osób.")]
    [Range(1, 500, ErrorMessage = "Liczba osób musi wynosić od {1} do {2}.")]
    [Display(Name = "Liczba osób")]
    public int? Attendees { get; set; } = 1;

    [Required(ErrorMessage = "Podaj cel rezerwacji.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Cel musi mieć od {2} do {1} znaków.")]
    [Display(Name = "Cel / nazwa spotkania")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Uwagi mogą mieć maksymalnie {1} znaków.")]
    [Display(Name = "Uwagi dla obsługi (opcjonalnie)")]
    public string? Notes { get; set; }

    // --- dane pomocnicze widoku ---
    public List<Room> Rooms { get; set; } = new();
    public ReservationStatus? CurrentStatus { get; set; }

    public DateTime StartDateTime => Combine(StartTime);
    public DateTime EndDateTime => Combine(EndTime);

    private DateTime Combine(string? time)
    {
        if (Date is null || string.IsNullOrEmpty(time)) return DateTime.MinValue;
        var parts = time.Split(':');
        return Date.Value.Date.AddHours(int.Parse(parts[0])).AddMinutes(int.Parse(parts[1]));
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Date is not null && StartTime is not null && EndTime is not null
            && TimeOk(StartTime) && TimeOk(EndTime) && EndDateTime <= StartDateTime)
        {
            yield return new ValidationResult("Godzina zakończenia musi być późniejsza niż godzina rozpoczęcia.",
                new[] { nameof(EndTime) });
        }
    }

    private static bool TimeOk(string t) =>
        System.Text.RegularExpressions.Regex.IsMatch(t, @"^([01]\d|2[0-4]):(00|30)$");
}

public class MyReservationsViewModel
{
    public List<Reservation> Upcoming { get; set; } = new();
    public List<Reservation> History { get; set; } = new();
    public decimal SpentTotal { get; set; }
    public double HoursTotal { get; set; }
}
