using Tickets.DataAccess.Entities;

namespace Tickets.Business.Security;

public interface ITokenService
{
    AccessToken Create(AuthUser user);
}

public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);