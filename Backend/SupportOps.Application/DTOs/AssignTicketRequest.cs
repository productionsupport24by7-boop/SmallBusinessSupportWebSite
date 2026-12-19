
namespace SupportOps.Application.DTOs.Tickets;

public class AssignTicketRequest
{
    public int AssignedToUserId { get; set; }
    public byte[]? RowVersion { get; set; }
}
