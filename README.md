# TP Frameworks de développement .NET

Mes TPs du module, un dossier par TP :

- TP1 : premiers pas avec ASP.NET Core MVC (port 5050)
- TP2 : EF Core et CRUD, avec un 2e DbContext et MongoDB (port 5070)
- TP3 : relations, seed des données, location sur deux bases (port 5080)
- TP4 : architecture en couches, repository générique et Identity (port 5090)

Le rapport du TP4 est dans `TP4/rapport/rapport.pdf`.

Pour lancer un TP il faut juste Docker :

```bash
cd TP2
docker compose up --build -d
```

Pour le TP4 il faut d'abord copier `.env.example` en `.env` et mettre un mot de passe admin.

J'ai utilisé PostgreSQL au lieu de SQL Server parce que je suis sous Linux et LocalDB n'existe pas
(j'explique ça dans le README du TP2).
