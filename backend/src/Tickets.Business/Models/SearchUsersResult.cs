using Tickets.DataAccess.Entities;

namespace Tickets.Business.Models;

public sealed record UserSearchQuery(string? Search, string? Role, bool? IsActive);

public enum SearchUsersOutcome
{
    Found,
    InvalidInput
}

public sealed record SearchUsersResult(
    SearchUsersOutcome Outcome,
    IReadOnlyList<UserDetail>? Users = null,
    IReadOnlyList<string>? Errors = null)
{
    public static SearchUsersResult Success(IReadOnlyList<UserDetail> users) => new(SearchUsersOutcome.Found, users);

    public static SearchUsersResult Invalid(IReadOnlyList<string> errors) => new(SearchUsersOutcome.InvalidInput, null, errors);
}