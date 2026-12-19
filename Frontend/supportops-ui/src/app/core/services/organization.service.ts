import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_BASE_URL } from './api-base-url';

export interface Organization {
  id: number;
  name: string;
  slug: string;
  legalName?: string | null;
  contactEmail?: string;
  contactPhone?: string;
  status?: string;
  timeZone: string;
  createdOn?: string;
  createdAt?: string;
  [key: string]: unknown;
}

export interface OrganizationMember {
  userId: number;
  email: string;
  firstName: string;
  lastName: string;
  organizationRole: string;
  isActive?: boolean;
  joinedOn?: string;
  [key: string]: unknown;
}

export interface OrganizationInvitation {
  id: number;
  organizationId: number;
  email: string;
  createdOn?: string;
  expiresOn: string;
  acceptedOn?: string | null;
  revokedOn?: string | null;
  status: string;
}

export interface OrganizationSetting {
  settingKey: string;
  settingValue: string;
  updatedOn?: string;
}

export type AgreementStatus = 'Draft' | 'Active' | 'Expired' | 'Cancelled';

export interface ServiceAgreement {
  id?: number;
  organizationId?: number;
  name: string;
  description: string;
  effectiveFrom: string;
  effectiveTo?: string | null;
  status: AgreementStatus;
  supportHours: string;
}

export interface InvitationAcceptance {
  token: string;
  firstName: string;
  lastName: string;
  password: string;
}

@Injectable({ providedIn: 'root' })
export class OrganizationService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${inject(API_BASE_URL)}/api`;

  getOrganizations(): Observable<Organization[]> {
    return this.http.get<Organization[]>(`${this.apiUrl}/organizations`);
  }

  createOrganization(organization: Partial<Organization>): Observable<Organization> {
    return this.http.post<Organization>(`${this.apiUrl}/organizations`, organization);
  }

  getOrganization(id: string | number): Observable<Organization> {
    return this.http.get<Organization>(`${this.apiUrl}/organizations/${encodeURIComponent(id)}`);
  }

  updateOrganization(id: string | number, organization: Partial<Organization>): Observable<Organization> {
    return this.http.put<Organization>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}`,
      organization,
    );
  }

  updateOrganizationStatus(id: string | number, isActive: boolean): Observable<Organization> {
    return this.http.put<Organization>(`${this.apiUrl}/organizations/${encodeURIComponent(id)}/status`, {
      isActive,
    });
  }

  getMembers(id: string | number): Observable<OrganizationMember[]> {
    return this.http.get<OrganizationMember[]>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/members`,
    );
  }

  addMember(id: string | number, userId: number, organizationRole: string): Observable<OrganizationMember> {
    return this.http.post<OrganizationMember>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/members`,
      { userId, organizationRole },
    );
  }

  updateMemberRole(id: string | number, userId: number, organizationRole: string): Observable<unknown> {
    return this.http.put(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/members/${encodeURIComponent(userId)}/role`,
      { organizationRole },
    );
  }

  removeMember(id: string | number, userId: number): Observable<unknown> {
    return this.http.delete(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/members/${encodeURIComponent(userId)}`,
    );
  }

  getSettings(id: string | number): Observable<OrganizationSetting[]> {
    return this.http.get<OrganizationSetting[]>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/settings`,
    );
  }

  updateSetting(id: string | number, settingKey: string, settingValue: string): Observable<OrganizationSetting> {
    return this.http.put<OrganizationSetting>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/settings`,
      { settingKey, settingValue },
    );
  }

  getAudit(id: string | number): Observable<Record<string, unknown>[]> {
    return this.http.get<Record<string, unknown>[]>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/audit`,
    );
  }

  getInvitations(id: string | number): Observable<OrganizationInvitation[]> {
    return this.http.get<OrganizationInvitation[]>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/invitations`,
    );
  }

  createInvitation(id: string | number, email: string): Observable<OrganizationInvitation> {
    return this.http.post<OrganizationInvitation>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/invitations`,
      { email },
    );
  }

  revokeInvitation(id: string | number, invitationId: number): Observable<unknown> {
    return this.http.delete(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/invitations/${encodeURIComponent(invitationId)}`,
    );
  }

  acceptInvitation(request: InvitationAcceptance): Observable<unknown> {
    return this.http.post(`${this.apiUrl}/invitations/accept`, request);
  }

  getAgreements(id: string | number): Observable<ServiceAgreement[]> {
    return this.http.get<ServiceAgreement[]>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/service-agreements`,
    );
  }

  createAgreement(id: string | number, agreement: ServiceAgreement): Observable<ServiceAgreement> {
    return this.http.post<ServiceAgreement>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/service-agreements`,
      agreement,
    );
  }

  updateAgreement(
    id: string | number,
    agreementId: number,
    agreement: ServiceAgreement,
  ): Observable<ServiceAgreement> {
    return this.http.put<ServiceAgreement>(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/service-agreements/${encodeURIComponent(agreementId)}`,
      agreement,
    );
  }

  deleteAgreement(id: string | number, agreementId: number): Observable<unknown> {
    return this.http.delete(
      `${this.apiUrl}/organizations/${encodeURIComponent(id)}/service-agreements/${encodeURIComponent(agreementId)}`,
    );
  }
}
