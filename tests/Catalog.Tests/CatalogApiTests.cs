using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Catalog.Application.Contracts;

namespace Catalog.Tests;

[CollectionDefinition("Catalog API")]
public sealed class CatalogApiCollection : ICollectionFixture<CatalogApiFixture>
{
}

[Collection("Catalog API")]
public sealed class CatalogApiTests(CatalogApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();

    [Fact]
    public async Task SearchReturnsSeededProductsMatchingSearchAndCategory()
    {
        var products = await _client.GetFromJsonAsync<ProductResponse[]>(
            "/products?search=studio&category=tech");

        var product = Assert.Single(products!);
        Assert.Equal("studio-headphones", product.Id);
    }

    [Fact]
    public async Task ProductWritesRequireAuthenticationAndInvalidateCachedCatalog()
    {
        var initial = await _client.GetFromJsonAsync<ProductResponse[]>("/products");
        Assert.Equal(8, initial!.Length);

        var unauthorized = await _client.PostAsJsonAsync("/products", NewProduct());
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        var authenticatedClient = fixture.Factory.CreateClient();
        authenticatedClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "catalog-test");
        var createdResponse = await authenticatedClient.PostAsJsonAsync("/products", NewProduct());
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        Assert.NotNull(createdResponse.Headers.Location);
        var created = await createdResponse.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.NotNull(created);

        var afterCreate = await _client.GetFromJsonAsync<ProductResponse[]>("/products?search=Travel+Mug");
        Assert.Contains(afterCreate!, product => product.Id == created.Id);

        var updatedResponse = await authenticatedClient.PutAsJsonAsync(
            $"/products/{created.Id}",
            new UpdateProductRequest
            {
                Name = "Insulated Travel Mug",
                Description = "A replacement description.",
                Category = "Travel",
                Price = 30,
                Currency = "usd",
                InStock = 12,
            });
        Assert.Equal(HttpStatusCode.OK, updatedResponse.StatusCode);

        var afterUpdate = await _client.GetFromJsonAsync<ProductResponse>(
            $"/products/{created.Id}");
        Assert.Equal("USD", afterUpdate?.Currency);
        Assert.Equal("Insulated Travel Mug", afterUpdate?.Name);

        var deleteResponse = await authenticatedClient.DeleteAsync($"/products/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        var missing = await _client.GetAsync($"/products/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task RedisOutageFallsBackToPostgres()
    {
        await fixture.StopRedisAsync();
        try
        {
            var products = await _client.GetFromJsonAsync<ProductResponse[]>("/products");
            Assert.Equal(8, products!.Length);
        }
        finally
        {
            await fixture.StartRedisAsync();
        }
    }

    private static CreateProductRequest NewProduct() =>
        new()
        {
            Name = "Travel Mug",
            Description = "Insulated stainless steel mug.",
            Category = "Travel",
            Price = 28.5m,
            Currency = "USD",
            InStock = 25,
        };
}
