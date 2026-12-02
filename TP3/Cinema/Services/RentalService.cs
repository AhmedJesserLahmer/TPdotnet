using Cinema.Data;
using Cinema.Models;
using Microsoft.EntityFrameworkCore;

namespace Cinema.Services;

public record RentalResult(bool Success, string? Error = null)
{
    public static RentalResult Ok() => new(true);
    public static RentalResult Fail(string error) => new(false, error);
}

// une location touche DEUX bases : Movie.IsAvailable (catalogue) et une ligne Rental (location).
// Il n'y a pas de transaction commune -> on ordonne les ecritures et on compense en cas d'echec.
public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rental = rental;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null) return RentalResult.Fail("Film introuvable.");
        if (!movie.IsAvailable) return RentalResult.Fail("Ce film est déjà loué.");

        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return RentalResult.Fail("Client introuvable.");

        // 1) catalogue : on reserve le film. UPDATE ... WHERE Id = @id AND IsAvailable = true
        //    ([ConcurrencyCheck] serait l'equivalent declaratif) -> 0 ligne si quelqu'un l'a pris entre temps
        var updated = await _catalog.Movies
            .Where(m => m.Id == movieId && m.IsAvailable)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false));
        if (updated == 0) return RentalResult.Fail("Ce film vient d'être loué par quelqu'un d'autre.");

        // 2) location : on cree la ligne Rental
        try
        {
            _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await _rental.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // compensation : on annule l'ecriture deja faite dans le catalogue
            _logger.LogError(ex, "Echec de l'ecriture Rental, compensation sur Movie {MovieId}", movieId);
            await _catalog.Movies
                .Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
            return RentalResult.Fail("La location n'a pas pu être enregistrée, réessayez.");
        }

        return RentalResult.Ok();
    }
}
