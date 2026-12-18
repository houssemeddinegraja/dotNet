# 10 — Repository Pattern & Injection de dépendances (DI)
 
## Le problème de départ
 
Notre `StockController` fait deux métiers à la fois :
 
1. **Gérer le HTTP** : recevoir la requête, renvoyer `Ok()`, `NotFound()`, `CreatedAtAction()`...
2. **Parler à la base de données** : `_context.Stock.ToListAsync()`, `FirstOrDefaultAsync(...)`, `SaveChangesAsync()`...
 
Conséquences :
 
- Les contrôleurs deviennent **trop gros**.
- Le même code de base de données est **copié-collé** dans plusieurs actions (le `FirstOrDefaultAsync` apparaît dans `GetById`, `Update`, `Delete`).
- Si on veut changer la façon d'interroger la base (filtre, tri croissant/décroissant...), on doit modifier **chaque action une par une**.
 
La règle : un contrôleur est fait pour **contrôler les URLs et les réponses HTTP**, pas pour construire des requêtes.
 
## La solution en une phrase
 
> On **sort le code de base de données du contrôleur**, on le met dans une classe dédiée (le **repository**), et on laisse ASP.NET **nous la fournir automatiquement** (l'**injection de dépendances**).
 
Quatre mots à bien distinguer : **abstraction**, **interface**, **repository**, **injection de dépendances**.
 
## 1. L'abstraction
 
Abstraire, c'est **cacher les détails derrière un nom**.
 
Dans la vidéo, l'exemple d'introduction : on remplace plusieurs `FirstOrDefault(...)` éparpillés par un seul appel `FindStock(...)`.
 
```csharp
// Avant : le détail est répété partout
var stock = await _context.Stock.FirstOrDefaultAsync(s => s.Id == id);
 
// Après : un nom, le détail est caché ailleurs
var stock = await _stockRepo.GetByIdAsync(id);
```
 
Le contrôleur dit **QUOI** (« donne-moi le stock n° 5 »), pas **COMMENT** (« avec EF, avec ce filtre, ce tri... »). Si demain on veut changer le comment (ajouter un `AsNoTracking`, un tri), on modifie **un seul endroit** et toutes les actions en profitent.
 
> Dans cette vidéo, seul `GetAll` est migré. `FindStock` est juste l'illustration de l'idée. Le reste suit dans les vidéos suivantes.
 
## 2. L'interface : un contrat
 
Une interface est une **liste de méthodes promises, sans aucun code** à l'intérieur : seulement les signatures.
 
```csharp
public interface IStockRepository
{
    Task<List<Stock>> GetAllAsync();
}
```
 
Elle dit : « toute classe qui prétend être un `IStockRepository` **doit** savoir faire `GetAllAsync()` ». Elle ne dit pas **comment**.
 
**Précision sur « les interfaces n'existent pas vraiment »** (phrase confuse de la vidéo) : une interface ne contient aucun code et ne peut pas être instanciée seule. À l'exécution, il y a toujours une **vraie classe** derrière (`StockRepository`). L'interface sert uniquement de **point de contact** entre le contrôleur et cette classe.
 
### Pourquoi s'embêter avec une interface ?
 
Le contrôleur est écrit contre le contrat `IStockRepository`, pas contre la classe `StockRepository`. Il ne sait donc pas quelle implémentation est derrière. On peut alors :
 
- changer l'implémentation (autre base de données, cache...) **sans toucher au contrôleur** ;
- brancher une **fausse implémentation** dans les tests unitaires, sans vraie base.
 
C'est ce que veut dire **« coder contre une interface »** (*code to an interface*) : le code utilisateur dépend du contrat, pas de la classe concrète. Le présentateur le résume par « coder contre une abstraction ».
 
Convention : le nom d'une interface commence par un **`I`** (`IStockRepository`).
 
## 3. Le repository : l'implémentation
 
Le repository est la classe qui **respecte le contrat** et contient le vrai code de base de données.
 
```csharp
public class StockRepository : IStockRepository
{
    private readonly ApplicationDBContext _context;
 
    public StockRepository(ApplicationDBContext context)
    {
        _context = context;
    }
 
    public async Task<List<Stock>> GetAllAsync()
    {
        return await _context.Stock.ToListAsync();
    }
}
```
 
Astuce VS Code : après avoir écrit `: IStockRepository`, `Ctrl + .` → *Implement interface* génère automatiquement les méthodes du contrat.
 
Il faut `using Microsoft.EntityFrameworkCore;` pour `ToListAsync`.
 
## 4. L'injection de dépendances (DI)
 
C'est la partie la plus floue de la vidéo. L'idée tient en une question : **qui crée le `StockRepository` ?**
 
### Sans DI
 
Le contrôleur le crée lui-même :
 
```csharp
var repo = new StockRepository(new ApplicationDBContext(...));
```
 
Problèmes : le contrôleur doit savoir **comment construire** le repository, il dépend de la **classe concrète**, et on ne peut plus la remplacer facilement.
 
### Avec DI
 
Le contrôleur **déclare simplement ce dont il a besoin** dans son constructeur, et **ASP.NET le lui fournit**.
 
```csharp
public StockController(ApplicationDBContext context, IStockRepository stockRepo)
{
    _context = context;
    _stockRepo = stockRepo;
}
```
 
Lecture : « pour fonctionner, je veux un `IStockRepository`. Débrouille-toi pour m'en donner un. »
 
C'est ce que la vidéo appelle *préchauffer le four* : avant que la méthode de l'action s'exécute, les objets nécessaires sont **déjà construits et prêts** parce qu'ASP.NET les a préparés et passés au constructeur.
 
> Tu faisais déjà de la DI sans le savoir : l'`ApplicationDBContext` arrivait dans le constructeur du contrôleur de la même façon.
 
### Qui sait quoi fournir ? Le conteneur de services
 
ASP.NET possède un **conteneur de services** (un registre). Mais il ne devine pas que `IStockRepository` correspond à `StockRepository`. Il faut le lui dire dans `Program.cs` :
 
```csharp
builder.Services.AddScoped<IStockRepository, StockRepository>();
```
 
Lecture : « quand quelqu'un demande un `IStockRepository`, donne-lui un `StockRepository`. »
 
Cette ligne se place **avant** `var app = builder.Build();`, car après le `Build()` on ne peut plus ajouter de services.
 
### Que veut dire `Scoped` ?
 
C'est la **durée de vie** de l'objet :
 
| Durée de vie | Une nouvelle instance... |
|---|---|
| `AddScoped` | **par requête HTTP** (le choix normal pour un repository) |
| `AddTransient` | à chaque fois qu'on la demande |
| `AddSingleton` | une seule fois pour toute la vie de l'application |
 
`Scoped` convient parce que le `DbContext` est lui aussi `Scoped` : le repository et le contexte vivent le temps d'une requête.
 
### La chaîne de dépendances
 
Le conteneur construit tout seul toute la chaîne, de la fin vers le début :
 
```
Requête GET /api/stock
   │
   ▼
StockController            ← demande un IStockRepository
   │
   ▼
StockRepository            ← demande un ApplicationDBContext
   │
   ▼
ApplicationDBContext       ← déjà enregistré par AddDbContext
   │
   ▼
Base de données SQL Server
```
 
On ne fait **aucun `new`** nous-mêmes.
 
## Étapes dans le projet
 
**1. Créer le dossier `Interfaces`** et l'interface :
 
```csharp
public interface IStockRepository
{
    Task<List<Stock>> GetAllAsync();
}
```
 
**2. Créer le dossier `Repository`** et la classe `StockRepository` (code ci-dessus), qui implémente l'interface et reçoit le `DbContext` par son constructeur.
 
**3. Modifier le contrôleur** : ajouter le repository dans le constructeur et l'utiliser dans `GetAll`.
 
```csharp
private readonly ApplicationDBContext _context;
private readonly IStockRepository _stockRepo;
 
public StockController(ApplicationDBContext context, IStockRepository stockRepo)
{
    _context = context;
    _stockRepo = stockRepo;
}
 
[HttpGet]
public async Task<IActionResult> GetAll()
{
    var stocks = await _stockRepo.GetAllAsync();
    var stockDto = stocks.Select(s => s.ToStockDto());
    return Ok(stockDto);
}
```
 
On **garde `_context` pour l'instant** : les autres actions (`GetById`, `Create`, `Update`, `Delete`) l'utilisent encore. Il disparaîtra du contrôleur quand elles seront migrées.
 
**4. Enregistrer le service** dans `Program.cs` (ligne `AddScoped` ci-dessus).
 
**5. Redémarrer l'application**, puis tester `GET /api/stock` dans Swagger : le résultat est identique, seule l'organisation du code a changé.
 
## Erreur fréquente
 
```
Unable to resolve service for type '...IStockRepository' while attempting to activate '...StockController'
```
 
Cause : **oubli de la ligne `AddScoped`** dans `Program.cs`. Le contrôleur demande un `IStockRepository` et le conteneur ne sait pas quoi fournir.