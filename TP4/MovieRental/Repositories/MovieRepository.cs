using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context) { }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId)
        => Set.AsNoTracking()
              .Include(m => m.Genre)
              .Where(m => m.GenreId == genreId)
              .OrderBy(m => m.Name)
              .ToListAsync();

    // eager loading du genre
    public Task<List<Movie>> GetAvailableAsync()
        => Set.AsNoTracking()
              .Include(m => m.Genre)
              .Where(m => m.IsAvailable)
              .OrderBy(m => m.Name)
              .ToListAsync();
}
