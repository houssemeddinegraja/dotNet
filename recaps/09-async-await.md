# 09 — Async / Await

## Pourquoi l'asynchrone ?

Les **appels à la base de données** et les **appels réseau** sont lents par nature : le code doit sortir de son propre processus pour aller chercher quelque chose dans un système extérieur (une base, un serveur à des milliers de kilomètres). Aucun matériel ni astuce de performance ne supprime cette attente.

- **Code synchrone** : le thread attend que l'opération se termine, sans rien faire d'autre.
- **Code asynchrone** : pendant l'attente, le thread est **libéré** et peut traiter d'autres requêtes. Le serveur gère donc beaucoup plus de requêtes en même temps. C'est l'une des raisons pour lesquelles les serveurs modernes sont rapides.

Le concept d'`async/await` a été popularisé par C#, puis repris par la plupart des autres langages.

> Précision : `await` ne rend pas une fonction plus rapide. Il évite de **bloquer un thread** pendant l'attente, ce qui augmente le nombre de requêtes servies en parallèle.

## Les trois ingrédients

Pour rendre une méthode asynchrone, on change trois choses :

| Élément | Rôle |
|---|---|
| `async` | Mot-clé sur la méthode. Il indique au développeur (et au compilateur) qu'elle contient des `await`. Seul, il ne fait rien. |
| `Task<T>` | **Type de retour** : un conteneur qui représente un résultat « à venir ». La méthode peut rendre la main avant que la valeur soit prête. |
| `await` | Attend la fin de l'opération **sans bloquer le thread**, puis reprend l'exécution avec le résultat. |

Exemple de signature :

```csharp
public async Task<IActionResult> GetAll()
```

`IActionResult` devient `Task<IActionResult>`.

### Points importants

- Seul le code placé **derrière un `await`** est asynchrone. Le reste de la méthode s'exécute normalement.
- On met `await` uniquement sur ce qui **sort du programme** (base de données, réseau), pas sur du code purement en mémoire.
- Quand un `await` est atteint, le thread est libéré. À la fin de l'opération, l'exécution **reprend là où elle s'était arrêtée** (le compilateur transforme la méthode en machine à états).
- Un code asynchrone est plus difficile à déboguer, d'où l'intérêt de voir `async` et `await` pour le repérer.

## Convertir le contrôleur

Entity Framework fournit déjà une version asynchrone de ses méthodes (suffixe `Async`), à utiliser avec `using Microsoft.EntityFrameworkCore;`.

| Synchrone | Asynchrone |
|---|---|
| `ToList()` | `await ToListAsync()` |
| `Find(id)` | `await FindAsync(id)` |
| `FirstOrDefault(...)` | `await FirstOrDefaultAsync(...)` |
| `SaveChanges()` | `await SaveChangesAsync()` |
| `Add(x)` | `await AddAsync(x)` |
| `Remove(x)` | `Remove(x)` (pas de version async) |

### GetAll

Le `Select` ne va pas à la base : on sépare donc la requête (asynchrone) du mapping (en mémoire).

```csharp
[HttpGet]
public async Task<IActionResult> GetAll()
{
    var stocks = await _context.Stock.ToListAsync();
    var stockDto = stocks.Select(s => s.ToStockDto());
    return Ok(stockDto);
}
```

Avant, `.ToList()` et `.Select(...)` étaient enchaînés dans la même ligne. Ici on attend d'abord que la liste soit revenue, puis on la transforme.

### GetById

```csharp
[HttpGet("{id:int}")]
public async Task<IActionResult> GetById([FromRoute] int id)
{
    var stock = await _context.Stock.FindAsync(id);
    if (stock == null) return NotFound();
    return Ok(stock.ToStockDto());
}
```

### Create

```csharp
[HttpPost]
public async Task<IActionResult> Create([FromBody] CreateStockRequestDto stockDto)
{
    var stockModel = stockDto.ToStockFromCreateDto();
    await _context.Stock.AddAsync(stockModel);
    await _context.SaveChangesAsync();
    return CreatedAtAction(nameof(GetById), new { id = stockModel.Id }, stockModel.ToStockDto());
}
```

### Update

```csharp
var stockModel = await _context.Stock.FirstOrDefaultAsync(s => s.Id == id);
// ... modification des propriétés ...
await _context.SaveChangesAsync();
```

### Delete

```csharp
var stockModel = await _context.Stock.FirstOrDefaultAsync(s => s.Id == id);
if (stockModel == null) return NotFound();

_context.Stock.Remove(stockModel);
await _context.SaveChangesAsync();
return NoContent();
```

**Pas de `await` sur `Remove`.** Le présentateur ne savait pas pourquoi. La raison : `Remove` ne parle pas à la base de données. Il se contente de **marquer l'entité comme supprimée** dans le suivi de changements d'EF, en mémoire. C'est `SaveChangesAsync()` qui envoie réellement le `DELETE`. Même logique pour `Add` : il existe `AddAsync`, mais `Add` synchrone suffit presque toujours, car il ne fait aussi que marquer l'objet comme « à insérer ».

## Tester

Tout fonctionne comme avant, avec les mêmes résultats : `GET`, `POST`, `GET by id`, `PUT` (ex. changer le `purchase`), puis `DELETE` qui renvoie **204 No Content**. La différence est invisible pour le client, elle se joue dans la capacité du serveur à gérer plusieurs requêtes en même temps.

## À retenir

- Les appels base de données et réseau sont lents : on utilise `async/await` pour **ne pas bloquer le thread** pendant l'attente.
- `async` (marqueur) + `Task<T>` (type de retour) + `await` (attente non bloquante).
- Seul ce qui est derrière un `await` est asynchrone.
- Chaque méthode EF qui touche la base a sa version `...Async` : `ToListAsync`, `FindAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`.
- `Remove` (et `Add`) n'ont pas besoin d'`await` : ils ne modifient que le suivi en mémoire.