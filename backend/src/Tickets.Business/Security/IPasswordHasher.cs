namespace Tickets.Business.Security;

public interface IPasswordHasher
{
    string Hash(string password);
}