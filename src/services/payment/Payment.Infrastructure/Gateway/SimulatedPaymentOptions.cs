namespace Payment.Infrastructure.Gateway;

public sealed class SimulatedPaymentOptions
{
    public const string SectionName = "Payment:Simulation";

    /// <summary>Probability (0..1) that an otherwise valid payment is declined.</summary>
    public double FailureRate { get; set; }

    /// <summary>Amounts above this value are always declined.</summary>
    public decimal DeclineAboveAmount { get; set; } = 10_000m;

    /// <summary>Artificial latency that mimics a real provider call.</summary>
    public int ProcessingDelayMs { get; set; } = 250;

    /// <summary>
    /// Test-mode provider behavior. When enabled, no external provider is called and no provider
    /// fee is applied; the order amount remains the amount recorded on the payment transaction.
    /// </summary>
    public bool TestMode { get; set; }

    /// <summary>Provider fee in test mode. This is informational and is always $0 locally.</summary>
    public decimal TestModeProviderFee { get; set; }

    public bool IsValid() =>
        FailureRate is >= 0d and <= 1d &&
        DeclineAboveAmount > 0m &&
        ProcessingDelayMs is >= 0 and <= 30_000 &&
        (!TestMode || TestModeProviderFee == 0m);
}
