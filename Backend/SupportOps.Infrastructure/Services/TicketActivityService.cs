using Microsoft.EntityFrameworkCore;
using SupportOps.Application.DTOs.Tickets;
using SupportOps.Application.Interfaces;
using SupportOps.Domain.Entities;
using SupportOps.Domain.Enums;
using SupportOps.Infrastructure.Data;
using SupportOps.Infrastructure.Identity;

namespace SupportOps.Infrastructure.Services;

public class TicketActivityService : ITicketActivityService
{
    private readonly SupportOpsDbContext _dbContext;
    private readonly ICurrentOrganizationContext _organizationContext;

    public TicketActivityService(
        SupportOpsDbContext dbContext,
        ICurrentOrganizationContext organizationContext)
    {
        _dbContext = dbContext;
        _organizationContext = organizationContext;
    }

    public async Task RecordActivityAsync(
        int ticketId,
        string activityType,
        int changedByUserId,
        string? fieldName = null,
        string? oldValue = null,
        string? newValue = null,
        string? comment = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(activityType))
        {
            throw new ArgumentException(
                "Activity type is required.",
                nameof(activityType));
        }

        var isPlatformAdmin =
            _organizationContext.OrganizationRole == OrganizationRoles.PlatformAdmin;
        var ticketQuery = _dbContext.Tickets.AsNoTracking().Where(ticket => ticket.Id == ticketId);
        if (!isPlatformAdmin)
        {
            if (_organizationContext.OrganizationId is not int organizationId)
            {
                throw new UnauthorizedAccessException("An active organization membership is required.");
            }

            ticketQuery = ticketQuery.Where(ticket => ticket.OrganizationId == organizationId);
        }

        if (!await ticketQuery.AnyAsync(cancellationToken))
        {
            throw new UnauthorizedAccessException("Ticket is outside the active organization.");
        }

        var activity = new TicketActivity
        {
            TicketId = ticketId,
            ActivityType = activityType.Trim(),
            FieldName = fieldName,
            OldValue = oldValue,
            NewValue = newValue,
            Comment = comment,
            ChangedByUserId = changedByUserId,
            CreatedOn = DateTime.UtcNow
        };

        _dbContext.TicketActivities.Add(activity);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<TicketActivityResponse>> GetActivitiesAsync(
        int ticketId,
        CancellationToken cancellationToken = default)
    {
        var isPlatformAdmin =
            _organizationContext.OrganizationRole == OrganizationRoles.PlatformAdmin;
        if (!isPlatformAdmin && _organizationContext.OrganizationId is not int)
        {
            return [];
        }

        var query = _dbContext.TicketActivities
            .AsNoTracking()
            .Where(x => x.TicketId == ticketId);
        if (!isPlatformAdmin)
        {
            var organizationId = _organizationContext.OrganizationId!.Value;
            query = query.Where(x => x.Ticket.OrganizationId == organizationId);
        }

        var activities = await query
            .OrderByDescending(x => x.CreatedOn)
            .ToListAsync(cancellationToken);

        if (activities.Count == 0)
        {
            return [];
        }

        var userIds = activities
            .Select(x => x.ChangedByUserId)
            .Distinct()
            .ToList();

        var users = await _dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(
                u => u.Id,
                cancellationToken);

        return activities.Select(activity =>
        {
            users.TryGetValue(
                activity.ChangedByUserId,
                out ApplicationUser? user);

            var changedByName = user == null
                ? "Unknown User"
                : $"{user.FirstName} {user.LastName}".Trim();

            if (string.IsNullOrWhiteSpace(changedByName))
            {
                changedByName = user?.Email ?? "Unknown User";
            }

            return new TicketActivityResponse
            {
                Id = activity.Id,
                TicketId = activity.TicketId,
                ActivityType = activity.ActivityType,
                FieldName = activity.FieldName,
                OldValue = activity.OldValue,
                NewValue = activity.NewValue,
                Comment = activity.Comment,
                ChangedByUserId = activity.ChangedByUserId,
                ChangedByName = changedByName,
                CreatedOn = activity.CreatedOn
            };
        }).ToList();
    }
}