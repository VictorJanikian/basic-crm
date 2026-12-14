namespace BasicCrm.Entities;

public class Message
{
    public int Id { get; set; }
    public int InteractionId { get; set; }
    public MessageSender Sender { get; set; }
    public DateTime? SentAt { get; set; }
    public required string Text { get; set; }
    public int Order { get; set; }

    public Interaction? Interaction { get; set; }
}
