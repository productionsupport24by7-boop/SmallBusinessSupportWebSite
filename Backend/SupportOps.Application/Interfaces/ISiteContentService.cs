using SupportOps.Application.DTOs.SiteContent;

namespace SupportOps.Application.Interfaces;

public interface ISiteContentService
{
    Task<IReadOnlyList<SitePageResponse>> GetPublishedPagesAsync(CancellationToken cancellationToken);

    Task<SitePageResponse?> GetPublishedPageAsync(string slug, CancellationToken cancellationToken);

    Task<IReadOnlyList<SitePageResponse>> GetAllPagesAsync(CancellationToken cancellationToken);

    Task<SitePageResponse?> GetPageByIdAsync(int id, CancellationToken cancellationToken);

    Task<SitePageResponse> CreatePageAsync(
        CreateSitePageRequest request,
        CancellationToken cancellationToken);

    Task<SitePageResponse?> UpdatePageAsync(
        int id,
        UpdateSitePageRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeletePageAsync(int id, CancellationToken cancellationToken);
}
