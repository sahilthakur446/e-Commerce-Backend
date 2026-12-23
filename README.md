# e-Commerce Backend API

ASP.NET Core 8.0 Web API for an e-commerce platform backed by SQL Server (EF Core 8), JWT authentication (BCrypt), AutoMapper, Swagger, and Razorpay payments.

## Project Structure

- `e-Commerce.API` — ASP.NET Core Web API host, controllers, middleware, auth helpers, Swagger, and static assets.
- `eCommerce.Data` — EF Core `ApplicationDbContext`, domain entities, DTOs, AutoMapper profile, migrations, repositories, and Razorpay payment service.
- `ClassLibrary1` (`eCommerce.Utilities`) — shared enums, converters, and typed domain exceptions.
- `eCommerce.Tests` — xUnit unit and integration tests.

## Configuration

Secrets are intentionally **not** stored in `appsettings.json`. Provide them via `dotnet user-secrets` (local development) or environment variables:

```bash
cd e-Commerce.API
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=E_Commerce;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Key" "<at-least-32-byte-random-secret>"
dotnet user-secrets set "PaymentSettings:KeyId" "<razorpay-key-id>"
dotnet user-secrets set "PaymentSettings:KeySecret" "<razorpay-key-secret>"
# Optional: seed an initial Admin user on startup
dotnet user-secrets set "SeedAdmin:Email" "admin@example.com"
dotnet user-secrets set "SeedAdmin:Password" "<strong-password>"
```

Equivalent environment variables: `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, `PaymentSettings__KeyId`, `PaymentSettings__KeySecret`, `Cors__AllowedOrigins__0`, `EnableSwagger`, `SeedAdmin__Email`, `SeedAdmin__Password`.

## Database Migrations

```bash
dotnet ef database update --project eCommerce.Data --startup-project e-Commerce.API
```

## Build & Test

```bash
dotnet build e-Commerce.sln
dotnet test e-Commerce.sln
```