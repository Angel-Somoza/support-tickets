namespace Tickets.Business.Security;

public static class PasswordPolicy
{
    public const int MinLength = 10;
    public const int MaxLength = 128;

    public static IReadOnlyList<string> Validate(string? password)
    {
        var errors = new List<string>();

        if (string.IsNullOrEmpty(password) || password.Length < MinLength || password.Length > MaxLength)
        {
            errors.Add($"La contraseña debe tener entre {MinLength} y {MaxLength} caracteres.");
        }

        if (string.IsNullOrEmpty(password))
        {
            return errors;
        }

        if (!password.Any(char.IsLower))
        {
            errors.Add("La contraseña debe incluir al menos una letra minúscula.");
        }

        if (!password.Any(char.IsUpper))
        {
            errors.Add("La contraseña debe incluir al menos una letra mayúscula.");
        }

        if (!password.Any(char.IsDigit))
        {
            errors.Add("La contraseña debe incluir al menos un número.");
        }

        if (!password.Any(c => !char.IsLetterOrDigit(c)))
        {
            errors.Add("La contraseña debe incluir al menos un símbolo.");
        }

        return errors;
    }
}