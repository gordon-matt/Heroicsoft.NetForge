using Microsoft.EntityFrameworkCore;

namespace Heroicsoft.NetForge.Data.MySql;

/// <summary>
/// Chooses the MySQL or MariaDB version Entity Framework should target.
/// A blank value uses the latest MySQL version this provider supports.
/// <c>mariadb</c> uses the latest supported MariaDB version.
/// A value such as <c>8.4.3-mysql</c> or <c>10.11.6-mariadb</c> pins that server.
/// </summary>
public static class MySqlServerVersions
{
    /// <summary>Configuration key read by hosts: <c>Database:ServerVersion</c>.</summary>
    public const string ConfigurationKey = "Database:ServerVersion";

    /// <summary>Environment variable that matches <see cref="ConfigurationKey"/>.</summary>
    public const string EnvironmentVariableName = "Database__ServerVersion";

    /// <summary>
    /// Resolves <paramref name="configured"/>, then <c>Database__ServerVersion</c>, then the latest supported MySQL version.
    /// </summary>
    /// <param name="configured">
    /// Version from configuration or a caller. Blank falls through to the environment variable, then the latest supported MySQL version.
    /// <c>mysql</c> and <c>mariadb</c> select the latest supported version of that server. Any other value is passed to <see cref="ServerVersion.Parse(string)"/>.
    /// </param>
    /// <returns>The server version EF should generate SQL for.</returns>
    public static ServerVersion Resolve(string? configured = null)
    {
        string? value = configured;
        if (string.IsNullOrWhiteSpace(value))
        {
            value = Environment.GetEnvironmentVariable(EnvironmentVariableName);
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return MySqlServerVersion.LatestSupportedServerVersion;
        }

        value = value.Trim();
        if (value.Equals("mysql", StringComparison.OrdinalIgnoreCase))
        {
            return MySqlServerVersion.LatestSupportedServerVersion;
        }

        if (value.Equals("mariadb", StringComparison.OrdinalIgnoreCase))
        {
            return MariaDbServerVersion.LatestSupportedServerVersion;
        }

        return ServerVersion.Parse(value);
    }

    /// <summary>
    /// Copies a configured version into <c>Database__ServerVersion</c> when that variable is empty,
    /// so libraries that only receive a connection string still see the host setting.
    /// </summary>
    /// <param name="configured">Version from host configuration. Blank leaves the environment unchanged.</param>
    public static void ApplyConfigured(string? configured)
    {
        if (string.IsNullOrWhiteSpace(configured))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvironmentVariableName)))
        {
            Environment.SetEnvironmentVariable(EnvironmentVariableName, configured.Trim());
        }
    }
}