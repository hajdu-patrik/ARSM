using AutoService.ApiService.Admin;
using AutoService.ApiService.Appointments.Realtime;
using AutoService.ApiService.Data;
using AutoService.ApiService.Email;
using AutoService.ApiService.Email.Sending;
using AutoService.ApiService.Security;
using AutoService.ApiService.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AutoService.UnitTests.Authorization;

/** The admin promote route exists and sits behind the AdminOnly policy of the /api/admin group. */
public sealed class AdminRouteAuthorizationTests
{
    private static List<RouteEndpoint> MapRoutes()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddDbContext<AutoServiceDbContext>(o => o.UseNpgsql("Host=unused;Database=unused"));
        builder.Services.AddIdentityCore<IdentityUser>();
        builder.Services.AddSingleton<ISessionRevocationService>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IProfilePictureStorage>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IAppointmentUpdateBroadcaster>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IEmailSender>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<EmailSettings>(_ => throw new NotSupportedException());
        var app = builder.Build();

        app.MapAdminEndpoints();

        return ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();
    }

    [Fact]
    public void The_promote_route_exists_and_requires_AdminOnly()
    {
        var promote = MapRoutes().Single(r =>
            r.RoutePattern.RawText == "/api/admin/mechanics/{id:int}/promote"
            && r.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single() == "POST");

        var policies = promote.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(data => data.Policy).OfType<string>();

        Assert.Contains("AdminOnly", policies);
    }
}
