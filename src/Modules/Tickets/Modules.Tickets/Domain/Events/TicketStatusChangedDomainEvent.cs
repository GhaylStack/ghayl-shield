using GhaylShield.Framework.Core.Domain;
using GhaylShield.Modules.Tickets.Contracts.Dtos;

namespace GhaylShield.Modules.Tickets.Domain.Events;

public sealed record TicketStatusChangedDomainEvent(
    Guid TicketId,
    TicketStatus PreviousStatus,
    TicketStatus NewStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
