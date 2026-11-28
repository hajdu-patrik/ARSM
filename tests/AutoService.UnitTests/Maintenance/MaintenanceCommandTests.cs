using AutoService.ApiService.Maintenance;
using AutoService.UnitTests.Security;

namespace AutoService.UnitTests.Maintenance;

/** The role provisioner's guard before it connects. */
public sealed class MaintenanceCommandTests
{
    [Theory]
    [InlineData("Host=localhost")]
    [InlineData("Host=localhost;Database=")]
    [InlineData("Host=localhost;Database=   ")]
    public async Task A_connection_string_without_a_database_is_refused_before_any_connection(string connectionString)
    {
        var logger = new RecordingLogger();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => AppRoleProvisioner.ProvisionAsync(connectionString, "unit-test-password", logger, CancellationToken.None));

        Assert.Equal("The connection string 'AutoServiceDb' names no database.", exception.Message);
        Assert.Empty(logger.Entries);
    }
}
