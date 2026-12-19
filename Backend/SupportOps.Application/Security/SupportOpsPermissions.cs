namespace SupportOps.Application.Security;

public static class SupportOpsPermissions
{
    public const string UsersManage = "Users.Manage";
    public const string OrganizationsManage = "Organizations.Manage";
    public const string TicketsCreate = "Tickets.Create";
    public const string TicketsReadOwn = "Tickets.Read.Own";
    public const string TicketsReadOrganization = "Tickets.Read.Organization";
    public const string TicketsAssign = "Tickets.Assign";
    public const string TicketsUpdate = "Tickets.Update";
    public const string NotesCreatePublic = "Notes.Create.Public";
    public const string NotesCreateInternal = "Notes.Create.Internal";
    public const string AttachmentsUpload = "Attachments.Upload";
    public const string AttachmentsDownload = "Attachments.Download";
    public const string ReportsView = "Reports.View";
}
