import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { OrganizationService } from '../../core/services/organization.service';

@Component({
  selector: 'app-accept-invitation',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './accept-invitation.html',
  styleUrl: './accept-invitation.css',
})
export class AcceptInvitationComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly organizationsApi = inject(OrganizationService);

  token = '';
  firstName = '';
  lastName = '';
  password = '';
  confirmPassword = '';
  loading = signal(false);
  accepted = false;
  errorMessage = '';

  ngOnInit(): void {
    this.token = this.route.snapshot.queryParamMap.get('token') ?? '';
    if (!this.token) {
      this.errorMessage = 'This invitation link is missing its token. Ask your organization administrator for a new invitation.';
    }
  }

  acceptInvitation(): void {
    this.errorMessage = '';
    if (!this.token) {
      this.errorMessage = 'This invitation link is invalid or incomplete.';
      return;
    }
    if (!this.firstName.trim() || !this.lastName.trim()) {
      this.errorMessage = 'Enter your first and last name to continue.';
      return;
    }
    if (this.password.length < 8) {
      this.errorMessage = 'Your password must be at least 8 characters.';
      return;
    }
    if (!/[A-Z]/.test(this.password) || !/[a-z]/.test(this.password) || !/\d/.test(this.password)) {
      this.errorMessage = 'Your password must include an uppercase letter, a lowercase letter, and a number.';
      return;
    }
    if (this.password !== this.confirmPassword) {
      this.errorMessage = 'The passwords do not match.';
      return;
    }
    this.loading.set(true);
    this.organizationsApi
      .acceptInvitation({
        token: this.token,
        firstName: this.firstName.trim(),
        lastName: this.lastName.trim(),
        password: this.password,
      })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => {
          this.accepted = true;
          this.password = '';
          this.confirmPassword = '';
        },
        error: (error: HttpErrorResponse) => {
          if (error.status === 0) this.errorMessage = 'Unable to connect to the account service. Please try again.';
          else if (error.status === 400 || error.status === 410) {
            const details = Array.isArray(error.error?.errors)
              ? error.error.errors.filter((detail: unknown): detail is string => typeof detail === 'string').join(' ')
              : '';
            this.errorMessage = details || error.error?.message || 'This invitation is invalid or has expired. Ask your administrator to send another.';
          } else if (error.status === 409) this.errorMessage = 'An account already exists for this invitation. Try signing in.';
          else this.errorMessage = error.error?.message || error.error?.title || 'Unable to accept this invitation. Please try again.';
        },
      });
  }
}
