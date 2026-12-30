# Production deployment

Keep deployment artifacts in the repository-root `deploy/` directory, organized by deployment tool. Use the three Linux container image builds (web, API, DbMigrator) in `deploy/docker/` from the repository root. Publish immutable release tags or digests to a configurable registry. Aspire remains the local development entry point. Build, verify, publish and deploy releases manually. GitHub Actions runs the [merge test gate](continuous-integration.spec.md).

Publish the API and DbMigrator as framework-dependent Linux applications for the container target architecture. SQL Server connections use the managed network provider on Linux. Fail the container build if the publish output or dependency manifest contains the Windows-native SQL networking package or the native Microsoft authentication broker. Use a private registry for the hosted Azure service images. Reassess licensing before any external binary or image distribution.

Include the reviewed third-party dependency notices in release artifacts. The API and DbMigrator publish `licenses/nuget-runtime-notices.txt` with their binaries. The web build serves `/licenses/npm-dependencies.txt` and `/licenses/geist-OFL-1.1.txt` with its static assets. Verify each notice matches its repository copy in the respective publish output and image before distribution. See the [dependency licensing review](../THIRD-PARTY-NOTICES.md) for the remaining external redistribution considerations.

Deploy with the Helm chart under deploy/helm/joelitaire. An existing Kubernetes cluster supplies an ingress controller, TLS secret, SQL Server, Redis, runtime and migration Secrets, and a persistent volume claim for the API's Data Protection keys. No cloud-specific resource or storage class is required.

The [Azure deployment walkthrough](../README.md#deploy-to-azure) uses AKS, a private Azure Container Registry, Azure SQL Database, and Azure Managed Redis. Use private endpoints for the database and cache, then verify migrations, ingress streaming, and recovery in staging before production. Azure provisioning and release commands are operator actions.

Supporter artwork uses a separate private volume, mounted read-only by the API. Follow the [custom deck deployment procedure](../README.md#deploy-custom-decks-and-artwork) to register, pack, provision, and verify each release's deck artwork.

- Route /api to the API and all other paths to the static web service under one HTTPS host. The ingress controller must support unbuffered SSE, WebSocket upgrades and long-lived connections. Configure its trusted proxy addresses on the API.
- Run DbMigrator as a pre-install and pre-upgrade Job. It uses its own database credential; a failed Job prevents the new workload release. Existing API pods can remain live during a compatible migration. For incompatible migrations, stop the API before upgrading and take a verified backup.
- Use a single API replica and Recreate deployment strategy until multiplayer ordering and realtime support multiple instances. The API checks /alive for liveness and /health for readiness.
- Keep the signing key and Data Protection keys stable through pod replacement. The key claim is provisioned separately and survives chart uninstall.
- Keep preview game modes disabled by default. Set enabling flags explicitly for staging or release.

## Container and network controls

Pin all Docker build and runtime bases to multi-platform image digests. Each Kubernetes container runs as a non-root UID and GID with a read-only root filesystem and writable temporary storage. The API has a writable Data Protection volume. The chart passes only named Secret keys to each workload and enforces the ingress hostname in the API and its probes.

The chart requires ingress peers and SQL and Redis egress peers when NetworkPolicies are enabled. The web accepts traffic from the configured ingress and has no outbound rules. The API accepts ingress traffic and can reach DNS, SQL, Redis, and explicitly configured integration destinations. The migration hook installs its own DNS and SQL policy before its Job can run and removes the policy after a successful migration. Validate policy enforcement in staging on the chosen CNI.

Before opening production traffic, verify the deployed SQL runtime identity lacks schema and admin-management privileges. Verify AKS Kubernetes-object KMS settings and check encryption and recovery of the persistent Data Protection storage separately. See the [Azure verification steps](../README.md#verify-azure-security-controls).

## Verification

Build all three images. Lint and template the chart with example values. Check separate credentials, required TLS and secret references, single API replica, ingress paths and hook ordering. Deploy to a disposable Kubernetes namespace with real dependencies, verify application sign-in and a saved game, restart the API and resume the game, and verify a deliberate migration failure blocks the release. Verify email confirmation and password reset links through a pod restart and live multiplayer events through the selected ingress before public rollout. Rehearse a backup restore and an application rollback against a compatible database.

## Initial implementation verification

On December 21, 2026, all three Linux Docker image builds succeeded. The web image served its index and health endpoint as UID 101. Both .NET images ran as UID 1654, and DbMigrator displayed its command help. Helm 3.19 lint and template succeeded using the example values. Rendering rejected an identical runtime and migration Secret and rejected a signing key supplied in plain API values. The checkout has no configured Kubernetes context, so deployment, migration execution against a staging database, live ingress and recovery verification remain pending.
