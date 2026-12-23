using Microsoft.EntityFrameworkCore;

namespace Heroicsoft.NetForge.Data.MySql.Tests;

[CollectionDefinition(nameof(MySqlServerVersionsTests), DisableParallelization = true)]
public sealed class MySqlServerVersionsTestsCollection;

[Collection(nameof(MySqlServerVersionsTests))]
public sealed class MySqlServerVersionsTests : IDisposable
{
    private readonly string? originalEnvironmentValue = Environment.GetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName);

    public MySqlServerVersionsTests()
    {
        Environment.SetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName, null);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName, originalEnvironmentValue);
    }

    [Fact]
    public void Resolve_Blank_UsesLatestMySql()
    {
        ServerVersion version = MySqlServerVersions.Resolve("  ");

        Assert.Equal(MySqlServerVersion.LatestSupportedServerVersion, version);
    }

    [Theory]
    [InlineData("mysql")]
    [InlineData("MySQL")]
    public void Resolve_MysqlKeyword_UsesLatestMySql(string configured)
    {
        ServerVersion version = MySqlServerVersions.Resolve(configured);

        Assert.Equal(MySqlServerVersion.LatestSupportedServerVersion, version);
    }

    [Theory]
    [InlineData("mariadb")]
    [InlineData("MariaDB")]
    public void Resolve_MariadbKeyword_UsesLatestMariaDb(string configured)
    {
        ServerVersion version = MySqlServerVersions.Resolve(configured);

        Assert.Equal(MariaDbServerVersion.LatestSupportedServerVersion, version);
    }

    [Fact]
    public void Resolve_PinnedMysql_ParsesVersion()
    {
        ServerVersion version = MySqlServerVersions.Resolve("8.0.36-mysql");

        Assert.Equal(ServerVersion.Parse("8.0.36-mysql"), version);
    }

    [Fact]
    public void Resolve_PinnedMariadb_ParsesVersion()
    {
        ServerVersion version = MySqlServerVersions.Resolve("10.11.6-mariadb");

        Assert.Equal(ServerVersion.Parse("10.11.6-mariadb"), version);
        Assert.IsType<MariaDbServerVersion>(version);
    }

    [Fact]
    public void Resolve_Blank_UsesEnvironmentVariable()
    {
        Environment.SetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName, "mariadb");

        ServerVersion version = MySqlServerVersions.Resolve();

        Assert.Equal(MariaDbServerVersion.LatestSupportedServerVersion, version);
    }

    [Fact]
    public void Resolve_Configured_WinsOverEnvironment()
    {
        Environment.SetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName, "mariadb");

        ServerVersion version = MySqlServerVersions.Resolve("mysql");

        Assert.Equal(MySqlServerVersion.LatestSupportedServerVersion, version);
    }

    [Fact]
    public void ApplyConfigured_Blank_LeavesEnvironment()
    {
        MySqlServerVersions.ApplyConfigured(" ");

        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName)));
    }

    [Fact]
    public void ApplyConfigured_WhenEnvironmentEmpty_SetsVariable()
    {
        MySqlServerVersions.ApplyConfigured(" 10.11.6-mariadb ");

        Assert.Equal("10.11.6-mariadb", Environment.GetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName));
    }

    [Fact]
    public void ApplyConfigured_WhenEnvironmentSet_DoesNotOverwrite()
    {
        Environment.SetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName, "mysql");

        MySqlServerVersions.ApplyConfigured("mariadb");

        Assert.Equal("mysql", Environment.GetEnvironmentVariable(MySqlServerVersions.EnvironmentVariableName));
    }
}
