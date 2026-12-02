using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IMovieService
{
    // I.4
    Task<List<Movie>> GetByGenreNameAsync(string genreName);                       // 1
    Task<List<MovieListItemVm>> GetAllOrderedByNameThenGenreAsync();               // 2
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);                             // 3
    Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(Guid genreId, string? sort, int page, int pageSize); // 4
    string GetAvailableByGenreSql(Guid genreId, string? sort, int page, int pageSize);
    Task<SqlLabVm> CompareDeferredVsEarlyAsync(Guid genreId, int page, int pageSize);

    // I.5
    Task<List<MovieListItemVm>> GetMovieListAsync();                               // 5
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();                          // 6
    Task<PagedResult<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable, string? sort, int page, int pageSize); // 7
    Task<bool> CanDeleteGenreAsync(Guid genreId);                                  // 8

    // CRUD
    Task<Movie?> GetDetailsAsync(int id);
    Task<Movie?> FindAsync(int id);
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(Movie movie);
    Task DeleteAsync(int id);

    Task<List<Genre>> GetGenresAsync();
    Task<Genre?> GetGenreAsync(Guid id);
    Task CreateGenreAsync(Genre genre);
    Task UpdateGenreAsync(Genre genre);
    Task<bool> DeleteGenreAsync(Guid id);
}
