using Microsoft.Extensions.Configuration;

namespace Forge.Orchestrator.Configuration;

public static class AppConfiguration
{
    public static AppOptions Load()
    {
        var options = LoadUnvalidated();
        options.Validate();
        return options;
    }

    public static AppOptions LoadUnvalidated()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables("FORGE_")
            .Build();

        return config.GetSection(AppOptions.SectionName).Get<AppOptions>() ?? new AppOptions();
    }
}
