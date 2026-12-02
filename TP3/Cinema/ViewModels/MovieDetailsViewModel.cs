using Cinema.Models;

namespace Cinema.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public bool ReviewsUnavailable { get; set; }
    public List<Customer> Customers { get; set; } = new();
}
