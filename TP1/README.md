# TP1 - Premiers pas avec ASP.NET Core MVC

Application MVC sans base de données : les films et les clients sont dans des listes en mémoire (`Data/FakeStore.cs`).

Ce qui est couvert :

- `MovieController` : `Index` (tri par titre ou date), `Details/{id}`, `Random` (ViewModel `RandomMovieViewModel`), `Edit/{id}` (ContentResult)
- routage par attribut avec contraintes : `/movie/released/{year}/{month}`
- `CustomerController` : `Index`, `Details/{id}`
- `NotFound()` quand l'identifiant n'existe pas

## Lancer

```bash
docker compose up --build -d
# http://localhost:5050
docker compose down
```

ou sans Docker : `dotnet run --project Cinema`
