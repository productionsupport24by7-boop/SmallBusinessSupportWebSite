using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.Organizations;

public sealed class CreateOrganizationRequest
{
    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(80), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(200)]
    public string? LegalName { get; set; }

    [EmailAddress, StringLength(254)]
    public string? ContactEmail { get; set; }

    [StringLength(40)]
    public string? ContactPhone { get; set; }

    [Required, StringLength(100)]
    public string TimeZone { get; set; } = "UTC";
}
