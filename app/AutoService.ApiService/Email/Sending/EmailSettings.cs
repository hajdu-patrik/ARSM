namespace AutoService.ApiService.Email.Sending;

/** Sender addresses and public link base used by the mailers; all blank while no mail provider exists. */
public sealed record EmailSettings(
    string From,
    string ReplyTo,
    string PublicUrl);
