using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public enum CreateUserOutcome
{
    Created,
    InvalidInput,
    EmailTaken
}

public sealed record CreateUserResult(
    CreateUserOutcome Outcome,
    CreatedUser? User = null,
    IReadOnlyList<string>? Errors = null)
{
    public static CreateUserResult Success(CreatedUser user) => new(CreateUserOutcome.Created, user);

    public static CreateUserResult Invalid(IReadOnlyList<string> errors) => new(CreateUserOutcome.InvalidInput, null, errors);

    public static CreateUserResult DuplicateEmail { get; } = new(CreateUserOutcome.EmailTaken);
}