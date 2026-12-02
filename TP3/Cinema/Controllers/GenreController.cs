using Cinema.Data;
using Cinema.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    public GenreController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
        => View(await _db.Genres.AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new GenreRow(g.Id, g.Name, g.Movies.Count))
            .ToListAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        ModelState.Remove(nameof(Genre.Movies));
        if (!ModelState.IsValid) return View(genre);

        _db.Genres.Add(genre);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // DeleteBehavior.Restrict : la base refuse de supprimer un genre qui a encore des films
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await _db.Genres.FindAsync(id);
        if (genre is null) return NotFound();
        try
        {
            _db.Genres.Remove(genre);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Impossible de supprimer « {genre.Name} » : des films y sont rattachés.";
        }
        return RedirectToAction(nameof(Index));
    }
}

public record GenreRow(Guid Id, string Name, int MovieCount);
