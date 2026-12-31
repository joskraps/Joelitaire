# API observability

Export built-in ASP.NET Core and existing Foundation instruments through OpenTelemetry. Record server command latency and outcomes across all playable game modes. Count receipt replays separately and record applied moves after their state and receipt commit. Use bounded mode, action and outcome tags.

Gameplay and Race own their instruments. The API host adds their default meter subscriptions and explicit histogram views. Foundations.Web configures shared instrumentation and exporters.

For Ranked Race, report waiting queue depth, time from queue entry to offer, ready outcomes, and reconnection or grace expiry. Record game starts and durable terminal outcomes, and measure the delay between the terminal decision and persisted settlement. Record active SSE streams, server publish latency and publish outcomes. Publish metrics describe server-side dispatch to stream buffers. Keep account, match, game and command IDs out of metric labels.

Local Aspire sends metrics to Prometheus using native OTLP HTTP ingestion and provisions Grafana with a Joelitaire API dashboard. Aspire continues to receive logs, traces and metrics. API appsettings declare supported option defaults and development overrides. Keep credentials and deployment addresses in environment variables or secret stores.
