using CoSpace.Data;
using CoSpace.Models;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Areas.Admin.Controllers;

/// <summary>Lista użytkowników z podsumowaniem ich rezerwacji.</summary>
public class UsersController : AdminControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public UsersController(ApplicationDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
        var admins = (await _userManager.GetUsersInRoleAsync(Roles.Admin)).Select(u => u.Id).ToHashSet();
        var reservations = await _db.Reservations.AsNoTracking()
            .Select(r => new { r.UserId, r.Status, r.End, r.TotalPrice })
            .ToListAsync();

        var rows = users.Select(u =>
        {
            var mine = reservations.Where(r => r.UserId == u.Id).ToList();
            return new UserRow
            {
                User = u,
                IsAdmin = admins.Contains(u.Id),
                Reservations = mine.Count,
                Active = mine.Count(r => r.End > now && r.Status is ReservationStatus.Pending or ReservationStatus.Approved),
                Spent = mine.Where(r => r.Status == ReservationStatus.Approved).Sum(r => r.TotalPrice)
            };
        }).ToList();

        return View(rows);
    }
}
