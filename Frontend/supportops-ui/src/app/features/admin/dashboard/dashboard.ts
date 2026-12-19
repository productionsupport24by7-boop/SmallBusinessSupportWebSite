import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth';
import { TicketService } from '../../../core/services/ticket.service';
import { Ticket } from '../../../core/models/ticket';

type DashboardRole =
  | 'PlatformAdmin'
  | 'Admin'
  | 'OrganizationAdmin'
  | 'SupportLead'
  | 'SupportAgent'
  | 'Customer';

interface DashboardAction {
  label: string;
  description: string;
  route: string;
  icon: string;
}

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  private readonly ticketService = inject(TicketService);
  private readonly authService = inject(AuthService);

  readonly tickets = signal<Ticket[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal('');

  readonly role = computed(() => this.resolveDashboardRole(this.authService.getRoles()));
  readonly roleLabel = computed(() =>
    this.role()?.replace(/([a-z])([A-Z])/g, '$1 $2') ?? 'SupportOps',
  );
  readonly title = computed(() => this.getRoleContent(this.role()).title);
  readonly subtitle = computed(() => this.getRoleContent(this.role()).subtitle);

  readonly stats = computed(() => {
    const tickets = this.tickets();
    return [
      { label: 'Total tickets', value: tickets.length, icon: '▤', tone: 'blue' },
      {
        label: 'Needs attention',
        value: tickets.filter((ticket) =>
          ['open', 'pending'].includes(ticket.status.toLowerCase()),
        ).length,
        icon: '○',
        tone: 'amber',
      },
      {
        label: 'In progress',
        value: tickets.filter((ticket) => this.isStatus(ticket, 'In Progress')).length,
        icon: '◷',
        tone: 'violet',
      },
      {
        label: 'Resolved',
        value: tickets.filter((ticket) =>
          ['resolved', 'closed'].includes(ticket.status.toLowerCase()),
        ).length,
        icon: '✓',
        tone: 'green',
      },
    ];
  });

  readonly recentTickets = computed(() =>
    [...this.tickets()]
      .sort((left, right) => Date.parse(right.createdOn) - Date.parse(left.createdOn))
      .slice(0, 5),
  );

  readonly actions = computed(() => this.getActions(this.role()));

  ngOnInit(): void {
    this.loadTickets();
  }

  loadTickets(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.ticketService.getMyTickets().subscribe({
      next: (tickets) => {
        this.tickets.set(tickets);
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set('Ticket summary is temporarily unavailable. Try again shortly.');
        this.loading.set(false);
      },
    });
  }

  private resolveDashboardRole(roles: string[]): DashboardRole | null {
    const precedence: DashboardRole[] = [
      'PlatformAdmin',
      'Admin',
      'OrganizationAdmin',
      'SupportLead',
      'SupportAgent',
      'Customer',
    ];
    return precedence.find((role) => roles.some((userRole) =>
      userRole.toLowerCase() === role.toLowerCase(),
    )) ?? null;
  }

  private getRoleContent(role: DashboardRole | null): { title: string; subtitle: string } {
    switch (role) {
      case 'PlatformAdmin':
      case 'Admin':
        return {
          title: 'Operations overview',
          subtitle: 'A clear view of support activity and the work that needs attention.',
        };
      case 'OrganizationAdmin':
        return {
          title: 'Organization overview',
          subtitle: 'Monitor your organization’s tickets and manage your support workspace.',
        };
      case 'SupportLead':
        return {
          title: 'Team overview',
          subtitle: 'Review your team’s ticket workload and keep support moving.',
        };
      case 'SupportAgent':
        return {
          title: 'Your support queue',
          subtitle: 'Focus on your assigned tickets and the next actions that need attention.',
        };
      case 'Customer':
        return {
          title: 'Your support overview',
          subtitle: 'Track your requests and get back to the conversations that matter.',
        };
      default:
        return {
          title: 'Support overview',
          subtitle: 'Your SupportOps workspace at a glance.',
        };
    }
  }

  private getActions(role: DashboardRole | null): DashboardAction[] {
    const actions: DashboardAction[] = [
      {
        label: 'View tickets',
        description: role === 'SupportAgent' ? 'Continue with your assigned work' : 'Search and follow up on support requests',
        route: '/tickets',
        icon: '▤',
      },
    ];

    if (role === 'Customer' || role === 'OrganizationAdmin' || role === 'SupportLead') {
      actions.push({
        label: 'Create a ticket',
        description: 'Tell our team what you need help with',
        route: '/customer/tickets/create',
        icon: '+',
      });
    }

    if (role === 'PlatformAdmin' || role === 'Admin' || role === 'OrganizationAdmin') {
      actions.push({
        label: 'Organizations',
        description: 'Review organization details and memberships',
        route: '/organizations',
        icon: '◇',
      });
    }

    if (role === 'PlatformAdmin' || role === 'Admin') {
      actions.push({
        label: 'Website content',
        description: 'Manage published pages and sections',
        route: '/admin/site-content',
        icon: '✎',
      });
    }

    return actions;
  }

  private isStatus(ticket: Ticket, status: string): boolean {
    return ticket.status.toLowerCase() === status.toLowerCase();
  }
}
