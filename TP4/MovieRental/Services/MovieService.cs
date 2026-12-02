using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

// toutes les regles metier LINQ (filtre, tri, projection, regroupement) sont ici, en dot notation
public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;
    private readonly IUnitOfWork _uow;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres, IUnitOfWork uow)
    {
        _movies = movies;
        _genres = genres;
        _uow = uow;
    }

    // 1. films d'un genre choisi par l'utilisateur (par son nom)
    public Task<List<Movie>> GetByGenreNameAsync(string genreName)
        => _movies.Query().AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .OrderBy(m => m.Name)
            .ToListAsync();

    // 2. tous les films, par nom croissant puis par genre
    public Task<List<MovieListItemVm>> GetAllOrderedByNameThenGenreAsync()
        => _movies.Query().AsNoTracking()
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();

    // 3. films par GenreId (requete specifique du repository)
    public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

    // 4. films disponibles d'un genre, tries et pagines : requete DIFFEREE (IQueryable)
    private IQueryable<MovieListItemVm> AvailableByGenreQuery(Guid genreId, string? sort, int page, int pageSize)
    {
        var query = _movies.Query().AsNoTracking()
            .Where(m => m.IsAvailable && m.GenreId == genreId);
        query = sort == "name_desc" ? query.OrderByDescending(m => m.Name) : query.OrderBy(m => m.Name);
        return query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable));
    }

    public async Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(Guid genreId, string? sort, int page, int pageSize)
    {
        (page, pageSize) = Normalize(page, pageSize);
        var total = await _movies.Query().CountAsync(m => m.IsAvailable && m.GenreId == genreId);
        var items = await AvailableByGenreQuery(genreId, sort, page, pageSize).ToListAsync();
        return new PagedResult<MovieListItemVm>(items, page, pageSize, total);
    }

    public string GetAvailableByGenreSql(Guid genreId, string? sort, int page, int pageSize)
    {
        (page, pageSize) = Normalize(page, pageSize);
        return AvailableByGenreQuery(genreId, sort, page, pageSize).ToQueryString();
    }

    // version "ToList() trop tot" pour comparaison
    public async Task<SqlLabVm> CompareDeferredVsEarlyAsync(Guid genreId, int page, int pageSize)
    {
        (page, pageSize) = Normalize(page, pageSize);
        var vm = new SqlLabVm();

        // a) differee : tout est traduit en SQL (WHERE + ORDER BY + LIMIT/OFFSET), une seule execution
        var deferred = AvailableByGenreQuery(genreId, null, page, pageSize);
        vm.DeferredSql = deferred.ToQueryString();
        var good = await deferred.ToListAsync();
        vm.DeferredRowsRead = good.Count;

        // b) ToList() trop tot : la requete s'execute ICI, sans filtre ; le reste se fait en memoire (LINQ to Objects)
        var tooEarlyQuery = _movies.Query().AsNoTracking().Include(m => m.Genre);
        vm.EarlySql = tooEarlyQuery.ToQueryString();
        var everything = await tooEarlyQuery.ToListAsync();               // <- execution immediate
        vm.EarlyRowsRead = everything.Count;
        var bad = everything
            .Where(m => m.IsAvailable && m.GenreId == genreId)
            .OrderBy(m => m.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
            .ToList();

        vm.ResultCount = bad.Count;
        return vm;
    }

    // 5. projection vers un ViewModel
    public Task<List<MovieListItemVm>> GetMovieListAsync()
        => _movies.Query().AsNoTracking()
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();

    // 6. nombre de films par genre, y compris les genres vides :
    //    LEFT JOIN Genres -> Movies (SelectMany + DefaultIfEmpty), puis GroupBy par genre et Count des films non nuls
    public Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
        => _genres.Query().AsNoTracking()
            .SelectMany(g => g.Movies.Select(m => (int?)m.Id).DefaultIfEmpty(),
                        (g, movieId) => new { g.Id, g.Name, MovieId = movieId })
            .GroupBy(x => new { x.Id, x.Name })
            .Select(grp => new { grp.Key.Id, grp.Key.Name, Count = grp.Count(x => x.MovieId != null) })
            // tri AVANT la projection vers le record : EF ne sait pas trier sur un objet construit par constructeur
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Name)
            .Select(x => new GenreCountVm(x.Id, x.Name, x.Count))
            .ToListAsync();

    // 7. recherche : filtres optionnels chaines dynamiquement, insensible a la casse
    public async Task<PagedResult<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable,
                                                                string? sort, int page, int pageSize)
    {
        (page, pageSize) = Normalize(page, pageSize);
        IQueryable<Movie> query = _movies.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(k));
        }
        if (genreId is Guid g && g != Guid.Empty)
            query = query.Where(m => m.GenreId == g);
        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        query = sort switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name),
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();
        return new PagedResult<MovieListItemVm>(items, page, pageSize, total);
    }

    // 8. un genre n'est supprimable que s'il existe et ne contient aucun film
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        var genre = _genres.Query().Where(g => g.Id == genreId);
        return await genre.AnyAsync()
            && await genre.AllAsync(g => !g.Movies.Any());
    }

    // ---- CRUD ----
    public Task<Movie?> GetDetailsAsync(int id)
        => _movies.Query().AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public Task<Movie?> FindAsync(int id) => _movies.Query().AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await _movies.AddAsync(movie);
        await _uow.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Movie movie)
    {
        var current = await _movies.GetByIdAsync(movie.Id);
        if (current is null) return false;
        current.Name = movie.Name;
        current.GenreId = movie.GenreId;
        await _uow.SaveChangesAsync();
        return true;
    }

    public async Task DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return;
        _movies.Remove(movie);
        await _uow.SaveChangesAsync();
    }

    public Task<List<Genre>> GetGenresAsync()
        => _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetGenreAsync(Guid id) => _genres.Query().AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);

    public async Task CreateGenreAsync(Genre genre)
    {
        genre.Id = Guid.NewGuid();
        await _genres.AddAsync(genre);
        await _uow.SaveChangesAsync();
    }

    public async Task UpdateGenreAsync(Genre genre)
    {
        var current = await _genres.GetByIdAsync(genre.Id);
        if (current is null) return;
        current.Name = genre.Name;
        await _uow.SaveChangesAsync();
    }

    public async Task<bool> DeleteGenreAsync(Guid id)
    {
        if (!await CanDeleteGenreAsync(id)) return false;
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null) return false;
        _genres.Remove(genre);
        await _uow.SaveChangesAsync();
        return true;
    }

    private static (int, int) Normalize(int page, int pageSize)
        => (Math.Max(1, page), pageSize is < 1 or > 50 ? 5 : pageSize);
}
