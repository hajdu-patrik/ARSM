using AutoService.ApiService.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoService.ApiService.DataInitialization;

/** Creates the `Seed:TestUsers` accounts that do not exist yet; never touches existing accounts,
 * never logs secrets, and never stops startup. */
public static class TestUserSeedInitializer
{
    private const string FailureCode = "test_user_seed_failed";

    // Transaction-scoped PostgreSQL advisory lock key: ASCII "ARSMSEED", serializes the seed across instances.
    private const long AdvisoryLockKey = 0x4152_534D_5345_4544;

    /** Runs after the admin bootstrap; a no-op unless the seed section is configured. */
    public static async Task EnsureTestUsersAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        var section = app.Configuration.GetSection(TestUserSeedSettings.SectionPath);
        if (!section.Exists())
        {
            return;
        }

        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("TestUserSeed");
        var entries = section.Get<List<TestUserSeedSettings>>() ?? [];

        for (var index = 0; index < entries.Count; index++)
        {
            // Deliberately broad: one failing entry (DB outage, commit error) must neither stop the API nor the others.
            try
            {
                await SeedEntryAsync(app.Services, entries[index], index, logger, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError("Test user seed entry {Index} failed and was rolled back ({FailureCode}, {FailureType}).", index, FailureCode, exception.GetType().Name);
            }
        }
    }

    private static async Task SeedEntryAsync(IServiceProvider services, TestUserSeedSettings entry, int index, ILogger logger, CancellationToken cancellationToken)
    {
        var invalidFields = entry.Validate(out var request);
        if (request is null)
        {
            logger.LogError("Test user seed entry {Index} skipped: invalid configuration in fields {InvalidFields}.", index, string.Join(", ", invalidFields));
            return;
        }

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AutoServiceDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        if (!await MechanicAccountWriter.IsPasswordAcceptedAsync(userManager, request))
        {
            logger.LogError("Test user seed entry {Index} skipped: invalid configuration in fields {InvalidFields}.", index, nameof(TestUserSeedSettings.Password));
            return;
        }

        var strategy = db.Database.CreateExecutionStrategy();
        var personId = await strategy.ExecuteAsync(
            ct => CreateUnderLockAsync(db, userManager, roleManager, request, entry.Admin, ct),
            cancellationToken);

        if (personId is { } createdId)
        {
            logger.LogInformation("Test user seed entry {Index} created mechanic {PersonId} (admin: {IsAdmin}).", index, createdId, entry.Admin);
        }
        else
        {
            logger.LogInformation("Test user seed entry {Index} skipped: its email or phone number already belongs to an account.", index);
        }
    }

    /** One retryable unit: lock, re-check the contact conflicts, create, commit; null when the account exists. */
    private static async Task<int?> CreateUnderLockAsync(
        AutoServiceDbContext db,
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager,
        MechanicAccountRequest request,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({AdvisoryLockKey})", cancellationToken);

        if (await MechanicAccountWriter.IsContactInUseAsync(db, userManager, request, cancellationToken))
        {
            return null;
        }

        var mechanic = await MechanicAccountWriter.CreateMechanicAsync(db, userManager, roleManager, request, isAdmin, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return mechanic.Id;
    }
}
