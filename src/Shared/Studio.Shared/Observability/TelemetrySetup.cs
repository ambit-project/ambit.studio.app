using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Studio.Shared.Health;

namespace Studio.Shared.Observability;

public static class TelemetrySetup
{
    /// <summary>The name from the standard of OpenTelemetry, which the exporter reads too.</summary>
    private const string Endpoint = "OTEL_EXPORTER_OTLP_ENDPOINT";

    internal const string Database = "Npgsql";

    extension(WebApplicationBuilder builder)
    {
        /// <summary>Traces, metrics and logs, only when there is somebody to send them to.</summary>
        /// <param name="service">The name to show.</param>
        /// <param name="libraries">What else has traces and metrics of its own.</param>
        public void AddTelemetry(string service, params string[] libraries)
        {
            if (string.IsNullOrWhiteSpace(builder.Configuration[Endpoint]))
            {
                return;
            }
            DatabaseErrors.HideInTraces();
            builder
                .Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(service))
                .WithTracing(tracing =>
                    tracing
                        .SetSampler(new ParentBasedSampler(new WholeWork()))
                        .AddSource([Database, .. libraries])
                        .AddAspNetCoreInstrumentation(options =>
                            options.Filter = context => !context.Request.Path.StartsWithSegments(HealthSetup.Path)
                        )
                        .AddHttpClientInstrumentation()
                )
                .WithMetrics(metrics =>
                    metrics.AddMeter([
                        Database,
                        "Microsoft.AspNetCore.Hosting",
                        "System.Net.Http",
                        "System.Runtime",
                        .. libraries,
                    ])
                )
                .WithLogging(
                    logging => logging.AddProcessor(new DatabaseErrors.ForLogs()),
                    options => options.IncludeFormattedMessage = true
                )
                .UseOtlpExporter();
        }
    }

    /// <summary>A trace starts with a request or a job. A question to the database alone, e.g. of a health check, does not.</summary>
    private sealed class WholeWork : Sampler
    {
        public override SamplingResult ShouldSample(in SamplingParameters samplingParameters) =>
            new(
                samplingParameters.Kind == ActivityKind.Client
                    ? SamplingDecision.Drop
                    : SamplingDecision.RecordAndSample
            );
    }
}
