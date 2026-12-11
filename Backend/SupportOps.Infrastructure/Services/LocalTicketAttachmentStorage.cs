using SupportOps.Application.Interfaces;

namespace SupportOps.Infrastructure.Services;

public sealed class LocalTicketAttachmentStorage : ITicketAttachmentStorage
{
    private readonly string _storageRoot;

    public LocalTicketAttachmentStorage(string storagePath, string? webRootPath)
    {
        _storageRoot = Path.GetFullPath(storagePath);
        var webRoot = Path.GetFullPath(webRootPath ?? Path.Combine(AppContext.BaseDirectory, "wwwroot"));
        var webRootPrefix = Path.EndsInDirectorySeparator(webRoot) ? webRoot : webRoot + Path.DirectorySeparatorChar;
        if (_storageRoot.StartsWith(webRootPrefix, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(_storageRoot, webRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Ticket attachment storage must be outside the public web root.");
        }

        Directory.CreateDirectory(_storageRoot);
    }

    public async Task<string> SaveAsync(string fileExtension, byte[] content, CancellationToken cancellationToken)
    {
        var storageKey = $"{Guid.NewGuid():N}{fileExtension}";
        var path = GetPath(storageKey);

        await using var file = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        try
        {
            await file.WriteAsync(content, cancellationToken);
        }
        catch
        {
            file.Close();
            File.Delete(path);
            throw;
        }

        return storageKey;
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream file = new FileStream(
            GetPath(storageKey),
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);
        return Task.FromResult(file);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(storageKey);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string GetPath(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) ||
            !string.Equals(Path.GetFileName(storageKey), storageKey, StringComparison.Ordinal))
        {
            throw new ArgumentException("Invalid attachment storage key.", nameof(storageKey));
        }

        return Path.Combine(_storageRoot, storageKey);
    }
}
