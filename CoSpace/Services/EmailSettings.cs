namespace CoSpace.Services;

public class EmailSettings
{
    public string FromAddress { get; set; } = "rezerwacje@cospace.local";
    public string FromName { get; set; } = "CoSpace";
    /// <summary>Adres, na który trafiają powiadomienia o nowych rezerwacjach.</summary>
    public string AdminAddress { get; set; } = "admin@cospace.pl";
    /// <summary>Adres aplikacji używany w linkach w e-mailach.</summary>
    public string AppBaseUrl { get; set; } = "http://localhost:5044";
    /// <summary>Folder na pliki .eml, gdy SMTP nie jest skonfigurowany (tryb deweloperski).</summary>
    public string PickupDirectory { get; set; } = "App_Data/mail";
    public SmtpSettings Smtp { get; set; } = new();
}

public class SmtpSettings
{
    /// <summary>Puste = brak SMTP, wiadomości zapisywane są do PickupDirectory.</summary>
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
