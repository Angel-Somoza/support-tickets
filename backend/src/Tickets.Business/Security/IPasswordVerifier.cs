namespace Tickets.Business.Security;

public interface IPasswordVerifier
{
    bool Verify(string password, string? hash);
}