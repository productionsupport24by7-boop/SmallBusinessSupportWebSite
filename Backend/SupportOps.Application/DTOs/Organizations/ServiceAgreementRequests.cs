using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.Organizations;

public sealed class SaveServiceAgreementRequest
{
    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    public DateTimeOffset EffectiveFrom { get; set; }

    public DateTimeOffset? EffectiveTo { get; set; }

    [Required, RegularExpression("^(Draft|Active|Expired|Cancelled)$")]
    public string Status { get; set; } = "Draft";

    [Required, StringLength(1000)]
    public string SupportHours { get; set; } = string.Empty;
}
