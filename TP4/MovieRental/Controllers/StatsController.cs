using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Data.Seed;
using MovieRental.Services;
using MovieRental.ViewModels;

namespace MovieRental.Controllers;

[Authorize(Roles = IdentitySeeder.Admin)]
public class StatsController : Controller
{
    private static readonly Guid ScienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

    private readonly IMovieService _movies;
    private readonly IRentalService _rentals;

    public StatsController(IMovieService movies, IRentalService rentals)
    {
        _movies = movies;
        _rentals = rentals;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new StatsVm
        {
            CountByGenre = await _movies.GetMovieCountByGenreAsync(),
            MostRented = await _rentals.GetMostRentedMoviesAsync(5),
            NeverRented = await _rentals.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync(),
            OrderedByNameThenGenre = await _movies.GetAllOrderedByNameThenGenreAsync()
        };
        return View(vm);
    }

    // requete n°4 : SQL genere (ToQueryString) + comparaison avec un ToList() trop tot
    public async Task<IActionResult> Sql(Guid? genreId, int page = 1, int pageSize = 2)
    {
        var g = genreId ?? ScienceFiction;
        ViewData["Page4"] = await _movies.GetAvailableByGenreAsync(g, null, page, pageSize);
        ViewData["Page"] = page;
        ViewData["PageSize"] = pageSize;
        return View(await _movies.CompareDeferredVsEarlyAsync(g, page, pageSize));
    }

    // requete n°9 pour un client donne
    public async Task<IActionResult> LastRentals(int customerId, int n = 3)
        => Json(await _rentals.GetLastRentalsAsync(customerId, n));
}
