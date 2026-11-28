using AutoService.ApiService.Data;
using AutoService.ApiService.Domain;
using AutoService.ApiService.Normalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoService.ApiService.DataInitialization;

/** Shared steps of the startup account initializers: password probe, contact conflicts, account creation. */
internal static class MechanicAccountWriter
{
    internal const string AdminRoleName = "Admin";

    /** Checks the password against the configured Identity password policy before anything is written. */
    internal static async Task<bool> IsPasswordAcceptedAsync(UserManager<IdentityUser> userManager, MechanicAccountRequest request)
    {
        var probeUser = new IdentityUser { UserName = request.Email, Email = request.Email };

        foreach (var validator in userManager.PasswordValidators)
        {
            if (!(await validator.ValidateAsync(userManager, probeUser, request.Password)).Succeeded)
            {
                return false;
            }
        }

        return true;
    }

    internal static async Task<bool> IsContactInUseAsync(
        AutoServiceDbContext db,
        UserManager<IdentityUser> userManager,
        MechanicAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (await userManager.FindByEmailAsync(request.Email) is not null ||
            await db.People.AsNoTracking().AnyAsync(p => p.Email == request.Email, cancellationToken))
        {
            return true;
        }

        if (request.PhoneNumber is null)
        {
            return false;
        }

        var candidates = ContactNormalization.BuildPhoneLookupCandidates(request.PhoneNumber);
        return await db.Users.AsNoTracking().AnyAsync(u => u.PhoneNumber != null && candidates.Contains(u.PhoneNumber.Trim()), cancellationToken) ||
               await db.People.AsNoTracking().AnyAsync(p => p.PhoneNumber != null && candidates.Contains(p.PhoneNumber), cancellationToken);
    }

    /** Creates the confirmed Identity user (Admin role when asked) and its linked Mechanic; the caller commits. */
    internal static async Task<Mechanic> CreateMechanicAsync(
        AutoServiceDbContext db,
        UserManager<IdentityUser> userManager,
        RoleManager<IdentityRole> roleManager,
        MechanicAccountRequest request,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var identityUser = new IdentityUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            PhoneNumber = request.PhoneNumber
        };

        EnsureSucceeded(await userManager.CreateAsync(identityUser, request.Password), "create the Identity user");

        if (isAdmin)
        {
            if (!await roleManager.RoleExistsAsync(AdminRoleName))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(AdminRoleName)), "create the Admin role");
            }

            EnsureSucceeded(await userManager.AddToRoleAsync(identityUser, AdminRoleName), "assign the Admin role");
        }

        var mechanic = new Mechanic(request.Name, request.Email, request.PhoneNumber, request.Specialization, request.Expertise)
        {
            IdentityUserId = identityUser.Id
        };
        db.Mechanics.Add(mechanic);

        await db.SaveChangesAsync(cancellationToken);
        return mechanic;
    }

    /** Turns a failed Identity result into an exception; the outer handler logs only its type. */
    private static void EnsureSucceeded(IdentityResult result, string step)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"Could not {step}.");
        }
    }
}
