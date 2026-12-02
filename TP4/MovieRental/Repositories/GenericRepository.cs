using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MovieRental.Data;

namespace MovieRental.Repositories;

// Q1 : le conteneur ne connait pas "DbContext", seulement CatalogDbContext et RentalDbContext.
// On passe par IDbContextResolver qui choisit le contexte dont le modele contient T.
public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext Context;
    protected readonly DbSet<T> Set;

    public GenericRepository(IDbContextResolver contexts) : this(contexts.For<T>()) { }

    // utilise par les repositories specifiques qui connaissent leur contexte
    protected GenericRepository(DbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();

    public async Task<T?> GetByIdAsync(object id) => await Set.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => Set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await Set.AddAsync(entity);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public IQueryable<T> Query() => Set;
}
