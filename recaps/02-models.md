# 02 — Models et relation One-to-Many



## 1. Pourquoi une API ?

Une API (dans ce contexte) est du **code posé au-dessus d'une base de données**. Elle permet d'interagir avec les données de façon **sûre et contrôlée** : personne n'accède directement à la base, tout passe par les endpoints que tu exposes.

## 2. Pourquoi une base de données ?

Une base de données, c'est comme un **classeur à tiroirs** :

| Analogie | En pratique |
|---|---|
| le classeur | la **base de données** |
| un tiroir | une **table** |
| le modèle de formulaire | le **model** (une classe C#) |
| une feuille remplie | une **ligne** (un enregistrement) |

Autre façon de le voir : chaque table est une **feuille Excel**, et ce qui rend la base puissante, c'est qu'on peut **lier les feuilles entre elles** avec des **clés primaires** et des **clés étrangères**, et les interroger très vite.

---

## 3. Le model `Stock`

Un **model** est une classe C# qui décrit la forme des données. Chaque propriété deviendra une **colonne** de la table.

```csharp
using System.ComponentModel.DataAnnotations.Schema;

namespace api.Models;

public class Stock
{
    public int Id { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Purchase { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal LastDiv { get; set; }

    public string Industry { get; set; } = string.Empty;
    public long MarketCap { get; set; }

    public List<Comment> Comments { get; set; } = new List<Comment>();
}
```

> Astuce : tape `prop` puis **Tab** pour générer une propriété (`public int MyProperty { get; set; }`).

### Choisir le bon type

| Propriété | Type | Pourquoi |
|---|---|---|
| `Id` | `int` | nombre entier qui **identifie de façon unique** chaque ligne (il peut y avoir trois « Teddy Smith », mais un seul Id 42) |
| `Symbol`, `CompanyName`, `Industry` | `string` | du texte (ex. `"AAPL"`) |
| `Purchase`, `LastDiv` | `decimal` | de l'**argent** : il faut des décimales, et `decimal` est précis (contrairement à `double`) |
| `MarketCap` | `long` | la capitalisation peut dépasser les milliards, or un `int` s'arrête à environ 2,1 milliards |

### `= string.Empty`

Sans valeur par défaut, une `string` non initialisée vaut `null`, et le compilateur affiche un avertissement de **nullabilité**. Initialiser avec `string.Empty` garantit une chaîne vide plutôt que `null`, ce qui évite des `NullReferenceException` plus tard.

### `[Column(TypeName = "decimal(18,2)")]`

Un **attribut** qui impose le type SQL de la colonne : **18 chiffres au total, dont 2 après la virgule**, le format classique pour un montant.

---

## 4. Relation One-to-Many

Un **stock** peut avoir **plusieurs commentaires**, mais un commentaire appartient à **un seul** stock.

| Clé | Rôle | Image mentale |
|---|---|---|
| **Primary Key (PK)** | identifie une ligne dans sa table | le **parent** |
| **Foreign Key (FK)** | pointe vers la PK d'une autre table | l'**enfant** |

Un parent peut avoir plusieurs enfants, mais pas l'inverse. C'est ce qui identifie une relation one-to-many (même schéma qu'un article de blog et ses commentaires).

```
Stock (PK: Id)  1 ──────< N  Comment (FK: StockId)
```

---

## 5. Le model `Comment`

```csharp
namespace api.Models;

public class Comment
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; } = DateTime.Now;

    public int? StockId { get; set; }
    public Stock? Stock { get; set; }
}
```

| Propriété | Rôle |
|---|---|
| `CreatedOn = DateTime.Now` | la date est remplie automatiquement à la création de l'objet |
| `StockId` | la **clé étrangère**, c'est elle qui crée le lien dans la base |
| `Stock` | la **propriété de navigation** |

> `int?` signifie que la FK accepte `null` (un commentaire peut exister sans stock). Le `?` sur `Stock?` indique la même chose côté objet.

---

## 6. Propriété de navigation

La FK (`StockId`) suffit à la base de données. La **propriété de navigation** sert au **code C#** : elle permet de « traverser » la relation avec un point.

```csharp
comment.Stock.CompanyName
stock.Comments.Count
```

Côté `Stock`, la navigation est la `List<Comment>`. Côté `Comment`, c'est `Stock`. On verra leur utilité concrète quand on fera des requêtes avec Entity Framework.

---

## 7. Relation « par convention »

On n'écrit nulle part « ces deux tables sont liées ». **Entity Framework Core** parcourt les classes et **déduit la relation** grâce aux noms :

- `Comment` a une propriété `StockId` **et** une propriété `Stock`
- `Stock` a une `List<Comment>`

EF Core en conclut qu'il s'agit d'un one-to-many entre `Stock` et `Comment`. C'est la **convention**.

L'autre approche, la **Fluent API**, consiste à configurer les relations explicitement dans le code. Elle sera utilisée plus tard dans le cours pour les cas plus complexes.

---

## Récap

- Une API protège et contrôle l'accès à la base de données.
- Un **model** est une classe C#, qui devient une **table**, et ses propriétés deviennent des **colonnes**.
- Choisir le bon type : `int` pour un Id, `decimal` + `decimal(18,2)` pour l'argent, `long` pour les très grands nombres, `string.Empty` pour éviter `null`.
- **One-to-many** : PK = parent, FK = enfant.
- **FK** (`StockId`) : le lien en base. **Navigation** (`Stock`, `Comments`) : le lien dans le code.
- EF Core détecte la relation **par convention**. La **Fluent API** sert à la configurer à la main.
