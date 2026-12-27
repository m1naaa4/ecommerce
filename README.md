<<<<<<< HEAD
# FASHIONSTORE

A responsive fashion storefront and separate administration area built with ASP.NET Core MVC, Razor, EF Core, Identity and SQL Server. The solution targets .NET 10.

## Solution structure

| Location | Responsibility |
| --- | --- |
| `FashionStore.Core/Entities.cs` | Domain entities, Identity user, order and promotion types |
| `FashionStore.Data/ApplicationDbContext.cs` | EF mappings, indexes, precision and relationships |
| `FashionStore.Data/Migrations/` | Initial SQL Server migration and model snapshot |
| `FashionStore.Data/StoreSeed.cs` | Roles, sample inventory, promotions and development accounts |
| `FashionStore.Data/DesignTimeFactory.cs` | EF tooling connection configuration |
| `FashionStore.Business/Pricing.cs` | Pricing strategies and quote calculation |
| `FashionStore.Business/OrderStates.cs` | Order state classes and permitted transitions |
| `FashionStore.Business/CommerceService.cs` | Cart, quotes, transactional checkout, stock and cancellation |
| `FashionStore.Web/Controllers/` | Storefront, catalog, account, bag and orders |
| `FashionStore.Web/Areas/Admin/` | Role-protected administration controllers and views |
| `FashionStore.Web/Views/` | Customer Razor pages, layout and product cards |
| `FashionStore.Web/ViewModels/` | Form validation and page models |
| `FashionStore.Web/wwwroot/` | Responsive CSS, JavaScript and image fallback |
| `tests/` | Business checks and SQL-backed HTTP smoke scripts |
| `tools/MigrationGenerator/` | Optional offline migration scaffolding utility |

Web controllers call Business services for commerce operations. Business services use the Data context and Core entities. Data owns SQL mapping and Identity persistence. Razor renders server-provided models and posts antiforgery-protected forms.

## Run locally

Install Visual Studio 2026 with the ASP.NET and web development workload, the .NET 10 SDK, and SQL Server LocalDB. SQL Server Express or a full SQL Server instance also works.

From the solution directory in PowerShell

```powershell
dotnet restore FashionStore.slnx
dotnet build FashionStore.slnx
dotnet run --project FashionStore.Web --launch-profile http
```

Open [http://localhost:5179](http://localhost:5179). The development launch profile sets the environment to Development. Startup applies migrations and seeds the database. The default connection uses `(localdb)\MSSQLLocalDB` and database `FashionStore`.

To use another SQL Server instance, set the connection string before running

```powershell
$env:ConnectionStrings__Store = 'Server=localhost\SQLEXPRESS;Database=FashionStore;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run --project FashionStore.Web --launch-profile http
```

Use a trusted server certificate and appropriate credentials in production. Store secrets in environment variables or .NET user secrets, never in source control.

## Development accounts

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@fashionstore.test` | `FashionStore!2026` |
| Client | `client@fashionstore.test` | `FashionStore!2026` |

Sign in at `/Account/Login`. Admins can open `/Admin/Store` or use the footer link. The client has a sample shipping address. Demo accounts are created only in Development when database initialization is enabled.

## Migrations

The checked-in migration is applied automatically on development startup. To use the standard EF CLI

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update --project FashionStore.Data --startup-project FashionStore.Web
dotnet ef migrations add YourMigrationName --project FashionStore.Data --startup-project FashionStore.Web
dotnet ef database update --project FashionStore.Data --startup-project FashionStore.Web
```

The design-time factory reads `ConnectionStrings__Store` when set. The optional offline scaffolder uses EF design-time internals and is pinned to the same EF version. Prefer the standard CLI for routine changes. Its usage from the solution directory is `dotnet run --project tools/MigrationGenerator -- MigrationName`.

## Verification

```powershell
dotnet run --project tests/BusinessChecks
```

For HTTP integration checks, start the development server on port 5080 in a separate terminal

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5080'
dotnet run --project FashionStore.Web --no-launch-profile
```

Then run

```powershell
./tests/storefront-check.ps1
./tests/admin-check.ps1
```

Both scripts accept `-BaseUrl`. They create test users, orders and catalog records in the configured development database. The admin script deactivates its test product and category. Run them only against a development database.

## Behavior and design decisions

- Checkout requires an authenticated customer and a saved address. Prices and stock are recalculated on the server. A serializable SQL transaction conditionally deducts stock on successful simulated payment and records stock movements.
- A failed simulation creates a PendingPayment order and retains the bag. A subsequent checkout creates a new order. Pending orders can be cancelled. Cancelling a paid, unshipped order restores stock.
- Automatic percentage and category discounts select the best applicable discount per line. A code applies to the order subtotal once and competes with the automatic discount. Delivery is €5.90 for a nonempty bag.
- Admins can deactivate products and categories, manage variants and stock, upload JPEG, PNG or WebP images up to 5 MB, configure promotions, and advance orders through permitted states.
- Product photography uses remote Unsplash URLs with a local SVG fallback. Internet access is needed for the photos and Bootstrap Icons CDN. See `ASSETS.md` for sources. Replace demo images with appropriately licensed production assets.
- Newsletter subscriptions are stored in SQL Server. Email delivery and real payment processing are intentionally outside this simulation.

## Production initialization

Initialization is disabled by default outside Development. Apply migrations as a deployment step. To seed roles and sample catalog data in a new environment, enable `InitializeDatabase=true` for a controlled initialization run. To provision an administrator on that run, provide `Seed__AdminEmail` and `Seed__AdminPassword` through a secure configuration provider. An existing non-admin email is never elevated automatically. Remove the bootstrap secrets and disable initialization afterward. Use HTTPS, a durable protected upload directory and appropriate database permissions.

## Git and GitHub

The repository includes a `.gitignore` for build outputs, local caches and uploads. To start a local repository if one does not already exist

```powershell
git init
git add .
git commit -m "Build FashionStore MVC application"
```

Create a GitHub repository and add its remote URL when ready. No remote has been configured or pushed.


=======
# ecommerce
>>>>>>> 6931006b36fd650e32f28a2faf41ce7e35a1d796
