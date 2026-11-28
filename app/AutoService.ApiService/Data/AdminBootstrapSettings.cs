namespace AutoService.ApiService.DataInitialization;

/** Raw `Bootstrap:Admin` configuration for the first-admin bootstrap; bound as-is, validated by Validate. */
internal sealed class AdminBootstrapSettings : MechanicAccountSettings
{
    internal const string SectionPath = "Bootstrap:Admin";
}
