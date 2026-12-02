using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Data.Seed;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize(Roles = IdentitySeeder.Admin)]
public class GenreController : Controller
{
    private readonly IMovieService _movies;

    public GenreController(IMovieService movies) => _movies = movies;

    // liste avec le nombre de films par genre (requete n°6)
    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await _movies.GetMovieCountByGenreAsync());

    // requete n°3 : films d'un genre par GenreId
    [AllowAnonymous]
    public async Task<IActionResult> Movies(Guid id)
    {
        var genre = await _movies.GetGenreAsync(id);
        if (genre is null) return NotFound();
        ViewData["Genre"] = genre.Name;
        return View(await _movies.GetByGenreIdAsync(id));
    }

    public IActionResult Create() => View(new Genre());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        await _movies.CreateGenreAsync(genre);
        TempData["Success"] = $"Genre « {genre.Name} » créé.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _movies.GetGenreAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id) return NotFound();
        if (!ModelState.IsValid) return View(genre);
        await _movies.UpdateGenreAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (!await _movies.DeleteGenreAsync(id))
            TempData["Error"] = "Ce genre contient des films : suppression impossible.";
        return RedirectToAction(nameof(Index));
    }
}
