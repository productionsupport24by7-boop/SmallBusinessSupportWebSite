using Microsoft.EntityFrameworkCore;
using SupportOps.Application.DTOs.Tickets;
using SupportOps.Application.Interfaces;
using SupportOps.Domain.Entities;
using SupportOps.Domain.Enums;
using SupportOps.Infrastructure.Data;

namespace SupportOps.Infrastructure.Repositories;

public class TicketRepository : ITicketRepository
{
    private readonly SupportOpsDbContext _context;
    private readonly ICurrentOrganizationContext _organizationContext;

    public TicketRepository(
        SupportOpsDbContext context,
        ICurrentOrganizationContext organizationContext)
    {
        _context = context;
        _organizationContext = organizationContext;
    }

    public async Task<Ticket> CreateAsync(Ticket ticket)
    {
        if (_organizationContext.OrganizationId is not int organizationId)
        {
            throw new UnauthorizedAccessException("An active organization membership is required.");
        }

        ticket.OrganizationId = organizationId;
        _context.Tickets.Add(ticket);

        await _context.SaveChangesAsync();

        return ticket;
    }

    public async Task<List<Ticket>> GetAllAsync()
    {
        return await InCurrentOrganization()
            .OrderByDescending(x => x.CreatedOn)
            .ToListAsync();
    }

    public async Task<Ticket?> GetByIdAsync(int id)
    {
        return await InCurrentOrganization()
            .FirstOrDefaultAsync(x => x.Id == id);
    }



    public async Task<bool> UpdateAsync(Ticket ticket, byte[] expectedRowVersion)
    {
        if (_organizationContext.OrganizationId is not int organizationId ||
            ticket.OrganizationId != organizationId)
        {
            return false;
        }

        _context.Tickets.Update(ticket);
        _context.Entry(ticket)
            .Property(item => item.RowVersion)
            .OriginalValue = expectedRowVersion;

        await _context.SaveChangesAsync();

        return true;
    }
    public async Task<bool> DeleteAsync(int id)
    {
        var ticket = await InCurrentOrganization()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (ticket == null)
        {
            return false;
        }

        _context.Tickets.Remove(ticket);

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<List<Ticket>> GetCustomerTicketsAsync(int customerId)
    {
        return await InCurrentOrganization()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.UpdatedOn ?? x.CreatedOn)
            .ToListAsync();
    }
    public async Task<List<Ticket>> GetResponsibleTicketsAsync(int agentId)
    {
        return await InCurrentOrganization()
            .Where(x => x.AssignedToUserId == agentId)
            .OrderByDescending(x => x.UpdatedOn ?? x.CreatedOn)
            .ToListAsync();
    }

    public async Task<PagedResult<Ticket>> GetQueueAsync(
        TicketQueueRequest request,
        int userId,
        string role)
    {
        var query = InCurrentOrganization();
        if (role == OrganizationRoles.Customer)
        {
            query = query.Where(ticket => ticket.CustomerId == userId);
        }
        else if (role == OrganizationRoles.SupportAgent)
        {
            query = query.Where(ticket => ticket.AssignedToUserId == userId);
        }
        else if (role is not OrganizationRoles.PlatformAdmin and
                 not OrganizationRoles.OrganizationAdmin and
                 not OrganizationRoles.SupportLead)
        {
            query = query.Where(_ => false);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(ticket =>
                ticket.TicketNumber.Contains(search) ||
                ticket.Title.Contains(search) ||
                ticket.Description.Contains(search) ||
                ticket.Category.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(ticket => ticket.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Priority))
        {
            query = query.Where(ticket => ticket.Priority == request.Priority);
        }

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            query = query.Where(ticket => ticket.Category == request.Category);
        }

        if (request.AssignedToUserId is int assignedToUserId)
        {
            query = query.Where(ticket => ticket.AssignedToUserId == assignedToUserId);
        }

        if (request.Assigned)
        {
            query = query.Where(ticket => ticket.AssignedToUserId != null);
        }

        if (request.Unassigned)
        {
            query = query.Where(ticket => ticket.AssignedToUserId == null);
        }

        var totalCount = await query.CountAsync();
        var descending = request.SortDirection == "desc";
        IOrderedQueryable<Ticket> ordered = request.SortBy switch
        {
            "updatedOn" => descending
                ? query.OrderByDescending(ticket => ticket.UpdatedOn)
                : query.OrderBy(ticket => ticket.UpdatedOn),
            "priority" => descending
                ? query.OrderByDescending(ticket => ticket.Priority)
                : query.OrderBy(ticket => ticket.Priority),
            "status" => descending
                ? query.OrderByDescending(ticket => ticket.Status)
                : query.OrderBy(ticket => ticket.Status),
            "ticketNumber" => descending
                ? query.OrderByDescending(ticket => ticket.TicketNumber)
                : query.OrderBy(ticket => ticket.TicketNumber),
            _ => descending
                ? query.OrderByDescending(ticket => ticket.CreatedOn)
                : query.OrderBy(ticket => ticket.CreatedOn)
        };
        var items = await ordered
            .ThenBy(ticket => ticket.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return new PagedResult<Ticket>(
            items,
            request.PageNumber,
            request.PageSize,
            totalCount,
            (totalCount + request.PageSize - 1) / request.PageSize);
    }

    private IQueryable<Ticket> InCurrentOrganization() =>
        _organizationContext.OrganizationRole == OrganizationRoles.PlatformAdmin
            ? _context.Tickets
            : _organizationContext.OrganizationId is int organizationId
            ? _context.Tickets.Where(ticket => ticket.OrganizationId == organizationId)
            : _context.Tickets.Where(_ => false);
}