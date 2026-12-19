using System.ComponentModel.DataAnnotations;

namespace SupportOps.Application.DTOs.Organizations;

public sealed class CreateCustomerInvitationRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;
}

public sealed class AcceptCustomerInvitationRequest
{
    [Required, StringLength(128, MinimumLength = 32)]
    public string Token { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}
