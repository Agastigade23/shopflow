using NetArchTest.Rules;
using Notification.Domain;
using Notification.Infrastructure;

namespace Notification.Tests;

public sealed class NotificationArchitectureTests
{
    [Fact]
    public void Domain_does_not_depend_on_application_or_outer_layers()
    {
        var result = Types.InAssembly(typeof(NotificationKind).Assembly)
            .Should()
            .NotHaveDependencyOnAny(
                typeof(Notification.Application.Abstractions.INotificationService).Namespace!,
                typeof(DependencyInjection).Namespace!,
                "Notification.Worker")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_worker()
    {
        var result = Types.InAssembly(typeof(Notification.Application.Abstractions.INotificationService).Assembly)
            .Should()
            .NotHaveDependencyOnAny(typeof(DependencyInjection).Namespace!, "Notification.Worker")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(Environment.NewLine, result.FailingTypeNames ?? []));
    }
}
