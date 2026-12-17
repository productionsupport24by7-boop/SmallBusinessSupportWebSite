
namespace SupportOps.Domain.Entities;

public class Ticket
{
    public int Id { get; set; }

    public string TicketNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public int? OrganizationId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Priority { get; set; } = "Medium";

    public string Status { get; set; } = "Open";

    public string Category { get; set; } = "Other";

    public int? CreatedByUserId { get; set; }

    public int? UpdatedByUserId { get; set; }

    public int? ResolvedByUserId { get; set; }

    public int? AssignedToUserId { get; set; }

    // Resolution information
    public string? ResolutionDescription { get; set; }

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedOn { get; set; }

    public DateTime? ResolvedOn { get; set; }

    public byte[] RowVersion { get; set; } = [];

    // Ticket activity history
    public ICollection<TicketActivity> Activities { get; set; }
        = new List<TicketActivity>();
}
