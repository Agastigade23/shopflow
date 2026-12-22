using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Catalog.Api.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var products = endpoints.MapGroup("/products").WithTags("Products");

        products.MapGet(
                "/",
                async Task<Ok<IReadOnlyList<ProductResponse>>>(
                    string? search,
                    string? category,
                    IProductService service,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await service.SearchAsync(search, category, cancellationToken)))
            .AllowAnonymous()
            .WithName("ListProducts")
            .WithSummary("Search or list products")
            .WithDescription("Filters the catalog by product name, description, and category.")
            .Produces<IReadOnlyList<ProductResponse>>();

        products.MapGet(
                "/{productId}",
                async Task<Results<Ok<ProductResponse>, NotFound>>(
                    string productId,
                    IProductService service,
                    CancellationToken cancellationToken) =>
                {
                    var product = await service.GetByIdAsync(productId, cancellationToken);
                    return product is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(product);
                })
            .AllowAnonymous()
            .WithName("GetProduct")
            .WithSummary("Get a product by ID")
            .ProducesProblem(StatusCodes.Status404NotFound);

        products.MapPost(
                "/",
                async Task<Created<ProductResponse>>(
                    CreateProductRequest request,
                    IProductService service,
                    CancellationToken cancellationToken) =>
                {
                    var product = await service.CreateAsync(request, cancellationToken);
                    return TypedResults.Created($"/api/catalog/products/{product.Id}", product);
                })
            .RequireAuthorization()
            .WithName("CreateProduct")
            .WithSummary("Create a product")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        products.MapPut(
                "/{productId}",
                async Task<Results<Ok<ProductResponse>, NotFound>>(
                    string productId,
                    UpdateProductRequest request,
                    IProductService service,
                    CancellationToken cancellationToken) =>
                {
                    var product = await service.UpdateAsync(productId, request, cancellationToken);
                    return product is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(product);
                })
            .RequireAuthorization()
            .WithName("UpdateProduct")
            .WithSummary("Replace a product")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        products.MapDelete(
                "/{productId}",
                async Task<Results<NoContent, NotFound>>(
                    string productId,
                    IProductService service,
                    CancellationToken cancellationToken) =>
                {
                    var deleted = await service.DeleteAsync(productId, cancellationToken);
                    return deleted ? TypedResults.NoContent() : TypedResults.NotFound();
                })
            .RequireAuthorization()
            .WithName("DeleteProduct")
            .WithSummary("Delete a product")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
