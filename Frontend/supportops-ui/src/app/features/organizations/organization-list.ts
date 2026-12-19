import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { Organization, OrganizationService } from '../../core/services/organization.service';
import { AuthService } from '../../core/services/auth';

@Component({
  selector: 'app-organization-list',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './organization-list.html',
  styleUrl: './organization-list.css',
})
export class OrganizationListComponent implements OnInit {
  private readonly organizationsApi = inject(OrganizationService);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);

  organizations: Organization[] = [];
  loading = signal(false);
  saving = signal(false);
  showCreateForm = false;
  searchTerm = '';
  errorMessage = '';
  successMessage = '';
  formError = '';
  name = '';
  slug = '';
  legalName = '';
  contactEmail = '';
  contactPhone = '';
  timeZone = 'UTC';

  get canCreateOrganization(): boolean {
    return this.authService.hasAnyRole(['Admin', 'PlatformAdmin']);
  }

  get filteredOrganizations(): Organization[] {
    const query = this.searchTerm.trim().toLocaleLowerCase();
    return this.organizations.filter((organization) =>
      [organization.name, organization.contactEmail ?? '', organization.contactPhone ?? '']
        .join(' ')
        .toLocaleLowerCase()
        .includes(query),
    );
  }

  ngOnInit(): void {
    this.loadOrganizations();
  }

  loadOrganizations(): void {
    this.loading.set(true);
    this.errorMessage = '';
    this.organizationsApi
      .getOrganizations()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (organizations) => {
          this.organizations = Array.isArray(organizations) ? organizations : [];
        },
        error: (error: HttpErrorResponse) => {
          this.errorMessage = this.getError(error, 'Unable to load organizations.');
        },
      });
  }

  createOrganization(): void {
    this.formError = '';
    this.successMessage = '';
    if (!this.name.trim() || !this.slug.trim()) {
      this.formError = 'Organization name and URL slug are required.';
      return;
    }

    this.saving.set(true);
    this.organizationsApi
      .createOrganization({
        name: this.name.trim(),
        slug: this.slug.trim(),
        legalName: this.legalName.trim(),
        contactEmail: this.contactEmail.trim(),
        contactPhone: this.contactPhone.trim(),
        timeZone: this.timeZone.trim(),
      })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (organization) => {
          this.organizations = [organization, ...this.organizations];
          this.successMessage = `${organization.name} was created.`;
          this.name = '';
          this.slug = '';
          this.legalName = '';
          this.contactEmail = '';
          this.contactPhone = '';
          this.timeZone = 'UTC';
          this.showCreateForm = false;
          if (organization.id) {
            void this.router.navigate(['/organizations', organization.id]);
          }
        },
        error: (error: HttpErrorResponse) => {
          this.formError = this.getError(error, 'Unable to create the organization.');
        },
      });
  }

  openOrganization(organization: Organization): void {
    void this.router.navigate(['/organizations', organization.id]);
  }

  organizationActive(organization: Organization): boolean {
    return organization.status?.toLocaleLowerCase() !== 'inactive';
  }

  updateSlug(): void {
    this.slug = this.name
      .trim()
      .toLocaleLowerCase()
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-|-$/g, '')
      .slice(0, 80);
  }

  private getError(error: HttpErrorResponse, fallback: string): string {
    if (error.status === 0) return 'Cannot connect to the organization service. Please try again.';
    if (error.status === 401) return 'Your session has expired. Please sign in again.';
    if (error.status === 403) return 'You are not authorized to manage organizations.';
    return error.error?.message || error.error?.title || fallback;
  }
}
