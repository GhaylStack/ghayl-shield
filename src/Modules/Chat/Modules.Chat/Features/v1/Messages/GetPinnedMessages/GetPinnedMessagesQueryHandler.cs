using System.Collections.ObjectModel;
using GhaylShield.Framework.Core.Context;
using GhaylShield.Framework.Core.Exceptions;
using GhaylShield.Modules.Chat.Contracts.v1.DTOs;
using GhaylShield.Modules.Chat.Contracts.v1.Queries;
using GhaylShield.Modules.Chat.Data;
using GhaylShield.Modules.Chat.Features.v1.Internal;
using GhaylShield.Modules.Chat.Localization;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace GhaylShield.Modules.Chat.Features.v1.Messages.GetPinnedMessages;

public sealed class GetPinnedMessagesQueryHandler(
    ChatDbContext db,
    ICurrentUser currentUser,
    IMediator mediator)
    : IQueryHandler<GetPinnedMessagesQuery, ReadOnlyCollection<MessageDto>>
{
    public async ValueTask<ReadOnlyCollection<MessageDto>> Handle(
        GetPinnedMessagesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var userId = currentUser.GetUserId();
        if (userId == Guid.Empty) throw new UnauthorizedException("no current user").Localized("Error.NoCurrentUser");
        var currentUserId = userId.ToString();

        var channel = await db.Channels.FirstOrDefaultAsync(c => c.Id == query.ChannelId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Channel not found.").Localized<ChatResources>("Chat.ChannelNotFound");
        channel.RequireMember(currentUserId);

        var rows = await db.Messages
            .Where(m => m.ChannelId == query.ChannelId && m.IsPinned)
            .OrderByDescending(m => m.PinnedAtUtc)
            .Include(m => m.Attachments)
            .Include(m => m.Mentions)
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var dtos = rows.Select(m => m.ToDto()).ToList();
        var resolved = await ChatAttachmentUrls.ResolveAsync(dtos, mediator, cancellationToken).ConfigureAwait(false);
        return resolved.AsReadOnly();
    }
}
