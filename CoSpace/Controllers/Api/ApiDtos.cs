using CoSpace.Infrastructure;
using CoSpace.Models;

namespace CoSpace.Controllers.Api;

public record RoomDto(int Id, string Name, string Type, string TypeText, int Capacity, decimal PricePerHour,
    string PriceText, string Location, string Color, IEnumerable<string> Amenities);

public record RangeDto(string Start, string End, double Hours);

public record DayAvailabilityDto(int RoomId, string Date, decimal PricePerHour, int Capacity, int SlotMinutes,
    int MinMinutes, int MaxHours, IEnumerable<RangeDto> Windows, IEnumerable<RangeDto> Busy, IEnumerable<RangeDto> Free);

public record CalendarEventDto
{
    public string? Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public DateTime Start { get; init; }
    public DateTime End { get; init; }
    public string? Color { get; init; }
    public string? TextColor { get; init; }
    public string? Display { get; init; }
    public string? Url { get; init; }
    public object? ExtendedProps { get; init; }
}

public record ReservationDto
{
    public int Id { get; init; }
    public int RoomId { get; init; }
    public string RoomName { get; init; } = string.Empty;
    public string RoomColor { get; init; } = string.Empty;
    public int RoomCapacity { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string UserEmail { get; init; } = string.Empty;
    public string? Company { get; init; }
    public DateTime Start { get; init; }
    public DateTime End { get; init; }
    public string TermText { get; init; } = string.Empty;
    public string HoursText { get; init; } = string.Empty;
    public int Attendees { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public ReservationStatus Status { get; init; }
    public string StatusText { get; init; } = string.Empty;
    public string PriceText { get; init; } = string.Empty;
    public string CreatedText { get; init; } = string.Empty;
    public string? AdminComment { get; init; }
    public bool HasConflict { get; init; }
    public bool CanCancel { get; init; }

    public static ReservationDto From(Reservation r, bool hasConflict = false) => new()
    {
        Id = r.Id,
        RoomId = r.RoomId,
        RoomName = r.Room?.Name ?? string.Empty,
        RoomColor = r.Room?.Color ?? "#64748b",
        RoomCapacity = r.Room?.Capacity ?? 0,
        UserName = r.User?.FullName ?? string.Empty,
        UserEmail = r.User?.Email ?? string.Empty,
        Company = r.User?.Company,
        Start = r.Start,
        End = r.End,
        TermText = Format.Range(r.Start, r.End),
        HoursText = Format.HoursText(r.Hours),
        Attendees = r.Attendees,
        Title = r.Title,
        Notes = r.Notes,
        Status = r.Status,
        StatusText = r.Status.DisplayName(),
        PriceText = r.TotalPrice.Money(),
        CreatedText = r.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
        AdminComment = r.AdminComment,
        HasConflict = hasConflict,
        CanCancel = r.CanBeChangedByUser
    };
}

public record DecisionRequest(string? Comment);
