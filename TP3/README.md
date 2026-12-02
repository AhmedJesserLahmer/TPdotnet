# TP3 - Relations, seed data, deux DbContext et MongoDB

Suite du TP2 (projet `Cinema`). PostgreSQL remplace SQL Server (voir le README du TP2), MongoDB pour les avis.

## Lancer

```bash
docker compose up --build -d      # http://localhost:5080
docker compose down -v            # -v pour repartir de bases vides
```

Les migrations des deux contextes sont appliquées au démarrage.

## Migrations

`Genre.Id` passe de `int` à `Guid` (cf. `genres.json`). PostgreSQL refuse un `ALTER COLUMN integer -> uuid`,
on repart donc d'un historique propre, rangé par contexte :

```bash
dotnet ef migrations add CatalogV2   --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef migrations add RentalV2    --context RentalDbContext      --output-dir Migrations/Rental
dotnet ef migrations add SeedCatalog --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef migrations add SeedRental  --context RentalDbContext      --output-dir Migrations/Rental
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
```

Sans `--context`, l'outil répond « More than one DbContext was found ».

## Relations et DeleteBehavior

| Relation | Configuration | DeleteBehavior | Pourquoi |
|---|---|---|---|
| Genre 1–N Movie | Fluent, `ApplicationDbContext` | `Restrict` | supprimer un genre ne doit pas effacer des films ; testé : « Impossible de supprimer Action » |
| MembershipType 1–N Customer | Fluent, `RentalDbContext` | `Restrict` | un abonnement utilisé ne disparaît pas |
| Customer 1–N Rental | Fluent, `RentalDbContext` | `Cascade` | l'historique n'a pas de sens sans le client |
| Rental → Movie | aucune (deux bases) | — | `MovieId` est une référence logique, aucune FK possible entre deux bases |

## Clients : Include ou Select ?

Page `/Customer?mode=include` et `/Customer?mode=select` : le SQL (`ToQueryString()`) est affiché sous le tableau.
En développement, `LogTo(Console.WriteLine)` écrit aussi chaque commande dans la console.

Include :
```sql
SELECT c."Id", c."Email", c."MembershipTypeId", c."Name", m."Id", m."DiscountPercent", m."Name"
FROM rental."Customers" AS c
INNER JOIN rental."MembershipTypes" AS m ON c."MembershipTypeId" = m."Id"
ORDER BY c."Name"
```
Select vers `CustomerListItemVm` :
```sql
SELECT c."Id", c."Name", c."Email", m."Name" AS "MembershipName", m."DiscountPercent"
FROM rental."Customers" AS c
INNER JOIN rental."MembershipTypes" AS m ON c."MembershipTypeId" = m."Id"
ORDER BY c."Name"
```

**Constat** : la même jointure, mais `Include` ramène toutes les colonnes des deux tables (dont `MembershipTypeId`,
`m."Id"`) pour matérialiser des entités complètes ; `Select` ne lit que les 5 colonnes affichées et produit
directement le ViewModel. La projection est plus légère et n'expose pas l'entité à la vue.
La jointure est un `INNER JOIN` car `MembershipTypeId` est un `int` non nullable (relation obligatoire).

**AsNoTracking()** : les entités ne sont pas enregistrées dans le ChangeTracker (pas de copie des valeurs
originales, pas de détection de modifications). Lecture plus rapide et moins de mémoire, mais un `SaveChanges()`
ne verrait pas les modifications faites sur ces objets. À utiliser pour les pages en lecture seule. Avec `Select`
vers un ViewModel il n'y a de toute façon rien à suivre (ce ne sont pas des entités).

## ModelState et la liste des erreurs

`ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)` aplatit toutes les erreurs de tous les
champs. Formulaire envoyé avec un nom vide et l'e-mail `pas-un-email` :

```
Le nom est obligatoire
Adresse e-mail invalide
```

Les erreurs viennent de deux sources : la **validation** (attributs `[Required]`, `[EmailAddress]`, `[StringLength]`)
et la **liaison** (ex. une valeur vide ou du texte pour un `int`/`Guid`). Les messages de liaison étaient en anglais
(« The value '' is invalid. »), ils sont traduits dans `Program.cs` via `ModelBindingMessageProvider`.
Contrairement à `asp-validation-for`, cette liste est un résumé unique en haut du formulaire.

## Seed data

- genres lus depuis `Data/Seed/genres.json` (copié dans `bin/` grâce au `<None Update ... CopyToOutputDirectory>`)
- les clés sont explicites et stables (Guid écrits en dur, jamais `Guid.NewGuid()`)
- on ne renseigne que `GenreId` / `MembershipTypeId`, pas les navigations
- chaque contexte seed ses propres tables

**Piège PostgreSQL rencontré** : `HasData` insère des `Id` explicites (1, 2, 3) dans des colonnes *identity* sans
avancer la séquence. Le premier client créé depuis le formulaire prenait l'`Id` 1 → violation de clé primaire.
Correction : après `Migrate()`, `setval(pg_get_serial_sequence(...), MAX(Id))` sur les tables seedées (`Program.cs`).

## Louer un film : deux bases, pas de transaction commune

`Services/RentalService.cs`. Une location modifie `Movies.IsAvailable` (cinemadb) **et** insère une ligne `Rentals`
(cinemarentaldb). Ce sont deux connexions différentes, un `SaveChanges()` par contexte : l'opération n'est plus atomique.

Ce qui est fait :
1. vérification : film existant et disponible, client existant ;
2. réservation du film avec un UPDATE conditionnel
   `UPDATE "Movies" SET "IsAvailable" = false WHERE "Id" = @id AND "IsAvailable"` (concurrence optimiste :
   si deux requêtes arrivent ensemble, une seule obtient 1 ligne modifiée, l'autre reçoit « vient d'être loué ») ;
3. insertion du `Rental` ;
4. si l'étape 3 échoue : **compensation**, on remet `IsAvailable = true`.

Le bouton « Louer » n'apparaît que si le film est disponible ; une seconde location (POST forcé) est refusée
par le service avec « Ce film est déjà loué. ».

## MongoDB : avis

`Services/ReviewService.cs` : avis d'un film (`Find` + tri), insertion (`InsertOneAsync`), moyenne calculée par
MongoDB (`Aggregate().Match().Group(Average)`). `MovieController.Details` charge le film depuis PostgreSQL puis
les avis et la moyenne depuis MongoDB dans un `MovieDetailsViewModel`.

Les documents d'une même collection n'ont pas la même forme (vérifié avec `mongosh`) :

```js
{ MovieId: 1, Author: 'Amal', Rating: 5, Comment: "Chef-d'oeuvre", Tags: ['rêve','sf'], Language: 'fr' }
{ MovieId: 1, Author: 'Youssef', Rating: 4, Comment: 'La toupie à la fin !', Spoiler: true, Language: 'fr' }
{ MovieId: 1, Author: 'Sarra', Rating: 3, Comment: 'Un peu long' }
```

Ce qui change par rapport à EF Core :

| | EF Core / PostgreSQL | MongoDB |
|---|---|---|
| Schéma | tables et colonnes fixes | libre, par document |
| Migrations | `dotnet ef migrations` | aucune, collection créée au 1er insert |
| Relations | FK, `Include`, jointures | référence logique `MovieId`, pas de jointure avec SQL |
| Transactions | `SaveChanges()` transactionnel | atomique par document ; multi-documents = replica set ; jamais avec PostgreSQL |
| Outils | dotnet-ef, psql | MongoDB.Driver, mongosh / Compass |
| Si Mongo est arrêté | — | la page Détails affiche « MongoDB indisponible » au lieu de planter |
