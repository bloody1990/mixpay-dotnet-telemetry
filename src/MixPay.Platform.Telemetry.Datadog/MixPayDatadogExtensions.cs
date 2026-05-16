using MixPay.Platform.Telemetry.Abstractions;

namespace MixPay.Platform.Telemetry.Datadog;

/// <summary>
/// Datadog layer: OTLP export to Datadog EU + optional Serilog enricher.
/// Prod uses same OTel SDK — Datadog is an exporter destination, not a separate SDK in app code.
/// </summary>
public static class MixPayDatadogExtensions
{
    public static IServiceCollection AddMixPayDatadogExporter(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DD_API_KEY, DD_ENV, DD_SERVICE mapped via OTEL_RESOURCE_ATTRIBUTES in container env
        // Datadog Agent sidecar OR direct OTLP to https://otlp.datadoghq.eu
        services.Configure<DatadogOptions>(configuration.GetSection("Datadog"));
        return services;
    }
}

public class DatadogOptions
{
    public string ApiKey { get; set; } = "";
    public string Env { get; set; } = "staging";
    public string Site { get; set; } = "datadoghq.eu";
    public bool LogsInjection { get; set; } = true;
}
