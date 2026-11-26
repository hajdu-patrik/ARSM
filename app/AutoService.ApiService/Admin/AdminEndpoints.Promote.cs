using AutoService.ApiService.Data;
using AutoService.ApiService.Http;
using AutoService.ApiService.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutoService.ApiService.Admin;

public static partial class AdminEndpoints
{
    /** Adds the Admin role to a non-admin mechanic's identity account; the role applies at the next login or token refresh. */
    private static async Task<IResult> PromoteMechanicAsync(
        int id,
        HttpContext httpContext,
        UserManager<IdentityUser> userManager,
        AutoServiceDbContext db,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var logger = loggerFactory.CreateLogger("AdminEndpoints.PromoteMechanic");

        var mechanic = await db.Mechanics.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        var identityUser = mechanic?.IdentityUserId is null ? null : await userManager.FindByIdAsync(mechanic.IdentityUserId);
        if (mechanic is null || identityUser is null)
        {
            return ApiProblem.NotFound("Mechanic not found.");
        }

        if (await userManager.IsInRoleAsync(identityUser, "Admin"))
        {
            return ApiProblem.Forbidden("Mechanic is already an administrator.");
        }

        var result = await userManager.AddToRoleAsync(identityUser, "Admin");
        if (!result.Succeeded)
        {
            return PromotionFailure(result, id, logger);
        }

        logger.LogInformation(
            "Admin {ActorPersonId} promoted mechanic {MechanicId} to Admin.", httpContext.User.GetPersonIdOrDefault(), id);
        return Results.NoContent();
    }

    /** Maps a failed role add: a concurrent promote is the already-admin 403, anything else a 500. */
    private static IResult PromotionFailure(IdentityResult result, int mechanicId, ILogger logger)
    {
        if (result.Errors.Any(e => e.Code == "UserAlreadyInRole"))
        {
            return ApiProblem.Forbidden("Mechanic is already an administrator.");
        }

        logger.LogWarning("PromoteMechanic failed while adding the Admin role for mechanic {MechanicId}.", mechanicId);
        return Results.Problem(
            detail: "Failed to promote the mechanic.",
            statusCode: StatusCodes.Status500InternalServerError);
    }
}
