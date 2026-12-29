using CoSpace.Data;
using CoSpace.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Areas.Admin.Controllers;

/// <summary>Słownik udogodnień: CRUD.</summary>
public class AmenitiesController : AdminControllerBase
{
    private readonly ApplicationDbContext _db;

    public AmenitiesController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Items = await _db.Amenities.AsNoTracking()
            .Include(a => a.Rooms)
            .OrderBy(a => a.Name)
            .ToListAsync();
        return View(new Amenity());
    }

    [HttpPost]
    public async Task<IActionResult> Create(Amenity model)
    {
        model.Name = model.Name?.Trim() ?? string.Empty;
        if (await _db.Amenities.AnyAsync(a => a.Name == model.Name))
            ModelState.AddModelError(nameof(model.Name), "Takie udogodnienie już istnieje.");

        if (!ModelState.IsValid)
        {
            ViewBag.Items = await _db.Amenities.AsNoTracking().Include(a => a.Rooms).OrderBy(a => a.Name).ToListAsync();
            return View(nameof(Index), model);
        }

        _db.Amenities.Add(new Amenity { Name = model.Name, Icon = model.Icon });
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Dodano udogodnienie „{model.Name}”.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var amenity = await _db.Amenities.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        return amenity is null ? NotFound() : View(amenity);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Amenity model)
    {
        var amenity = await _db.Amenities.FirstOrDefaultAsync(a => a.Id == id);
        if (amenity is null)
            return NotFound();

        model.Name = model.Name?.Trim() ?? string.Empty;
        if (await _db.Amenities.AnyAsync(a => a.Name == model.Name && a.Id != id))
            ModelState.AddModelError(nameof(model.Name), "Takie udogodnienie już istnieje.");

        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        amenity.Name = model.Name;
        amenity.Icon = model.Icon;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Zapisano zmiany.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var amenity = await _db.Amenities.FirstOrDefaultAsync(a => a.Id == id);
        if (amenity is null)
            return NotFound();

        _db.Amenities.Remove(amenity); // powiązania w RoomAmenities usuwane kaskadowo
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Usunięto udogodnienie „{amenity.Name}”.";
        return RedirectToAction(nameof(Index));
    }
}
