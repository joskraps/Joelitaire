internal static class LocalMetrics
{
    internal static void AddLocalMetrics(this IDistributedApplicationBuilder builder, IResourceBuilder<ProjectResource> api)
    {
        if (!builder.ExecutionContext.IsRunMode)
            return;

        var files = Path.Combine(builder.AppHostDirectory, "Observability");
        var prometheus = builder.AddContainer("prometheus", "prom/prometheus", "v3.5.1")
            .WithBindMount(Path.Combine(files, "prometheus.yml"), "/etc/prometheus/prometheus.yml", isReadOnly: true)
            .WithArgs("--config.file=/etc/prometheus/prometheus.yml", "--web.enable-otlp-receiver")
            .WithHttpEndpoint(port: 19090, targetPort: 9090, name: "http");

        api.WithEnvironment("OpenTelemetryOptions__Exporter__Prometheus__Endpoint",
            ReferenceExpression.Create($"{prometheus.GetEndpoint("http")}/api/v1/otlp/v1/metrics"));

        builder.AddContainer("grafana", "grafana/grafana", "12.3.1")
            .WithBindMount(Path.Combine(files, "grafana", "provisioning"), "/etc/grafana/provisioning", isReadOnly: true)
            .WithBindMount(Path.Combine(files, "grafana", "dashboards"), "/var/lib/grafana/dashboards", isReadOnly: true)
            .WithEnvironment("PROMETHEUS_URL", prometheus.GetEndpoint("http"))
            .WithHttpEndpoint(port: 13000, targetPort: 3000, name: "http")
            .WaitFor(prometheus);
    }
}
