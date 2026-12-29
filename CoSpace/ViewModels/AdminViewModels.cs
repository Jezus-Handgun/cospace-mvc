using System.ComponentModel.DataAnnotations;
using CoSpace.Models;

namespace CoSpace.ViewModels;

public class DashboardViewModel
{
    public int ActiveReservations { get; set; }
    public int PendingReservations { get; set; }
    public int TodayReservations { get; set; }
    public decimal RevenueThisMonth { get; set; }
    public decimal RevenueLastMonth { get; set; }
    public int UsersCount { get; set; }
    public int ActiveRooms { get; set; }
    public double OccupancyNext7Days { get; set; }

    public List<string> DayLabels { get; set; } = new();
    public List<int> DayApproved { get; set; } = new();
    public List<int> DayPending { get; set; } = new();

    public List<RoomStat> RoomStats { get; set; } = new();
    public Dictionary<ReservationStatus, int> StatusCounts { get; set; } = new();
    public List<Reservation> Latest { get; set; } = new();
    public List<Reservation> Today { get; set; } = new();
}

public class RoomStat
{
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#4f46e5";
    public double AvailableHours { get; set; }
    public double ReservedHours { get; set; }
    public double Occupancy => AvailableHours > 0 ? Math.Min(100, ReservedHours / AvailableHours * 100) : 0;
    public decimal Revenue { get; set; }
}

public class AdminReservationFilter
{
    public ReservationStatus? Status { get; set; }
    public int? RoomId { get; set; }
    public string? Q { get; set; }
    [DataType(DataType.Date)] public DateTime? From { get; set; }
    [DataType(DataType.Date)] public DateTime? To { get; set; }
    public int Page { get; set; } = 1;

    public List<Reservation> Items { get; set; } = new();
    public List<Room> Rooms { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageSize { get; set; } = 15;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}

public class DecisionViewModel
{
    public int Id { get; set; }

    [StringLength(500, ErrorMessage = "Komentarz może mieć maksymalnie {1} znaków.")]
    [Display(Name = "Komentarz dla klienta")]
    public string? Comment { get; set; }
}

/// <summary>Pojedynczy termin dostępności.</summary>
public class AvailabilityFormViewModel
{
    [Required(ErrorMessage = "Wybierz salę.")]
    [Display(Name = "Sala")]
    public int? RoomId { get; set; }

    [Required(ErrorMessage = "Wybierz datę.")]
    [DataType(DataType.Date)]
    [Display(Name = "Data")]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Podaj godzinę otwarcia.")]
    [DataType(DataType.Time)]
    [Display(Name = "Od godziny")]
    public TimeOnly? From { get; set; } = new(8, 0);

    [Required(ErrorMessage = "Podaj godzinę zamknięcia.")]
    [DataType(DataType.Time)]
    [Display(Name = "Do godziny")]
    public TimeOnly? To { get; set; } = new(20, 0);

    public List<Room> Rooms { get; set; } = new();
}

/// <summary>Masowe generowanie terminów.</summary>
public class AvailabilityGenerateViewModel
{
    [Display(Name = "Sale")]
    public List<int> RoomIds { get; set; } = new();

    [Required(ErrorMessage = "Podaj datę początkową.")]
    [DataType(DataType.Date)]
    [Display(Name = "Od dnia")]
    public DateTime? DateFrom { get; set; }

    [Required(ErrorMessage = "Podaj datę końcową.")]
    [DataType(DataType.Date)]
    [Display(Name = "Do dnia")]
    public DateTime? DateTo { get; set; }

    [Display(Name = "Dni tygodnia")]
    public List<DayOfWeek> Days { get; set; } = new();

    [Required(ErrorMessage = "Podaj godzinę otwarcia.")]
    [DataType(DataType.Time)]
    [Display(Name = "Od godziny")]
    public TimeOnly? From { get; set; } = new(8, 0);

    [Required(ErrorMessage = "Podaj godzinę zamknięcia.")]
    [DataType(DataType.Time)]
    [Display(Name = "Do godziny")]
    public TimeOnly? To { get; set; } = new(20, 0);

    public List<Room> Rooms { get; set; } = new();
}

public class AvailabilityListViewModel
{
    public int? RoomId { get; set; }
    public DateTime WeekStart { get; set; }
    public List<Room> Rooms { get; set; } = new();
    public List<AvailabilityRow> Rows { get; set; } = new();
}

public class AvailabilityRow
{
    public Availability Window { get; set; } = null!;
    public int ActiveReservations { get; set; }
    public double ReservedHours { get; set; }
}

public class UserRow
{
    public AppUser User { get; set; } = null!;
    public bool IsAdmin { get; set; }
    public int Reservations { get; set; }
    public int Active { get; set; }
    public decimal Spent { get; set; }
}
