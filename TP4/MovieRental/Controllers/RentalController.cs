using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Identity;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize] // utilisateur authentifie, quel que soit son role
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _userManager = userManager;
    }

    // POST /Rental/Louer/{movieId}
    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User)!;
        var result = await _rentals.RentAsync(userId, movieId);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }
        TempData["Success"] = "Location enregistrée.";
        return RedirectToAction(nameof(MesLocations));
    }

    // uniquement les locations de l'utilisateur courant
    public async Task<IActionResult> MesLocations()
        => View(await _rentals.GetMyRentalsAsync(_userManager.GetUserId(User)!));

    public async Task<IActionResult> Details(int id)
    {
        var rental = await _rentals.GetRentalDetailsAsync(id, _userManager.GetUserId(User)!);
        return rental is null ? NotFound() : View(rental);
    }
}
