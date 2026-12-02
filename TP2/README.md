# TP2 - Entity Framework Core & CRUD

Projet `Cinema` (ASP.NET Core MVC, .NET 10).

## Choix techniques

- **PostgreSQL** (provider `Npgsql.EntityFrameworkCore.PostgreSQL`) à la place de SQL Server / LocalDB :
  LocalDB n'existe pas sous Linux et un conteneur SQL Server demande au moins 2 Go de RAM.
  Le code EF Core est identique, seule la ligne `UseNpgsql(...)` change.
- Deux bases : `cinemadb` (catalogue, `ApplicationDbContext`) et `cinemarentaldb` (location, `RentalDbContext`, schéma `rental`).
  La seconde base est créée par `initdb/01-rental.sql`.
- MongoDB pour les avis (`ReviewService`, collection `reviews`).
- Les migrations sont appliquées au démarrage (`Database.Migrate()`), ce qui évite de lancer `dotnet ef database update` à la main dans Docker.

## Ce qui est fait

| Partie | Où |
|---|---|
| Modèles Movie / Genre / Customer, nullable activé | `Models/`, `Cinema.csproj` |
| DbContext + injection + chaîne de connexion | `Data/ApplicationDbContext.cs`, `Program.cs`, `appsettings.Development.json` |
| Migrations `InitialCreate`, `SeedGenres`, `AddGenreToMovie`, `AddIsAvailableToMovie` | `Migrations/` |
| GenreController (Index, Create) | `Controllers/GenreController.cs` |
| CRUD complet Movie avec `Include` du genre, liste déroulante des genres | `Controllers/MovieController.cs`, `Views/Movie/` |
| Tri (`sortOrder`) et pagination (`page`, `pageSize`) | `MovieController.Index` |
| Deuxième DbContext (Customer, Rental) sur une autre base | `Data/RentalDbContext.cs`, `Migrations/Rental/` |
| Avis MongoDB sur la page Détails d'un film | `Data/ReviewService.cs`, `Views/Movie/Details.cshtml` |

Commandes utilisées pour les migrations (deux contextes donc `--context` obligatoire) :

```bash
dotnet ef migrations add AddIsAvailableToMovie --context ApplicationDbContext
dotnet ef migrations add InitialRental --context RentalDbContext --output-dir Migrations/Rental
```

## Lancer

```bash
docker compose up --build -d
# http://localhost:5070
docker compose down
```

## MongoDB : quels changements ?

- **Schéma** : aucun schéma imposé côté base. Un avis peut avoir des étiquettes, un autre non, un autre un champ
  `spoiler` ou `langue`, dans la même collection. Le "schéma" n'existe que dans la classe C# `Review`.
- **Migrations** : il n'y en a pas. Pas de `dotnet ef migrations add`, pas de table `__EFMigrationsHistory`.
  La base et la collection sont créées au premier `InsertOne`. En contrepartie, si la classe change, les anciens
  documents restent dans l'ancien format et c'est au code de gérer les deux.
- **Relations** : pas de clé étrangère. `Review.MovieId` est une référence *logique* vers un film de PostgreSQL ;
  rien n'empêche d'avoir un avis pour un film supprimé. Pas d'`Include` / de jointure entre les deux bases.
- **Transactions** : pas de `SaveChanges()` ni de suivi des modifications (change tracker). Chaque `InsertOne`
  est atomique au niveau du document. Les transactions multi-documents existent mais demandent un replica set,
  et aucune transaction ne peut englober à la fois PostgreSQL et MongoDB.
- **Outils** : pas d'EF Core, on utilise directement `MongoDB.Driver` (`IMongoCollection<T>`, `Find`, `InsertOneAsync`).
  On consulte les données avec `mongosh` ou MongoDB Compass au lieu de l'explorateur de serveur / pgAdmin.
- **Identifiants** : `ObjectId` généré par le driver, pas d'entier auto-incrémenté.
