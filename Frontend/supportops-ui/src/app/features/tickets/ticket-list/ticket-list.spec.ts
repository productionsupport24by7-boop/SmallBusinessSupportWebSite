import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TicketList } from './ticket-list';
import { TicketService } from '../../../core/services/ticket.service';
import { AuthService } from '../../../core/services/auth';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { Ticket } from '../../../core/models/ticket';
import { TicketQueueRequest, TicketQueueResult } from '../../../core/models/ticket-queue';
import { vi } from 'vitest';

describe('TicketList', () => {
  let component: TicketList;
  let fixture: ComponentFixture<TicketList>;
  let getQueue: ReturnType<typeof vi.fn>;

  beforeEach(async () => {
    const emptyQueue: TicketQueueResult = {
      items: [],
      pageNumber: 1,
      pageSize: 20,
      totalCount: 0,
      totalPages: 0,
    };
    getQueue = vi.fn((_request: TicketQueueRequest) => of(emptyQueue));

    await TestBed.configureTestingModule({
      imports: [TicketList],
      providers: [
        {
          provide: TicketService,
          useValue: {
            getQueue,
            getSupportAgents: () => of([]),
          },
        },
        {
          provide: AuthService,
          useValue: { getRole: () => 'OrganizationAdmin', hasAnyRole: () => true },
        },
        { provide: Router, useValue: { navigate: () => Promise.resolve(true) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TicketList);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('requests filtered, sorted server pages with normalized query values', () => {
    component.searchTerm = '  ticket  ';
    component.statusFilter = 'Open';
    component.priorityFilter = 'Critical';
    component.categoryFilter = 'Technical';
    component.assignmentFilter = 'Unassigned';

    component.loadTickets();

    expect(getQueue).toHaveBeenLastCalledWith({
      pageNumber: 1,
      pageSize: 20,
      search: 'ticket',
      status: 'Open',
      priority: 'Critical',
      category: 'Technical',
      unassigned: true,
      sortBy: 'createdOn',
      sortDirection: 'desc',
    });
  });

  it('clears filters, restores default sorting, and reloads the first page', () => {
    component.searchTerm = 'missing';
    component.statusFilter = 'Closed';
    component.priorityFilter = 'Low';
    component.categoryFilter = 'Database';
    component.assignmentFilter = 'Assigned';
    component.pageNumber = 3;
    component.sortBy = 'priority';
    component.sortDirection = 'asc';

    component.resetFilters();

    expect(getQueue).toHaveBeenLastCalledWith({
      pageNumber: 1,
      pageSize: 20,
      sortBy: 'createdOn',
      sortDirection: 'desc',
    });
  });

  function ticket(
    id: number,
    ticketNumber: string,
    title: string,
    description: string,
    category: string,
  ): Ticket {
    return {
      id,
      ticketNumber,
      title,
      description,
      category,
      customerId: 1,
      priority: 'Medium',
      status: 'Open',
      createdOn: '2026-01-01T00:00:00Z',
      rowVersion: '',
    };
  }
});
