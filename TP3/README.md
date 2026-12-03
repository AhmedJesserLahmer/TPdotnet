# TP3 - Relations, seed data et MongoDB

C'est la suite du TP2 (même projet `Cinema`), toujours avec PostgreSQL et MongoDB pour les avis.

Lancer : `docker compose up --build -d` puis http://localhost:5080
(`docker compose down -v` pour repartir de bases vides). Les migrations sont appliquées au démarrage.

## Migrations

L'Id de Genre est devenu un Guid (à cause de `genres.json`). PostgreSQL ne veut pas convertir une colonne
integer en uuid, donc j'ai refait les migrations depuis le début, un dossier par contexte :

```bash
dotnet ef migrations add CatalogV2   --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef migrations add RentalV2    --context RentalDbContext      --output-dir Migrations/Rental
dotnet ef migrations add SeedCatalog --context ApplicationDbContext --output-dir Migrations/Catalog
dotnet ef migrations add SeedRental  --context RentalDbContext      --output-dir Migrations/Rental
```

Sans `--context` on a l'erreur "More than one DbContext was found".

## Relations

- Genre -> Movie : Restrict, on ne doit pas perdre des films en supprimant un genre (si on essaie de supprimer
  Action on a un message d'erreur).
- MembershipType -> Customer : Restrict aussi.
- Customer -> Rental : Cascade, les locations n'ont plus de sens sans le client.
- Rental -> Movie : pas de relation possible, les deux tables ne sont pas dans la même base. `MovieId` est juste un entier.

## Include ou Select ?

Sur `/Customer?mode=include` et `/Customer?mode=select` j'affiche le SQL généré (avec `ToQueryString()`).

Avec Include :
```sql
SELECT c."Id", c."Email", c."MembershipTypeId", c."Name", m."Id", m."DiscountPercent", m."Name"
FROM rental."Customers" AS c
INNER JOIN rental."MembershipTypes" AS m ON c."MembershipTypeId" = m."Id"
ORDER BY c."Name"
```
Avec Select :
```sql
SELECT c."Id", c."Name", c."Email", m."Name" AS "MembershipName", m."DiscountPercent"
FROM rental."Customers" AS c
INNER JOIN rental."MembershipTypes" AS m ON c."MembershipTypeId" = m."Id"
ORDER BY c."Name"
```

C'est la même jointure, mais Include ramène toutes les colonnes des deux tables pour construire les entités,
alors que Select ne prend que les colonnes affichées et remplit directement le ViewModel. Donc Select est plus léger.
C'est un INNER JOIN parce que `MembershipTypeId` n'est pas nullable.

AsNoTracking : EF ne garde pas les entités dans le change tracker, donc c'est plus rapide et ça prend moins de
mémoire, mais SaveChanges ne verra pas les modifications. C'est bien pour les pages en lecture seule.

## ModelState

`ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)` donne toutes les erreurs du formulaire
dans une seule liste. Par exemple avec un nom vide et l'email `pas-un-email` :

```
Le nom est obligatoire
Adresse e-mail invalide
```

Les erreurs viennent soit des attributs de validation ([Required], [EmailAddress]...) soit de la liaison
(par exemple du texte dans un champ int). Les messages de liaison étaient en anglais, je les ai mis en français
dans `Program.cs`.

## Seed

- les genres sont lus depuis `Data/Seed/genres.json`
- les Id sont écrits en dur (pas de `Guid.NewGuid()`, sinon ça change à chaque migration)
- on met seulement `GenreId` / `MembershipTypeId`, pas les objets de navigation

Problème que j'ai eu avec PostgreSQL : HasData insère les Id 1, 2, 3 mais la séquence ne bouge pas, donc le premier
client ajouté prenait l'Id 1 et ça plantait (clé dupliquée). J'ai réglé ça avec un `setval(...)` après les migrations.

## Louer un film

Dans `Services/RentalService.cs`. Une location change `IsAvailable` dans cinemadb et ajoute une ligne dans
cinemarentaldb : ce sont deux bases, donc pas de transaction commune. Ce que je fais :
1. je vérifie que le film existe et est disponible, et que le client existe
2. je mets le film indisponible avec un UPDATE qui vérifie `IsAvailable` (si deux personnes louent en même temps,
   une seule réussit)
3. j'ajoute la location
4. si l'étape 3 plante, je remets le film disponible

Le bouton Louer n'est affiché que si le film est disponible, et si on force le POST on a "Ce film est déjà loué.".

## Avis MongoDB

`Services/ReviewService.cs` : lire les avis d'un film, en ajouter un, et calculer la moyenne avec un Aggregate.
La page Détails prend le film dans PostgreSQL et les avis dans MongoDB.

Les avis n'ont pas tous les mêmes champs (vu avec mongosh) :

```js
{ MovieId: 1, Author: 'Amal', Rating: 5, Comment: "Chef-d'oeuvre", Tags: ['rêve','sf'], Language: 'fr' }
{ MovieId: 1, Author: 'Youssef', Rating: 4, Comment: 'La toupie à la fin !', Spoiler: true, Language: 'fr' }
{ MovieId: 1, Author: 'Sarra', Rating: 3, Comment: 'Un peu long' }
```

Différences avec EF Core : pas de schéma fixe, pas de migrations, pas de jointure avec la base SQL,
transactions seulement au niveau d'un document. Si MongoDB est arrêté, la page Détails affiche un message au lieu de planter.
