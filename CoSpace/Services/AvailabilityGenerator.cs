using CoSpace.Models;

namespace CoSpace.Services;

/// <summary>Generuje okna dostępności dla zakresu dat i wybranych dni tygodnia.</summary>
public static class AvailabilityGenerator
{
    public static IEnumerable<Availability> Generate(int roomId, DateOnly from, DateOnly to,
        IEnumerable<DayOfWeek> days, TimeOnly open, TimeOnly close)
    {
        var daySet = days.ToHashSet();
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            if (!daySet.Contains(d.DayOfWeek)) continue;
            yield return new Availability
            {
                RoomId = roomId,
                Start = d.ToDateTime(open),
                End = d.ToDateTime(close)
            };
        }
    }

    public static readonly DayOfWeek[] Weekdays =
        { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
}
