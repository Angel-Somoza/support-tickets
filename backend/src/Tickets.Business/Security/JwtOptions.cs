namespace Tickets.Business.Security;

public sealed class JwtOptions
{
    public const int MinKeyLength = 32;

    public string Issuer { get; init; } = "tickets-api";

    public string Audience { get; init; } = "tickets-web";

    public string Key { get; init; } = string.Empty;

    public int ExpirationMinutes { get; init; } = 30;
}