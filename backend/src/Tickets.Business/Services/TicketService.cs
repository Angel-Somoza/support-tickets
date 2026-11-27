using Microsoft.Extensions.Logging;
using Tickets.Business.Models;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Business.Services;

public sealed class TicketService
{
    private const string OpenStatusName = "Abierto";

    private readonly ITicketRepository _tickets;
    private readonly ILogger<TicketService> _logger;

    public TicketService(ITicketRepository tickets, ILogger<TicketService> logger)
    {
        _tickets = tickets;
        _logger = logger;
    }

    public async Task<CreateTicketResult> CreateAsync(
        CreateTicketCommand command, int actorUserId, UserRole actorRole, CancellationToken cancellationToken)
    {
        if (actorRole is not (UserRole.Administrator or UserRole.Requester))
        {
            _logger.LogWarning("Ticket creation denied for user {ActorUserId} with role {Role}", actorUserId, actorRole);
            return CreateTicketResult.NotAllowed;
        }

        if (actorRole == UserRole.Requester
            && command.RequesterUserId is not null
            && command.RequesterUserId != actorUserId)
        {
            _logger.LogWarning("Requester {ActorUserId} tried to create a ticket for another user", actorUserId);
            return CreateTicketResult.NotAllowed;
        }

        var errors = new List<string>();

        var title = (command.Title ?? string.Empty).Trim();
        if (title.Length is < 5 or > 150)
        {
            errors.Add("El título debe tener entre 5 y 150 caracteres.");
        }

        var description = (command.Description ?? string.Empty).Trim();
        if (description.Length is < 10 or > 4000)
        {
            errors.Add("La descripción debe tener entre 10 y 4000 caracteres.");
        }

        var requesterUserId = actorUserId;
        if (actorRole == UserRole.Administrator)
        {
            if (command.RequesterUserId is null or <= 0)
            {
                errors.Add("Indique el usuario solicitante.");
            }
            else
            {
                requesterUserId = command.RequesterUserId.Value;
            }
        }

        if (errors.Count > 0)
        {
            _logger.LogWarning("Ticket rejected for user {ActorUserId}: {ErrorCount} validation errors", actorUserId, errors.Count);
            return CreateTicketResult.Invalid(errors);
        }

        try
        {
            var created = await _tickets.CreateAsync(
                new NewTicket(title, description, requesterUserId), actorUserId, cancellationToken);

            _logger.LogInformation(
                "Ticket {TicketNumber} created by user {ActorUserId} for requester {RequesterUserId}",
                created.Number, actorUserId, requesterUserId);

            return CreateTicketResult.Success(new TicketSummary(
                created.Id, created.Number, title, description, OpenStatusName, requesterUserId));
        }
        catch (TicketForbiddenException)
        {
            _logger.LogWarning("Database denied ticket creation for user {ActorUserId}", actorUserId);
            return CreateTicketResult.NotAllowed;
        }
        catch (RequesterNotFoundException)
        {
            _logger.LogWarning("Ticket rejected for user {ActorUserId}: requester {RequesterUserId} not found", actorUserId, requesterUserId);
            return CreateTicketResult.UnknownRequester;
        }
    }
}