# 05 — Les DTOs (Data Transfer Objects)

## C'est quoi un DTO ?

**DTO = Data Transfer Object** : un objet dont le seul rôle est de **transporter des données** entre l'API et le client (ou entre deux couches). Le terme est très vague, mais dans le contexte d'une API .NET, presque tous les DTO appartiennent à l'une de ces deux familles :

| Type | Sens | Rôle |
|---|---|---|
| **Response DTO** | API → client | Renvoyer seulement ce qu'on veut montrer, pas le modèle complet |
| **Request DTO** | client → API | Définir le format exact que le front doit envoyer, et pouvoir y placer des *data annotations* (validation, vue plus tard) |

### Pourquoi ne pas renvoyer le modèle directement ?

- Le modèle contient parfois des champs qu'on ne doit **jamais exposer**. Exemple : un `User` avec `Username` et `Password` : on veut renvoyer le nom, jamais le mot de passe.
- On ne veut pas non plus forcer le front à envoyer **tout** le modèle quand il crée une ressource.
- Le DTO permet de **remodeler** les données (retirer, renommer, regrouper des champs) sans toucher au modèle de la base.

Dans cette vidéo : le **response DTO** uniquement. Objectif pratique : ne plus renvoyer la liste `Comments` dans la réponse de `Stock`.

## Étapes

### 1. Créer le DTO

Dossier `Dtos`, avec un **sous-dossier par modèle** (on va en créer beaucoup, autant organiser dès le début) : `Dtos/Stock/StockDto.cs`.

On copie les propriétés du modèle `Stock`, **sans** `Comments`. Les annotations de colonne (`[Column(TypeName = "decimal(18,2)")]`) restent sur le **modèle** : elles concernent la base de données, pas le DTO.

```csharp
namespace api.Dtos.Stock
{
    public class StockDto
    {
        public int Id { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public decimal Purchase { get; set; }
        public decimal LastDiv { get; set; }
        public string Industry { get; set; } = string.Empty;
        public long MarketCap { get; set; }
    }
}
```

Tout champ qu'on retire du DTO n'apparaîtra plus dans la réponse (symbole, nom de société... à nous de choisir).

### 2. Créer le mapper (sans AutoMapper)

Le présentateur n'utilise pas AutoMapper : il préfère écrire ses propres mappers, à la manière de Java, mais sous forme de **méthodes d'extension**.

`Mappers/StockMappers.cs` :

```csharp
using api.Dtos.Stock;
using api.Models;

namespace api.Mappers
{
    public static class StockMappers
    {
        public static StockDto ToStockDto(this Stock stockModel)
        {
            return new StockDto
            {
                Id = stockModel.Id,
                Symbol = stockModel.Symbol,
                CompanyName = stockModel.CompanyName,
                Purchase = stockModel.Purchase,
                LastDiv = stockModel.LastDiv,
                Industry = stockModel.Industry,
                MarketCap = stockModel.MarketCap
            };
        }
    }
}
```

Points clés :
- **Méthode d'extension** = méthode `static` dans une classe `static`, avec `this` devant le premier paramètre. Elle s'appelle ensuite comme si elle appartenait au type : `stock.ToStockDto()`.
- Le mapper **crée un nouvel objet** `StockDto` et copie dedans les valeurs du modèle. C'est ce qui remodèle les données.
- Tous les mappers vivent dans cette classe (un fichier de mappers par modèle).

### 3. Utiliser le mapper dans le contrôleur

**`GetAll`** : on ne peut pas écrire `.ToStockDto()` directement sur la liste, car c'est une **liste** de stocks alors que la méthode attend **un seul** `Stock`. Il faut parcourir la liste avec **`Select`** :

```csharp
var stocks = _context.Stock.ToList().Select(s => s.ToStockDto());
return Ok(stocks);
```

**`GetById`** : un seul objet, donc on l'appelle directement :

```csharp
return Ok(stock.ToStockDto());
```

> **`Select` en C# = `map` en JavaScript.** Il applique une transformation à chaque élément d'une collection et renvoie une nouvelle collection.

Il faut aussi ajouter le `using api.Mappers;` en haut du contrôleur pour voir la méthode d'extension.

### 4. Tester dans Swagger

- `GET /api/stock` : la liste revient **sans** `comments`.
- `GET /api/stock/21` (le stock Tesla) : même résultat, plus de `comments`.

Le DTO est appliqué avec succès.

## À retenir

- Un DTO **n'est pas** le modèle : c'est la forme des données **à la frontière** de l'API.
- **Response DTO** = ce qu'on renvoie ; **Request DTO** = ce qu'on accepte (validation dans une prochaine vidéo).
- Le mapper (`ToStockDto`) fait le passage **modèle → DTO** ; c'est lui qui décide quels champs sortent.
- **Liste → `Select`**, **objet unique → appel direct**.
- Les annotations liées à la base (`[Column]`) restent sur le modèle ; celles de validation iront sur les request DTO.