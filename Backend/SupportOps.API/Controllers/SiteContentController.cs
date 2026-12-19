using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportOps.Application.DTOs.SiteContent;
using SupportOps.Application.Interfaces;
using SupportOps.Application.Security;

namespace SupportOps.API.Controllers;

/// <summary>Reads public site pages and manages their content for administrators.</summary>
[ApiController]
[Route("api/site-content")]
public sealed class SiteContentController(ISiteContentService siteContentService) : ControllerBase
{
    /// <summary>Lists all published pages available for public navigation.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<SitePageResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SitePageResponse>>> GetPublishedPages(
        CancellationToken cancellationToken)
    {
        return Ok(await siteContentService.GetPublishedPagesAsync(cancellationToken));
    }

    /// <summary>Gets one published page and its published sections by URL slug.</summary>
    [HttpGet("{slug}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SitePageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SitePageResponse>> GetPublishedPage(
        string slug,
        CancellationToken cancellationToken)
    {
        var page = await siteContentService.GetPublishedPageAsync(slug, cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    /// <summary>Lists all pages, including drafts, for the Admin CMS.</summary>
    [HttpGet("admin")]
    [Authorize(Policy = SupportOpsPermissions.UsersManage)]
    [ProducesResponseType(typeof(IReadOnlyList<SitePageResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<SitePageResponse>>> GetAllPages(
        CancellationToken cancellationToken)
    {
        return Ok(await siteContentService.GetAllPagesAsync(cancellationToken));
    }

    /// <summary>Gets one page, including drafts, for the Admin CMS.</summary>
    [HttpGet("admin/{id:int}")]
    [Authorize(Policy = SupportOpsPermissions.UsersManage)]
    [ProducesResponseType(typeof(SitePageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SitePageResponse>> GetPageById(
        int id,
        CancellationToken cancellationToken)
    {
        var page = await siteContentService.GetPageByIdAsync(id, cancellationToken);
        return page is null ? NotFound() : Ok(page);
    }

    /// <summary>Creates a page and its content sections.</summary>
    [HttpPost]
    [Authorize(Policy = SupportOpsPermissions.UsersManage)]
    [ProducesResponseType(typeof(SitePageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SitePageResponse>> CreatePage(
        [FromBody] CreateSitePageRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var page = await siteContentService.CreatePageAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetPageById), new { id = page.Id }, page);
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["content"] = [exception.Message]
            }));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Page URL conflict",
                Detail = exception.Message
            });
        }
    }

    /// <summary>Replaces page content and its ordered sections.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = SupportOpsPermissions.UsersManage)]
    [ProducesResponseType(typeof(SitePageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SitePageResponse>> UpdatePage(
        int id,
        [FromBody] UpdateSitePageRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var page = await siteContentService.UpdatePageAsync(id, request, cancellationToken);
            return page is null ? NotFound() : Ok(page);
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["content"] = [exception.Message]
            }));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Page URL conflict",
                Detail = exception.Message
            });
        }
    }

    /// <summary>Deletes a page and its sections.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = SupportOpsPermissions.UsersManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePage(int id, CancellationToken cancellationToken)
    {
        try
        {
            return await siteContentService.DeletePageAsync(id, cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (ArgumentException exception)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["content"] = [exception.Message]
            }));
        }
    }
}
