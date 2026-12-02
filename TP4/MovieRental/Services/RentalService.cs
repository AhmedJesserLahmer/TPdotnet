using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Identity;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class RentalService : IRentalService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly ICustomerService _customerService;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IUnitOfWork _uow;
    private readonly IConfiguration _config;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IMovieRepository movies, IGenericRepository<Rental> rentals, IGenericRepository<Customer> customers,
                         ICustomerService customerService, UserManager<ApplicationUser> users, IUnitOfWork uow,
                         IConfiguration config, ILogger<RentalService> logger)
    {
        _movies = movies;
        _rentals = rentals;
        _customers = customers;
        _customerService = customerService;
        _users = users;
        _uow = uow;
        _config = config;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(string userId, int movieId)
    {
        // 2. le film existe et est disponible
        var movie = await _movies.GetByIdAsync(movieId);           // suivi (tracked) : IsAvailable original = true
        if (movie is null) return new(false, "Film introuvable.");

        var customerId = await _customerService.EnsureCustomerForUserAsync(userId);

        if (!movie.IsAvailable)
        {
            var mine = await _rentals.Query().AnyAsync(r => r.MovieId == movieId && r.CustomerId == customerId);
            return new(false, mine ? "Vous avez déjà loué ce film." : "Ce film n'est pas disponible.");
        }

        // fenetre de concurrence elargie pour la demo Q10 (0 par defaut)
        var delay = _config.GetValue<int>("Demo:RentDelayMs");
        if (delay > 0) await Task.Delay(delay);

        // 3a. catalogue : IsAvailable -> false. [ConcurrencyCheck] => WHERE "IsAvailable" = true
        movie.IsAvailable = false;
        try
        {
            await _uow.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _uow.DiscardPendingChanges();
            _logger.LogWarning("Conflit de concurrence sur le film {MovieId}", movieId);
            return new(false, "Ce film vient d'être loué par un autre client.");
        }

        // 3b. location : nouvelle ligne Rental (autre base)
        var rental = new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow };
        try
        {
            await _rentals.AddAsync(rental);
            await _uow.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // compensation : on rend le film disponible
            _logger.LogError(ex, "Echec de l'insertion Rental, compensation du film {MovieId}", movieId);
            _uow.DiscardPendingChanges();
            var m = await _movies.GetByIdAsync(movieId);
            if (m is not null)
            {
                m.IsAvailable = true;
                await _uow.SaveChangesAsync();
            }
            return new(false, "La location n'a pas pu être enregistrée.");
        }

        return new(true, null, rental.Id);
    }

    // I.6 : deux requetes au lieu d'une jointure impossible entre deux bases.
    //   1) les locations du client (base location)
    //   2) les titres de TOUS les films concernes en UNE requete (WHERE Id IN (...)) -> pas de N+1
    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentals.Query().AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Select(r => new { r.Id, r.MovieId, r.RentedAt })
            .ToListAsync();

        var titles = await TitlesAsync(rentals.Select(r => r.MovieId));

        return rentals
            .Select(r => new RentalHistoryItemVm(r.Id, r.MovieId, titles.GetValueOrDefault(r.MovieId, "(film supprimé)"), r.RentedAt))
            .ToList();
    }

    public async Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId)
    {
        var customerId = await CustomerIdOf(userId);
        return customerId is int id ? await GetRentalHistoryAsync(id) : new();
    }

    // Q11 (IDOR) : controle de propriete cote service. Une location qui n'appartient pas au client
    // courant est traitee comme inexistante (404) : on ne revele meme pas qu'elle existe.
    public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, string userId)
    {
        var customerId = await CustomerIdOf(userId);
        if (customerId is null) return null;

        var rental = await _rentals.Query().AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);
        if (rental is null) return null;

        var titles = await TitlesAsync(new[] { rental.MovieId });
        return new RentalHistoryItemVm(rental.Id, rental.MovieId, titles.GetValueOrDefault(rental.MovieId, "(film supprimé)"), rental.RentedAt);
    }

    // 9. les n dernieres locations d'un client
    public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
    {
        var last = await _rentals.Query().AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();
        var titles = await TitlesAsync(last.Select(r => r.MovieId));
        return last.Select(r => new RentalHistoryItemVm(r.Id, r.MovieId, titles.GetValueOrDefault(r.MovieId, "?"), r.RentedAt)).ToList();
    }

    // 10. films les plus loues : GroupBy + Count + Take dans la base location, titres depuis le catalogue
    public async Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentals.Query().AsNoTracking()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();
        var titles = await TitlesAsync(counts.Select(c => c.MovieId));
        return counts.Select(c => new MostRentedVm(c.MovieId, titles.GetValueOrDefault(c.MovieId, "?"), c.Count)).ToList();
    }

    // 11. films jamais loues : ids loues (base location) puis NOT IN dans le catalogue
    public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query().AsNoTracking().Select(r => r.MovieId).Distinct().ToListAsync();
        var allIds = await _movies.Query().AsNoTracking().Select(m => m.Id).ToListAsync();
        var neverIds = allIds.Except(rentedIds).ToList();             // Except en memoire

        return await _movies.Query().AsNoTracking()
            .Where(m => neverIds.Contains(m.Id))                      // Contains -> = ANY(@ids) en SQL
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();
    }

    // 12. moyenne du nombre de locations par client (clients sans location compris)
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        if (!await _customers.Query().AnyAsync()) return 0;
        return await _customers.Query().AsNoTracking()
            .Select(c => c.Rentals.Count())
            .AverageAsync();
    }

    private async Task<Dictionary<int, string>> TitlesAsync(IEnumerable<int> movieIds)
    {
        var ids = movieIds.Distinct().ToList();
        if (ids.Count == 0) return new();
        return await _movies.Query().AsNoTracking()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);
    }

    private async Task<int?> CustomerIdOf(string userId)
        => (await _users.FindByIdAsync(userId))?.CustomerId;
}
