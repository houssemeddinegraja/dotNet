# 03 — Entity Framework Core et ORM


## 1. Le problème : une table n'est pas exploitable en code

Reprise de l'analogie du cours : une table de base de données ressemble à une **feuille Excel**. C'est génial pour stocker des données, mais un développeur ne peut pas la manipuler directement dans son code. Il faut un **ORM** (*Object-Relational Mapper*) qui transforme les tables en objets.

| Terme | Signification |
|---|---|
| **ORM** | le **concept** : faire correspondre tables et objets |
| **Entity Framework Core** | l'ORM de **.NET** (équivalent d'Hibernate en Java, de Prisma ou Sequelize en JavaScript) |

Idée clé : **une ligne de table = un objet** (une *entité*), une représentation « couchée sur le côté » de la ligne. Plusieurs lignes = une `List<T>`.

| Base de données | Code C# |
|---|---|
| table `Stocks` | `DbSet<Stock>` |
| une ligne | un objet `Stock` |
| une colonne | une propriété de `Stock` |

---

## 2. Les packages utilisés

| Package | Rôle |
|---|---|
| `Microsoft.EntityFrameworkCore.SqlServer` | EF Core + le fournisseur SQL Server (il tire le reste automatiquement) |
| `Microsoft.EntityFrameworkCore.Design` | nécessaire pour générer les migrations avec `dotnet ef` |
| `Microsoft.EntityFrameworkCore.Tools` | surtout utile avec la console de Visual Studio (optionnel avec la CLI) |

**Piège fréquent :** la version des packages doit correspondre à la version de .NET du projet. Une version trop récente ou trop ancienne provoque des erreurs.

---

## 3. Le DbContext

Le `DbContext` est la classe centrale d'EF Core : c'est le **pont entre le code et la base de données**. On le crée dans un dossier `Data`.

### C'est quoi, simplement ?

Image à retenir : le `DbContext` est le **serveur d'un restaurant**.

| Restaurant | Entity Framework |
|---|---|
| toi, le client | ton code C# (les controllers) |
| la cuisine | la base de données SQL Server |
| le serveur | le **`DbContext`** |
| la carte du menu | les **`DbSet`** (la liste des tables disponibles) |

Tu ne rentres pas dans la cuisine : tu dis au serveur ce que tu veux **en C#**, et c'est lui qui le transmet à la cuisine **en SQL**, puis te rapporte le résultat sous forme d'objets.

Ce que le `DbContext` **n'est pas** :

- **pas la base de données** : il ne contient aucune donnée, il sait seulement comment la joindre ;
- **pas un model** : `Stock` et `Comment` décrivent la forme des données, le `DbContext` les relie à la base.

### Ce qu'il fait concrètement

| Rôle | Explication |
|---|---|
| **Connaître les tables** | grâce aux `DbSet`, il sait que `Stocks` et `Comments` existent |
| **Traduire** | il convertit ton code C# en requêtes SQL (tu n'écris pas de SQL) |
| **Suivre les changements** | si tu ajoutes, modifies ou supprimes un objet, il le note |
| **Enregistrer** | au moment de `SaveChanges()`, il envoie tout d'un coup à la base |

Aperçu de son usage, qu'on verra dans les prochaines vidéos :

```csharp
var stocks = _context.Stocks.ToList();

_context.Stocks.Add(nouveauStock);
_context.SaveChanges();
```

À retenir : **tu modifies des objets C#, et le `DbContext` s'occupe de la base.**

### Le code

```csharp
using api.Models;
using Microsoft.EntityFrameworkCore;

namespace api.Data;

public class ApplicationDBContext : DbContext
{
    public ApplicationDBContext(DbContextOptions<ApplicationDBContext> dbContextOptions)
        : base(dbContextOptions)
    {
    }

    public DbSet<Stock> Stocks { get; set; }
    public DbSet<Comment> Comments { get; set; }
}
```

| Élément | Rôle |
|---|---|
| `: DbContext` | l'héritage apporte toutes les fonctionnalités d'EF Core |
| constructeur + `base(...)` | reçoit les **options** (quelle base, quelle connexion) et les **transmet à la classe parente** |
| `DbSet<T>` | représente **une table entière**. EF Core parcourt les `DbSet` pour savoir quelles tables créer |

> La vidéo utilise `DbContextOptions` sans paramètre de type. La version générique `DbContextOptions<ApplicationDBContext>` est la recommandée, et la seule qui marche quand il y a plusieurs contextes.

**Exécution différée (*deferred execution*) :** une requête sur un `DbSet` n'est envoyée à la base qu'au moment où on lit réellement les résultats. Ce sera détaillé plus tard dans la série.

---

## 4. Brancher le DbContext dans `Program.cs`

Analogie du cours : on va **derrière la télé** pour brancher le contexte. Il faut le faire **avant** `builder.Build()`, sinon ça ne marche pas.

```csharp
builder.Services.AddDbContext<ApplicationDBContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});
```

| Appel | Rôle |
|---|---|
| `AddDbContext<T>` | enregistre le contexte dans l'**injection de dépendances** |
| `UseSqlServer(...)` | indique le **type de base** utilisée |
| `GetConnectionString("DefaultConnection")` | lit la chaîne de connexion dans `appsettings.json` |

---

## 5. La chaîne de connexion

Dans `appsettings.json`, la section doit s'appeler **`ConnectionStrings`** (au **pluriel**), et la clé doit correspondre exactement à celle passée à `GetConnectionString`.

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=finshark;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

- `Database=` doit correspondre au nom de la base créée à la main.
- La base doit **exister avant** la migration : EF Core crée les tables, pas toujours la base elle-même.
- Chaque type de base (PostgreSQL, MySQL...) a sa propre syntaxe de chaîne de connexion.

> **Différence avec ta version (Linux + conteneur) :** `Trusted_Connection` (authentification Windows) n'existe pas sous Linux. Tu utilises l'authentification SQL :
>
> ```json
> "DefaultConnection": "Server=localhost,1433;Database=finshark;User Id=sa;Password=MotDePasse;TrustServerCertificate=True;"
> ```
>
> De même, `dotnet-ef` et les packages EF Core doivent être en **version 10.x** pour correspondre à `net10.0`.

---

## 6. Les migrations

Une migration est un **historique versionné des changements de schéma** de la base. Le processus se fait en **deux temps** :

| Commande | Effet |
|---|---|
| `dotnet ef migrations add init` | **génère du code C#** (dossier `Migrations`) qui décrit comment construire la base. Rien n'est créé en base. |
| `dotnet ef database update` | **exécute** ce code : les tables sont réellement créées |

```bash
dotnet ef migrations add init
dotnet ef database update
```

Entre les deux commandes, la base n'a toujours aucune table. Après le `update`, elle contient :

- `Stocks`
- `Comments`
- `__EFMigrationsHistory` (suivi des migrations déjà appliquées)

> Dans la vidéo, l'auteur dit qu'on utilise peu les migrations en entreprise. En pratique, c'est au contraire la méthode standard avec EF Core en approche **code-first** : on décrit le modèle en C#, EF Core génère la base.

---

## 7. Vérifier le résultat

Rafraîchir la base dans l'outil SQL, ouvrir `Tables`, puis clic droit sur une table et **Select Top 1000 Rows** pour voir son contenu. Si les tables et la table d'historique sont là, la migration a réussi.

---

## Récap

- Un **ORM** transforme tables et lignes en classes et objets, et **EF Core** est l'ORM de .NET.
- Le **`DbContext`** est le pont avec la base, avec un **`DbSet<T>`** par table.
- On l'enregistre avec **`AddDbContext`** + **`UseSqlServer`** dans `Program.cs`, **avant** `builder.Build()`.
- La **chaîne de connexion** vit dans `appsettings.json`, sous `ConnectionStrings` (pluriel).
- **`migrations add`** génère le code, **`database update`** crée vraiment les tables.
