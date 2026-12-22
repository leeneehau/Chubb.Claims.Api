# Chubb.Claims.Api

## Project
- ASP.NET Core Web API targeting .NET 8 (`net8.0`), with nullable reference types and implicit usings enabled.
- Keep changes scoped to this project unless the task requires updates elsewhere.

## Structure
- `Controllers/`: HTTP endpoints and request handling.
- `Contracts/`: API request and response types.
- `Domain/`: domain entities.
- `Data/`: EF Core `ClaimsDbContext` and seed data.
- `Infrastructure/`: authentication/security and outbox/event-publishing services.
- `Program.cs`: dependency injection, configuration, middleware, and application startup.

## Conventions
- Follow existing C# formatting and naming conventions; keep nullable annotations accurate.
- Keep controllers focused on HTTP concerns and use the existing contracts, domain, data, and infrastructure layers.
- Preserve the configurable SQL Server/SQLite database provider behavior and existing JWT authentication setup.
- When changing persistence, consider both configured database providers and existing seed-data behavior.
- Keep claim event publishing compatible with the configured Kafka and logging implementations and the outbox dispatcher.
- Do not commit secrets or hard-code environment-specific connection strings, JWT secrets, or credentials.

## Validation
- Build from the solution directory with `dotnet build Chubb.Claims.Api/Chubb.Claims.Api.csproj`.
- Run applicable tests when present; this project file does not define a test project.
