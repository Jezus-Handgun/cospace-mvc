using System.ComponentModel.DataAnnotations;

namespace CoSpace.Models;

/// <summary>
/// Udogodnienie sali (projektor, wideokonferencja...). Relacja wiele-do-wielu z Room.
/// </summary>
public class Amenity
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Podaj nazwę udogodnienia.")]
    [StringLength(50)]
    [Display(Name = "Nazwa")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Klasa ikony Bootstrap Icons, np. "bi-projector".</summary>
    [Required, StringLength(40)]
    [RegularExpression(@"^bi-[a-z0-9-]+$", ErrorMessage = "Ikona musi mieć format bi-nazwa (Bootstrap Icons).")]
    [Display(Name = "Ikona")]
    public string Icon { get; set; } = "bi-check2-circle";

    public ICollection<Room> Rooms { get; set; } = new List<Room>();
}
