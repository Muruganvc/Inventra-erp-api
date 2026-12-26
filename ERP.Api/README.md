# Inventra ERP API

The API is implemented with ASP.NET Core Minimal APIs returning `IResult`, MediatR CQRS handlers, FluentValidation pipeline validation, EF Core/Npgsql persistence, and claim-based permissions. The Angular project is unchanged.

## Required configuration

Configure these values outside source control before starting the API:

- `ConnectionStrings__PostgreSQLConnection`: PostgreSQL connection string in Npgsql `key=value;...` format. `ConnectionStrings__Default` is also accepted as a compatibility alias.
- `Jwt__SigningKey`: random signing key of at least 32 bytes. Keep it stable and secret; changing it invalidates issued access tokens.
- Optional `Jwt__Issuer` and `Jwt__Audience` (defaults are `Inventra.Api` and `Inventra.Ui`).
- `Cors__AllowedOrigins`: comma-separated Angular origin(s), without path components (for example, `https://your-frontend.example.com`). Required outside Development; local development defaults to localhost:4200.
- Optional `ProductImages__Path` for product image files. The default is `App_Data/product-images` beneath the API content root; use a Render persistent disk and set this to its mount path (for example, `/var/data/product-images`) if uploaded images must survive restarts or redeploys.

## Docker and Render

The repository root contains a multi-stage Dockerfile for the .NET 10 API. Build from the repository root with `docker build -t inventra-erp-api .`; the container listens on `0.0.0.0:10000` and runs as the non-root user provided by the .NET runtime image.

For a Render Web Service, select Docker and deploy from the repository root. Set the connection string, `Jwt__SigningKey` (at least 32 bytes), and `Cors__AllowedOrigins` as Render environment variables. Keep credentials and signing keys out of source control. The Docker image sets `ASPNETCORE_ENVIRONMENT=Production`; Render's `PORT` is not used because the service is explicitly configured for port 10000.

Swagger/OpenAPI and Scalar remain available only in Development, not on the public production service. Apply the PostgreSQL schema and seed scripts before the first login. The Angular production environment currently uses the relative API URL `/api`; if the frontend is hosted on a separate Render service, configure a same-origin `/api` proxy or point its production API URL at this API service. CORS must list the actual frontend origin.

## Project and package versions

- `ERP.Api`: `net10.0`; references `ERP.Application` and `ERP.Infrastructure`; packages `Microsoft.AspNetCore.OpenApi` 10.0.16, `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.0, and `Scalar.AspNetCore` 3.6.0.
- `ERP.Application`: `net10.0`; references `ERP.Domain`; packages FluentValidation.DependencyInjectionExtensions 11.11.0, MediatR 12.4.1, and Microsoft.EntityFrameworkCore 10.0.0; framework reference `Microsoft.AspNetCore.App`.
- `ERP.Infrastructure`: `net10.0`; references `ERP.Application` and `ERP.Domain`; packages Microsoft.EntityFrameworkCore 10.0.0 and Npgsql.EntityFrameworkCore.PostgreSQL 10.0.0.
- `ERP.Domain`: `net10.0`; no package or project references.

Apply the repository's PostgreSQL schema and role/permission seed scripts before the first login. The initial account seed script must be configured for your environment and its credentials changed immediately.

## Implemented route areas

All routes below are under `/api`. Except for health, login, and refresh, requests require a valid bearer access token and the route-specific permission claim.

- `auth`: login, refresh-cookie rotation, logout, current profile, profile update, and password change.
- Master data: categories, subcategories, brands, units, suppliers, customers, tax rates, and products (including image upload/read and barcode lookup).
- Administration: users, roles and permission assignments, permissions, settings, company profile, and selectable lookup lists.
- Inventory: current stock/alerts, movement history, stock adjustments, and location transfers.
- Commerce: sales and purchase invoice create/list/detail, returns, customer payments, and supplier payments. Invoice/stock/payment writes run transactionally.
- Dashboard and reports: the report keys configured by the Angular UI, including sales/purchase, product/category/brand sales, stock, GST, profit/loss, and outstanding balances.

User creation generates a one-time temporary password when one is not provided. It is returned only in the create response; the current UI does not display that response value, so provision credentials through a secure administrative workflow and do not share browser/network logs.
