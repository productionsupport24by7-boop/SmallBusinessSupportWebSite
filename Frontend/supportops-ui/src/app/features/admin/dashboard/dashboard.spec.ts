import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { Ticket } from '../../../core/models/ticket';
import { AuthService } from '../../../core/services/auth';
import { TicketService } from '../../../core/services/ticket.service';
import { Dashboard } from './dashboard';

describe('Dashboard', () => {
  let component: Dashboard;
  let fixture: ComponentFixture<Dashboard>;
  let roles: string[];

  const tickets: Ticket[] = [
    {
      id: 1,
      ticketNumber: 'SUP-001',
      customerId: 7,
      title: 'Recent issue',
      description: 'Issue details',
      priority: 'High',
      status: 'Open',
      category: 'Technical',
      createdOn: '2026-06-02T10:00:00Z',
      rowVersion: '',
    },
    {
      id: 2,
      ticketNumber: 'SUP-002',
      customerId: 7,
      title: 'Waiting on response',
      description: 'Issue details',
      priority: 'Medium',
      status: 'Pending',
      category: 'Technical',
      createdOn: '2026-06-01T10:00:00Z',
      rowVersion: '',
    },
    {
      id: 3,
      ticketNumber: 'SUP-003',
      customerId: 7,
      title: 'Completed issue',
      description: 'Issue details',
      priority: 'Low',
      status: 'Resolved',
      category: 'Technical',
      createdOn: '2026-05-30T10:00:00Z',
      rowVersion: '',
    },
  ];

  beforeEach(async () => {
    roles = ['Customer'];
    const getMyTickets = vi.fn(() => of(tickets));

    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [
        { provide: TicketService, useValue: { getMyTickets } },
        { provide: AuthService, useValue: { getRoles: () => roles } },
        provideRouter([]),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(Dashboard);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('creates a role-aware customer overview and limits quick actions', () => {
    expect(component.title()).toBe('Your support overview');
    expect(component.actions().map((action) => action.route)).toEqual([
      '/tickets',
      '/customer/tickets/create',
    ]);
  });

  it('summarizes statuses and shows most recent tickets first', () => {
    expect(component.stats().map((stat) => stat.value)).toEqual([3, 2, 0, 1]);
    expect(component.recentTickets().map((ticket) => ticket.id)).toEqual([1, 2, 3]);
  });

  it('offers management actions to platform administrators', () => {
    roles = ['PlatformAdmin'];
    const adminFixture = TestBed.createComponent(Dashboard);
    adminFixture.detectChanges();
    const adminDashboard = adminFixture.componentInstance;

    expect(adminDashboard.title()).toBe('Operations overview');
    expect(adminDashboard.actions().map((action) => action.route)).toContain('/organizations');
    expect(adminDashboard.actions().map((action) => action.route)).toContain('/admin/site-content');
  });
});
