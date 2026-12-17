namespace SupportOps.Domain.Entities;

public sealed class OrganizationSetting
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public DateTimeOffset UpdatedOn { get; set; } = DateTimeOffset.UtcNow;
}
