using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public enum UpdateUserOutcome
{
    Updated,
    InvalidInput,
    NotFound,
    EmailTaken,
    CannotDeactivateSelf
}

public sealed record UpdateUserResult(
    UpdateUserOutcome Outcome,
    UserDetail? User = null,
    IReadOnlyList<string>? Errors = null)
{
    public static UpdateUserResult Success(UserDetail user) => new(UpdateUserOutcome.Updated, user);

    public static UpdateUserResult Invalid(IReadOnlyList<string> errors) => new(UpdateUserOutcome.InvalidInput, null, errors);

    public static UpdateUserResult NotFound { get; } = new(UpdateUserOutcome.NotFound);

    public static UpdateUserResult DuplicateEmail { get; } = new(UpdateUserOutcome.EmailTaken);

    public static UpdateUserResult SelfDeactivation { get; } = new(UpdateUserOutcome.CannotDeactivateSelf);
}