using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.Tickets;

public sealed class TicketQueueRequest
{
    [Range(1, 1000000)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    [StringLength(200)]
    public string? Search { get; set; }

    [StringLength(30)]
    public string? Status { get; set; }

    [StringLength(30)]
    public string? Priority { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [Range(1, int.MaxValue)]
    public int? AssignedToUserId { get; set; }

    public bool Assigned { get; set; }

    public bool Unassigned { get; set; }

    [RegularExpression("^(createdOn|updatedOn|priority|status|ticketNumber)$")]
    public string SortBy { get; set; } = "createdOn";

    [RegularExpression("^(asc|desc)$", ErrorMessage = "SortDirection must be 'asc' or 'desc'.")]
    public string SortDirection { get; set; } = "desc";
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);
