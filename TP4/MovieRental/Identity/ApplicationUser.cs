using Microsoft.AspNetCore.Identity;

namespace MovieRental.Identity;

public class ApplicationUser : IdentityUser
{
    [PersonalData]
    public string? City { get; set; }

    // cle vers Customer (RentalDbContext, autre base) : pas de contrainte FK possible entre deux bases
    public int? CustomerId { get; set; }
}
