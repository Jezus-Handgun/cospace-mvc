using System.ComponentModel.DataAnnotations;

namespace CoSpace.Models;

/// <summary>
/// Rejestr wysłanych powiadomień e-mail (podgląd w panelu administratora).
/// </summary>
public class EmailLog
{
    public int Id { get; set; }

    [Required, StringLength(256)]
    [Display(Name = "Odbiorca")]
    public string To { get; set; } = string.Empty;

    [Required, StringLength(200)]
    [Display(Name = "Temat")]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string HtmlBody { get; set; } = string.Empty;

    [Display(Name = "Data")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>"SMTP" albo "Pickup" (zapis do pliku .eml w trybie deweloperskim).</summary>
    [Required, StringLength(20)]
    [Display(Name = "Kanał")]
    public string Channel { get; set; } = "Pickup";

    [Display(Name = "Wysłano")]
    public bool Success { get; set; }

    [StringLength(1000)]
    [Display(Name = "Błąd")]
    public string? Error { get; set; }
}
