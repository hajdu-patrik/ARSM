namespace AutoService.ApiService.DataInitialization;

/** One `Seed:TestUsers` entry: a mechanic account plus whether it gets the Admin role. */
internal sealed class TestUserSeedSettings : MechanicAccountSettings
{
    internal const string SectionPath = "Seed:TestUsers";

    public bool Admin { get; set; }
}
