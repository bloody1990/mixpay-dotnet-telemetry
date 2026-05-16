# mixpay-dotnet-telemetry

Vendor-neutral telemetry **abstractions** + **OpenTelemetry** + **Datadog** exporter configuration for C# services.

## packages

| project | references | used by |
|---------|------------|---------|
| MixPay.Platform.Telemetry.Abstractions | none | all C# services |
| MixPay.Platform.Telemetry.OpenTelemetry | OTel SDK, Prometheus exporter | payments-api, admin-api, ledger |
| MixPay.Platform.Telemetry.Datadog | abstractions | prod overlay only |

## usage (payments-api)

```csharp
builder.Services.AddMixPayOpenTelemetry(builder.Configuration, "mixpay-payments-api");
builder.Services.AddMixPayDatadogExporter(builder.Configuration); // staging/prod

var app = builder.Build();
app.UseMixPayPrometheusScraping(); // GET /metrics
```

Business code injects `IMixPayTelemetry` — never `ActivitySource` directly in services (lint rule planned).

## conventions

See mixpay-observability/contracts/semantic-conventions.md
