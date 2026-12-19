namespace SupportOps.Application.Interfaces;

public interface ITicketAttachmentStorage
{
    Task<string> SaveAsync(string fileExtension, byte[] content, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}
