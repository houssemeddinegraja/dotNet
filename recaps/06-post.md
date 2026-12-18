# 06 — POST : créer une ressource

## Le principe

**POST** est le verbe HTTP de la **création de données**. Avec une API (contrairement à un site MVC classique avec formulaires), le client envoie du **JSON** au serveur, et le code du contrôleur le range dans la base de données.

### Ce qui se passe avec Entity Framework

1. Le JSON reçu est converti en objet.
2. `_context.Stock.Add(...)` : EF **commence à suivre** (*tracking*) l'objet.
3. `_context.SaveChanges()` : seulement maintenant, EF **écrit dans la base**.

> **À retenir : `Add` n'enregistre rien.** Il marque l'objet comme « à insérer ». Sans `SaveChanges()`, la base n'est pas modifiée.

`SaveChanges()` n'est lié à aucune table : c'est une méthode du **contexte** (`ApplicationDBContext`), qui enregistre d'un coup tout ce qui est suivi.

## Pourquoi un Request DTO ?

Si le contrôleur demandait un `Stock` complet, le développeur front devrait fournir des données qu'il n'a pas forcément (l'`Id` généré par la base, la liste `Comments`...). Le **request DTO** définit exactement ce que le client doit envoyer, et rien d'autre. C'est aussi une spécification claire visible dans Swagger.

## Étapes

### 1. Créer le Request DTO

`Dtos/Stock/CreateStockRequestDto.cs` : les propriétés du modèle `Stock`, **sans `Id`** (généré par la base) et **sans `Comments`**.

```csharp
namespace api.Dtos.Stock
{
    public class CreateStockRequestDto
    {
        public string Symbol { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public decimal Purchase { get; set; }
        public decimal LastDiv { get; set; }
        public string Industry { get; set; } = string.Empty;
        public long MarketCap { get; set; }
    }
}
```

### 2. Ajouter le mapper DTO → modèle

Dans `Mappers/StockMappers.cs`, on ajoute le sens inverse du `ToStockDto` :

```csharp
public static Stock ToStockFromCreateDto(this CreateStockRequestDto stockDto)
{
    return new Stock
    {
        Symbol = stockDto.Symbol,
        CompanyName = stockDto.CompanyName,
        Purchase = stockDto.Purchase,
        LastDiv = stockDto.LastDiv,
        Industry = stockDto.Industry,
        MarketCap = stockDto.MarketCap
    };
}
```

**Pourquoi ce mapper est obligatoire :** `Add` d'Entity Framework n'accepte que des **entités** (le modèle `Stock`), jamais un DTO. Il faut donc convertir le DTO reçu en modèle avant de l'ajouter.

| Mapper | Sens | Utilisé pour |
|---|---|---|
| `ToStockDto` | modèle → DTO | réponses (GET) |
| `ToStockFromCreateDto` | request DTO → modèle | création (POST) |

### 3. Écrire l'action `Create`

```csharp
[HttpPost]
public IActionResult Create([FromBody] CreateStockRequestDto stockDto)
{
    var stockModel = stockDto.ToStockFromCreateDto();
    _context.Stock.Add(stockModel);
    _context.SaveChanges();
    return CreatedAtAction(nameof(GetById), new { id = stockModel.Id }, stockModel.ToStockDto());
}
```

Points clés :
- **`[HttpPost]`** : bien un POST. Mettre `[HttpGet]` ne fonctionnerait pas.
- **`[FromBody]`** : les données arrivent dans le **corps** de la requête HTTP, en JSON, et non dans l'URL. Sans cet attribut, la liaison ne se fait probablement pas.
- Enchaînement : DTO → modèle (mapper) → `Add` (tracking) → `SaveChanges` (écriture) → réponse.
- Après `SaveChanges`, EF a rempli `stockModel.Id` avec l'identifiant généré par la base.

### 4. `CreatedAtAction`

Renvoie un code **201 Created** (au lieu de 200) et indique **où récupérer** la ressource créée :

```csharp
CreatedAtAction(nameof(GetById), new { id = stockModel.Id }, stockModel.ToStockDto())
```

| Argument | Rôle |
|---|---|
| `nameof(GetById)` | l'action à appeler pour lire la ressource |
| `new { id = stockModel.Id }` | la valeur de l'`id` passée à cette action |
| `stockModel.ToStockDto()` | le corps de la réponse (un response DTO) |

La réponse contient donc le nouvel objet **et** un en-tête `Location` pointant vers `GET /api/stock/{id}`.

### 5. Tester dans Swagger

- L'exemple de corps de `POST /api/stock` ne montre plus **ni `Id` ni `comments`** : c'est le request DTO qui définit le contrat.
- On envoie un stock, la réponse revient avec son nouvel `Id`, et le stock apparaît ensuite dans `GET /api/stock`.
- Lancement depuis le dossier de l'API : `cd api` puis `dotnet watch run`.

## À retenir

- **POST = créer**, avec le JSON dans le corps de la requête (`[FromBody]`).
- **`Add` suit l'objet, `SaveChanges` l'enregistre** : les deux sont nécessaires.
- **Request DTO** (ce que le client envoie, sans `Id` ni `Comments`) **≠ Response DTO** (ce que l'API renvoie).
- Un mapper est nécessaire pour passer du DTO au modèle avant `Add`.
- `CreatedAtAction` renvoie **201** + l'objet créé + l'URL pour le relire.
- Prochaines vidéos : **update** et **delete**.