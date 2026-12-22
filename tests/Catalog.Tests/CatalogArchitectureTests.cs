using Catalog.Application.Abstractions;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Persistence;
using NetArchTest.Rules;

namespace Catalog.Tests;

public sealed class CatalogArchitectureTests
{
    [Fact]
    public void DependenciesPointInward()
    {
        AssertNoDependency(typeof(Product).Assembly, "Catalog.Application");
        AssertNoDependency(typeof(Product).Assembly, "Catalog.Infrastructure");
        AssertNoDependency(typeof(Product).Assembly, "Catalog.Api");
        AssertNoDependency(typeof(IProductService).Assembly, "Catalog.Infrastructure");
        AssertNoDependency(typeof(IProductService).Assembly, "Catalog.Api");
        AssertNoDependency(typeof(CatalogDbContext).Assembly, "Catalog.Api");
    }

    private static void AssertNoDependency(System.Reflection.Assembly assembly, string dependency)
    {
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOn(dependency)
            .GetResult();
        Assert.True(result.IsSuccessful, $"The assembly must not depend on {dependency}.");
    }
}
