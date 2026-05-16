using System.Diagnostics;
using System.Diagnostics.Metrics;
using MixPay.Platform.Telemetry.Abstractions;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MixPay.Platform.Telemetry.OpenTelemetry;

public static class MixPayOpenTelemetryExtensions
{
    public static IServiceCollection AddMixPayOpenTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        var otlpEndpoint = configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] ?? "http://localhost:4317";
        var environment = configuration["ASPNETCORE_ENVIRONMENT"] ?? "Development";

        services.AddSingleton<IMixPayTelemetry, OpenTelemetryMixPayTelemetry>();

        services.AddOpenTelemetry()
            .ConfigureResource(r => r
                .AddService(serviceName)
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment.environment"] = environment,
                    ["mixpay.team"] = configuration["MixPay:Team"] ?? "platform"
                }))
            .WithTracing(t => t
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddSqlClientInstrumentation()
                .AddOtlpExporter(o => o.Endpoint = new Uri(otlpEndpoint)))
            .WithMetrics(m => m
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddMeter("MixPay.Payments")
                .AddPrometheusExporter()
                .AddOtlpExporter(o => o.Endpoint = new Uri(otlpEndpoint)));

        return services;
    }

    public static WebApplication UseMixPayPrometheusScraping(this WebApplication app)
    {
        app.MapPrometheusScrapingEndpoint();
        return app;
    }
}

internal sealed class OpenTelemetryMixPayTelemetry : IMixPayTelemetry
{
    private static readonly ActivitySource ActivitySource = new("MixPay.Platform");
    private static readonly Meter Meter = new("MixPay.Payments");

    private readonly Counter<long> _transferCounter = Meter.CreateCounter<long>("mixpay_transfer_total");
    private readonly Histogram<double> _transferDuration = Meter.CreateHistogram<double>("mixpay_transfer_duration_seconds");

    public IMixPayTracer Tracer { get; } = new OtelTracer();
    public IMixPayMetrics Metrics { get; } = new OtelMetrics(Meter);

    public void TrackTransfer(string provider, string status, TimeSpan duration)
    {
        _transferCounter.Add(1, new KeyValuePair<string, object?>("provider", provider), new KeyValuePair<string, object?>("status", status));
        _transferDuration.Record(duration.TotalSeconds, new KeyValuePair<string, object?>("provider", provider));
    }

    public void TrackConversionQuote(string status) =>
        Meter.CreateCounter<long>("mixpay_conversion_quotes_total").Add(1, new KeyValuePair<string, object?>("status", status));
}

internal sealed class OtelTracer : IMixPayTracer
{
    private static readonly ActivitySource Source = new("MixPay.Platform");

    public IDisposable StartSpan(string name, IDictionary<string, object>? tags = null)
    {
        var activity = Source.StartActivity(name, ActivityKind.Internal);
        if (activity != null && tags != null)
            foreach (var kv in tags)
                activity.SetTag(kv.Key, kv.Value?.ToString());
        return activity ?? NoopDisposable.Instance;
    }

    public void SetBaggage(string key, string value) => Activity.Current?.SetBaggage(key, value);

    private sealed class NoopDisposable : IDisposable
    {
        public static readonly NoopDisposable Instance = new();
        public void Dispose() { }
    }
}

internal sealed class OtelMetrics(Meter meter) : IMixPayMetrics
{
    public void IncrementCounter(string name, double value = 1, params (string Key, string Value)[] labels)
    {
        var counter = meter.CreateCounter<double>(name);
        counter.Add(value, labels.Select(l => new KeyValuePair<string, object?>(l.Key, l.Value)).ToArray());
    }

    public void RecordHistogram(string name, double value, params (string Key, string Value)[] labels)
    {
        var hist = meter.CreateHistogram<double>(name);
        hist.Record(value, labels.Select(l => new KeyValuePair<string, object?>(l.Key, l.Value)).ToArray());
    }
}
