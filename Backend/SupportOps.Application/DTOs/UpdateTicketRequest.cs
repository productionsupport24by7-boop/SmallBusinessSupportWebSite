namespace SupportOps.Application.DTOs.Tickets;

public class UpdateTicketRequest
{
    public string? Title { get; set; }

    public string? Description { get; set; }

    public string? Priority { get; set; }

    public string? Status { get; set; }

    public string? Category { get; set; }

    public int? AssignedToUserId { get; set; }
    public string? ResolutionDescription { get; set;  }

    public byte[]? RowVersion { get; set; }
}