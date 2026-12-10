# Orders API (training lab)

A small .NET 10 Minimal API for **Customers** and **Orders**, backed by an EF Core in-memory database (data resets on every restart; 3 customers and 4 orders are seeded at startup). No authentication.

## Solution layout

| Project | Purpose |
|---|---|
| `src/OrdersApi.Contracts` | Class library with request/response records and the `OrderStatus` enum. Packable as the `OrdersApi.Contracts` NuGet package. |
| `src/OrdersApi` | The Minimal API (endpoints grouped with `MapGroup`, results via `TypedResults`). |
| `tests/OrdersApi.Tests` | xUnit integration tests using `WebApplicationFactory<Program>`; each test gets its own in-memory database. |

## Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/health` | Returns `{ "status": "healthy" }` |
| GET | `/api/customers` | List customers |
| POST | `/api/customers` | Create customer (`name`, `email` required) |
| GET | `/api/customers/{id}` | Get customer |
| PUT | `/api/customers/{id}` | Update customer |
| DELETE | `/api/customers/{id}` | Delete customer (and their orders) |
| GET | `/api/customers/{id}/orders` | List a customer's orders |
| GET | `/api/orders` | List orders |
| POST | `/api/orders` | Create order (400 if customer unknown or `quantity <= 0`) |
| GET | `/api/orders/{id}` | Get order |
| PUT | `/api/orders/{id}` | Update order (including `status`) |
| DELETE | `/api/orders/{id}` | Delete order |
| GET | `/openapi/v1.json` | OpenAPI document |
| GET | `/scalar` | Scalar API reference UI (`/` redirects here) |

Order status is one of `Pending`, `Shipped`, `Delivered`, `Cancelled` (serialized as a string). `Total` is computed as `Quantity * UnitPrice`.

## Run

```powershell
dotnet run --project src/OrdersApi
```

The default URL comes from `launchSettings.json` (`http://localhost:5047`); open `/scalar` to explore. Use `ASPNETCORE_URLS` to change it. Sample requests are in `src/OrdersApi/OrdersApi.http`.

## Test

```powershell
dotnet test
```

## CI/CD: GitHub Packages, Actions and Azure App Service

Workflow file: `.github/workflows/ci-cd.yml`. Infra scripts: `infra/`.

```
Code --> Build/Test --+--> Pack --> GitHub Packages (OrdersApi.Contracts)
 (push)  (build-test) |    (publish-package)
                      +--> Publish --> Deploy --> Azure App Service
                           (build-app)  (deploy)   /health smoke test
```

### Slide topics mapped to this lab

| Slide topic | Where to see it |
|---|---|
| GitHub Packages in DevOps | `publish-package` job pushes a NuGet package to `nuget.pkg.github.com` |
| Connecting a repository to a package | `-p:RepositoryUrl=...` in the pack step; package page shows the repo link |
| Packages for code dependencies | `docs/consume-package.md`, `nuget.config.example` |
| Workflow | `.github/workflows/ci-cd.yml` (name, `on`, `env`) |
| Jobs | `build-test`, `publish-package`, `build-app`, `deploy` and their `needs` |
| Steps / actions | `run:` commands and `uses:` actions (checkout, setup-dotnet, upload-artifact, azure/login, webapps-deploy) |
| Runner | `runs-on: ubuntu-latest` (GitHub-hosted VM) |

### Lab steps

1. **Create a GitHub repo and push.** Create an empty repo (e.g. `dotnet-orders-api`), then `git init`, commit, add the remote and push to `main`. (Do this after steps 2-4 if you want the first run to deploy; otherwise the deploy job will fail until secrets exist.)
2. **Create Azure resources** (needs Azure CLI, `az login`):
   ```powershell
   ./infra/create-azure-resources.ps1 -AppName <globally-unique-name> -GitHubRepo <owner>/<repo>
   ```
3. **Set secrets and variable** in the repo using the values the script prints (it also prints ready-to-run `gh secret set` / `gh variable set` commands): secrets `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`; variable `AZURE_WEBAPP_NAME`.
4. **Create the `production` environment**: repo Settings > Environments > New environment > `production` (optionally add a required reviewer). The Azure federated credential trusts exactly this environment name.
5. **Push to `main`** and open the **Actions** tab; watch the four jobs run.
6. **View the package**: repo home page > **Packages** (right sidebar), or your profile/org > Packages. Version is `1.0.<run number>`.
7. **Verify the repo link**: the package page shows "Repository" pointing to your repo (set by `RepositoryUrl` during pack). If a package is not linked, use Package settings > Connect repository.
8. **Browse the app**: `https://<app>.azurewebsites.net/scalar`.
9. **Consume the package** from another project: see `docs/consume-package.md`.

### Cleanup

```powershell
./infra/delete-azure-resources.ps1          # asks for confirmation; add -Force to skip
```

Also delete the package versions and the repo on GitHub if you no longer need them.
