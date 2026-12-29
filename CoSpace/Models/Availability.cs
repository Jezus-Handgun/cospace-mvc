using System.ComponentModel.DataAnnotations;

namespace CoSpace.Models;

/// <summary>
/// Termin dostępny do rezerwacji: okno czasowe, w którym sala przyjmuje rezerwacje.
/// </summary>
public class Availability
{
    public int Id { get; set; }

    [Display(Name = "Sala")]
    public int RoomId { get; set; }
    public Room? Room { get; set; }

    [Display(Name = "Od")]
    public DateTime Start { get; set; }

    [Display(Name = "Do")]
    public DateTime End { get; set; }

    public double Hours => (End - Start).TotalHours;
}
