using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.Tickets;

public sealed class CreateTicketNoteRequest
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Note { get; set; } = string.Empty;

    [Required]
    public string Visibility { get; set; } = "Public";
}
