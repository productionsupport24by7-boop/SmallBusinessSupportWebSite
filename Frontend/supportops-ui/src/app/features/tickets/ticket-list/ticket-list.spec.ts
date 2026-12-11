import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TicketList } from './ticket-list';
import { TicketService } from '../../../core/services/ticket.service';
import { AuthService } from '../../../core/services/auth';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { Ticket } from '../../../core/models/ticket';

describe('TicketList', () => {
  let component: TicketList;
  let fixture: ComponentFixture<TicketList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TicketList],
      providers: [
        {
          provide: TicketService,
          useValue: {
            getMyTickets: () => of([]),
            getSupportAgents: () => of([]),
          },
        },
        { provide: AuthService, useValue: { getRole: () => 'Admin' } },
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

  it('searches by ticket number, title, description, and category', () => {
    component.tickets = [
      ticket(1, 'INC-101', 'Email problem', 'Cannot authenticate to mailbox', 'Access'),
      ticket(2, 'INC-102', 'Database timeout', 'Query is slow', 'Database'),
    ];

    component.searchTerm = 'inc-102';
    expect(component.filteredTickets.map((item) => item.id)).toEqual([2]);

    component.searchTerm = 'authenticate';
    expect(component.filteredTickets.map((item) => item.id)).toEqual([1]);

    component.searchTerm = 'access';
    expect(component.filteredTickets.map((item) => item.id)).toEqual([1]);

    component.searchTerm = 'timeout';
    expect(component.filteredTickets.map((item) => item.id)).toEqual([2]);
  });

  it('combines status, priority, and assignment filters', () => {
    component.tickets = [
      {
        ...ticket(1, 'INC-101', 'Critical open', 'Details', 'Technical'),
        status: 'Open',
        priority: 'Critical',
      },
      {
        ...ticket(2, 'INC-102', 'Critical progress', 'Details', 'Technical'),
        status: 'In Progress',
        priority: 'Critical',
        assignedToUserId: 7,
      },
      {
        ...ticket(3, 'INC-103', 'Normal open', 'Details', 'Technical'),
        status: 'Open',
        priority: 'Medium',
      },
      {
        ...ticket(4, 'INC-104', 'Critical access', 'Details', 'Access'),
        status: 'Open',
        priority: 'Critical',
      },
    ];
    component.statusFilter = 'Open';
    component.priorityFilter = 'Critical';
    component.categoryFilter = 'Technical';
    component.assignmentFilter = 'Unassigned';

    expect(component.filteredTickets.map((item) => item.id)).toEqual([1]);
  });

  it('clears every filter and reports queue counts', () => {
    component.tickets = [
      {
        ...ticket(1, 'INC-101', 'Open ticket', 'Details', 'Technical'),
        status: 'Open',
        priority: 'Critical',
      },
      {
        ...ticket(2, 'INC-102', 'Pending ticket', 'Details', 'Access'),
        status: 'Pending',
        assignedToUserId: 4,
      },
    ];
    component.searchTerm = 'missing';
    component.statusFilter = 'Closed';
    component.priorityFilter = 'Low';
    component.categoryFilter = 'Database';
    component.assignmentFilter = 'Assigned';

    component.resetFilters();

    expect(component.filteredTickets.length).toBe(2);
    expect(component.ticketCounts).toEqual({
      open: 1,
      inProgress: 0,
      pending: 1,
      critical: 1,
      unassigned: 1,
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
    };
  }
});
