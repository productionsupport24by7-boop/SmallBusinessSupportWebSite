import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';

import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';

import { ContactService } from '../../core/services/contact.service';
import { SitePage } from '../../core/models/site-content';
import { SiteContentService } from '../../core/services/site-content.service';

@Component({
  selector: 'app-contact',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatCardModule,
    MatSnackBarModule,
  ],
  templateUrl: './contact.html',
  styleUrl: './contact.css',
})
export class Contact implements OnInit {
  readonly fb = inject(FormBuilder);
  readonly contactService = inject(ContactService);
  readonly siteContentService = inject(SiteContentService);
  readonly snackBar = inject(MatSnackBar);
  private readonly changeDetector = inject(ChangeDetectorRef);

  isSubmitting = false;
  page: SitePage | null = null;
  serviceOptions: string[] = [];
  contentError: string | null = null;

  form = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    company: [''],
    email: ['', [Validators.required, Validators.email]],
    phone: [''],
    service: ['', Validators.required],
    message: ['', [Validators.required, Validators.minLength(10)]],
  });

  ngOnInit(): void {
    this.siteContentService.getPublishedPage('contact').subscribe({
      next: (page) => {
        this.page = page;
        this.contentError = null;
        this.changeDetector.markForCheck();
      },
      error: () => {
        this.contentError = 'Contact page content is temporarily unavailable.';
        this.changeDetector.markForCheck();
      },
    });

    this.siteContentService.getPublishedPage('services').subscribe({
      next: (page) => {
        this.serviceOptions = page.sections.map((section) => section.heading);
        this.changeDetector.markForCheck();
      },
      error: () => {
        this.contentError = 'Service options are temporarily unavailable.';
        this.changeDetector.markForCheck();
      },
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;

    this.contactService.create(this.form.getRawValue()).subscribe({
      next: () => {
        this.snackBar.open('Thank you! We will contact you shortly.', 'Close', {
          duration: 4000,
        });

        this.form.reset();
        this.isSubmitting = false;
        this.changeDetector.markForCheck();
      },

      error: () => {
        this.snackBar.open('Unable to submit your request.', 'Close', {
          duration: 4000,
        });

        this.isSubmitting = false;
        this.changeDetector.markForCheck();
      },
    });
  }
}
