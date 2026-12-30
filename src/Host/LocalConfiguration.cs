using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;

internal static class LocalConfiguration
{
    internal static void AddLocalSettings(ConfigurationManager configuration)
    {
        // Keep the normal user-secret, environment-variable, and command-line precedence.
        var sources = configuration.Sources;
        var index = sources.Count;
        for (var current = sources.Count - 1; current >= 0; current--)
        {
            if (sources[current] is JsonConfigurationSource { Path: { } path } &&
                path.StartsWith("appsettings", StringComparison.Ordinal))
            {
                index = current + 1;
                break;
            }
        }

        sources.Insert(index, new JsonConfigurationSource { Path = "appsettings.Local.json", Optional = true });
    }
}
