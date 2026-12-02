using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;

namespace MovieRental.Data;

// catalogue : Movie, Genre (base cinemadb)
public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Movie>()
            .HasOne(m => m.Genre)
            .WithMany(g => g.Movies)
            .HasForeignKey(m => m.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<Movie>().Property(m => m.Name).HasMaxLength(100);
        mb.Entity<Genre>().Property(g => g.Name).HasMaxLength(50);

        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = JsonSerializer.Deserialize<List<Genre>>(File.ReadAllText(path),
                         new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
        mb.Entity<Genre>().HasData(genres);

        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var drame = Guid.Parse("79e6f638-d7e7-4f63-8365-f172cb925381");
        var sf = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");
        var comedie = Guid.Parse("c1d2e3f4-0a1b-4c5d-8e9f-a0b1c2d3e4f5");

        mb.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = sf },
            new Movie { Id = 2, Name = "Gladiator", GenreId = action },
            new Movie { Id = 3, Name = "Interstellar", GenreId = sf },
            new Movie { Id = 4, Name = "Mad Max: Fury Road", GenreId = action },
            new Movie { Id = 5, Name = "Le Parrain", GenreId = drame },
            new Movie { Id = 6, Name = "Intouchables", GenreId = comedie },
            new Movie { Id = 7, Name = "Heat", GenreId = action },
            new Movie { Id = 8, Name = "Blade Runner", GenreId = sf });
    }
}
