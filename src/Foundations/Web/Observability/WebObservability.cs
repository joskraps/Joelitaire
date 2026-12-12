using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;

namespace Joelitaire.Foundations.Web;

internal static class WebObservability
{
    internal static void AddWebObservability(this WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration;
        var options = configuration.GetSection("OpenTelemetryOptions");
        var enabled = options.GetValue("Enabled", true);
        var aspireEndpoint = configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        var exporter = options.GetSection("Exporter:Otlp");
        var useAspire = !string.IsNullOrWhiteSpace(aspireEndpoint);
        var externalEndpoint = exporter.GetValue<bool>("Enabled") ? exporter["Endpoint"] : null;
        var externalProtocol = exporter["Protocol"]?.Equals("http/protobuf", StringComparison.OrdinalIgnoreCase) == true
            ? OtlpExportProtocol.HttpProtobuf : OtlpExportProtocol.Grpc;

        builder.Services.AddSerilog((services, logger) =>
        {
            logger.ReadFrom.Services(services);
            if (configuration.GetSection("Serilog").Exists())
                logger.ReadFrom.Configuration(configuration);
            else
                logger.Enrich.FromLogContext().WriteTo.Console();

            var logsEndpoint = useAspire ? aspireEndpoint : externalEndpoint;
            if (enabled && !string.IsNullOrWhiteSpace(logsEndpoint))
            {
                logger.WriteTo.OpenTelemetry(sink =>
                {
                    sink.Endpoint = logsEndpoint;
                    if (!useAspire)
                        sink.Protocol = externalProtocol == OtlpExportProtocol.Grpc
                            ? Serilog.Sinks.OpenTelemetry.OtlpProtocol.Grpc : Serilog.Sinks.OpenTelemetry.OtlpProtocol.HttpProtobuf;
                    sink.ResourceAttributes = new Dictionary<string, object> { ["service.name"] = "joelitaire-api" };
                });
            }
        });

        if (!enabled)
            return;

        var telemetry = builder.Services.AddOpenTelemetry();
        if (options.GetValue("Tracing:Enabled", true))
        {
            telemetry.WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation()
                    .AddSource("Joelitaire.Caching", "Joelitaire.Eventing", "Joelitaire.Jobs");
                if (useAspire) tracing.AddOtlpExporter();
                else if (externalEndpoint is not null) tracing.AddOtlpExporter(otlp => ConfigureExternal(otlp, "traces"));
            });
        }

        if (options.GetValue("Metrics:Enabled", true))
        {
            telemetry.WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation().AddMeter(options.GetSection("Metrics:MeterNames").Get<string[]>() ??
                    ["Joelitaire.Caching", "Joelitaire.Eventing", "Joelitaire.Jobs", "Joelitaire.Gameplay", "Joelitaire.Ranked", "Joelitaire.Realtime"]);
                var latency = new ExplicitBucketHistogramConfiguration
                {
                    Boundaries = [0.001, 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60],
                };
                metrics.AddView("joelitaire.game.command.duration", latency)
                    .AddView("joelitaire.game.settlement.duration", latency)
                    .AddView("joelitaire.sse.publish.duration", latency)
                    .AddView("joelitaire.ranked.queue.wait", new ExplicitBucketHistogramConfiguration
                    {
                        Boundaries = [0.1, 0.5, 1, 2, 5, 10, 20, 30, 60, 120, 300, 600],
                    });
                if (useAspire) metrics.AddOtlpExporter();
                else if (externalEndpoint is not null) metrics.AddOtlpExporter(otlp => ConfigureExternal(otlp, "metrics"));

                if (options["Exporter:Prometheus:Endpoint"] is { Length: > 0 } prometheusEndpoint)
                {
                    metrics.AddOtlpExporter("prometheus", (otlp, reader) =>
                    {
                        otlp.Endpoint = new Uri(prometheusEndpoint);
                        otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
                        otlp.Headers = string.Empty;
                        reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 10_000;
                    });
                }
            });
        }

        void ConfigureExternal(OtlpExporterOptions otlp, string signal)
        {
            var endpoint = externalProtocol == OtlpExportProtocol.HttpProtobuf
                ? new Uri(externalEndpoint!.TrimEnd('/') + "/v1/" + signal) : new Uri(externalEndpoint!);
            otlp.Endpoint = endpoint;
            otlp.Protocol = externalProtocol;
        }
    }

    internal static void UseWebObservability(this WebApplication app) => app.UseSerilogRequestLogging();
}
