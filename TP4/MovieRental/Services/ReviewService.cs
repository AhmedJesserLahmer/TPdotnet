using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public interface IReviewService
{
    Task<(List<Review> Reviews, double? Average)> GetForMovieAsync(int movieId);
    Task AddAsync(int movieId, string author, int rating, string? comment, string? tags, bool spoiler);
}

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;

    public ReviewService(IReviewRepository reviews) => _reviews = reviews;

    public async Task<(List<Review>, double?)> GetForMovieAsync(int movieId)
        => (await _reviews.GetByMovieAsync(movieId), await _reviews.GetAverageRatingAsync(movieId));

    public Task AddAsync(int movieId, string author, int rating, string? comment, string? tags, bool spoiler)
    {
        var tagList = (tags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        return _reviews.AddAsync(new Review
        {
            MovieId = movieId,
            Author = author,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment ?? "",
            Tags = tagList.Count > 0 ? tagList : null,
            Spoiler = spoiler
        });
    }
}
