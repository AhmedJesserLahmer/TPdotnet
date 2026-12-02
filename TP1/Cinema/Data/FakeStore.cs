using Cinema.Models;

namespace Cinema.Data;

// pas encore de base de donnees au TP1 : listes en memoire
public static class FakeStore
{
    public static readonly List<Movie> Movies = new()
    {
        new Movie { Id = 1, Name = "Inception", ReleaseDate = new DateTime(2010, 7, 16) },
        new Movie { Id = 2, Name = "Gladiator", ReleaseDate = new DateTime(2000, 5, 5) },
        new Movie { Id = 3, Name = "Interstellar", ReleaseDate = new DateTime(2014, 11, 7) },
        new Movie { Id = 4, Name = "Le Fabuleux Destin d'Amélie Poulain", ReleaseDate = new DateTime(2001, 4, 25) },
        new Movie { Id = 5, Name = "Shrek", ReleaseDate = new DateTime(2001, 5, 18) },
    };

    public static readonly List<Customer> Customers = new()
    {
        new Customer { Id = 1, Name = "Amal Ben Salah" },
        new Customer { Id = 2, Name = "Youssef Trabelsi" },
    };
}
