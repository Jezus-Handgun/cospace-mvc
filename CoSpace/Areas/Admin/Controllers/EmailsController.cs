using CoSpace.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Areas.Admin.Controllers;

/// <summary>Podgląd wysłanych powiadomień e-mail.</summary>
public class EmailsController : AdminControllerBase
{
    private readonly ApplicationDbContext _db;

    public EmailsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.EmailLogs.AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .Take(100)
            .ToListAsync();
        return View(items);
    }

    // Treść HTML wiadomości – wyświetlana w <iframe> w oknie modalnym.
    public async Task<IActionResult> Show(int id)
    {
        var mail = await _db.EmailLogs.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (mail is null)
            return NotFound();
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; img-src data:";
        return Content(mail.HtmlBody, "text/html; charset=utf-8");
    }
}
