using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.Organizations;

public sealed class UpdateOrganizationMemberRequest
{
    [Required, StringLength(40)]
    public string OrganizationRole { get; set; } = string.Empty;
}
