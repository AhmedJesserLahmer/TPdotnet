using Cinema.Models;

namespace Cinema.ViewModels;

// regroupe plusieurs modeles pour une seule vue
public class RandomMovieViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
