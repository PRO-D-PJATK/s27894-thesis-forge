using Microsoft.Extensions.Configuration;

namespace Hephaestus.Orchestrator.Configuration;

public static class AppConfiguration
{
    public static AppOptions Load()
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables("HEPHAESTUS_")
            .Build();

        var options = config.GetSection(AppOptions.SectionName).Get<AppOptions>() ?? new AppOptions();
        options.Validate();
        return options;
    }
}
