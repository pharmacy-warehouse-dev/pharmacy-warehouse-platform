# Pharmacy & Warehouse Platform

The backend of the platform that connects pharmacies with warehouses: ordering, distribution and reporting in one place. This repository holds the platform API that the patient app, the pharmacy app, the warehouse portal and the admin dashboard talk to.

## What the platform covers

- **Patient app**: patients search for medicines and place orders, by choosing items or by photographing a prescription.
- **Pharmacy app**: pharmacies browse products and place orders. Two permission levels, manager and branch, and a pharmacy can have more than one branch, so data is scoped per branch.
- **Warehouse portal**: warehouse teams manage stock and fulfil orders.
- **Admin dashboard**: account approval, products and reports.

Cash and credit (آجل) offers, returns and disputes, ratings, and warehouse commission are part of the platform's scope.

## Repository layout

| Path | What it is |
| --- | --- |
| `pharmacy-warehouse-platform.sln` | Solution file |
| `pharmacy-warehouse-platform/` | ASP.NET Core Web API project (`net8.0`) — the platform API |
| `pharmacy-warehouse-platform/Controllers/` | API controllers |
| `pharmacy-warehouse-platform/Program.cs` | App startup: controllers, Swagger, HTTPS redirection |
| `pharmacy-warehouse-platform/appsettings.json` | Configuration |
| `pharmacy-warehouse-platform/pharmacy-warehouse-platform.http` | Sample requests for local testing |

## Tech stack

- C# / .NET 8
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Swagger (Swashbuckle) for the API docs

## Requirements

- .NET 8 SDK
- PostgreSQL for the platform database

## Build and run

```
dotnet restore
dotnet build pharmacy-warehouse-platform.sln
dotnet run --project pharmacy-warehouse-platform
```

The API listens on the address in `Properties/launchSettings.json` (`http://localhost:5068`). Swagger UI is at `/swagger` in Development.

## Seed data

On startup, the API creates any missing Identity roles from `AdminRole` and `MemberRole`, plus the `Patient` role. In Development, it also creates five approved, active demo pharmacies when `SeedData:PharmacyPassword` is configured. All five accounts use that password:

- `pharma1@example.com`
- `pharma2@example.com`
- `pharma3@example.com`
- `pharma4@example.com`
- `pharma5@example.com`

Set a development-only password in PowerShell before running the API:

```powershell
$env:SeedData__PharmacyPassword = "your-development-password"
dotnet run --project pharmacy-warehouse-platform
```

The seeded pharmacies use sample contact details and license URLs. If no active approved admin exists, the seeder creates a passwordless support-admin account to record their approval.

## Current state

The repo currently holds the starter Web API template: one project, with the template's `WeatherForecastController` and `WeatherForecast` and its sample endpoint. The domain model, the EF Core and PostgreSQL setup, the endpoints and the DTOs come next; those are tracked in the team's Notion tasks.

## Related repositories

- Warehouse sync agent: https://github.com/pharmacy-warehouse-dev/pharmacy-warehouse-agent

## Working on this repo

- Create a branch for each task, open a pull request, and keep `main` buildable.
- Requirements, the task list and meeting notes are in the team's Notion workspace. Ask Mina for access.
- Design decisions are recorded there too: the Data Model & API page and the Decisions & Meetings page.
