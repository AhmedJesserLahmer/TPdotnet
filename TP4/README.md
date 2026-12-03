# TP4 - Architecture en couches, Repository générique et Identity

Projet `MovieRental` (ASP.NET Core MVC, EF Core, PostgreSQL, MongoDB et Identity).
Les réponses aux questions Q1 à Q11 sont dans `rapport/rapport.pdf`.

## Lancer

```bash
cp .env.example .env      # mettre un mot de passe admin dans ADMIN_PASSWORD
docker compose up --build -d
```

Puis http://localhost:5090. Le compte admin c'est `admin@movierental.local` avec le mot de passe du `.env`.
Les migrations et les données de départ (rôles, admin, genres, films) sont créées au démarrage.

Sans Docker pour l'appli (les bases restent dans Docker) :

```bash
docker compose up -d postgres mongo
cd MovieRental
dotnet user-secrets set "Seed:AdminPassword" "MonMotDePasse1"
ASPNETCORE_ENVIRONMENT=Development dotnet run
```

## Organisation

- `Controllers/` : les contrôleurs appellent seulement les services, jamais un DbContext
- `Services/` : la logique et les requêtes LINQ (1 à 8 dans MovieService, 9 à 12 dans RentalService)
- `Repositories/` : le repository générique, MovieRepository et le repository des avis (MongoDB)
- `Data/` : les 3 DbContext, le resolver de contexte et la Unit of Work
- `Areas/Identity/` : inscription (avec la ville), connexion, déconnexion

Il y a 3 bases PostgreSQL : `cinemadb` (films, genres), `cinemarentaldb` (clients, locations) et
`cinemaidentitydb` (Identity), plus MongoDB pour les avis.

## Options pour les tests

Pour reproduire certaines questions j'ai ajouté des options dans la config (désactivées par défaut) :
- `Demo:MovieServiceSingleton` : MovieService en singleton (Q5)
- `Demo:SwapAuthOrder` : inverse UseAuthentication et UseAuthorization (Q7)
- `Demo:RentDelayMs` : ajoute une pause pendant la location pour tester deux locations en même temps (Q10)
- `Demo:LogSql` : affiche le SQL envoyé par EF

Les logs de mes tests sont dans `docs/` et les captures d'écran dans `docs/screens/`.
