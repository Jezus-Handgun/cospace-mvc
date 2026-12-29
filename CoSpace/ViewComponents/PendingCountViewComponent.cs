using CoSpace.Data;
using CoSpace.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.ViewComponents;

/// <summary>Licznik rezerwacji oczekujących na zatwierdzenie (plakietka w menu admina).</summary>
public class PendingCountViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _db;

    public PendingCountViewComponent(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var now = DateTime.Now;
        var count = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending && r.End > now);
        return View(count);
    }
}
