using MovieRental.Identity;

namespace MovieRental.Services;

public interface ICustomerService
{
    // inscription : tentative de creation du Customer (peut echouer sans bloquer l'inscription)
    Task<int?> TryCreateForUserAsync(ApplicationUser user, string? displayName);

    // Q8 : creation paresseuse, appelee avant chaque location -> le lien user/customer finit toujours par exister
    Task<int> EnsureCustomerForUserAsync(string userId);
}
