# Inventra ERP API

The API is implemented with ASP.NET Core Minimal APIs returning `IResult`, MediatR CQRS handlers, FluentValidation pipeline validation, EF Core/Npgsql persistence, and claim-based permissions. The Angular project is unchanged.

## Required configuration

Configure these values outside source control before starting the API:

- `ConnectionStrings__Default`: PostgreSQL connection string.
- `Jwt__SigningKey`: random signing key of at least 32 bytes. Keep it stable and secret; changing it invalidates issued access tokens.
- Optional `Jwt__Issuer` and `Jwt__Audience` (defaults are `Inventra.Api` and `Inventra.Ui`).
- Optional `ProductImages__Path` for product image files. The default is `App_Data/product-images` beneath the API content root; mount persistent storage there in production.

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
