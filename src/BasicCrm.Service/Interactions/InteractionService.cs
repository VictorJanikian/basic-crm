using BasicCrm.Entities;
using BasicCrm.Service.Abstractions;
using BasicCrm.Service.ChatParsing;
using BasicCrm.Service.Common;
using BasicCrm.Service.Settings;
using Microsoft.EntityFrameworkCore;

namespace BasicCrm.Service.Interactions;

public class InteractionService(ICrmDbContext db, SettingsService settings, IClock clock)
{
    private const int RecentLimit = 100;
    private const int ExcerptLength = 300;

    public async Task<ConversationPreviewDto> PreviewAsync(PreviewConversationRequest request, CancellationToken cancellationToken = default)
    {
        var text = RequiredText.Normalize(request.Text, "Conversa", InteractionContent.MaxRawTextLength);
        var profiles = await db.ParserProfiles.AsNoTracking().ToListAsync(cancellationToken);
        var myNames = await settings.GetMyNamesAsync(cancellationToken);

        var conversation = ConversationParser.Parse(text, profiles, myNames.Names, clock.LocalNow);
        return new ConversationPreviewDto(
            conversation.Format, conversation.ProfileName, SuggestChannel(conversation.Format), conversation.Messages, conversation.SenderNames, conversation.Warnings);
    }

    public async Task<IReadOnlyList<InteractionDto>> ListAsync(int projectId, int contactId, CancellationToken cancellationToken = default)
    {
        await EnsureContactExistsAsync(projectId, contactId, cancellationToken);
        var interactions = await db.Interactions
            .AsNoTracking()
            .Include(i => i.Messages)
            .Where(i => i.ContactId == contactId)
            .OrderByDescending(i => i.OccurredAt)
            .ThenByDescending(i => i.Id)
            .ToListAsync(cancellationToken);
        return interactions.Select(InteractionDto.From).ToList();
    }

    public async Task<ContactHistoryDto> GetHistoryAsync(int projectId, int contactId, CancellationToken cancellationToken = default)
    {
        var interactions = await ListAsync(projectId, contactId, cancellationToken);
        var transitions = await db.StageTransitions
            .Where(t => t.ContactId == contactId)
            .OrderByDescending(t => t.At)
            .ThenByDescending(t => t.Id)
            .Select(t => new StageTransitionDto(t.Id, t.FromStageId, t.FromStageName, t.ToStageId, t.ToStageName, t.At, t.InteractionId))
            .ToListAsync(cancellationToken);
        return new ContactHistoryDto(interactions, transitions);
    }

    public async Task<IReadOnlyList<RecentInteractionDto>> ListRecentAsync(int projectId, CancellationToken cancellationToken = default)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
            throw new NotFoundException("Projeto não encontrado.");

        var recent = await db.Interactions
            .Where(i => i.Contact!.ProjectId == projectId)
            .OrderByDescending(i => i.OccurredAt)
            .ThenByDescending(i => i.Id)
            .Take(RecentLimit)
            .Select(i => new
            {
                Interaction = i,
                i.Contact!.Name,
                i.Contact.StageId,
                LastMessage = i.Messages.OrderByDescending(m => m.Order).FirstOrDefault(),
                MessageCount = i.Messages.Count,
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return recent
            .Select(r => new RecentInteractionDto(
                r.Interaction.Id, r.Interaction.ContactId, r.Name, r.StageId, r.Interaction.Channel, r.Interaction.OccurredAt,
                r.Interaction.Summary, r.LastMessage?.Sender, Excerpt(r.LastMessage?.Text ?? r.Interaction.RawText), r.MessageCount))
            .ToList();
    }

    private static string? Excerpt(string? text) =>
        text is { Length: > ExcerptLength } ? text[..ExcerptLength] : text;

    public async Task<InteractionDto> CreateAsync(int projectId, int contactId, CreateInteractionRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureContactExistsAsync(projectId, contactId, cancellationToken);
        var interaction = InteractionContent.Create(contactId, request, clock.UtcNow, clock.LocalNow);
        db.Interactions.Add(interaction);
        await db.SaveChangesAsync(cancellationToken);
        return InteractionDto.From(interaction);
    }

    public async Task<InteractionDto> UpdateAsync(
        int projectId, int contactId, int interactionId, UpdateInteractionRequest request, CancellationToken cancellationToken = default)
    {
        var interaction = await FindAsync(projectId, contactId, interactionId, cancellationToken);
        InteractionContent.Apply(interaction, request.Channel, request.OccurredAt, request.Summary, request.Messages);
        await db.SaveChangesAsync(cancellationToken);
        return InteractionDto.From(interaction);
    }

    public async Task DeleteAsync(int projectId, int contactId, int interactionId, CancellationToken cancellationToken = default)
    {
        db.Interactions.Remove(await FindAsync(projectId, contactId, interactionId, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static InteractionChannel? SuggestChannel(ConversationFormat format) => format switch
    {
        ConversationFormat.WhatsApp => InteractionChannel.WhatsApp,
        ConversationFormat.InstagramWeb => InteractionChannel.Instagram,
        _ => null,
    };

    private async Task<Interaction> FindAsync(int projectId, int contactId, int interactionId, CancellationToken cancellationToken) =>
        await db.Interactions
            .Include(i => i.Messages)
            .SingleOrDefaultAsync(
                i => i.Id == interactionId && i.ContactId == contactId && i.Contact!.ProjectId == projectId, cancellationToken)
        ?? throw new NotFoundException("Interação não encontrada.");

    private async Task EnsureContactExistsAsync(int projectId, int contactId, CancellationToken cancellationToken)
    {
        if (!await db.Contacts.AnyAsync(c => c.Id == contactId && c.ProjectId == projectId, cancellationToken))
            throw new NotFoundException("Contato não encontrado.");
    }
}
