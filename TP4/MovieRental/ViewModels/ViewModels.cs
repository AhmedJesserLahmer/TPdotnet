using MovieRental.Models;

namespace MovieRental.ViewModels;

public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}

// n°5 : projection sans exposer l'entite Movie
public record MovieListItemVm(int Id, string Name, string GenreName, bool IsAvailable);

// n°6
public record GenreCountVm(Guid GenreId, string GenreName, int MovieCount);

// n°10
public record MostRentedVm(int MovieId, string Title, int RentalCount);

// I.6 / n°9
public record RentalHistoryItemVm(int RentalId, int MovieId, string MovieTitle, DateTime RentedAt);

public class MovieIndexVm
{
    public string? Keyword { get; set; }
    public Guid? GenreId { get; set; }
    public bool OnlyAvailable { get; set; }
    public string? Sort { get; set; }
    public PagedResult<MovieListItemVm> Movies { get; set; } = new(new(), 1, 5, 0);
    public List<Genre> Genres { get; set; } = new();
}

public class MovieDetailsVm
{
    public Movie Movie { get; set; } = null!;
    public List<Review> Reviews { get; set; } = new();
    public double? AverageRating { get; set; }
    public bool ReviewsUnavailable { get; set; }
}

public class StatsVm
{
    public List<GenreCountVm> CountByGenre { get; set; } = new();
    public List<MostRentedVm> MostRented { get; set; } = new();
    public List<MovieListItemVm> NeverRented { get; set; } = new();
    public double AverageRentalsPerCustomer { get; set; }
    public List<MovieListItemVm> OrderedByNameThenGenre { get; set; } = new();
}

public class SqlLabVm
{
    public string DeferredSql { get; set; } = "";
    public int DeferredRowsRead { get; set; }
    public string EarlySql { get; set; } = "";
    public int EarlyRowsRead { get; set; }
    public int ResultCount { get; set; }
}

public record UserListItemVm(string Id, string Email, string? City, int? CustomerId, string Roles);
