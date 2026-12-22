using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using NetArchTest.Rules;

namespace Identity.Tests;

public sealed class IdentityArchitectureTests
{
    [Fact]
    public void DependenciesPointInward()
    {
        AssertNoDependency(typeof(User).Assembly, "Identity.Application");
        AssertNoDependency(typeof(User).Assembly, "Identity.Infrastructure");
        AssertNoDependency(typeof(User).Assembly, "Identity.Api");

        AssertNoDependency(typeof(IIdentityService).Assembly, "Identity.Infrastructure");
        AssertNoDependency(typeof(IIdentityService).Assembly, "Identity.Api");

        AssertNoDependency(typeof(IdentityDbContext).Assembly, "Identity.Api");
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
