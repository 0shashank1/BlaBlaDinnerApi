# BlaBlaDinner API

A .NET 10 Web API built with Clean Architecture / DDD-inspired structure.

## Projects

- `Src/BlaBlaDinner.Api` - ASP.NET Core API (controllers, HTTP mapping, error handling, API composition)
- `Src/BlaBlaDinner.Application` - Use cases (MediatR commands/queries, validation, application ports/interfaces, orchestration)
- `Src/BlaBlaDinner.Domain` - Domain model only (aggregates, entities, value objects, domain events, domain services/policies, domain errors)
- `Src/BlaBlaDinner.Infrastructure` - EF Core persistence, JWT auth, and implementations of application ports/external services
- `Src/BlaBlaDinner.Contracts` - API request/response contracts (DTOs shared at the API boundary)

## Responsibility boundaries

- API, Application, and Contracts own their respective logic: HTTP/presentation concerns in `Api`, use-case orchestration/validation/ports in `Application`, and transport DTOs in `Contracts`.
- Domain contains business rules and model behavior only. It must not contain API, Application, or Infrastructure concerns (no controllers, handlers, DTOs, EF/Core persistence, JWT, or framework-specific code).
- Infrastructure contains technical implementations only (database, auth, external services) and implements Application ports. It must not contain API, Application, or Domain business logic.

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

URL-segment versioning is enabled; current routes are version `1.0`:

- `POST /api/v1/auth/register`
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/refresh` (requires JWT)
- `POST /api/v1/auth/logout` (requires JWT)
- `POST /api/v1/me/roles/host` (requires JWT)
- `GET` / `PUT /api/v1/me/guest-profile` (requires `GUEST` JWT)
- `GET` / `PUT /api/v1/me/host-profile` (requires `HOST` JWT)
- `GET /api/v1/hosts/{hostId}` (public)
- `POST /api/v1/hosts/{hostId}/menus` (requires JWT)

Unversioned routes return `404`; responses include `api-supported-versions: 1.0`.

Full request/response and error documentation: [`Docs/Api/README.md`](Docs/Api/README.md).

## Tests

```bash
dotnet test BlaBlaDinner.slnx
```

Integration tests live in `tests/BlaBlaDinner.Api.IntegrationTests`. They boot the real API
pipeline with `WebApplicationFactory`, deterministic JWT settings, and in-memory persistence
ports, so no running database is required. They cover routing/versioning, authentication, role
policy (including the persisted-role admin re-check), validation, admin moderation flows, guest
and host profile reads/writes, host-role grants, host-owned menu creation/queries, dinner
authoring/publication/completion, and anonymous discovery.

## Notes

- The solution uses MediatR + FluentValidation for application use cases.
- Error responses use ProblemDetails.
