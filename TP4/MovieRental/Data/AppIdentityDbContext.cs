using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MovieRental.Identity;

namespace MovieRental.Data;

// Q6 : contexte dedie a l'identite (base cinemaidentitydb), separe du catalogue et de la location
public class AppIdentityDbContext : IdentityDbContext<ApplicationUser>
{
    public AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>().Property(u => u.City).HasMaxLength(100);
        builder.Entity<ApplicationUser>().HasIndex(u => u.CustomerId);
    }
}
