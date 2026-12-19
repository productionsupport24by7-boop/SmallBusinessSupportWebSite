import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth';
import {
  AgreementStatus,
  Organization,
  OrganizationInvitation,
  OrganizationMember,
  OrganizationSetting,
  OrganizationService,
  ServiceAgreement,
} from '../../core/services/organization.service';

type OrganizationTab = 'overview' | 'members' | 'invitations' | 'agreements' | 'settings' | 'audit';
type MemberRole = 'OrganizationAdmin' | 'SupportLead' | 'Customer' | 'SupportAgent';

@Component({
  selector: 'app-organization-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './organization-detail.html',
})
export class OrganizationDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly organizationsApi = inject(OrganizationService);
  private readonly authService = inject(AuthService);

  readonly tabs: { id: OrganizationTab; label: string; icon: string }[] = [
    { id: 'overview', label: 'Overview', icon: '◈' },
    { id: 'members', label: 'Members', icon: '♙' },
    { id: 'invitations', label: 'Invitations', icon: '✉' },
    { id: 'agreements', label: 'Service agreements', icon: '▤' },
    { id: 'settings', label: 'Settings', icon: '⚙' },
    { id: 'audit', label: 'Audit log', icon: '◷' },
  ];

  organizationId = '';
  organization: Organization | null = null;
  activeTab: OrganizationTab = 'overview';
  loading = signal(false);
  saving = signal(false);
  tabLoading = signal(false);
  errorMessage = '';
  successMessage = '';
  formError = '';

  editName = '';
  editSlug = '';
  editLegalName = '';
  editEmail = '';
  editPhone = '';
  editTimeZone = 'UTC';
  memberUserId = 0;
  memberRole: MemberRole = 'Customer';
  invitationEmail = '';
  agreementName = '';
  agreementDescription = '';
  agreementFrom = '';
  agreementTo = '';
  agreementStatus: AgreementStatus = 'Draft';
  agreementHours = '';
  editingAgreementId: number | null = null;

  members: OrganizationMember[] = [];
  invitations: OrganizationInvitation[] = [];
  agreements: ServiceAgreement[] = [];
  membersLoaded = false;
  invitationsLoaded = false;
  agreementsLoaded = false;
  auditEntries: Record<string, unknown>[] = [];
  settings: OrganizationSetting[] = [];
  newSettingKey = '';
  newSettingValue = '';
  roleEdits: Record<string, string> = {};

  ngOnInit(): void {
    this.organizationId = this.route.snapshot.paramMap.get('id') ?? '';
    this.loadOrganization();
  }

  loadOrganization(): void {
    if (!this.organizationId) {
      this.errorMessage = 'Organization was not found.';
      return;
    }
    this.loading.set(true);
    this.errorMessage = '';
    this.organizationsApi
      .getOrganization(this.organizationId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (organization) => {
          this.organization = organization;
          this.copyOrganizationToForm(organization);
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage = this.getError(error, 'Unable to load this organization.');
        },
      });
  }

  selectTab(tab: OrganizationTab): void {
    this.activeTab = tab;
    this.successMessage = '';
    this.formError = '';
    switch (tab) {
      case 'members': this.loadMembers(); break;
      case 'invitations': this.loadInvitations(); break;
      case 'agreements': this.loadAgreements(); break;
      case 'settings': this.loadSettings(); break;
      case 'audit': this.loadAudit(); break;
    }
  }

  saveOrganization(): void {
    if (!this.editName.trim() || !this.editSlug.trim() || !this.editTimeZone.trim()) {
      this.formError = 'Organization name, URL slug, and time zone are required.';
      return;
    }
    this.runSave(
      this.organizationsApi.updateOrganization(this.organizationId, {
        name: this.editName.trim(),
        slug: this.editSlug.trim(),
        legalName: this.editLegalName.trim(),
        contactEmail: this.editEmail.trim(),
        contactPhone: this.editPhone.trim(),
        timeZone: this.editTimeZone.trim(),
      }),
      'Organization details saved.',
      (updated) => {
        if (updated && typeof updated === 'object') {
          this.organization = { ...this.organization, ...updated };
        } else if (this.organization) {
          this.organization = {
            ...this.organization,
            name: this.editName.trim(),
            contactEmail: this.editEmail.trim(),
            contactPhone: this.editPhone.trim(),
          };
        }
      },
    );
  }

  toggleOrganizationStatus(): void {
    if (!this.organization) return;
    const active = this.isOrganizationActive;
    this.formError = '';
    this.successMessage = '';
    this.saving.set(true);
    this.organizationsApi
      .updateOrganizationStatus(this.organizationId, !active)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (updated) => {
          this.organization = { ...this.organization!, ...updated };
          this.successMessage = `Organization ${!active ? 'activated' : 'deactivated'}.`;
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to update organization status.'),
      });
  }

  get isOrganizationActive(): boolean {
    if (!this.organization) return false;
    return this.organization.status?.toLocaleLowerCase() !== 'inactive';
  }

  get canChangeStatus(): boolean {
    return this.authService.hasAnyRole(['Admin', 'PlatformAdmin']);
  }

  addMember(): void {
    this.formError = '';
    this.successMessage = '';
    if (!Number.isInteger(this.memberUserId) || this.memberUserId < 1) {
      this.formError = 'Enter a valid user ID to add.';
      return;
    }
    this.saving.set(true);
    this.organizationsApi
      .addMember(this.organizationId, this.memberUserId, this.memberRole)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (member) => {
          this.members = [member, ...this.members];
          this.roleEdits[member.userId] = member.organizationRole;
          this.memberUserId = 0;
          this.successMessage = 'Member added to the organization.';
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to add this member.'),
      });
  }

  updateMemberRole(member: OrganizationMember): void {
    const role = this.roleEdits[member.userId];
    if (!role || role === member.organizationRole) return;
    this.formError = '';
    this.successMessage = '';
    this.saving.set(true);
    this.organizationsApi
      .updateMemberRole(this.organizationId, member.userId, role)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          member.organizationRole = role;
          this.successMessage = `Role updated for ${member.email}.`;
        },
        error: (error: HttpErrorResponse) => {
          this.roleEdits[member.userId] = member.organizationRole;
          this.formError = this.getError(error, 'Unable to update member role.');
        },
      });
  }

  removeMember(member: OrganizationMember): void {
    if (!globalThis.confirm(`Deactivate ${member.email} in this organization?`)) return;
    this.formError = '';
    this.successMessage = '';
    this.saving.set(true);
    this.organizationsApi
      .removeMember(this.organizationId, member.userId)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.members = this.members.map((item) =>
            item.userId === member.userId ? { ...item, isActive: false } : item,
          );
          this.successMessage = `${member.email} was deactivated.`;
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to remove this member.'),
      });
  }

  activateMember(member: OrganizationMember): void {
    this.formError = '';
    this.successMessage = '';
    this.saving.set(true);
    this.organizationsApi
      .addMember(this.organizationId, member.userId, member.organizationRole)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (updatedMember) => {
          this.members = this.members.map((item) => item.userId === member.userId ? updatedMember : item);
          this.successMessage = `${member.email} was activated.`;
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to activate this member.'),
      });
  }

  sendInvitation(): void {
    this.formError = '';
    this.successMessage = '';
    if (!this.invitationEmail.trim()) {
      this.formError = 'Enter an email address to invite.';
      return;
    }
    this.saving.set(true);
    this.organizationsApi
      .createInvitation(this.organizationId, this.invitationEmail.trim())
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (invitation) => {
          this.invitations = [invitation, ...this.invitations];
          this.invitationEmail = '';
          this.successMessage = `Invitation created and queued for email delivery to ${invitation.email}. It expires in 7 days.`;
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to send this invitation.'),
      });
  }

  revokeInvitation(invitation: OrganizationInvitation): void {
    if (!globalThis.confirm(`Revoke the invitation for ${invitation.email}?`)) return;
    this.formError = '';
    this.successMessage = '';
    this.saving.set(true);
    this.organizationsApi
      .revokeInvitation(this.organizationId, invitation.id)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.invitations = this.invitations.map((item) =>
            item.id === invitation.id ? { ...item, revokedOn: new Date().toISOString(), status: 'Revoked' } : item,
          );
          this.successMessage = `Invitation for ${invitation.email} revoked.`;
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to revoke invitation.'),
      });
  }

  editAgreement(agreement: ServiceAgreement): void {
    this.editingAgreementId = agreement.id ?? null;
    this.agreementName = agreement.name;
    this.agreementDescription = agreement.description;
    this.agreementFrom = agreement.effectiveFrom?.slice(0, 10) ?? '';
    this.agreementTo = agreement.effectiveTo?.slice(0, 10) ?? '';
    this.agreementStatus = agreement.status;
    this.agreementHours = agreement.supportHours;
    this.formError = '';
  }

  resetAgreementForm(): void {
    this.editingAgreementId = null;
    this.agreementName = '';
    this.agreementDescription = '';
    this.agreementFrom = '';
    this.agreementTo = '';
    this.agreementStatus = 'Draft';
    this.agreementHours = '';
  }

  saveAgreement(): void {
    this.formError = '';
    this.successMessage = '';
    if (
      !this.agreementName.trim() ||
      !this.agreementDescription.trim() ||
      !this.agreementFrom ||
      !this.agreementHours.trim()
    ) {
      this.formError = 'Name, description, effective date, and support hours are required.';
      return;
    }
    if (this.agreementTo && this.agreementTo < this.agreementFrom) {
      this.formError = 'The end date must be on or after the effective date.';
      return;
    }
    const agreement: ServiceAgreement = {
      name: this.agreementName.trim(),
      description: this.agreementDescription.trim(),
      effectiveFrom: `${this.agreementFrom}T00:00:00Z`,
      effectiveTo: this.agreementTo ? `${this.agreementTo}T00:00:00Z` : null,
      status: this.agreementStatus,
      supportHours: this.agreementHours.trim(),
    };
    this.saving.set(true);
    const request = this.editingAgreementId
      ? this.organizationsApi.updateAgreement(this.organizationId, this.editingAgreementId, agreement)
      : this.organizationsApi.createAgreement(this.organizationId, agreement);
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (saved) => {
        this.agreements = this.editingAgreementId
          ? this.agreements.map((item) => item.id === this.editingAgreementId ? { ...agreement, ...saved } : item)
          : [saved, ...this.agreements];
        this.successMessage = this.editingAgreementId ? 'Service agreement updated.' : 'Service agreement created.';
        this.resetAgreementForm();
      },
      error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to save this service agreement.'),
    });
  }

  deleteAgreement(agreement: ServiceAgreement): void {
    if (agreement.id === undefined || !globalThis.confirm(`Cancel “${agreement.name}”?`)) return;
    this.formError = '';
    this.successMessage = '';
    this.saving.set(true);
    this.organizationsApi
      .deleteAgreement(this.organizationId, agreement.id)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.agreements = this.agreements.map((item) =>
            item.id === agreement.id ? { ...item, status: 'Cancelled' } : item,
          );
          this.successMessage = 'Service agreement cancelled.';
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to delete this service agreement.'),
      });
  }

  loadMembers(): void {
    this.loadTab(this.organizationsApi.getMembers(this.organizationId), (members) => {
      this.members = Array.isArray(members) ? members : [];
      this.roleEdits = Object.fromEntries(this.members.map((member) => [member.userId, member.organizationRole]));
      this.membersLoaded = true;
    }, 'Unable to load organization members.');
  }

  loadInvitations(): void {
    this.loadTab(this.organizationsApi.getInvitations(this.organizationId), (items) => {
      this.invitations = Array.isArray(items) ? items : [];
      this.invitationsLoaded = true;
    }, 'Unable to load invitations.');
  }

  loadAgreements(): void {
    this.loadTab(this.organizationsApi.getAgreements(this.organizationId), (items) => {
      this.agreements = Array.isArray(items) ? items : [];
      this.agreementsLoaded = true;
    }, 'Unable to load service agreements.');
  }

  loadAudit(): void {
    this.loadTab(this.organizationsApi.getAudit(this.organizationId), (items) => {
      this.auditEntries = Array.isArray(items) ? items : [];
    }, 'Unable to load the audit log.');
  }

  loadSettings(): void {
    this.loadTab(this.organizationsApi.getSettings(this.organizationId), (settings) => {
      this.settings = Array.isArray(settings) ? settings : [];
    }, 'Unable to load organization settings.');
  }

  saveSetting(setting: OrganizationSetting): void {
    this.formError = '';
    this.successMessage = '';
    if (!setting.settingKey.trim() || !setting.settingValue.trim()) {
      this.formError = 'Setting key and value are required.';
      return;
    }
    this.saving.set(true);
    this.organizationsApi
      .updateSetting(this.organizationId, setting.settingKey.trim(), setting.settingValue)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (updated) => {
          this.settings = this.settings.map((item) => item.settingKey === updated.settingKey ? updated : item);
          this.successMessage = `Setting “${updated.settingKey}” saved.`;
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to save this setting.'),
      });
  }

  addSetting(): void {
    this.formError = '';
    this.successMessage = '';
    if (!this.newSettingKey.trim() || !this.newSettingValue.trim()) {
      this.formError = 'Setting key and value are required.';
      return;
    }
    this.saving.set(true);
    this.organizationsApi
      .updateSetting(this.organizationId, this.newSettingKey.trim(), this.newSettingValue)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (setting) => {
          this.settings = [...this.settings.filter((item) => item.settingKey !== setting.settingKey), setting];
          this.newSettingKey = '';
          this.newSettingValue = '';
          this.successMessage = `Setting “${setting.settingKey}” added.`;
        },
        error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to add this setting.'),
      });
  }

  auditSummary(entry: Record<string, unknown>): string {
    return String(entry['action'] ?? entry['description'] ?? entry['eventType'] ?? 'Organization activity');
  }

  auditDate(entry: Record<string, unknown>): string {
    return String(entry['createdOn'] ?? entry['createdAt'] ?? entry['occurredAt'] ?? entry['timestamp'] ?? '');
  }

  invitationStatus(invitation: OrganizationInvitation): string {
    if (invitation.revokedOn) return 'Revoked';
    if (invitation.acceptedOn) return 'Accepted';
    if (new Date(invitation.expiresOn).getTime() < Date.now()) return 'Expired';
    return invitation.status || 'Pending';
  }

  private copyOrganizationToForm(organization: Organization): void {
    this.editName = organization.name ?? '';
    this.editSlug = organization.slug ?? '';
    this.editLegalName = organization.legalName ?? '';
    this.editEmail = organization.contactEmail ?? '';
    this.editPhone = organization.contactPhone ?? '';
    this.editTimeZone = organization.timeZone ?? 'UTC';
  }

  private loadTab<T>(request: import('rxjs').Observable<T>, onSuccess: (value: T) => void, fallback: string): void {
    this.tabLoading.set(true);
    this.formError = '';
    request.pipe(finalize(() => this.tabLoading.set(false))).subscribe({
      next: onSuccess,
      error: (error: HttpErrorResponse) => this.formError = this.getError(error, fallback),
    });
  }

  private runSave<T>(request: import('rxjs').Observable<T>, message: string, onSuccess: (value: T) => void): void {
    this.formError = '';
    this.successMessage = '';
    this.saving.set(true);
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (value) => {
        onSuccess(value);
        this.successMessage = message;
      },
      error: (error: HttpErrorResponse) => this.formError = this.getError(error, 'Unable to save your changes.'),
    });
  }

  private getError(error: HttpErrorResponse, fallback: string): string {
    if (error.status === 0) return 'Cannot connect to the organization service. Please try again.';
    if (error.status === 401) return 'Your session has expired. Please sign in again.';
    if (error.status === 403) return 'You are not authorized to perform this action.';
    if (error.status === 404) return 'This organization or item no longer exists.';
    return error.error?.message || error.error?.title || fallback;
  }
}
