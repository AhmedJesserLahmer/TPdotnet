using Cinema.Models;
using MongoDB.Driver;

namespace Cinema.Data;

public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IConfiguration config)
    {
        var client = new MongoClient(config["MongoDb:ConnectionString"]);
        _reviews = client.GetDatabase(config["MongoDb:Database"]).GetCollection<Review>("reviews");
    }

    public Task<List<Review>> ForMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);
}
