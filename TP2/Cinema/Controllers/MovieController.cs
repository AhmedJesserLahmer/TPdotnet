using Cinema.Data;
using Cinema.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ReviewService _reviews;

    public MovieController(ApplicationDbContext db, ReviewService reviews)
    {
        _db = db;
        _reviews = reviews;
    }

    // Tri dynamique + pagination
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 5;

        ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
        ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";
        ViewData["SortOrder"] = sortOrder;

        IQueryable<Movie> query = _db.Movies.AsNoTracking().Include(m => m.Genre);
        query = sortOrder switch
        {
            "name" => query.OrderBy(m => m.Name),
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name),
            _ => query.OrderBy(m => m.Id),
        };

        var total = await query.CountAsync();
        var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewData["Page"] = page;
        ViewData["PageSize"] = pageSize;
        ViewData["TotalPages"] = (int)Math.Ceiling(total / (double)pageSize);
        return View(movies);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        ViewData["Reviews"] = await TryGetReviews(movie.Id);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, int rating, string comment, string? tags)
    {
        var review = new Review
        {
            MovieId = id,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment ?? string.Empty,
            Tags = (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
        };
        try { await _reviews.AddAsync(review); }
        catch (Exception) { TempData["Error"] = "MongoDB indisponible : avis non enregistré."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        // modele par defaut : IsAvailable = true -> case cochee
        return View(new Movie());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId,IsAvailable")] Movie movie)
    {
        ModelState.Remove(nameof(Movie.Genre));
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();
        await LoadGenres(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,IsAvailable")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        ModelState.Remove(nameof(Movie.Genre));
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }
        try
        {
            _db.Update(movie);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _db.Movies.AnyAsync(m => m.Id == id)) return NotFound();
            throw;
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenres(int? selected = null)
        => ViewData["GenreId"] = new SelectList(
            await _db.Genres.AsNoTracking().ToListAsync(), "Id", "Name", selected);

    private async Task<List<Review>> TryGetReviews(int movieId)
    {
        try { return await _reviews.ForMovieAsync(movieId); }
        catch (Exception) { TempData["Error"] = "MongoDB indisponible : avis non chargés."; return new(); }
    }
}
