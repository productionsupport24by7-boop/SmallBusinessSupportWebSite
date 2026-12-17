using SupportOps.Domain.Entities;
using SupportOps.Application.DTOs.Tickets;

namespace SupportOps.Application.Interfaces;

public interface ITicketRepository
{
    Task<Ticket> CreateAsync(Ticket ticket);

    Task<List<Ticket>> GetAllAsync();

    Task<Ticket?> GetByIdAsync(int id);

    Task<bool> DeleteAsync(int id);

    // Task<bool> CheckUserTicketsAsync(int customerId);
    Task<List<Ticket>> GetCustomerTicketsAsync(int customerId);
    Task<List<Ticket>> GetResponsibleTicketsAsync(int agentId);
    Task<PagedResult<Ticket>> GetQueueAsync(
        TicketQueueRequest request,
        int userId,
        string role);
    Task<bool> UpdateAsync(Ticket ticket, byte[] expectedRowVersion);
}