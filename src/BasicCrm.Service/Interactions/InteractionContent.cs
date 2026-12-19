using BasicCrm.Entities;
using BasicCrm.Service.Common;

namespace BasicCrm.Service.Interactions;

internal static class InteractionContent
{
    public const int MaxRawTextLength = 500_000;

    public static Interaction Create(int contactId, CreateInteractionRequest request, DateTime utcNow, DateTime localNow)
    {
        var interaction = new Interaction
        {
            ContactId = contactId,
            RawText = OptionalText.Normalize(request.RawText, "Conversa", MaxRawTextLength),
            OccurredAt = localNow,
            CreatedAt = utcNow,
        };
        Apply(interaction, request.Channel, request.OccurredAt, request.Summary, request.Messages);
        return interaction;
    }

    public static void Apply(
        Interaction interaction,
        InteractionChannel channel,
        DateTime? occurredAt,
        string? summary,
        IReadOnlyList<MessageInput>? messages)
    {
        var newMessages = (messages ?? []).Select(ToMessage).ToList();

        interaction.Channel = channel;
        interaction.Summary = OptionalText.Normalize(summary, "Resumo", 1000);
        interaction.OccurredAt = occurredAt ?? newMessages.FirstOrDefault(m => m.SentAt is not null)?.SentAt ?? interaction.OccurredAt;
        interaction.Messages.Clear();
        interaction.Messages.AddRange(newMessages);

        if (newMessages.Count == 0 && interaction.Summary is null && interaction.RawText is null)
            throw new BusinessRuleException("Cole uma conversa ou escreva um resumo para registrar a interação.");
    }

    private static Message ToMessage(MessageInput input, int index) => new()
    {
        Sender = input.Sender ?? throw new BusinessRuleException("Indique quem enviou cada mensagem antes de salvar."),
        SentAt = input.SentAt,
        Text = RequiredText.Normalize(input.Text, "Texto da mensagem", 20_000),
        Order = index + 1,
    };
}
