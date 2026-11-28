using BCryptNet = BCrypt.Net.BCrypt;

namespace Tickets.Business.Security;

public sealed class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string password) => BCryptNet.HashPassword(password, WorkFactor);
}