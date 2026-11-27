# 04 — Controllers et endpoints


## 1. Qu'est-ce qu'un controller ?

Analogie du cours : les controllers sont les **portes d'une maison**. Pour entrer dans une API, on passe forcément par un controller, plus précisément par un de ses **endpoints**.

Un **endpoint** est une **URL** associée à une action :

```
GET  /api/stock        →  liste de tous les stocks
GET  /api/stock/3      →  le stock n°3
```

---

## 2. Liste vs Détail

Un concept qu'on retrouve partout en développement :

| Type | Exemple (Facebook) | Endpoint |
|---|---|---|
| **Liste** | le fil d'actualité | `GET /api/stock` renvoie **tous** les éléments |
| **Détail** | le profil d'une personne | `GET /api/stock/{id}` renvoie **un seul** élément |

Les deux premiers endpoints du cours sont exactement ça : `GetAll` (liste) et `GetById` (détail).

---

## 3. Un controller par model

On crée un dossier `Controllers/`, puis **un controller par model** : `StockController`, plus tard `CommentController`, etc.

C'est la **séparation des responsabilités** (*separation of concerns*) : chaque controller ne gère qu'une seule ressource.

> **Astuce du cours :** écris d'abord `: ControllerBase` après le nom de la classe, *puis* les attributs `[ApiController]` et `[Route]`. VS Code ajoutera automatiquement le bon `using Microsoft.AspNetCore.Mvc;`.

---

## 4. Le `StockController` commenté

```csharp
using firstapi.Data;
using Microsoft.AspNetCore.Mvc;

namespace firstapi.Controllers
{
    // [Route] définit l'URL de base de toutes les actions de ce controller.
    // Ici, chaque endpoint commencera par /api/stock.
    [Route("api/stock")]

    // [ApiController] active des comportements pratiques pour une API :
    // validation automatique des données reçues, réponse 400 si elles sont invalides,
    // et déduction automatique de la provenance des paramètres (route, body, query...).
    [ApiController]

    // ControllerBase est la classe de base des controllers d'API (sans gestion de vues HTML).
    // C'est elle qui fournit les méthodes Ok(), NotFound(), BadRequest()...
    public class StockController : ControllerBase
    {
        // Le DbContext est notre accès à la base de données.
        // "readonly" empêche de réassigner ce champ ailleurs que dans le constructeur :
        // une fois défini, il ne peut plus être remplacé par erreur.
        private readonly ApplicationDBContext _context;

        // Constructeur (snippet : ctor + Tab).
        // On ne crée jamais le DbContext nous-mêmes avec "new" : ASP.NET le fournit
        // automatiquement grâce à l'injection de dépendances (enregistré dans Program.cs
        // avec AddDbContext). C'est le rôle de "builder.Services".
        public StockController(ApplicationDBContext context)
        {
            _context = context;
        }

        // [HttpGet] sans paramètre : répond à GET /api/stock (endpoint "liste").
        // GET correspond au "Read" du CRUD : on lit des données sans rien modifier.
        [HttpGet]
        public IActionResult GetAll()
        {
            // _context.Stocks représente la table Stocks.
            // Seul, il ne fait AUCUNE requête : c'est une requête "en préparation"
            // (exécution différée / deferred execution).
            // .ToList() déclenche réellement l'exécution : EF Core génère le SQL
            // (SELECT * FROM Stocks), l'envoie à SQL Server et récupère les résultats.
            var stocks = _context.Stocks.ToList();

            // Ok(...) renvoie le code HTTP 200 (succès) avec les données dans le corps
            // de la réponse, automatiquement converties en JSON.
            return Ok(stocks);
        }

        // [HttpGet("{id:int}")] : répond à GET /api/stock/5 (endpoint "détail").
        // {id} est une partie variable de l'URL. ":int" impose que ce soit un entier.
        [HttpGet("{id:int}")]
        // IActionResult = "n'importe quel type de réponse HTTP".
        // Grâce à lui, la même méthode peut renvoyer un 200 (Ok) OU un 404 (NotFound)
        // sans écrire nous-mêmes les codes de statut et les en-têtes.
        //
        // [FromRoute] : la valeur de "id" vient de l'URL.
        // ASP.NET fait du "model binding" : il extrait "5" de l'URL (une chaîne),
        // le convertit en int, et le passe au paramètre.
        public IActionResult GetById([FromRoute] int id)
        {
            // Find() cherche directement par clé primaire (la colonne Id).
            // C'est le choix le plus efficace pour une recherche par Id.
            // Il renvoie null si aucune ligne ne correspond.
            var stock = _context.Stocks.Find(id);

            // Toujours vérifier null quand on cherche UN élément :
            // l'Id demandé peut ne pas exister.
            if (stock == null)
            {
                // NotFound() renvoie le code HTTP 404 (ressource introuvable).
                return NotFound();
            }

            // Stock trouvé : code 200 + le stock en JSON.
            return Ok(stock);
        }
    }
}
```

---

## 5. `IActionResult` et les codes HTTP

`IActionResult` est un **wrapper** : il évite d'écrire à la main le code de statut, les en-têtes et la sérialisation. `ControllerBase` fournit des méthodes prêtes à l'emploi :

| Méthode | Code HTTP | Signification |
|---|---|---|
| `Ok(data)` | **200** | succès, avec les données |
| `NotFound()` | **404** | la ressource n'existe pas |
| `BadRequest()` | **400** | la requête du client est invalide |
| `NoContent()` | **204** | succès, mais rien à renvoyer (souvent après un DELETE) |
| *(exception non gérée)* | **500** | erreur côté serveur (ex. échec de connexion à la base) |

---

## 6. Exécution différée (*deferred execution*)

```csharp
var requete = _context.Stocks;
var resultat = _context.Stocks.ToList();
```

| Ligne | Ce qui se passe |
|---|---|
| `_context.Stocks` | une requête **décrite** mais **pas exécutée** : aucun SQL envoyé |
| `.ToList()` | la requête est **exécutée** : SQL généré, envoyé, résultats chargés en mémoire |

Intérêt : on peut **construire** une requête en plusieurs étapes (`.Where(...)`, `.OrderBy(...)`) et EF Core ne générera qu'**un seul** SQL optimisé au moment du `.ToList()`.

---

## 7. `Find` vs `FirstOrDefault`

| Méthode | Usage |
|---|---|
| `Find(id)` | recherche **par clé primaire uniquement**. Le plus direct pour un Id. |
| `FirstOrDefault(s => s.Symbol == "TSLA")` | recherche selon **n'importe quelle condition** |

Les deux renvoient `null` si rien n'est trouvé.

---

## 8. Enregistrer les controllers dans `Program.cs`

Sans ces deux lignes, le controller existe mais **aucune route n'est enregistrée**, et Swagger affiche *« No operations defined in spec! »* :

```csharp
builder.Services.AddControllers();
```

```csharp
app.MapControllers();
```

`AddControllers()` va avec les services (`builder`). `MapControllers()` va avec le pipeline (`app`), **avant** `app.Run()`.

---

## 9. Tester

1. Ajouter quelques lignes de test dans la table `Stocks`. Ne pas remplir `Id`, qui est généré automatiquement.
2. Relancer `dotnet watch run`.
3. Dans Swagger :
   - `GET /api/stock` : tous les stocks
   - `GET /api/stock/{id}` avec un Id existant : 200 + le stock
   - avec un Id inexistant (ex. `999`) : **404 Not Found**

> **Spécifique à ta version (.NET 10) :**
> - Sans `:int` dans la route, Swagger UI peut refuser d'envoyer l'Id (« Required field is not provided ») à cause du type `integer | string`. `{id:int}` corrige ça.
> - Une erreur **500 « Login failed for user 'sa' »** signifie que la chaîne de connexion (User Secrets) contient un mauvais mot de passe.

---

## Récap

- Controller = porte d'entrée de l'API. Endpoint = URL + verbe HTTP.
- Deux endpoints de base : **liste** (`GetAll`) et **détail** (`GetById`).
- `[Route]` donne l'URL de base, `[ApiController]` les comportements d'API, `ControllerBase` les méthodes `Ok()`, `NotFound()`…
- Le `DbContext` est **injecté** par le constructeur et stocké en `readonly`.
- `IActionResult` permet de renvoyer différents codes HTTP depuis une même méthode.
- `.ToList()` déclenche l'exécution de la requête (exécution différée).
- `Find(id)` cherche par clé primaire. Toujours vérifier `null` et renvoyer `NotFound()`.
- Ne pas oublier `AddControllers()` et `MapControllers()` dans `Program.cs`.
