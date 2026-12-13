using GhaylShield.Framework.Core.Domain;
using GhaylShield.Modules.Chat.Contracts.v1.DTOs;

namespace GhaylShield.Modules.Chat.Domain.Events;

public sealed record ChannelCreatedDomainEvent(
    Guid ChannelId,
    ChannelType Type,
    string? Name,
    string CreatedByUserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
