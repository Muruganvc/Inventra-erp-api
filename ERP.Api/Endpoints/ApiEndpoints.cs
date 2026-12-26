using ERP.Application.Abstractions.Persistence;
using ERP.Application.Features.Records;
using ERP.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Endpoints;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapInventraApi(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api");
        api.RequireAuthorization();
        api.MapGet("/health", () => Results.Ok(new { status = "ok", service = "Inventra ERP API" }))
            .WithName("HealthCheck").AllowAnonymous();
        api.MapAuthenticationEndpoints();

        api.MapRecordResource<Category>("/categories", "categories");
        api.MapRecordResource<Subcategory>("/subcategories", "subcategories");
        api.MapRecordResource<Brand>("/brands", "brands");
        api.MapRecordResource<ERP.Domain.Entities.Unit>("/units", "units");
        api.MapRecordResource<Supplier>("/suppliers", "suppliers");
        api.MapRecordResource<Customer>("/customers", "customers");
        api.MapRecordResource<TaxRate>("/tax-rates", "tax");
        api.MapRecordResource<Product>("/products", "products");
        api.MapGet("/products/{id:long}/image", GetProductImage)
            .RequireAuthorization("permission:products.read");
        api.MapRecordResource<StockLocation>("/stock-locations", "inventory");

        api.MapRecordResource<AppUser>("/administration/users", "users");
        api.MapRecordResource<Role>("/administration/roles", "roles")
            .RequireAuthorization(policy => policy.RequireRole("Super Admin"));
        api.MapRecordResource<Permission>("/administration/permissions", "permissions")
            .RequireAuthorization(policy => policy.RequireRole("Super Admin"));
        api.MapRecordResource<AppSetting>("/administration/settings", "settings");

        api.MapGet("/company-profile", GetCompanyProfile).WithName("GetCompanyProfile").RequireAuthorization("permission:settings.read");
        api.MapPut("/company-profile", UpdateCompanyProfile).WithName("UpdateCompanyProfile").RequireAuthorization("permission:settings.update");
        api.MapInventoryEndpoints();
        api.MapCommerceEndpoints();
        api.MapReportingEndpoints();
        api.MapLookupEndpoints();
        api.MapAuditLogEndpoints();
        return endpoints;
    }

    private static async Task<IResult> GetCompanyProfile(IUnitOfWork unitOfWork, ISender sender, CancellationToken cancellationToken)
    {
        var profile = (await unitOfWork.Repository<CompanyProfile>().ListAsync(cancellationToken: cancellationToken))
            .FirstOrDefault(item => item.IsSingleton);
        if (profile is null)
            return Results.NotFound();

        var record = await sender.Send(new GetRecordQuery<CompanyProfile>(profile.Id), cancellationToken);
        return record is null ? Results.NotFound() : Results.Ok(record);
    }

    private static async Task<IResult> UpdateCompanyProfile(
        System.Text.Json.JsonElement body,
        IUnitOfWork unitOfWork,
        ISender sender,
        CancellationToken cancellationToken)
    {
        try
        {
            var profile = (await unitOfWork.Repository<CompanyProfile>().ListAsync(cancellationToken: cancellationToken))
                .FirstOrDefault(item => item.IsSingleton);
            var result = await sender.Send(new SaveRecordCommand<CompanyProfile>(profile?.Id, body), cancellationToken);
            return result is null ? Results.Problem("The company profile could not be saved.") : Results.Ok(result);
        }
        catch (FluentValidation.ValidationException exception)
        {
            var errors = exception.Errors
                .GroupBy(error => string.IsNullOrWhiteSpace(error.PropertyName) ? "request" : error.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray());
            return Results.ValidationProblem(errors);
        }
    }

    private static async Task<IResult> GetProductImage(
        long id,
        IUnitOfWork unitOfWork,
        IProductImageStorage storage,
        CancellationToken cancellationToken)
    {
        var image = await unitOfWork.Repository<ProductImage>().Query()
            .FirstOrDefaultAsync(item => item.ProductId == id && item.IsPrimary, cancellationToken);
        if (image is null)
            return Results.NotFound();
        var content = await storage.OpenReadAsync(image.StorageKey, cancellationToken);
        return content is null ? Results.NotFound() : Results.File(content, image.ContentType);
    }
}
