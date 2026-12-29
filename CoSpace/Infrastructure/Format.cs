using System.Globalization;

namespace CoSpace.Infrastructure;

public static class Format
{
    /// <summary>
    /// Kultura aplikacji: polska, ale z kropką jako separatorem dziesiętnym liczb,
    /// żeby pola &lt;input type="number"&gt; poprawnie wiązały się z modelem.
    /// Kwoty (format "C") nadal wyświetlają się po polsku: "120,00 zł".
    /// </summary>
    public static CultureInfo AppCulture { get; } = CreateCulture();

    private static CultureInfo CreateCulture()
    {
        var c = (CultureInfo)CultureInfo.GetCultureInfo("pl-PL").Clone();
        c.NumberFormat.NumberDecimalSeparator = ".";
        c.NumberFormat.NumberGroupSeparator = " ";
        c.NumberFormat.CurrencyDecimalSeparator = ",";
        return c;
    }

    public static string Money(this decimal value) => value.ToString("C", AppCulture);

    public static string Day(this DateTime d)
    {
        var text = d.ToString("dddd, d MMMM yyyy", AppCulture);
        return char.ToUpper(text[0], AppCulture) + text[1..];
    }

    public static string ShortDate(this DateTime d) => d.ToString("dd.MM.yyyy", AppCulture);

    public static string Time(this DateTime d) => d.ToString("HH:mm", AppCulture);

    public static string Range(DateTime start, DateTime end) =>
        start.Date == end.Date
            ? $"{start.ToString("ddd dd.MM.yyyy", AppCulture)}, {start:HH:mm}–{end:HH:mm}"
            : $"{start:dd.MM.yyyy HH:mm} – {end:dd.MM.yyyy HH:mm}";

    /// <summary>Liczba z jednym miejscem po przecinku, po polsku (np. 1,5).</summary>
    public static string Num(double value) => value.ToString("0.#", AppCulture).Replace('.', ',');

    public static string HoursText(double hours)
    {
        var text = hours.ToString("0.#", AppCulture).Replace('.', ',');
        return hours switch
        {
            1 => "1 godz.",
            _ => $"{text} godz."
        };
    }
}
