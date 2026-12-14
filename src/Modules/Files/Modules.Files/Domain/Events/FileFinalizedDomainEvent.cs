using GhaylShield.Framework.Core.Domain;
using GhaylShield.Modules.Files.Contracts.v1.DTOs;

namespace GhaylShield.Modules.Files.Domain.Events;

public sealed record FileFinalizedDomainEvent(
    Guid FileAssetId,
    string OwnerType,
    Guid? OwnerId,
    FileAssetStatus FinalStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
