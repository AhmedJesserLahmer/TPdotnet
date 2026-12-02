using Cinema.Data;
using Cinema.Models;
using Cinema.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.Controllers;

public class MovieController : Controller
{
    // GET /Movie
    public IActionResult Index(string? sortBy)
    {
        IEnumerable<Movie> movies = FakeStore.Movies;
        movies = sortBy switch
        {
            "date" => movies.OrderBy(m => m.ReleaseDate),
            _ => movies.OrderBy(m => m.Name),
        };
        ViewData["SortBy"] = sortBy ?? "name";
        return View(movies.ToList());
    }

    // GET /Movie/Details/3
    public IActionResult Details(int id)
    {
        var movie = FakeStore.Movies.FirstOrDefault(m => m.Id == id);
        if (movie is null) return NotFound();
        return View(movie);
    }

    // GET /Movie/Random : un film + la liste des clients via un ViewModel
    public IActionResult Random()
    {
        var movie = FakeStore.Movies[System.Random.Shared.Next(FakeStore.Movies.Count)];
        var vm = new RandomMovieViewModel { Movie = movie, Customers = FakeStore.Customers };
        return View(vm);
    }

    // GET /Movie/Edit/1 : renvoie du texte brut (ContentResult)
    public IActionResult Edit(int id) => Content("id = " + id);

    // routage par attribut avec contraintes
    [Route("movie/released/{year:int:range(1900,2100)}/{month:int:range(1,12)}")]
    public IActionResult ByReleaseDate(int year, int month)
    {
        var movies = FakeStore.Movies
            .Where(m => m.ReleaseDate.Year == year && m.ReleaseDate.Month == month)
            .ToList();
        ViewData["Year"] = year;
        ViewData["Month"] = month;
        return View(movies);
    }
}
