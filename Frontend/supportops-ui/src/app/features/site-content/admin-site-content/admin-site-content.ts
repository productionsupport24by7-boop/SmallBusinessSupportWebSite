import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, OnInit, inject } from '@angular/core';
import {
  FormArray,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';

import {
  SitePage,
  SitePageInput,
  SitePageSection,
} from '../../../core/models/site-content';
import { SiteContentService } from '../../../core/services/site-content.service';

type SectionControls = {
  heading: FormControl<string>;
  body: FormControl<string>;
  icon: FormControl<string>;
  features: FormControl<string>;
  actionLabel: FormControl<string>;
  actionUrl: FormControl<string>;
  isPublished: FormControl<boolean>;
  sortOrder: FormControl<number>;
};

@Component({
  selector: 'app-admin-site-content',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './admin-site-content.html',
  styleUrl: './admin-site-content.css',
})
export class AdminSiteContentComponent implements OnInit {
  private readonly contentService = inject(SiteContentService);
  private readonly changeDetector = inject(ChangeDetectorRef);

  pages: SitePage[] = [];
  selectedPageId: number | null = null;
  loading = true;
  saving = false;
  errorMessage: string | null = null;
  successMessage: string | null = null;

  readonly form = new FormGroup({
    slug: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.maxLength(80),
        Validators.pattern(/^[a-z0-9]+(?:-[a-z0-9]+)*$/),
      ],
    }),
    title: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(160)],
    }),
    subtitle: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(400)],
    }),
    body: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(6000)],
    }),
    actionLabel: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(80)],
    }),
    actionUrl: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(500)],
    }),
    isPublished: new FormControl(false, { nonNullable: true }),
    sortOrder: new FormControl(0, { nonNullable: true }),
    sections: new FormArray<FormGroup<SectionControls>>([]),
  });

  get sections(): FormArray<FormGroup<SectionControls>> {
    return this.form.controls.sections;
  }

  get isBuiltInPage(): boolean {
    return ['about', 'contact', 'home', 'services'].includes(
      this.form.controls.slug.value,
    );
  }

  ngOnInit(): void {
    this.loadPages();
  }

  loadPages(): void {
    this.loading = true;
    this.contentService.getAdminPages().subscribe({
      next: (pages) => {
        this.pages = pages;
        this.loading = false;
        this.errorMessage = null;
        this.changeDetector.markForCheck();
      },
      error: (error: unknown) => {
        this.loading = false;
        this.errorMessage = this.describeError(
          error,
          'Unable to load site pages.',
        );
        this.changeDetector.markForCheck();
      },
    });
  }

  startNewPage(): void {
    this.selectedPageId = null;
    this.successMessage = null;
    this.errorMessage = null;
    this.form.reset({
      slug: '',
      title: '',
      subtitle: '',
      body: '',
      actionLabel: '',
      actionUrl: '',
      isPublished: false,
      sortOrder: 0,
    });
    this.sections.clear();
  }

  selectPage(page: SitePage): void {
    this.selectedPageId = page.id;
    this.successMessage = null;
    this.errorMessage = null;
    this.contentService.getAdminPage(page.id).subscribe({
      next: (loadedPage) => {
        this.populateForm(loadedPage);
        this.changeDetector.markForCheck();
      },
      error: (error: unknown) => {
        this.errorMessage = this.describeError(
          error,
          'Unable to load the selected page.',
        );
        this.changeDetector.markForCheck();
      },
    });
  }

  addSection(section?: SitePageSection): void {
    this.sections.push(this.createSectionForm(section));
  }

  removeSection(index: number): void {
    this.sections.removeAt(index);
  }

  savePage(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving = true;
    this.errorMessage = null;
    this.successMessage = null;
    const payload = this.toPayload();
    const saveRequest = this.selectedPageId === null
      ? this.contentService.createPage(payload)
      : this.contentService.updatePage(this.selectedPageId, payload);

    saveRequest.subscribe({
      next: (savedPage) => {
        this.saving = false;
        this.selectedPageId = savedPage.id;
        this.successMessage = 'Page content saved.';
        this.populateForm(savedPage);
        this.changeDetector.markForCheck();
        this.loadPages();
      },
      error: (error: unknown) => {
        this.saving = false;
        this.errorMessage = this.describeError(error, 'Unable to save page content.');
        this.changeDetector.markForCheck();
      },
    });
  }

  deletePage(): void {
    if (this.selectedPageId === null || this.isBuiltInPage) {
      return;
    }

    if (!window.confirm('Delete this page and all of its sections?')) {
      return;
    }

    this.saving = true;
    this.errorMessage = null;
    this.contentService.deletePage(this.selectedPageId).subscribe({
      next: () => {
        this.saving = false;
        this.startNewPage();
        this.successMessage = 'Page deleted.';
        this.changeDetector.markForCheck();
        this.loadPages();
      },
      error: (error: unknown) => {
        this.saving = false;
        this.errorMessage = this.describeError(error, 'Unable to delete page.');
        this.changeDetector.markForCheck();
      },
    });
  }

  private populateForm(page: SitePage): void {
    this.selectedPageId = page.id;
    this.form.patchValue({
      slug: page.slug,
      title: page.title,
      subtitle: page.subtitle,
      body: page.body,
      actionLabel: page.actionLabel ?? '',
      actionUrl: page.actionUrl ?? '',
      isPublished: page.isPublished,
      sortOrder: page.sortOrder,
    });
    this.sections.clear();
    page.sections.forEach((section) => this.addSection(section));
  }

  private createSectionForm(section?: SitePageSection): FormGroup<SectionControls> {
    return new FormGroup({
      heading: new FormControl(section?.heading ?? '', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(160)],
      }),
      body: new FormControl(section?.body ?? '', {
        nonNullable: true,
        validators: [Validators.maxLength(3000)],
      }),
      icon: new FormControl(section?.icon ?? '', {
        nonNullable: true,
        validators: [Validators.maxLength(80)],
      }),
      features: new FormControl(section?.features.join('\n') ?? '', {
        nonNullable: true,
      }),
      actionLabel: new FormControl(section?.actionLabel ?? '', {
        nonNullable: true,
        validators: [Validators.maxLength(80)],
      }),
      actionUrl: new FormControl(section?.actionUrl ?? '', {
        nonNullable: true,
        validators: [Validators.maxLength(500)],
      }),
      isPublished: new FormControl(section?.isPublished ?? true, {
        nonNullable: true,
      }),
      sortOrder: new FormControl(section?.sortOrder ?? this.sections.length, {
        nonNullable: true,
      }),
    });
  }

  private toPayload(): SitePageInput {
    const value = this.form.getRawValue();
    return {
      slug: value.slug.trim(),
      title: value.title.trim(),
      subtitle: value.subtitle.trim(),
      body: value.body.trim(),
      actionLabel: value.actionLabel.trim() || null,
      actionUrl: value.actionUrl.trim() || null,
      isPublished: value.isPublished,
      sortOrder: value.sortOrder,
      sections: value.sections.map((section) => ({
        heading: section.heading.trim(),
        body: section.body.trim(),
        icon: section.icon.trim() || null,
        features: section.features
          .split(/\r?\n/)
          .map((feature) => feature.trim())
          .filter(Boolean),
        actionLabel: section.actionLabel.trim() || null,
        actionUrl: section.actionUrl.trim() || null,
        isPublished: section.isPublished,
        sortOrder: section.sortOrder,
      })),
    };
  }

  private describeError(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse) {
      const detail = error.error?.detail ?? error.error?.title;
      if (typeof detail === 'string' && detail !== 'One or more validation errors occurred.') {
        return detail;
      }

      const validationErrors = error.error?.errors;
      if (validationErrors && typeof validationErrors === 'object') {
        const messages = Object.values(validationErrors).flat();
        const firstMessage = messages.find(
          (message): message is string => typeof message === 'string',
        );
        if (firstMessage) {
          return firstMessage;
        }
      }

      return typeof detail === 'string' ? detail : fallback;
    }

    return fallback;
  }
}
