using NetArchTest.Rules;
using Payment.Domain;
using Payment.Infrastructure;

namespace Payment.Tests;

public sealed class PaymentArchitectureTests
{
    [Fact]
    public void Domain_does_not_depend_on_application_or_outer_layers()
    {
        var result = Types.InAssembly(typeof(PaymentStatus).Assembly)
            .Should()
            .NotHaveDependencyOnAny(
                typeof(Payment.Application.Abstractions.IPaymentProcessor).Namespace!,
                typeof(DependencyInjection).Namespace!,
                "Payment.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_api()
    {
        var result = Types.InAssembly(typeof(Payment.Application.Abstractions.IPaymentProcessor).Assembly)
            .Should()
            .NotHaveDependencyOnAny(typeof(DependencyInjection).Namespace!, "Payment.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }
}
