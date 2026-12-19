import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { API_BASE_URL } from './api-base-url';
import { OrganizationService } from './organization.service';

describe('OrganizationService', () => {
  let service: OrganizationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '' },
      ],
    });
    service = TestBed.inject(OrganizationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('uses the organization collection endpoints', () => {
    service.getOrganizations().subscribe((items) => expect(items).toEqual([]));
    http.expectOne({ method: 'GET', url: '/api/organizations' }).flush([]);

    service.createOrganization({ name: 'Northstar' }).subscribe((item) => {
      expect(item.id).toBe('org-1');
    });
    http.expectOne((request) =>
      request.method === 'POST' &&
      request.url === '/api/organizations' &&
      request.body.name === 'Northstar',
    ).flush({ id: 'org-1', name: 'Northstar' });
  });

  it('sends invitation acceptance and service-agreement requests', () => {
    service.createInvitation('org/one', 'person@example.com').subscribe();
    http.expectOne((request) =>
      request.method === 'POST' &&
      request.url === '/api/organizations/org%2Fone/invitations' &&
      request.body.email === 'person@example.com',
    ).flush({ id: 'invite-1' });

    service.acceptInvitation({
      token: 'one-time-token',
      firstName: 'Ada',
      lastName: 'Lovelace',
      password: 'secure-password',
    }).subscribe();
    http.expectOne((request) =>
      request.method === 'POST' &&
      request.url === '/api/invitations/accept' &&
      request.body.token === 'one-time-token',
    ).flush({});

    const agreement = {
      name: 'Standard',
      description: 'Support coverage',
      effectiveFrom: '2026-01-01',
      status: 'Draft' as const,
      supportHours: 'Weekdays, 9 AM–5 PM',
    };
    service.createAgreement('org-1', agreement).subscribe((result) =>
      expect(result.name).toBe('Standard'),
    );
    http.expectOne((request) =>
      request.method === 'POST' &&
      request.url === '/api/organizations/org-1/service-agreements' &&
      request.body.supportHours === agreement.supportHours,
    ).flush(agreement);
  });

  it('uses the organization membership and key-value settings payloads', () => {
    service.addMember(12, 42, 'Customer').subscribe((member) => {
      expect(member.organizationRole).toBe('Customer');
    });
    http.expectOne((request) =>
      request.method === 'POST' &&
      request.url === '/api/organizations/12/members' &&
      request.body.userId === 42 &&
      request.body.organizationRole === 'Customer',
    ).flush({ userId: 42, organizationRole: 'Customer' });

    service.updateSetting(12, 'timezone', 'America/New_York').subscribe((setting) => {
      expect(setting.settingValue).toBe('America/New_York');
    });
    http.expectOne((request) =>
      request.method === 'PUT' &&
      request.url === '/api/organizations/12/settings' &&
      request.body.settingKey === 'timezone' &&
      request.body.settingValue === 'America/New_York',
    ).flush({ settingKey: 'timezone', settingValue: 'America/New_York' });
  });
});
