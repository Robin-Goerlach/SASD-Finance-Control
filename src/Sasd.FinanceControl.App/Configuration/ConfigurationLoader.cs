using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Sasd.FinanceControl.App.Configuration;

/// <summary>
/// Builds the application configuration with an explicit and documented
/// precedence order.
/// </summary>
public static class ConfigurationLoader
{
    private const string EnvironmentVariablePrefix = "SASD_FINANCECONTROL_";

    /// <summary>
    /// Gets the writable per-user settings file used by the Settings page.
    /// </summary>
    /// <remarks>
    /// The path intentionally stays below the default LocalAppData location even
    /// when DataRoot is customized. Otherwise a setting that changes DataRoot
    /// could make its own configuration file disappear on the next startup.
    /// </remarks>
    public static string UserSettingsFilePath
    {
        get
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localAppData))
            {
                throw new ConfigurationValidationException(
                    "The operating system did not provide a LocalApplicationData directory.");
            }

            return Path.Combine(localAppData, "SASD", "FinanceControl", "appsettings.User.json");
        }
    }

    /// <summary>
    /// Loads configuration from the executable directory, per-user settings and environment.
    /// </summary>
    /// <returns>A ready-to-use configuration root.</returns>
    /// <remarks>
    /// Later sources override earlier ones:
    /// appsettings.json &lt; appsettings.Local.json &lt; appsettings.User.json &lt; environment variables.
    /// Environment variables use the prefix <c>SASD_FINANCECONTROL_</c>; nested
    /// keys use the normal double-underscore notation, for example
    /// <c>SASD_FINANCECONTROL_FinanceControl__EnvironmentName=Test</c>.
    /// </remarks>
    public static IConfigurationRoot Load()
    {
        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
            .AddJsonFile(UserSettingsFilePath, optional: true, reloadOnChange: false)
            .AddEnvironmentVariables(EnvironmentVariablePrefix)
            .Build();
    }

    /// <summary>
    /// Binds and validates the <see cref="FinanceControlOptions"/> section.
    /// </summary>
    /// <param name="configuration">Configuration to read.</param>
    /// <returns>Validated startup settings.</returns>
    /// <exception cref="ConfigurationValidationException">
    /// Thrown when required values are missing or unsafe.
    /// </exception>
    public static FinanceControlOptions LoadOptions(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var options = new FinanceControlOptions();
        configuration.GetSection("FinanceControl").Bind(options);
        Validate(options);
        return options;
    }

    private static void Validate(FinanceControlOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApplicationName))
        {
            throw new ConfigurationValidationException(
                "FinanceControl:ApplicationName must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(options.EnvironmentName))
        {
            throw new ConfigurationValidationException(
                "FinanceControl:EnvironmentName must not be empty.");
        }

        if (!string.IsNullOrWhiteSpace(options.DataRoot) && !Path.IsPathRooted(options.DataRoot))
        {
            throw new ConfigurationValidationException(
                "FinanceControl:DataRoot must be empty or an absolute path.");
        }

        if (options.MinimumLogLevel == LogLevel.None)
        {
            throw new ConfigurationValidationException(
                "FinanceControl:MinimumLogLevel must not be None. Auditability requires logging.");
        }

        if (options.BackupRetentionCount is < 1 or > 1000)
        {
            throw new ConfigurationValidationException(
                "FinanceControl:BackupRetentionCount must be between 1 and 1000.");
        }
    }
}
