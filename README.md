# BlaBlaDinner API

A .NET 10 Web API built with Clean Architecture / DDD-inspired structure.

## Projects

- `Src/BlaBlaDinner.Api` - ASP.NET Core API (controllers, HTTP mapping, error handling)
- `Src/BlaBlaDinner.Application` - Use cases (MediatR commands/queries, validation, interfaces)
- `Src/BlaBlaDinner.Domain` - Domain model (aggregates, entities, value objects, domain errors)
- `Src/BlaBlaDinner.Infrastructure` - EF Core persistence, JWT auth, external service implementations
- `Src/BlaBlaDinner.Contracts` - API request/response contracts

## Prerequisites

- .NET SDK 10.0+
- PostgreSQL

## Configuration

Set local configuration via user-secrets or environment variables (do not commit secrets):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=blabladinner;Username=postgres;Password=postgres" --project Src/BlaBlaDinner.Api
dotnet user-secrets set "JwtSettings:Secret" "YOUR_DEV_SECRET_AT_LEAST_32_CHARS" --project Src/BlaBlaDinner.Api
dotnet user-secrets set "JwtSettings:Issuer" "BlaBlaDinner" --project Src/BlaBlaDinner.Api
dotnet user-secrets set "JwtSettings:Audience" "BlaBlaDinner" --project Src/BlaBlaDinner.Api
dotnet user-secrets set "JwtSettings:ExpiryMinutes" "60" --project Src/BlaBlaDinner.Api
```

## Run

```bash
dotnet restore
dotnet build BlaBlaDinner.slnx
dotnet run --project Src/BlaBlaDinner.Api
```

## Migrations

```bash
./run-migrations.sh
# or
dotnet ef database update --project Src/BlaBlaDinner.Infrastructure --startup-project Src/BlaBlaDinner.Api
```

## API Endpoints

- `POST /auth/register`
- `POST /auth/login`
- `POST /hosts/{hostId}/menus` (requires JWT)

## Notes

- The solution uses MediatR + FluentValidation for application use cases.
- Error responses use ProblemDetails.
