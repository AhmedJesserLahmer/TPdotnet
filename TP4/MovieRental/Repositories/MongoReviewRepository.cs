using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class MongoReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public MongoReviewRepository(IMongoDatabase db) => _reviews = db.GetCollection<Review>("reviews");

    public Task<List<Review>> GetByMovieAsync(int movieId)
        => _reviews.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

    // ecriture immediate : pas de change tracker ni de SaveChanges cote MongoDB
    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var res = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();
        return res?.Avg;
    }
}
