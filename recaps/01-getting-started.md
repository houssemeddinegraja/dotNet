# 01 — Créer le projet ASP.NET Core Web API

> Notes de la vidéo 1 de la série *ASP.NET Core Web API .NET 8* (Teddy Smith).
> Les étapes d'installation (VS Code, Visual Studio, SQL Server, SSMS) sont volontairement omises.

---

## 1. Le projet du cours

Le cours construit une **API pour un réseau social boursier** (nom du projet : *FinShark*) :

- stocker des actions (*stocks*)
- commenter une action
- ajouter des actions à un **portfolio** personnel
- système d'utilisateurs avec **connexion** et **sécurité par JWT**

Un front-end React existe, mais il n'est **pas nécessaire** pour la partie API. Il sera connecté plus tard dans la série.

---

## 2. Créer un projet Web API

```bash
dotnet new webapi -o api
cd api
```

| Élément | Rôle |
|---|---|
| `dotnet new webapi` | génère un projet à partir du template *Web API* |
| `-o api` | crée un **dossier** `api` qui contient le projet, au lieu de tout déverser dans le dossier courant |

**Piège fréquent :** les commandes `dotnet` doivent être lancées **dans le dossier qui contient le `.csproj`**. Si le terminal est encore dans le dossier parent, `cd` dans le projet d'abord.

---

## 3. Lancer l'application

```bash
dotnet watch run
```

- Compile puis démarre le serveur web.
- `watch` surveille les fichiers et **recharge l'app à chaque sauvegarde** (*hot reload*).
- Analogie du cours : c'est comme **démarrer le moteur** d'une voiture neuve, pour vérifier que tout fonctionne avant d'aller plus loin.

---

## 4. Swagger

**Swagger** (spécification *OpenAPI*) est un standard pour **décrire et cartographier les endpoints** d'une API.

- Avant, il fallait un logiciel séparé pour tester une API.
- Swagger UI détecte automatiquement les endpoints et fournit une page web pour les **tester directement dans le navigateur**.

> **Différence avec ta version (.NET 10) :** depuis .NET 9, le template n'inclut plus Swagger UI. Le projet génère seulement la description JSON (`/openapi/v1.json`). Pour retrouver la page Swagger :
>
> ```bash
> dotnet add package Swashbuckle.AspNetCore.SwaggerUI
> ```
>
> ```csharp
> if (app.Environment.IsDevelopment())
> {
>     app.MapOpenApi();
>     app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "v1"));
> }
> ```
>
> Puis ouvrir `http://localhost:<port>/swagger`.

---

## 5. `Program.cs` : le point d'entrée

Analogie du cours : c'est **l'arrière de la télé**. On y touche peu, mais c'est là qu'on **branche** les composants et qu'on règle les paramètres importants.

Il se découpe en trois temps :

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();
```

| Partie | Rôle |
|---|---|
| `builder` | configure les **services** et l'**injection de dépendances** (DI). On y ajoute des fonctionnalités à l'app, un peu comme des modules. |
| `app` | configure le **pipeline des requêtes HTTP** : c'est là que se placent les **middlewares** (redirection HTTPS, authentification, etc.). |
| `app.Run()` | **démarre le serveur**. C'est le « Big Bang » de l'application. |

**Nettoyage du template :** le projet généré contient un exemple (`/weatherforecast`) et un `record WeatherForecast`. Ce code est du *boilerplate* et le cours le supprime pour partir d'une base propre.

---

## 6. Fondamentaux d'une API : CRUD et verbes HTTP

Idée clé du cours : un programme ne fait, au fond, que du **CRUD** sur des données. Une API expose ces opérations via les **verbes HTTP** :

| CRUD | Verbe HTTP | Exemple |
|---|---|---|
| **C**reate | `POST` | créer une action |
| **R**ead | `GET` | lister / lire une action |
| **U**pdate | `PUT` (remplacement) / `PATCH` (partiel) | modifier une action |
| **D**elete | `DELETE` | supprimer une action |

À retenir : **POST = créer**, **GET = lire**.

> Dans la vidéo, l'auteur dit « update » pour le verbe de modification. Le vrai verbe HTTP est **`PUT`** (ou `PATCH`) : c'est ce que tu verras dans le code.

---

## 7. Extensions VS Code mentionnées

| Extension | Utilité |
|---|---|
| **C# Dev Kit** | IntelliSense, snippets (`prop`, `ctor`…), Solution Explorer. Installe aussi l'extension C#. |
| **NuGet Gallery** | chercher et installer des packages NuGet depuis VS Code |
| **C# Extensions** (JosKreativ) | clic droit → créer rapidement une classe ou une interface C# |
| **Prettier** | formatage automatique du code |

---

## Récap

- `dotnet new webapi -o api` crée le projet, et il faut se placer dans son dossier avant de lancer quoi que ce soit.
- `dotnet watch run` démarre l'app avec rechargement automatique.
- Swagger sert à visualiser et tester les endpoints (à ajouter manuellement en .NET 10).
- `Program.cs` : `builder` pour les services et la DI, `app` pour le pipeline et les middlewares, `app.Run()` pour démarrer.
- CRUD ↔ `POST` / `GET` / `PUT` / `DELETE`.
