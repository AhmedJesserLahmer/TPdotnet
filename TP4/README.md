# TP4 - Architecture en couches, Repository générique et Identity

Projet `MovieRental` (ASP.NET Core MVC .NET 10, EF Core 10, PostgreSQL, MongoDB, ASP.NET Core Identity).
Le compte rendu (réponses Q1 à Q11, SQL, captures du scénario) est dans [`rapport/rapport.pdf`](rapport/rapport.pdf).

## Lancer avec Docker

```bash
cp .env.example .env        # puis choisir ADMIN_PASSWORD (8+ caractères, chiffre, majuscule)
docker compose up --build -d
# http://localhost:5090   admin : admin@movierental.local / mot de passe du .env
docker compose down         # ajouter -v pour repartir de bases vides
```

Les migrations des trois contextes et le seed (rôles, admin, genres, films, abonnements) sont appliqués au démarrage.

## Lancer sans Docker (bases dans Docker)

```bash
docker compose up -d postgres mongo
cd MovieRental
dotnet user-secrets set "Seed:AdminPassword" "UnMotDePasse2026"
ASPNETCORE_ENVIRONMENT=Development dotnet run
```

## Organisation

```
MovieRental/
├─ Controllers/    Movie, Genre, Rental, UserManagement, Stats  (aucun DbContext)
├─ Models/         Movie, Genre, Customer, MembershipType, Rental, Review
├─ Identity/       ApplicationUser (City, CustomerId)
├─ ViewModels/
├─ Data/           CatalogDbContext, RentalDbContext, AppIdentityDbContext,
│                  DbContextResolver, UnitOfWork, Seed/
├─ Repositories/   IGenericRepository<T>, GenericRepository<T>, IMovieRepository,
│                  IReviewRepository (MongoDB)
├─ Services/       MovieService (requêtes LINQ 1 à 8), RentalService (9 à 12, location),
│                  CustomerService, ReviewService
├─ Areas/Identity/ Register (avec ville), Login, Logout, AccessDenied
└─ Migrations/     Catalog/, Rental/, Identity/
```

| Base | Contexte | Contenu |
|---|---|---|
| `cinemadb` | `CatalogDbContext` | Movies, Genres |
| `cinemarentaldb` (schéma `rental`) | `RentalDbContext` | MembershipTypes, Customers, Rentals |
| `cinemaidentitydb` | `AppIdentityDbContext` | AspNetUsers, AspNetRoles, ... |
| MongoDB `MovieRentalReviews` | `MongoReviewRepository` | reviews |

## Réglages de démonstration (désactivés par défaut)

Utilisés pour reproduire les comportements demandés dans les questions :

| Clé | Effet |
|---|---|
| `Demo:MovieServiceSingleton` | enregistre `MovieService` en singleton (Q5) |
| `Demo:SwapAuthOrder` | `UseAuthorization()` avant `UseAuthentication()` (Q7) |
| `Demo:RentDelayMs` | attente entre la lecture et l'écriture d'une location, pour provoquer la course (Q10) |
| `Demo:LogSql` | affiche le SQL envoyé par EF Core |

Les traces brutes des tests sont dans `docs/`, les captures dans `docs/screens/`.
