using Microsoft.EntityFrameworkCore;

namespace MovieRental.Data;

// Q1 : GenericRepository<T> ne peut pas demander "DbContext" au conteneur (seuls CatalogDbContext
// et RentalDbContext sont enregistres). Ce resolver choisit le contexte dont le modele contient T.
public interface IDbContextResolver
{
    DbContext For<T>() where T : class;
    IEnumerable<DbContext> All { get; }
}

public class DbContextResolver : IDbContextResolver
{
    private readonly DbContext[] _contexts;

    public DbContextResolver(CatalogDbContext catalog, RentalDbContext rental)
        => _contexts = new DbContext[] { catalog, rental };

    public IEnumerable<DbContext> All => _contexts;

    public DbContext For<T>() where T : class
        => _contexts.FirstOrDefault(c => c.Model.FindEntityType(typeof(T)) is not null)
           ?? throw new InvalidOperationException(
               $"Aucun DbContext ne mappe l'entité {typeof(T).Name}.");
}
