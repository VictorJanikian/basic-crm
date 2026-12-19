using BasicCrm.Entities;

namespace BasicCrm.Service.Interactions;

public record StageTransitionDto(
    int Id,
    int? FromStageId,
    string? FromStageName,
    int? ToStageId,
    string ToStageName,
    DateTime At,
    int? InteractionId);

public record ContactHistoryDto(
    IReadOnlyList<InteractionDto> Interactions,
    IReadOnlyList<StageTransitionDto> Transitions);

public record RecentInteractionDto(
    int Id,
    int ContactId,
    string ContactName,
    int StageId,
    InteractionChannel Channel,
    DateTime OccurredAt,
    string? Summary,
    MessageSender? LastSender,
    string? LastText,
    int MessageCount);
