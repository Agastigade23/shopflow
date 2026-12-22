using Payment.Application.Abstractions;
using Payment.Application.Services;
using Payment.Domain;
using ShopFlow.Contracts;

namespace Payment.Tests;

public sealed class PaymentProcessorTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 17, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Approved_charge_stages_a_completed_payment()
    {
        var repository = new InMemoryPaymentRepository();
        var gateway = new ScriptedGateway(PaymentGatewayResult.Approved);
        var processor = CreateProcessor(repository, gateway);
        var order = NewOrder(148m);

        var payment = await processor.ProcessAsync(order, CancellationToken.None);

        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Completed, payment.Status);
        Assert.Equal(order.OrderId, payment.OrderId);
        Assert.Equal(order.UserId, payment.UserId);
        Assert.Equal(148m, payment.Amount);
        Assert.Equal("USD", payment.Currency);
        Assert.Null(payment.FailureReason);
        Assert.Equal(Now, payment.ProcessedAt);
        Assert.Single(repository.Payments);
        Assert.Equal(1, gateway.Calls);
    }

    [Fact]
    public async Task Declined_charge_stages_a_failed_payment_with_the_reason()
    {
        var repository = new InMemoryPaymentRepository();
        var gateway = new ScriptedGateway(PaymentGatewayResult.Declined("Card declined."));
        var processor = CreateProcessor(repository, gateway);

        var payment = await processor.ProcessAsync(NewOrder(148m), CancellationToken.None);

        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal("Card declined.", payment.FailureReason);
        Assert.Single(repository.Payments);
    }

    [Fact]
    public async Task Duplicate_order_event_is_ignored_and_does_not_charge_again()
    {
        var repository = new InMemoryPaymentRepository();
        var gateway = new ScriptedGateway(PaymentGatewayResult.Approved);
        var processor = CreateProcessor(repository, gateway);
        var order = NewOrder(148m);

        var first = await processor.ProcessAsync(order, CancellationToken.None);
        var second = await processor.ProcessAsync(order with { EventId = Guid.NewGuid() }, CancellationToken.None);

        Assert.NotNull(first);
        Assert.Null(second);
        Assert.Single(repository.Payments);
        Assert.Equal(1, gateway.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Non_positive_total_fails_without_calling_the_gateway(int total)
    {
        var repository = new InMemoryPaymentRepository();
        var gateway = new ScriptedGateway(PaymentGatewayResult.Approved);
        var processor = CreateProcessor(repository, gateway);

        var payment = await processor.ProcessAsync(NewOrder(total), CancellationToken.None);

        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal(0, gateway.Calls);
    }

    [Fact]
    public void Completed_payment_requires_a_positive_amount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PaymentTransaction.Complete(Guid.NewGuid(), Guid.NewGuid(), 0m, "USD", Now));
    }

    [Fact]
    public void Failed_payment_normalizes_currency_and_falls_back_to_a_default_reason()
    {
        var payment = PaymentTransaction.Fail(Guid.NewGuid(), Guid.NewGuid(), 10m, " usd ", "  ", Now);

        Assert.Equal("USD", payment.Currency);
        Assert.Equal("Payment failed.", payment.FailureReason);
    }

    private static PaymentProcessor CreateProcessor(IPaymentRepository repository, IPaymentGateway gateway) =>
        new(repository, gateway, new FixedTimeProvider(Now));

    private static OrderCreated NewOrder(decimal total) => new()
    {
        OrderId = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        Total = total,
        Currency = "USD",
    };

    private sealed class InMemoryPaymentRepository : IPaymentRepository
    {
        public List<PaymentTransaction> Payments { get; } = [];

        public Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken cancellationToken) =>
            Task.FromResult(Payments.Any(payment => payment.OrderId == orderId));

        public void Add(PaymentTransaction payment) => Payments.Add(payment);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class ScriptedGateway(PaymentGatewayResult result) : IPaymentGateway
    {
        public int Calls { get; private set; }

        public Task<PaymentGatewayResult> ChargeAsync(
            PaymentGatewayRequest request,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
