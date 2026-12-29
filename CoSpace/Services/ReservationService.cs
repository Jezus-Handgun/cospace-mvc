using CoSpace.Data;
using CoSpace.Models;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Services;

public record TimeRange(DateTime Start, DateTime End)
{
    public double Hours => (End - Start).TotalHours;
}

/// <summary>Dostępność sali w wybranym dniu.</summary>
public class DayAvailability
{
    public int RoomId { get; init; }
    public DateOnly Date { get; init; }
    /// <summary>Okna dostępności zdefiniowane przez administratora.</summary>
    public List<TimeRange> Windows { get; init; } = new();
    /// <summary>Zajęte przedziały (rezerwacje oczekujące i zatwierdzone).</summary>
    public List<TimeRange> Busy { get; init; } = new();
    /// <summary>Wolne przedziały = okna minus zajęte (minus przeszłość dla dnia dzisiejszego).</summary>
    public List<TimeRange> Free { get; init; } = new();
}

public class ReservationService
{
    private readonly ApplicationDbContext _db;

    public ReservationService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Zapytanie o rezerwacje blokujące salę.</summary>
    public IQueryable<Reservation> ActiveReservations() =>
        _db.Reservations.Where(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved);

    public async Task<DayAvailability> GetDayAvailabilityAsync(int roomId, DateOnly date, int? excludeReservationId = null)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var windows = await _db.Availabilities
            .Where(a => a.RoomId == roomId && a.Start < dayEnd && a.End > dayStart)
            .OrderBy(a => a.Start)
            .Select(a => new { a.Start, a.End })
            .ToListAsync();

        var busy = await ActiveReservations()
            .Where(r => r.RoomId == roomId && r.Start < dayEnd && r.End > dayStart
                        && (excludeReservationId == null || r.Id != excludeReservationId))
            .OrderBy(r => r.Start)
            .Select(r => new { r.Start, r.End })
            .ToListAsync();

        var windowRanges = windows
            .Select(w => new TimeRange(Max(w.Start, dayStart), Min(w.End, dayEnd)))
            .ToList();
        var busyRanges = busy
            .Select(b => new TimeRange(Max(b.Start, dayStart), Min(b.End, dayEnd)))
            .ToList();

        // Nie można rezerwować w przeszłości: dla dzisiaj odcinamy czas do najbliższej pełnej "połówki".
        var notBefore = RoundUp(DateTime.Now, ReservationRules.SlotMinutes);

        var free = new List<TimeRange>();
        foreach (var w in windowRanges)
        {
            var cursor = Max(w.Start, notBefore);
            foreach (var b in busyRanges.Where(b => b.End > w.Start && b.Start < w.End).OrderBy(b => b.Start))
            {
                if (b.Start > cursor)
                    AddIfLongEnough(free, cursor, Min(b.Start, w.End));
                cursor = Max(cursor, b.End);
            }
            if (cursor < w.End)
                AddIfLongEnough(free, cursor, w.End);
        }

        return new DayAvailability
        {
            RoomId = roomId,
            Date = date,
            Windows = windowRanges,
            Busy = busyRanges,
            Free = free
        };
    }

    /// <summary>
    /// Walidacja reguł biznesowych. Zwraca komunikat błędu albo null, gdy wszystko jest w porządku.
    /// </summary>
    public async Task<string?> ValidateAsync(int roomId, DateTime start, DateTime end, int attendees, int? excludeReservationId = null)
    {
        var room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roomId);
        if (room is null)
            return "Wybrana sala nie istnieje.";
        if (!room.IsActive)
            return "Wybrana sala jest obecnie niedostępna do rezerwacji.";

        if (end <= start)
            return "Godzina zakończenia musi być późniejsza niż godzina rozpoczęcia.";
        if (start.Minute % ReservationRules.SlotMinutes != 0 || end.Minute % ReservationRules.SlotMinutes != 0
            || start.Second != 0 || end.Second != 0)
            return $"Rezerwacje zaczynają się i kończą co {ReservationRules.SlotMinutes} minut.";
        if (start < DateTime.Now)
            return "Nie można rezerwować terminu w przeszłości.";
        if (start > DateTime.Today.AddDays(ReservationRules.MaxDaysAhead))
            return $"Rezerwować można najwyżej {ReservationRules.MaxDaysAhead} dni do przodu.";

        var duration = end - start;
        if (duration.TotalMinutes < ReservationRules.MinDurationMinutes)
            return $"Minimalny czas rezerwacji to {ReservationRules.MinDurationMinutes} minut.";
        if (duration.TotalHours > ReservationRules.MaxDurationHours)
            return $"Maksymalny czas jednej rezerwacji to {ReservationRules.MaxDurationHours} godzin.";

        if (attendees < 1)
            return "Liczba osób musi wynosić co najmniej 1.";
        if (attendees > room.Capacity)
            return $"Sala „{room.Name}” mieści maksymalnie {room.Capacity} os.";

        var insideWindow = await _db.Availabilities
            .AnyAsync(a => a.RoomId == roomId && a.Start <= start && a.End >= end);
        if (!insideWindow)
            return "Wybrany przedział nie mieści się w godzinach dostępności sali.";

        var overlaps = await ActiveReservations()
            .AnyAsync(r => r.RoomId == roomId
                           && (excludeReservationId == null || r.Id != excludeReservationId)
                           && r.Start < end && start < r.End);
        if (overlaps)
            return "Ten termin jest już zajęty. Wybierz inny przedział czasu.";

        return null;
    }

    /// <summary>Sprawdza, czy zatwierdzenie nie spowoduje konfliktu z inną zatwierdzoną rezerwacją.</summary>
    public Task<bool> HasApprovedConflictAsync(Reservation reservation) =>
        _db.Reservations.AnyAsync(r => r.RoomId == reservation.RoomId
                                       && r.Id != reservation.Id
                                       && r.Status == ReservationStatus.Approved
                                       && r.Start < reservation.End && reservation.Start < r.End);

    public static decimal CalculatePrice(Room room, DateTime start, DateTime end) =>
        Math.Round(room.PricePerHour * (decimal)(end - start).TotalHours, 2, MidpointRounding.AwayFromZero);

    public static DateTime RoundUp(DateTime value, int minutes)
    {
        var ticks = TimeSpan.FromMinutes(minutes).Ticks;
        return new DateTime((value.Ticks + ticks - 1) / ticks * ticks, value.Kind);
    }

    private static void AddIfLongEnough(List<TimeRange> list, DateTime start, DateTime end)
    {
        if ((end - start).TotalMinutes >= ReservationRules.MinDurationMinutes)
            list.Add(new TimeRange(start, end));
    }

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}
