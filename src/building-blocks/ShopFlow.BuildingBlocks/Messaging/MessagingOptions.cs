namespace ShopFlow.BuildingBlocks.Messaging;

public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    public MessagingProvider Provider { get; set; } = MessagingProvider.RabbitMq;
    public string RabbitMqHost { get; set; } = "localhost";
    public ushort RabbitMqPort { get; set; } = 5672;
    public string RabbitMqVirtualHost { get; set; } = "/";
    public string? RabbitMqUsername { get; set; }
    public string? RabbitMqPassword { get; set; }
    public string AwsRegion { get; set; } = "us-east-1";
    public string? AwsAccessKey { get; set; }
    public string? AwsSecretKey { get; set; }
    public string AzureServiceBusConnectionString { get; set; } = string.Empty;
    public string KafkaBrokers { get; set; } = "localhost:9092";
    public string KafkaConsumerGroup { get; set; } = "shopflow";
}
