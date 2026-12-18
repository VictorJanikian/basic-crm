using BasicCrm.Entities;

namespace BasicCrm.Service.ChatParsing;

public record ParsedConversation(
    ConversationFormat Format,
    string? ProfileName,
    IReadOnlyList<ParsedMessage> Messages,
    IReadOnlyList<string> SenderNames,
    IReadOnlyList<string> Warnings);

/// <summary><see cref="Sender"/> nulo significa que o usuário precisa indicar o lado do balão.</summary>
public record ParsedMessage(MessageSender? Sender, string? SenderName, DateTime? SentAt, string Text);
