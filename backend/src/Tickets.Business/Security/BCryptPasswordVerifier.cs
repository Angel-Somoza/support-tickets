using BCryptNet = BCrypt.Net.BCrypt;

namespace Tickets.Business.Security;

public sealed class BCryptPasswordVerifier : IPasswordVerifier
{
    private const int WorkFactor = 12;

    private readonly string _dummyHash = BCryptNet.HashPassword(Guid.NewGuid().ToString("N"), WorkFactor);

    public bool Verify(string password, string? hash)
    {
        if (string.IsNullOrEmpty(hash))
        {
            BCryptNet.Verify(password, _dummyHash);
            return false;
        }

        try
        {
            return BCryptNet.Verify(password, hash);
        }
        catch (Exception ex) when (ex is BCrypt.Net.SaltParseException or ArgumentException)
        {
            return false;
        }
    }
}