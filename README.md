# dotNet

A personal learning repository documenting my journey with C#, .NET, and ASP.NET Core, containing hands-on API projects, database setups, and study notes.

## Repository Structure

```text
dotNet/
├── firstapi/       # ASP.NET Core Web API (FinShark) with EF Core & SQL Server
├── recaps/         # Study summaries, notes, and key takeaways
└── .gitignore      # Excludes build outputs (bin/, obj/), secrets, and SQL dumps
```

## Projects

### `firstapi`

An ASP.NET Core Web API built with .NET 10 and Entity Framework Core, backed by SQL Server (`finshark` database).

- **Models:** `Stock`, `Comment`
- **Data Access:** `ApplicationDBContext` with an initial EF Core migration (`init`)
- **API Tooling:** Built-in OpenAPI support and `.http` request testing

### `recaps`

Written notes and concept recaps covering .NET architecture, Entity Framework Core workflows, and backend development fundamentals.

## Getting Started (`firstapi`)

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (local instance or Docker container)
- EF Core CLI tools: `dotnet tool install --global dotnet-ef`

### Setup & Run

1. Clone the repository and navigate to the API project:

   ```bash
   git clone https://github.com/houssemeddinegraja/dotNet.git
   cd dotNet/firstapi
   ```

2. Configure your database connection string with User Secrets.

   `appsettings.json` uses a `CHANGE_ME` placeholder so credentials are never committed. Store your local connection string with .NET User Secrets:

   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=finshark;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True;"
   ```

3. Apply database migrations:

   ```bash
   dotnet ef database update
   ```

4. Start the application:

   ```bash
   dotnet run
   ```
