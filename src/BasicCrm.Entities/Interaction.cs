namespace BasicCrm.Entities;

/// <summary>
/// <see cref="OccurredAt"/> guarda o horário local de parede, como aparece na conversa,
/// diferente dos carimbos de sistema, que são UTC.
/// </summary>
public class Interaction
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public InteractionChannel Channel { get; set; }
    public DateTime OccurredAt { get; set; }
    public string? Summary { get; set; }
    public string? RawText { get; set; }
    public DateTime CreatedAt { get; set; }

    public Contact? Contact { get; set; }
    public List<Message> Messages { get; set; } = [];
}
