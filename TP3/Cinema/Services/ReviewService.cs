using Cinema.Models;
using MongoDB.Driver;

namespace Cinema.Services;

public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IConfiguration config)
    {
        var client = new MongoClient(config["MongoDb:ConnectionString"]);
        _reviews = client.GetDatabase(config["MongoDb:Database"]).GetCollection<Review>("reviews");
    }

    // tous les avis d'un film
    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();

    // inserer un avis
    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

    // moyenne des notes, calculee cote MongoDB ($match + $group)
    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();
        return result?.Avg;
    }
}
