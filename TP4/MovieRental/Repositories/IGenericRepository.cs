using System.Linq.Expressions;

namespace MovieRental.Repositories;

public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);

    // acces brut pour composer des requetes LINQ dans la couche service (non execute ici)
    IQueryable<T> Query();
}
