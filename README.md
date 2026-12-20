# Bison

A web app for logging wildlife/nature observations. Users post observations tagged with a taxon (species), comment on each other's observations, and propose alternative species identifications.

BDSA 2026, Group 18.

Built with ASP.NET Core 8 Razor Pages, Entity Framework Core (SQLite) and ASP.NET Core Identity. Deployed to Azure App Service (`bdsagroup18bison`).

## Layout

The code follows an onion architecture. Each layer is its own project, and project references only point inward:

```text
Bison.Razor  ──►  Bison.Service  ──►  Bison.Domain
     │                                     ▲
     └──────►  Bison.Repository  ──────────┘
```

| Layer | Project | Purpose |
| --- | --- | --- |
| Domain | `src/Bison.Domain` | Entities, repository interfaces, domain logic. No dependencies on other layers |
| Repository | `src/Bison.Repository` | EF Core data access: implements the Domain repository interfaces |
| Service | `src/Bison.Service` | Application logic: maps entities to view models for the pages. Depends on the Domain interfaces only |
| UI | `src/Bison.Razor` | Razor Pages web app and composition root (wires implementations to interfaces in `Program.cs`) |

| Path | Purpose |
| --- | --- |
| `Bison.slnx` | Solution containing all projects |
| `src/Bison.Domain/DBObjects/` | Entities: `User`, `Post` (base), `Observation`, `Comment`, `Proposal`, `Taxon`, `Follow`, `ObservationLike` |
| `src/Bison.Domain/IPostRepository.cs`, `IUserRepository.cs` | Repository interfaces |
| `src/Bison.Domain/ObservationFilter.cs` | Taxon filtering, backed by the Dafny-generated code |
| `src/Bison.Domain/Constants.cs` | Shared constants (deleted-user id, max image size) |
| `src/Bison.Repository/BisonDbContext.cs` | EF Core context (`IdentityDbContext<User>`) and table/column mappings |
| `src/Bison.Repository/PostRepository.cs`, `UserRepository.cs` | Repository implementations |
| `src/Bison.Repository/DbInitializer.cs` | Seed data (users, taxa, observations, comments, proposals) |
| `src/Bison.Repository/Migrations/` | EF Core migrations |
| `src/Bison.Service/BisonService.cs` | `ObservationService` and its view models |
| `src/Bison.Service/UserService.cs` | `UserService`: profiles and follows |
| `src/Bison.Service/ImageSniffer.cs` | Detects uploaded image type from magic bytes |
| `src/Bison.Razor/Program.cs` | Startup: DI, database setup/seeding, Identity, middleware |
| `src/Bison.Razor/Pages/` | Razor pages and shared layout/nav (`Shared/_Layout`, `Shared/_LoginPartial`) |
| `src/Bison.Razor/ViewModels/` | Form input models (`CommentInput`, `ObservationInput`) |
| `src/Bison.Razor/Areas/Identity/Pages/Account/` | Custom `Login` and `Register` pages (other Identity pages come from the default Identity UI) |
| `dafny/` | Formally verified observation-by-taxon filter (`.dfy`) and its translated C# |
| `data/taxon.csv` | Taxon source data |
| `src/Database/` | Legacy SQL schema/dumps and `initDB.sh` |
| `tests/API.Tests` | Integration tests using `WebApplicationFactory` against a temp DB, migrated and seeded by `DbInitializer` |
| `tests/ObservationFilter.Tests` | Unit tests for the taxon filter |
| `tests/Repository.Tests` | Tests for the repositories and `ObservationService` |
| `tests/Bison.Playwright.Tests` | Playwright browser tests: `EndToEnd/` and `UI/`, server started by `BisonServerFixture` |

### Data model

`Post` is the base type (author, text, publish date) mapped with table-per-type, so `Observation`, `Comment` and `Proposal` each get their own table:

- **Observation**: a post about a sighting of a `Taxon`
- **Comment**: a post on an `Observation`
- **Proposal**: suggests a different `Taxon` for an `Observation`
- **Taxon**: a hierarchical species tree (`ParentTaxon` / `ChildTaxons`)
- **User**: extends `IdentityUser` with a required display `Name`

## Pages

| Route | Page |
| --- | --- |
| `/obs` | Public timeline of all observations |
| `/obs/{author}` | One user's observations |
| `/ob/{id}` | A single observation with its comments and proposals |
| `/Identity/Account/Register` | Create an account (username, email, password) |
| `/Identity/Account/Login` | Log in with email and password |

## Requirements

- .NET 8 SDK (building `Bison.slnx` directly needs SDK 9.0.200 or newer; the per-project commands work with 8)
- To rebuild the Dafny filter: `dotnet tool restore` and `z3` installed

## Build and run

```bash
./Build.sh          # builds Debug and Release
./Build.sh -r       # Release only
./Build.sh -d       # Debug only
./Build.sh -f FLAG  # build with a preprocessor feature flag

./Run.sh            # runs the Release build
```

Or during development:

```bash
dotnet run --project src/Bison.Razor
```

The `http` launch profile serves on `http://localhost:5273`; the `https` profile adds `https://localhost:7102`.

### Database

- If `BISONDBPATH` is set, the database is `src/Database/<BISONDBPATH>`; otherwise it's `bison.db` in the system temp directory.
- On startup, migrations are applied and seed data is inserted.
- **In the `Development` environment the database is deleted and recreated on every run.**
- In the `Testing` environment (used by the API tests) startup migration and seeding are skipped.

## Tests

```bash
dotnet test Bison.slnx                 # all tests
dotnet test tests/API.Tests/
dotnet test tests/ObservationFilter.Tests/
dotnet test tests/Repository.Tests/
dotnet test tests/Bison.Playwright.Tests/
```

### Playwright tests (E2E and UI)

`BisonServerFixture` starts `Bison.Razor` with `dotnet run` on `http://localhost:5299` (Development environment, database `src/Database/e2e-test.db`, recreated and seeded on every run) and kills it when the tests finish. Every test class that uses it needs `[Collection("BisonServer")]`. The seeded users have no passwords, so tests register their own users with unique usernames and emails.

One-time setup: build the project, then install the browser (from the repo root):

```bash
dotnet build tests/Bison.Playwright.Tests
pwsh tests/Bison.Playwright.Tests/bin/Debug/net8.0/playwright.ps1 install chromium
```

Without PowerShell 7 (`pwsh`), use Windows PowerShell: `powershell -ExecutionPolicy Bypass -File tests\Bison.Playwright.Tests\bin\Debug\net8.0\playwright.ps1 install chromium`.

Running the tests (options for `dotnet test` go before `--`, Playwright options go after it):

```bash
# Headless (default, as in CI)
dotnet test tests/Bison.Playwright.Tests/

# With a visible browser, pausing 500 ms after each action
dotnet test tests/Bison.Playwright.Tests/ -- Playwright.LaunchOptions.Headless=false Playwright.LaunchOptions.SlowMo=500

# Only some tests: ~ means "contains", = means exact match
dotnet test tests/Bison.Playwright.Tests/ --filter "FullyQualifiedName~AccountTests"
dotnet test tests/Bison.Playwright.Tests/ --filter "FullyQualifiedName~EndToEnd"

# Step through a test in the Playwright Inspector (turns off timeouts)
dotnet test tests/Bison.Playwright.Tests/ --filter "FullyQualifiedName~SigningUpAndInFlow" -e PWDEBUG=1
```

To stop at one specific line, add `await Page.PauseAsync();` there and run with a visible browser. Remove it before committing, or the test hangs in CI.

To record a test by clicking through the app (with the app running, e.g. `dotnet run --project src/Bison.Razor`):

```bash
pwsh tests/Bison.Playwright.Tests/bin/Debug/net8.0/playwright.ps1 codegen http://localhost:5273
```

### Dafny filter

The filter in `dafny/ObservationTaxonFilter.dfy` is verified and translated to C#, which is compiled into `Bison.Domain`:

```bash
cd dafny
dotnet tool run dafny -- verify ObservationTaxonFilter.dfy --allow-warnings --solver-path /usr/bin/z3
dotnet tool run dafny -- translate cs ObservationTaxonFilter.dfy --allow-warnings --include-runtime --solver-path /usr/bin/z3
```

## Formatting

Code is formatted with CSharpier, and PRs are checked in CI:

```bash
dotnet tool restore
dotnet csharpier format .
dotnet csharpier check .
```

## CI/CD

| Workflow | Trigger | What it does |
| --- | --- | --- |
| `build_and_test.yml` | push/PR to `main` | Verifies Dafny, builds, runs tests, publishes self-contained builds for Windows/Linux/macOS (x64 + arm64) |
| `validate_formatting.yml` | PR to `main` | `csharpier check` |
| `main_bdsagroup18bison.yml` | push to `main` | Builds and deploys to Azure App Service |
