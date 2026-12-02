using MovieRental.Models;

namespace MovieRental.Repositories;

// Q3 : volontairement SANS heriter d'IGenericRepository<T> (MongoDB, pas EF Core)
public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> GetAverageRatingAsync(int movieId);
}
