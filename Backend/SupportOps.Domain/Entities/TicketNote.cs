namespace SupportOps.Domain.Entities;

public class TicketNote
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public string Note { get; set; } = string.Empty;

    public string Visibility { get; set; } = "Public";

    public int CreatedByUserId { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    public Ticket Ticket { get; set; } = null!;
}
