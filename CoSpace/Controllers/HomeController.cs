using System.Diagnostics;
using CoSpace.Data;
using CoSpace.Models;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public HomeController(ApplicationDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var rooms = await _db.Rooms
            .AsNoTracking()
            .Include(r => r.Amenities)
            .Where(r => r.IsActive)
            .ToListAsync();

        var vm = new HomeViewModel
        {
            Featured = rooms.OrderByDescending(r => r.Capacity).Take(3).ToList(),
            RoomCount = rooms.Count,
            TotalSeats = rooms.Sum(r => r.Capacity),
            ApprovedReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Approved)
        };

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        vm.Today = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Room)
            .Where(r => r.Start >= today && r.Start < tomorrow
                        && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
            .OrderBy(r => r.Start)
            .Take(4)
            .ToListAsync();

        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = _userManager.GetUserId(User);
            var now = DateTime.Now;
            vm.NextReservation = await _db.Reservations
                .AsNoTracking()
                .Include(r => r.Room)
                .Where(r => r.UserId == userId && r.End > now
                            && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
                .OrderBy(r => r.Start)
                .FirstOrDefaultAsync();
        }

        return View(vm);
    }

    [Route("Home/StatusCode/{code:int}")]
    public IActionResult HttpStatus(int code)
    {
        Response.StatusCode = code;
        ViewData["Code"] = code;
        return View("StatusCode");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
