namespace AutoService.ApiService.Email.Sending;

/** Registers the e-mail settings and the sender. */
public static class EmailServiceCollectionExtensions
{
    // No mail provider exists, so the settings stay blank and the logging no-op sends nothing.
    public static IServiceCollection AddArsmEmail(this IServiceCollection services)
    {
        services.AddSingleton(new EmailSettings(string.Empty, string.Empty, string.Empty));
        services.AddSingleton<IEmailSender, LoggingNoOpEmailSender>();

        return services;
    }
}
