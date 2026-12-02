using MovieRental.ViewModels;

namespace MovieRental.Services;

public record RentalResult(bool Success, string? Error = null, int? RentalId = null);

public interface IRentalService
{
    Task<RentalResult> RentAsync(string userId, int movieId);

    // I.6 : historique (titre du film + date), deux contextes
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
    Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId);

    // Q11
    Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, string userId);

    // I.5
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);   // 9
    Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top);                    // 10
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();                       // 11
    Task<double> GetAverageRentalsPerCustomerAsync();                              // 12
}
