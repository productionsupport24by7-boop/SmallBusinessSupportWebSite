import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { HttpErrorResponse } from '@angular/common/http';
import { Subscription } from 'rxjs';

import { TicketService } from '../../../core/services/ticket.service';
import { Ticket } from '../../../core/models/ticket';
import { TicketQueueRequest } from '../../../core/models/ticket-queue';
import { AuthService } from '../../../core/services/auth';

import { SupportAgent } from '../../../core/models/isupport-agent';

@Component({
  selector: 'app-ticket-list',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './ticket-list.html',
  styleUrl: './ticket-list.css',
})
export class TicketList implements OnDestroy, OnInit {
  private readonly ticketService = inject(TicketService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly lastvisitedcomp = 'home';
  private ticketRequest: Subscription | null = null;

  tickets: Ticket[] = [];
  supportAgents: SupportAgent[] = [];
  selectedAgentIds: Record<number, number | null> = {};
  agentsLoading = signal(false);
  assigningTicketId = signal<number | null>(null);
  loading = signal(false);
  errorMessage = '';
  assignmentError = '';
  assignmentSuccess = '';
  searchTerm = '';
  statusFilter = 'All';
  priorityFilter = 'All';
  categoryFilter = 'All';
  assignmentFilter = 'All';
  pageNumber = 1;
  readonly pageSize = 20;
  totalCount = 0;
  totalPages = 0;
  sortBy: TicketQueueRequest['sortBy'] = 'createdOn';
  sortDirection: TicketQueueRequest['sortDirection'] = 'desc';

  get filteredTickets(): Ticket[] {
    return this.tickets;
  }

  get hasActiveFilters(): boolean {
    return this.searchTerm.trim().length > 0 ||
      this.statusFilter !== 'All' ||
      this.priorityFilter !== 'All' ||
      this.categoryFilter !== 'All' ||
      this.assignmentFilter !== 'All';
  }

  get isAdmin(): boolean {
    return this.authService.hasAnyRole(['OrganizationAdmin', 'SupportLead']);
  }

  setStatusFilter(status: string): void {
    this.statusFilter = this.statusFilter === status ? 'All' : status;
    this.loadFirstPage();
  }

  resetFilters(): void {
    this.searchTerm = '';
    this.statusFilter = 'All';
    this.priorityFilter = 'All';
    this.categoryFilter = 'All';
    this.assignmentFilter = 'All';
    this.sortBy = 'createdOn';
    this.sortDirection = 'desc';
    this.loadFirstPage();
  }

  onSearchChange(event: Event): void {
    this.searchTerm = (event.currentTarget as HTMLInputElement).value;
    this.loadFirstPage();
  }

  onFilterChange(filter: 'status' | 'priority' | 'category' | 'assignment', event: Event): void {
    const value = (event.currentTarget as HTMLSelectElement).value;
    switch (filter) {
      case 'status':
        this.statusFilter = value;
        break;
      case 'priority':
        this.priorityFilter = value;
        break;
      case 'category':
        this.categoryFilter = value;
        break;
      case 'assignment':
        this.assignmentFilter = value;
        break;
    }
    this.loadFirstPage();
  }

  onSortChange(event: Event, field: 'sortBy' | 'sortDirection'): void {
    const value = (event.currentTarget as HTMLSelectElement).value;
    if (field === 'sortBy') {
      this.sortBy = value as TicketQueueRequest['sortBy'];
    } else {
      this.sortDirection = value as TicketQueueRequest['sortDirection'];
    }
    this.loadFirstPage();
  }

  goToPage(pageNumber: number): void {
    if (pageNumber < 1 || pageNumber > this.totalPages || pageNumber === this.pageNumber) {
      return;
    }
    this.pageNumber = pageNumber;
    this.loadTickets();
  }

  private loadFirstPage(): void {
    this.pageNumber = 1;
    this.loadTickets();
  }

  private getQueueRequest(): TicketQueueRequest {
    const request: TicketQueueRequest = {
      pageNumber: this.pageNumber,
      pageSize: this.pageSize,
      sortBy: this.sortBy,
      sortDirection: this.sortDirection,
    };

    if (this.searchTerm.trim()) request.search = this.searchTerm.trim();
    if (this.statusFilter !== 'All') request.status = this.statusFilter;
    if (this.priorityFilter !== 'All') request.priority = this.priorityFilter;
    if (this.categoryFilter !== 'All') request.category = this.categoryFilter;
    if (this.assignmentFilter === 'Assigned') request.assigned = true;
    if (this.assignmentFilter === 'Unassigned') request.unassigned = true;

    return request;
  }

  ngOnInit(): void {
    sessionStorage.setItem(this.lastvisitedcomp, 'ticket-list');
    this.loadTickets();
    if (this.isAdmin) {
      this.loadSupportAgents();
    }
  }

  loadTickets(): void {
    this.ticketRequest?.unsubscribe();
    this.loading.set(true);
    this.errorMessage = '';

    this.ticketRequest = this.ticketService
      .getQueue(this.getQueueRequest())
      .pipe(
        finalize(() => this.loading.set(false)),
      )
      .subscribe({
        next: (response) => {
          this.tickets = response.items;
          this.pageNumber = response.pageNumber;
          this.totalCount = response.totalCount;
          this.totalPages = response.totalPages;
          this.selectedAgentIds = {};

          for (const ticket of this.tickets) {
            this.selectedAgentIds[ticket.id] = ticket.assignedToUserId ?? null;
          }
        },
        error: (error: HttpErrorResponse) => {
          console.error('Ticket API error:', error);

          this.tickets = [];
          this.totalCount = 0;
          this.totalPages = 0;

          if (error.status === 401) {
            this.errorMessage = 'Your session has expired. Please log in again.';
          } else if (error.status === 403) {
            this.errorMessage = 'You are not authorized to view these tickets.';
          } else if (error.status === 0) {
            this.errorMessage = 'Unable to connect to the support service.';
          } else {
            this.errorMessage = 'Unable to load your tickets. Please try again.';
          }
        },
      });
  }

  ngOnDestroy(): void {
    this.ticketRequest?.unsubscribe();
  }
  loadSupportAgents(): void {
    this.agentsLoading.set(true);

    this.ticketService
      .getSupportAgents()
      .pipe(finalize(() => this.agentsLoading.set(false)))
      .subscribe({
        next: (response) => {
          this.supportAgents = Array.isArray(response) ? response : [];
        },
        error: (error: HttpErrorResponse) => {
          console.error('Unable to load Support Agents:', error);
          this.assignmentError = 'Unable to load Support Agents. Please refresh the page.';
        },
      });
  }

  onAgentSelectionChange(ticketId: number, event: Event): void {
    const select = event.target as HTMLSelectElement;
    const agentId = Number(select.value);

    this.selectedAgentIds[ticketId] = agentId > 0 ? agentId : null;

    this.assignmentError = '';
    this.assignmentSuccess = '';
  }

  isAssignDisabled(ticket: Ticket): boolean {
    const selectedAgentId = this.selectedAgentIds[ticket.id];

    return (
      !selectedAgentId ||
      ticket.rowVersion == null ||
      selectedAgentId === (ticket.assignedToUserId ?? null) ||
      this.assigningTicketId() === ticket.id
    );
  }

  assignTicket(ticket: Ticket): void {
    const agentId = this.selectedAgentIds[ticket.id];

    if (!agentId) {
      this.assignmentError = 'Please select a Support Agent.';
      return;
    }

    this.assignmentError = '';
    this.assignmentSuccess = '';
    this.assigningTicketId.set(ticket.id);

    this.ticketService
      .assignTicket(ticket.id, agentId, ticket.rowVersion)
      .pipe(finalize(() => this.assigningTicketId.set(null)))
      .subscribe({
        next: () => {
          const agent = this.supportAgents.find((item) => item.id === agentId);

          this.assignmentSuccess =
            `Ticket ${ticket.ticketNumber} assigned to ` +
            `${agent?.firstName ?? ''} ${agent?.lastName ?? ''}.`;
          this.loadTickets();
        },
        error: (error: HttpErrorResponse) => {
          console.error('Ticket assignment failed:', error);

          if (error.status === 401) {
            this.assignmentError = 'Your session has expired. Please log in again.';
          } else if (error.status === 403) {
            this.assignmentError = 'You are not authorized to assign tickets.';
          } else if (error.status === 409) {
            this.assignmentError =
              'This ticket changed while you were assigning it. The latest ticket data has been loaded.';
            this.loadTickets();
          } else {
            this.assignmentError =
              error.error?.message || 'Unable to assign ticket. Please try again.';
          }
        },
      });
  }

  getAgentName(agentId?: number | null): string {
    if (!agentId) {
      return 'Unassigned';
    }

    const agent = this.supportAgents.find((item) => item.id === agentId);

    return agent ? `${agent.firstName} ${agent.lastName}` : 'Assigned Agent';
  }

  viewDetails(ticket: Ticket): void {
    void this.router.navigate(['/tickets', ticket.id]);
  }

  createTicket(): void {
    void this.router.navigate(['/customer/tickets/create']);
  }
}
