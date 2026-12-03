# TP1 - ASP.NET Core MVC

Pas de base de données dans ce TP, les films et les clients sont dans des listes en mémoire (`Data/FakeStore.cs`).

Ce que j'ai fait :
- MovieController avec Index (tri par titre ou par date), Details, Random (avec un ViewModel) et Edit qui renvoie juste du texte
- une route par attribut avec contraintes : `/movie/released/{year}/{month}`
- CustomerController avec Index et Details
- NotFound() si l'id n'existe pas

Pour lancer :

```bash
docker compose up --build -d
```

puis aller sur http://localhost:5050 (ou `dotnet run --project Cinema` sans Docker).
