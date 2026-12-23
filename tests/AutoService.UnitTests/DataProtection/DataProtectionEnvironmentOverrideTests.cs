using AutoService.ApiService.DataProtection;
using Microsoft.Extensions.Configuration;

namespace AutoService.UnitTests.DataProtection;

/** A non-blank 'DataProtection__*' environment variable wins over configuration; a blank one falls back to it. */
[Collection(DataProtectionEnvironmentCollection.Name)]
public sealed class DataProtectionEnvironmentOverrideTests : IDisposable
{
    private static readonly string[] VariableNames =
    [
        "DataProtection__Provider",
        "DataProtection__KeyDirectory"
    ];

    private readonly Dictionary<string, string?> _originalValues =
        VariableNames.ToDictionary(name => name, Environment.GetEnvironmentVariable);

    public DataProtectionEnvironmentOverrideTests()
    {
        foreach (var name in VariableNames)
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    public void Dispose()
    {
        foreach (var (name, value) in _originalValues)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    private static IConfiguration Configure(Dictionary<string, string?> values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>($"DataProtection:{v.Key}", v.Value)))
            .Build();

    [Fact]
    public void An_environment_provider_wins_over_the_configured_one()
    {
        Environment.SetEnvironmentVariable("DataProtection__Provider", "FileSystem");

        var provider = DataProtectionSettingsResolver.ResolveProvider(Configure(new() { ["Provider"] = "Redis" }));

        Assert.Equal(DataProtectionKeyProvider.FileSystem, provider);
    }

    [Fact]
    public void An_environment_provider_applies_without_any_configuration()
    {
        Environment.SetEnvironmentVariable("DataProtection__Provider", "filesystem");

        Assert.Equal(DataProtectionKeyProvider.FileSystem, DataProtectionSettingsResolver.ResolveProvider(Configure(new())));
    }

    [Fact]
    public void A_blank_environment_provider_falls_back_to_configuration()
    {
        Environment.SetEnvironmentVariable("DataProtection__Provider", "   ");

        Assert.Null(DataProtectionSettingsResolver.ResolveProvider(Configure(new())));
        Assert.Equal(
            DataProtectionKeyProvider.FileSystem,
            DataProtectionSettingsResolver.ResolveProvider(Configure(new() { ["Provider"] = "FileSystem" })));
    }

    [Fact]
    public void An_invalid_environment_value_is_not_rescued_by_a_valid_configured_one()
    {
        Environment.SetEnvironmentVariable("DataProtection__KeyDirectory", "relative/keys");
        var configuration = Configure(new() { ["KeyDirectory"] = Path.Combine(Path.GetTempPath(), "arsm-keys") });

        var exception = Assert.Throws<InvalidOperationException>(
            () => DataProtectionSettingsResolver.ResolveFileSystem(configuration));

        Assert.Contains("must be an absolute path", exception.Message);
    }
}
