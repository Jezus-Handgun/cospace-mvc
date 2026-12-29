namespace CoSpace.Services;

/// <summary>Stałe reguł biznesowych rezerwacji.</summary>
public static class ReservationRules
{
    /// <summary>Siatka czasu (rezerwacje zaczynają i kończą się co 30 minut).</summary>
    public const int SlotMinutes = 30;

    /// <summary>Minimalna długość rezerwacji w minutach.</summary>
    public const int MinDurationMinutes = 30;

    /// <summary>Maksymalna długość jednej rezerwacji w godzinach.</summary>
    public const int MaxDurationHours = 12;

    /// <summary>Jak daleko w przód można rezerwować (dni).</summary>
    public const int MaxDaysAhead = 90;
}
