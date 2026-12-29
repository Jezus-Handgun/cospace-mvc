using System.ComponentModel.DataAnnotations;
using System.Reflection;
using CoSpace.Models;

namespace CoSpace.Infrastructure;

public static class EnumExtensions
{
    /// <summary>Zwraca nazwę z atrybutu [Display(Name=...)].</summary>
    public static string DisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }

    public static string BadgeClass(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "status-pending",
        ReservationStatus.Approved => "status-approved",
        ReservationStatus.Rejected => "status-rejected",
        ReservationStatus.Cancelled => "status-cancelled",
        _ => "bg-secondary"
    };

    public static string Icon(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "bi-hourglass-split",
        ReservationStatus.Approved => "bi-check-circle-fill",
        ReservationStatus.Rejected => "bi-x-circle-fill",
        ReservationStatus.Cancelled => "bi-slash-circle",
        _ => "bi-question-circle"
    };

    public static string Icon(this RoomType type) => type switch
    {
        RoomType.ConferenceRoom => "bi-easel2",
        RoomType.MeetingRoom => "bi-people",
        RoomType.HotDesk => "bi-laptop",
        RoomType.PrivateOffice => "bi-door-closed",
        _ => "bi-building"
    };

    /// <summary>Kolor statusu w kalendarzu (FullCalendar).</summary>
    public static string CalendarColor(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "#f59e0b",
        ReservationStatus.Approved => "#10b981",
        ReservationStatus.Rejected => "#ef4444",
        ReservationStatus.Cancelled => "#94a3b8",
        _ => "#64748b"
    };
}
