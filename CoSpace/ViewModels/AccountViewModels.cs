using System.ComponentModel.DataAnnotations;
using CoSpace.Infrastructure;

namespace CoSpace.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Podaj adres e-mail.")]
    [EmailAddress(ErrorMessage = "Nieprawidłowy adres e-mail.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj hasło.")]
    [DataType(DataType.Password)]
    [Display(Name = "Hasło")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Zapamiętaj mnie")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Podaj imię.")]
    [StringLength(50, ErrorMessage = "Imię może mieć maksymalnie {1} znaków.")]
    [Display(Name = "Imię")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj nazwisko.")]
    [StringLength(50, ErrorMessage = "Nazwisko może mieć maksymalnie {1} znaków.")]
    [Display(Name = "Nazwisko")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Nazwa firmy może mieć maksymalnie {1} znaków.")]
    [Display(Name = "Firma (opcjonalnie)")]
    public string? Company { get; set; }

    [Required(ErrorMessage = "Podaj adres e-mail.")]
    [EmailAddress(ErrorMessage = "Nieprawidłowy adres e-mail.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Nieprawidłowy numer telefonu.")]
    [Display(Name = "Telefon (opcjonalnie)")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Podaj hasło.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi mieć od {2} do {1} znaków.")]
    [DataType(DataType.Password)]
    [Display(Name = "Hasło")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Powtórz hasło.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Hasła nie są identyczne.")]
    [Display(Name = "Powtórz hasło")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [MustBeTrue(ErrorMessage = "Musisz zaakceptować regulamin.")]
    [Display(Name = "Akceptuję regulamin rezerwacji")]
    public bool AcceptTerms { get; set; }

    public string? ReturnUrl { get; set; }
}
