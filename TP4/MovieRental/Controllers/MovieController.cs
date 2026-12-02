using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MovieRental.Data.Seed;
using MovieRental.Models;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

// Controller -> Service : aucun DbContext ici
[Authorize(Roles = IdentitySeeder.Admin)]
public class MovieController : Controller
{
    private readonly IMovieService _movies;
    private readonly IReviewService _reviews;

    public MovieController(IMovieService movies, IReviewService reviews)
    {
        _movies = movies;
        _reviews = reviews;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? keyword, Guid? genreId, bool onlyAvailable = false,
                                           string? sort = null, int page = 1, int pageSize = 5)
    {
        var vm = new MovieIndexVm
        {
            Keyword = keyword,
            GenreId = genreId,
            OnlyAvailable = onlyAvailable,
            Sort = sort,
            Movies = await _movies.SearchAsync(keyword, genreId, onlyAvailable, sort, page, pageSize),
            Genres = await _movies.GetGenresAsync()
        };
        return View(vm);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _movies.GetDetailsAsync(id);
        if (movie is null) return NotFound();

        var vm = new MovieDetailsVm { Movie = movie };
        try
        {
            (vm.Reviews, vm.AverageRating) = await _reviews.GetForMovieAsync(id);
        }
        catch (Exception)
        {
            vm.ReviewsUnavailable = true;
        }
        return View(vm);
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, int rating, string? comment, string? tags, bool spoiler)
    {
        if (await _movies.FindAsync(id) is null) return NotFound();
        try { await _reviews.AddAsync(id, User.Identity!.Name!, rating, comment, tags, spoiler); }
        catch (Exception) { TempData["Error"] = "MongoDB indisponible : avis non enregistré."; }
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenres();
        return View(new Movie());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (movie.GenreId == Guid.Empty) ModelState.AddModelError(nameof(Movie.GenreId), "Choisissez un genre");
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }
        await _movies.CreateAsync(movie);
        TempData["Success"] = $"Film « {movie.Name} » ajouté.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movies.FindAsync(id);
        if (movie is null) return NotFound();
        await LoadGenres(movie.GenreId);
        return View(movie);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
    {
        if (id != movie.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await LoadGenres(movie.GenreId);
            return View(movie);
        }
        if (!await _movies.UpdateAsync(movie)) return NotFound();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movies.GetDetailsAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movies.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenres(Guid? selected = null)
        => ViewData["Genres"] = new SelectList(await _movies.GetGenresAsync(), "Id", "Name", selected);
}
