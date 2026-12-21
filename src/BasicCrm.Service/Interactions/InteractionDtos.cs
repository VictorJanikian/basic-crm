using BasicCrm.Entities;
using BasicCrm.Service.ChatParsing;

namespace BasicCrm.Service.Interactions;

public record MessageDto(int Id, MessageSender Sender, DateTime? SentAt, string Text);

public record InteractionDto(
    int Id,
    int ContactId,
    InteractionChannel Channel,
    DateTime OccurredAt,
    string? Summary,
    string? RawText,
    DateTime CreatedAt,
    IReadOnlyList<MessageDto> Messages)
{
    public static InteractionDto From(Interaction interaction) => new(
        interaction.Id, interaction.ContactId, interaction.Channel, interaction.OccurredAt,
        interaction.Summary, interaction.RawText, interaction.CreatedAt,
        interaction.Messages.OrderBy(m => m.Order).Select(m => new MessageDto(m.Id, m.Sender, m.SentAt, m.Text)).ToList());
}

public record MessageInput(MessageSender? Sender, DateTime? SentAt, string Text);

public record CreateInteractionRequest(
    InteractionChannel Channel,
    DateTime? OccurredAt = null,
    string? Summary = null,
    string? RawText = null,
    IReadOnlyList<MessageInput>? Messages = null);

/// <summary>O texto original colado não faz parte da edição: ele é mantido como foi registrado.</summary>
public record UpdateInteractionRequest(
    InteractionChannel Channel,
    DateTime? OccurredAt = null,
    string? Summary = null,
    IReadOnlyList<MessageInput>? Messages = null);

public record PreviewConversationRequest(string Text);

public record ConversationPreviewDto(
    ConversationFormat Format,
    string? ProfileName,
    InteractionChannel? SuggestedChannel,
    IReadOnlyList<ParsedMessage> Messages,
    IReadOnlyList<string> SenderNames,
    IReadOnlyList<string> Warnings);
