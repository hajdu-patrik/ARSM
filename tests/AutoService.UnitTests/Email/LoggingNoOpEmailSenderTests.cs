using AutoService.ApiService.Email;
using AutoService.ApiService.Email.Sending;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AutoService.UnitTests.Email;

/** The no-op sender answers Sent, and the composition always picks it with blank settings. */
public sealed class LoggingNoOpEmailSenderTests
{
    private static readonly EmailMessage Message = new(
        "customer@example.com", "Subject", "<p>x</p>", "x", [new EmailAttachment("a.png", [1], "image/png", null)]);

    [Fact]
    public async Task SendAsync_returns_sent_with_the_noop_id()
    {
        var sender = new LoggingNoOpEmailSender(NullLogger<LoggingNoOpEmailSender>.Instance);

        var result = await sender.SendAsync(Message, CancellationToken.None);

        Assert.True(result.Sent);
        Assert.Equal("noop", result.ProviderMessageId);
        Assert.Equal(200, result.StatusCode);
        Assert.False(result.Retryable);
        Assert.True(result.Skipped);
    }

    [Fact]
    public void AddArsmEmail_registers_the_noop_sender_with_blank_settings()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddArsmEmail();
        using var provider = services.BuildServiceProvider();

        Assert.IsType<LoggingNoOpEmailSender>(provider.GetRequiredService<IEmailSender>());
        Assert.Equal(new EmailSettings(string.Empty, string.Empty, string.Empty), provider.GetRequiredService<EmailSettings>());
    }
}
