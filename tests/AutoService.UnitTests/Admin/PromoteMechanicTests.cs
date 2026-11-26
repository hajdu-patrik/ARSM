using AutoService.ApiService.Admin;
using AutoService.UnitTests.Data;
using AutoService.UnitTests.Http;
using AutoService.UnitTests.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoService.UnitTests.Admin;

/** PromoteMechanicAsync answers 404, 403, 500 or 204 in the contract order and adds the Admin role only for a normal mechanic. */
public sealed class PromoteMechanicTests
{
    private static readonly IdentityUser Target = new("mechanic") { Id = "identity-7" };

    private static Task<IResult> Promote(ScriptedUserManager users, params IInterceptor[] interceptors)
    {
        var db = TestDbContextFactory.Create([new NoConnectionInterceptor(), .. interceptors]);
        var context = new DefaultHttpContext { User = SessionClaims.SignedIn(1, "jti-admin") };
        return PrivateStatic.Call<Task<IResult>>(
            typeof(AdminEndpoints), "PromoteMechanicAsync", 7, context, users, db, NullLoggerFactory.Instance, CancellationToken.None);
    }

    private static ScriptedRowsInterceptor Mechanic(string? identityUserId = "identity-7") =>
        new(MechanicRows.Row(7, identityUserId));

    [Fact]
    public async Task An_unknown_mechanic_is_404()
    {
        var users = new ScriptedUserManager(Target);

        var result = await Promote(users, new EmptyRowsInterceptor());

        ResultAssert.Problem(result, 404, "Mechanic not found.");
        Assert.Empty(users.AddedRoles);
    }

    [Fact]
    public async Task A_mechanic_without_an_identity_link_is_404()
    {
        var users = new ScriptedUserManager(Target);

        var result = await Promote(users, Mechanic(identityUserId: null));

        ResultAssert.Problem(result, 404, "Mechanic not found.");
        Assert.Empty(users.AddedRoles);
    }

    [Fact]
    public async Task A_mechanic_whose_identity_user_is_missing_is_404()
    {
        var users = new ScriptedUserManager(null);

        var result = await Promote(users, Mechanic());

        ResultAssert.Problem(result, 404, "Mechanic not found.");
        Assert.Empty(users.AddedRoles);
    }

    [Fact]
    public async Task An_administrator_is_403_and_gets_no_role_add()
    {
        var users = new ScriptedUserManager(Target, isAdmin: true);

        var result = await Promote(users, Mechanic());

        ResultAssert.Problem(result, 403, "Mechanic is already an administrator.");
        Assert.Empty(users.AddedRoles);
    }

    [Fact]
    public async Task A_normal_mechanic_gets_the_Admin_role_once_and_204()
    {
        var users = new ScriptedUserManager(Target);

        var result = await Promote(users, Mechanic());

        Assert.Equal(204, ResultAssert.StatusOf(result));
        Assert.Equal(["Admin"], users.AddedRoles);
    }

    [Fact]
    public async Task A_concurrent_promote_failing_with_UserAlreadyInRole_is_403()
    {
        var failure = IdentityResult.Failed(new IdentityError { Code = "UserAlreadyInRole", Description = "already" });
        var users = new ScriptedUserManager(Target, addToRoleResult: failure);

        var result = await Promote(users, Mechanic());

        ResultAssert.Problem(result, 403, "Mechanic is already an administrator.");
        Assert.Single(users.AddedRoles);
    }

    [Fact]
    public async Task Any_other_role_add_failure_is_500()
    {
        var failure = IdentityResult.Failed(new IdentityError { Code = "DefaultError", Description = "boom" });
        var users = new ScriptedUserManager(Target, addToRoleResult: failure);

        var result = await Promote(users, Mechanic());

        ResultAssert.Problem(result, 500, "Failed to promote the mechanic.");
    }
}
