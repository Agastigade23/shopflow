using NetArchTest.Rules;
using Order.Application;
using Order.Domain;
using Order.Infrastructure;

namespace Order.Tests;

public sealed class OrderArchitectureTests
{
    [Fact]
    public void Domain_does_not_depend_on_application_or_outer_layers()
    {
        var result = Types.InAssembly(typeof(OrderStatus).Assembly)
            .Should()
            .NotHaveDependencyOnAny(
                typeof(Order.Application.Abstractions.IOrderService).Namespace!,
                typeof(Order.Infrastructure.DependencyInjection).Namespace!,
                "Order.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_api()
    {
        var result = Types.InAssembly(typeof(Order.Application.Abstractions.IOrderService).Assembly)
            .Should()
            .NotHaveDependencyOnAny(typeof(Order.Infrastructure.DependencyInjection).Namespace!, "Order.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }
}
