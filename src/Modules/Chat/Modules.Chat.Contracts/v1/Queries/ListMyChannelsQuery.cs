using System.Collections.ObjectModel;
using GhaylShield.Modules.Chat.Contracts.v1.DTOs;
using Mediator;

namespace GhaylShield.Modules.Chat.Contracts.v1.Queries;

public sealed record ListMyChannelsQuery(int Page = 1, int PageSize = 50)
    : IQuery<ReadOnlyCollection<ChannelDto>>;
