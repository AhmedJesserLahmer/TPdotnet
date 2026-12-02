namespace MovieRental.Data;

// Q2 : le service decide quand valider ; le repository ne fait qu'enregistrer des intentions.
public interface IUnitOfWork
{
    // enregistre les modifications en attente de chaque contexte (catalogue puis location).
    // ATTENTION : deux bases = deux transactions, l'ensemble n'est pas atomique.
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    // oublie les modifications non enregistrees (utile avant une compensation)
    void DiscardPendingChanges();
}

public class UnitOfWork : IUnitOfWork
{
    private readonly IDbContextResolver _contexts;

    public UnitOfWork(IDbContextResolver contexts) => _contexts = contexts;

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var total = 0;
        foreach (var ctx in _contexts.All)
        {
            if (ctx.ChangeTracker.HasChanges())
                total += await ctx.SaveChangesAsync(ct);
        }
        return total;
    }

    public void DiscardPendingChanges()
    {
        foreach (var ctx in _contexts.All) ctx.ChangeTracker.Clear();
    }
}
