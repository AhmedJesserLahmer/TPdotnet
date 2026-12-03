# TP2 - EF Core & CRUD

Projet `Cinema` en ASP.NET Core MVC (.NET 10).

J'ai utilisé PostgreSQL à la place de SQL Server : LocalDB n'existe pas sous Linux et le conteneur SQL Server
prend trop de RAM sur mon PC. Le code EF Core reste le même, il y a juste `UseNpgsql(...)` au lieu de `UseSqlServer(...)`.

Il y a deux bases : `cinemadb` pour les films et genres, `cinemarentaldb` pour les clients et locations.
Les avis sont dans MongoDB. Les migrations se lancent toutes seules au démarrage de l'appli.

Ce qui est fait :
- modèles Movie, Genre, Customer
- DbContext, chaîne de connexion et migrations (InitialCreate, SeedGenres, AddGenreToMovie, AddIsAvailableToMovie)
- GenreController (liste + ajout)
- CRUD des films avec le genre (Include) et une liste déroulante des genres
- tri et pagination de la liste des films
- un deuxième DbContext pour Customer et Rental
- les avis MongoDB sur la page détails d'un film

Comme il y a deux contextes il faut préciser `--context` pour les migrations :

```bash
dotnet ef migrations add AddIsAvailableToMovie --context ApplicationDbContext
dotnet ef migrations add InitialRental --context RentalDbContext --output-dir Migrations/Rental
```

Lancer : `docker compose up --build -d` puis http://localhost:5070

## MongoDB, qu'est-ce qui change ?

- Schéma : il n'y en a pas côté base. Deux avis dans la même collection peuvent avoir des champs différents,
  le "schéma" c'est juste la classe `Review` en C#.
- Migrations : aucune. La collection est créée au premier insert. Par contre si la classe change,
  les anciens documents gardent l'ancien format.
- Relations : pas de clé étrangère, `MovieId` dans un avis pointe vers un film de PostgreSQL mais rien ne le vérifie.
  Pas de jointure possible entre les deux bases.
- Transactions : pas de SaveChanges ni de change tracker. Un insert est atomique pour un document, mais on ne peut
  pas faire une transaction qui englobe PostgreSQL et MongoDB.
- Outils : on utilise directement MongoDB.Driver (pas EF Core) et mongosh ou Compass pour voir les données.
- Les Id sont des ObjectId et pas des entiers auto-incrémentés.
