using AutoService.ApiService.DataInitialization;
using AutoService.ApiService.Domain.UniqueTypes;
using Microsoft.Extensions.Configuration;

namespace AutoService.UnitTests.Data;

/** `Seed:TestUsers` binds as an indexed list (env style keys too) and reuses the mechanic registration rules. */
public sealed class TestUserSeedSettingsTests
{
    private static List<TestUserSeedSettings> Bind(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return configuration.GetSection(TestUserSeedSettings.SectionPath).Get<List<TestUserSeedSettings>>() ?? [];
    }

    private static Dictionary<string, string?> Entry(int index, string email, bool? admin)
    {
        var prefix = $"Seed:TestUsers:{index}:";
        var values = new Dictionary<string, string?>
        {
            [prefix + "Email"] = email,
            [prefix + "Password"] = "Str0ng-Passw0rd!",
            [prefix + "FirstName"] = "Teszt",
            [prefix + "LastName"] = "Elek",
            [prefix + "PhoneNumber"] = "+36 20 123 4567",
            [prefix + "Specialization"] = "All",
            [prefix + "Expertise:0"] = "Engine",
            [prefix + "Expertise:1"] = "Brakes",
        };
        if (admin is { } flag)
        {
            values[prefix + "Admin"] = flag ? "true" : "false";
        }

        return values;
    }

    [Fact]
    public void Entries_bind_in_order_with_the_admin_flag_defaulting_to_false()
    {
        var values = Entry(0, "Admin@Example.Test", admin: true)
            .Concat(Entry(1, "mechanic@example.test", admin: null))
            .ToDictionary();

        var entries = Bind(values);

        Assert.Equal(2, entries.Count);
        Assert.True(entries[0].Admin);
        Assert.False(entries[1].Admin);
        Assert.Equal(new[] { "Engine", "Brakes" }, entries[1].Expertise);
    }

    [Fact]
    public void A_bound_entry_validates_into_a_normalized_request()
    {
        var entry = Bind(Entry(0, "Admin@Example.Test", admin: true)).Single();

        var errors = entry.Validate(out var request);

        Assert.Empty(errors);
        Assert.NotNull(request);
        Assert.Equal("admin@example.test", request.Email);
        Assert.Equal("+36201234567", request.PhoneNumber);
        Assert.Equal(SpecializationType.All, request.Specialization);
    }

    [Fact]
    public void An_incomplete_entry_reports_field_names_only()
    {
        var values = Entry(0, "not-an-email", admin: false);
        values.Remove("Seed:TestUsers:0:Password");

        var errors = Bind(values).Single().Validate(out var request);

        Assert.Null(request);
        Assert.Contains(nameof(TestUserSeedSettings.Email), errors);
        Assert.Contains(nameof(TestUserSeedSettings.Password), errors);
        Assert.DoesNotContain(errors, error => error.Contains("not-an-email"));
    }
}
