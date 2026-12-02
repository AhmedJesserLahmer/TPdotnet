using Cinema.Data;
using Cinema.Models;
using Cinema.Services;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Controllers;

public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly ReviewService _reviews;
    private readonly RentalService _rentals;

    public MovieController(ApplicationDbContext db, RentalDbContext rentalDb, ReviewService reviews, RentalService rentals)
    {
        _db = db;
        _rentalDb = rentalDb;
        _reviews = reviews;
        _rentals = rentals;
    }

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

    // film depuis PostgreSQL + avis et moyenne depuis MongoDB
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();
        var movie = await _db.Movies.AsNoTracking().Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        var vm = new MovieDetailsViewModel
        {
            Movie = movie,
            Customers = await _rentalDb.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync()
        };
        try
        {
            vm.Reviews = await _reviews.GetByMovieAsync(movie.Id);
            vm.AverageRating = await _reviews.GetAverageRatingAsync(movie.Id);
        }
        catch (Exception)
        {
            vm.ReviewsUnavailable = true;
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, string? author, int rating, string? comment, string? tags, bool spoiler, string? language)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == id)) return NotFound();

        var tagList = (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        var review = new Review
        {
            MovieId = id,
            Author = string.IsNullOrWhiteSpace(author) ? "Anonyme" : author.Trim(),
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment ?? string.Empty,
            Tags = tagList.Count > 0 ? tagList : null,
            Spoiler = spoiler,
            Language = string.IsNullOrWhiteSpace(language) ? null : language.Trim()
        };
        try { await _reviews.AddAsync(review); }
        catch (Exception) { TempData["Error"] = "MongoDB indisponible : avis non enregistré."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentals.RentAsync(id, customerId);
        if (result.Success) TempData["Success"] = "Film loué.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        ModelState.Remove(nameof(Movie.Genre));
        if (movie.GenreId == Guid.Empty)
            ModelState.AddModelError(nameof(Movie.GenreId), "Choisissez un genre");
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }
        movie.IsAvailable = true; // jamais saisi par l'utilisateur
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

    private async Task LoadGenres(Guid? selected = null)
        => ViewData["GenreId"] = new SelectList(
            await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync(), "Id", "Name", selected);
}
