using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.Organizations;

public sealed class SetOrganizationSettingRequest
{
    [Required, StringLength(100)]
    public string SettingKey { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string SettingValue { get; set; } = string.Empty;
}
