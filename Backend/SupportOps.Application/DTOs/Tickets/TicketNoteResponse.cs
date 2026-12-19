namespace SupportOps.Application.DTOs.Tickets;

public sealed class TicketNoteResponse
{
    public int Id { get; set; }

    public string Note { get; set; } = string.Empty;

    public string Visibility { get; set; } = string.Empty;

    public int CreatedByUserId { get; set; }

    public string CreatedByName { get; set; } = string.Empty;

    public DateTime CreatedOn { get; set; }
}
