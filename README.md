# TP Frameworks de développement (.NET)

| TP | Sujet | Dossier | Port |
|---|---|---|---|
| TP1 | ASP.NET Core MVC : contrôleurs, vues, ViewModel, routage | [TP1](TP1) | 5050 |
| TP2 | EF Core & CRUD, deux DbContext, MongoDB | [TP2](TP2) | 5070 |
| TP3 | Relations, seed data, location sur deux bases, avis MongoDB | [TP3](TP3) | 5080 |
| TP4 | Architecture en couches, Repository générique, Identity | [TP4](TP4) | 5090 |

Le compte rendu du TP4 (questions Q1 à Q11) : [TP4/rapport/rapport.pdf](TP4/rapport/rapport.pdf), source LaTeX dans le même dossier.

Chaque TP se lance seul depuis son dossier :

```bash
cd TP4
cp .env.example .env      # TP4 seulement : mot de passe admin
docker compose up --build -d
docker compose down
```

Prérequis : Docker. Pour développer hors conteneur : SDK .NET 10 et `dotnet-ef`.
Les bases sont en PostgreSQL (SQL Server LocalDB n'existe pas sous Linux), voir le README du TP2.
