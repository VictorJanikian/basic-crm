namespace BasicCrm.Entities;

/// <summary>
/// Os nomes das etapas são copiados no momento da transição para o histórico
/// continuar legível mesmo que a etapa seja renomeada ou removida depois.
/// </summary>
public class StageTransition
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public int? FromStageId { get; set; }
    public string? FromStageName { get; set; }
    public int? ToStageId { get; set; }
    public required string ToStageName { get; set; }
    public DateTime At { get; set; }
    public int? InteractionId { get; set; }

    public Contact? Contact { get; set; }
    public PipelineStage? FromStage { get; set; }
    public PipelineStage? ToStage { get; set; }
    public Interaction? Interaction { get; set; }
}
