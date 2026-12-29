using CoSpace.Data;
using CoSpace.Models;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    private readonly ApplicationDbContext _db;

    public DashboardController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);
        var horizon = today.AddDays(14);

        // Rezerwacje z ostatnich dwóch miesięcy i przyszłe – dalsze obliczenia w pamięci
        // (SQLite nie sumuje typu decimal).
        var recent = await _db.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.User)
            .Where(r => r.Start >= lastMonthStart)
            .ToListAsync();

        var rooms = await _db.Rooms.AsNoTracking().Where(r => r.IsActive).OrderBy(r => r.Name).ToListAsync();
        var weekEnd = today.AddDays(7);
        var windows = await _db.Availabilities.AsNoTracking()
            .Where(a => a.Start < weekEnd && a.End > today)
            .ToListAsync();

        bool IsActive(Reservation r) => r.Status is ReservationStatus.Pending or ReservationStatus.Approved;

        var vm = new DashboardViewModel
        {
            ActiveReservations = recent.Count(r => IsActive(r) && r.End > now),
            PendingReservations = recent.Count(r => r.Status == ReservationStatus.Pending && r.End > now),
            TodayReservations = recent.Count(r => IsActive(r) && r.Start.Date == today),
            RevenueThisMonth = recent.Where(r => r.Status == ReservationStatus.Approved && r.Start >= monthStart && r.Start < monthStart.AddMonths(1))
                .Sum(r => r.TotalPrice),
            RevenueLastMonth = recent.Where(r => r.Status == ReservationStatus.Approved && r.Start >= lastMonthStart && r.Start < monthStart)
                .Sum(r => r.TotalPrice),
            UsersCount = await _db.Users.CountAsync(),
            ActiveRooms = rooms.Count,
            Latest = (await _db.Reservations.AsNoTracking()
                    .Include(r => r.Room).Include(r => r.User)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(8)
                    .ToListAsync()),
            Today = recent.Where(r => IsActive(r) && r.Start.Date == today).OrderBy(r => r.Start).ToList()
        };

        // Wykres: rezerwacje na najbliższe 14 dni
        for (var d = today; d < horizon; d = d.AddDays(1))
        {
            vm.DayLabels.Add(d.ToString("ddd dd.MM"));
            vm.DayApproved.Add(recent.Count(r => r.Status == ReservationStatus.Approved && r.Start.Date == d));
            vm.DayPending.Add(recent.Count(r => r.Status == ReservationStatus.Pending && r.Start.Date == d));
        }

        // Obłożenie sal w najbliższych 7 dniach + przychód w bieżącym miesiącu
        foreach (var room in rooms)
        {
            var available = windows.Where(w => w.RoomId == room.Id)
                .Sum(w => (Min(w.End, weekEnd) - Max(w.Start, today)).TotalHours);
            var reserved = recent.Where(r => r.RoomId == room.Id && IsActive(r) && r.Start < weekEnd && r.End > today)
                .Sum(r => (Min(r.End, weekEnd) - Max(r.Start, today)).TotalHours);
            vm.RoomStats.Add(new RoomStat
            {
                Name = room.Name,
                Color = room.Color,
                AvailableHours = available,
                ReservedHours = reserved,
                Revenue = recent.Where(r => r.RoomId == room.Id && r.Status == ReservationStatus.Approved && r.Start >= monthStart)
                    .Sum(r => r.TotalPrice)
            });
        }
        var totalAvailable = vm.RoomStats.Sum(s => s.AvailableHours);
        vm.OccupancyNext7Days = totalAvailable > 0 ? vm.RoomStats.Sum(s => s.ReservedHours) / totalAvailable * 100 : 0;

        // Statusy wszystkich rezerwacji
        var statusCounts = await _db.Reservations
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();
        foreach (ReservationStatus s in Enum.GetValues<ReservationStatus>())
            vm.StatusCounts[s] = statusCounts.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        return View(vm);
    }

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
}
