using GhaylShield.Modules.Tickets.Sla;
using GhaylShield.Framework.Core.Exceptions;
using GhaylShield.Modules.Tickets.Contracts.v1.Tickets;
using GhaylShield.Modules.Tickets.Localization;
using GhaylShield.Modules.Tickets.Data;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylShield.Modules.Tickets.Features.v1.Tickets.CloseTicket;

public sealed class CloseTicketCommandHandler(TicketsDbContext dbContext, TicketServiceLevels sla)
    : ICommandHandler<CloseTicketCommand, Guid>
{
    public async ValueTask<Guid> Handle(CloseTicketCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        await using var tx = await sla.LockAsync(cancellationToken).ConfigureAwait(false);
        var visible = await sla.VisibleAsync(cancellationToken).ConfigureAwait(false);
        var ticket = await visible
            .FirstOrDefaultAsync(t => t.Id == command.TicketId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Ticket {command.TicketId} not found.")
                .Localized<TicketsResources>("Tickets.TicketNotFound", command.TicketId);

        ticket.Close();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        return ticket.Id;
    }
}
