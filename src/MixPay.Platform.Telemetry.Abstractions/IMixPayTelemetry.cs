# MixPay.Platform.Telemetry — abstractions only (no vendor SDK references)

namespace MixPay.Platform.Telemetry.Abstractions;

/// <summary>Vendor-neutral telemetry facade. Implementations in MixPay.Platform.Telemetry.OpenTelemetry / .Datadog.</summary>
public interface IMixPayTelemetry
{
    IMixPayTracer Tracer { get; }
    IMixPayMetrics Metrics { get; }
    void TrackTransfer(string provider, string status, TimeSpan duration);
    void TrackConversionQuote(string status);
}

public interface IMixPayTracer
{
    IDisposable StartSpan(string name, IDictionary<string, object>? tags = null);
    void SetBaggage(string key, string value);
}

public interface IMixPayMetrics
{
    void IncrementCounter(string name, double value = 1, params (string Key, string Value)[] labels);
    void RecordHistogram(string name, double value, params (string Key, string Value)[] labels);
}

public interface ITelemetryExporterConfigurator
{
    void Configure(IServiceCollection services, IConfiguration configuration);
}
