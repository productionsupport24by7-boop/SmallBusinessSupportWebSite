import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs/operators';

import { TicketService } from '../../../core/services/ticket.service';
import { AuthService } from '../../../core/services/auth';
import { Ticket } from '../../../core/models/ticket';
import { IupdateTicketRequest } from '../../../core/models/iupdate-ticket-request';
import { TicketActivity } from '../../../core/models/iticket-activity.model';
import { TicketNote } from '../../../core/models/ticket-note';
import { TicketAttachment } from '../../../core/models/ticket-attachment';
import { TicketAIAssistant } from '../ticket-ai-assistant/ticket-ai-assistant';

@Component({
  selector: 'app-ticket-details.component',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, TicketAIAssistant],
  templateUrl: './ticket-details.component.html',
  styleUrls: ['./ticket-details.component.css'],
})
export class TicketDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly ticketService = inject(TicketService);
  public readonly authService = inject(AuthService);
  private readonly fb = inject(FormBuilder);

  // ticket: Ticket | null = null;
  // loading = true;
  ticket = signal<Ticket | null>(null);
  loading = signal(true);
  saving = signal(false);
  editing = signal(false);
  //ticket activities: TicketActivity[] = [];
  activities = signal<TicketActivity[]>([]);
  activityLoading = signal(false);
  activityError = signal('');
  notes = signal<TicketNote[]>([]);
  notesLoading = signal(false);
  attachments = signal<TicketAttachment[]>([]);
  attachmentsLoading = signal(false);
  communicationError = signal('');
  noteSaving = signal(false);
  uploading = signal(false);
  selectedFiles = signal<File[]>([]);
  private fileInput: HTMLInputElement | null = null;

  errorMessage = '';
  successMessage = '';
  concurrencyConflict = false;

  editForm = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.maxLength(5000)]],
    priority: ['Medium', Validators.required],
    category: ['Other', Validators.required],
    status: ['Open', Validators.required],
    resolutionDescription: ['', [Validators.maxLength(4000)]],
  });
  noteForm = this.fb.nonNullable.group({
    note: ['', [Validators.required, Validators.maxLength(4000)]],
    visibility: ['Public' as 'Public' | 'Internal', Validators.required],
  });

  get isStaff(): boolean {
    return this.authService.hasAnyRole([
      'PlatformAdmin',
      'OrganizationAdmin',
      'SupportLead',
      'SupportAgent',
    ]);
  }

  get availableStatuses(): string[] {
    const status = this.ticket()?.status;
    const transitions: Record<string, string[]> = {
      Open: ['In Progress', 'Pending', 'Resolved', 'Closed'],
      'In Progress': ['Pending', 'Resolved', 'Closed'],
      Pending: ['In Progress', 'Resolved', 'Closed'],
      Resolved: ['Open', 'Closed'],
      Closed: [],
    };
    return status ? [status, ...(transitions[status] ?? [])] : [];
  }

  get canEdit(): boolean {
    const currentTicket = this.ticket();

    if (!currentTicket) return false;

    if (this.isStaff) {
      return true;
    }

    return this.authService.hasRole('Customer') &&
      currentTicket.status.toLowerCase() === 'open';
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    if (!Number.isInteger(id) || id <= 0) {
      this.errorMessage = 'Invalid ticket ID.';
      this.loading.set(false);
      return;
    }

    this.loadTicket(id);
  }

  // private loadTicket(id: number): void {
  //   this.loading = true;
  //   this.errorMessage = '';
  //   this.ticket = null;

  //   this.ticketService
  //     .getTicket(id)
  //     .pipe(finalize(() => (this.loading = false)))
  //     .subscribe({
  //       next: (response: any) => {
  //         console.log('Ticket details raw response:', response);

  //         // Handle both direct Ticket and { data: Ticket } responses.
  //         const ticketData = response?.data ?? response;

  //         if (!ticketData || !ticketData.id) {
  //           console.error('Invalid ticket response:', response);
  //           this.errorMessage = 'Ticket details were returned in an unexpected format.';
  //           return;
  //         }

  //         this.ticket = ticketData as Ticket;

  //         console.log('Ticket assigned:', this.ticket);
  //       },
  //       error: (error) => {
  //         console.error('Unable to load ticket:', error);

  //         this.errorMessage =
  //           error.status === 401 || error.status === 403
  //             ? 'You are not authorized to view this ticket.'
  //             : error.status === 404
  //               ? 'Ticket not found.'
  //               : 'Unable to load ticket. Please try again.';
  //       },
  //     });
  // }
  private loadTicket(id: number): void {
    this.loading.set(true);
    this.errorMessage = '';
    this.ticket.set(null);

    this.ticketService
      .getTicket(id)
      .pipe(
        finalize(() => {
          console.log('Ticket loading completed');
          this.loading.set(false);
        }),
      )
      .subscribe({
        next: (response) => {
          console.log('Ticket details received:', response);

          this.ticket.set(response);
          this.loadTicketActivities(id);
          this.loadCommunication(id);

          console.log('Ticket signal updated:', this.ticket());
        },

        error: (error) => {
          console.error('Unable to update ticket:', error);
          console.error('API validation response:', error.error);

          if (error.status === 400) {
            const apiError = error.error;

            if (apiError?.errors) {
              this.errorMessage = Object.values(apiError.errors).flat().join(' ');
            } else {
              this.errorMessage =
                apiError?.message || apiError?.title || 'Please check the submitted information.';
            }
          } else if (error.status === 403 || error.status === 404) {
            this.errorMessage = 'You are not authorized to view this ticket.';
          } else {
            this.errorMessage = 'Unable to update ticket. Please try again.';
          }
        },
      });
  }
  startEdit(): void {
    const currentTicket = this.ticket();

    if (!currentTicket || !this.canEdit) return;

    this.editForm.patchValue({
      title: currentTicket.title,
      description: currentTicket.description,
      priority: currentTicket.priority,
      category: currentTicket.category,
      status: currentTicket.status,
      resolutionDescription: currentTicket.resolutionDescription ?? '',
    });
    this.updateResolutionValidator();
    this.editing.set(true);
    this.errorMessage = '';
    this.successMessage = '';
    this.concurrencyConflict = false;
  }

  cancelEdit(): void {
    this.editing.set(false);
    this.errorMessage = '';
  }

  saveChanges(): void {
    this.updateResolutionValidator();
    const currentTicket = this.ticket();

    if (!currentTicket || this.editForm.invalid || this.saving()) {
      this.editForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage = '';

    const request: IupdateTicketRequest = {
      rowVersion: currentTicket.rowVersion,
      title: this.editForm.controls.title.value,
      description: this.editForm.controls.description.value,
    };

    if (this.isStaff) {
      request.priority = this.editForm.controls.priority.value;
      request.category = this.editForm.controls.category.value;
      request.status = this.editForm.controls.status.value;
      if (request.status === 'Resolved') {
        request.resolutionDescription = this.editForm.controls.resolutionDescription.value.trim();
      }
    }

    this.ticketService
      .updateTicket(currentTicket.id, request)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.editing.set(false);
          this.successMessage = 'Ticket updated successfully.';
          this.concurrencyConflict = false;

          this.loadTicket(currentTicket.id);
        },
        error: (error) => {
          console.error('Unable to update ticket:', error);
          console.error('API validation response:', error.error);

          if (error.status === 400) {
            const apiError = error.error;

            if (apiError?.errors) {
              this.errorMessage = Object.values(apiError.errors).flat().join(' ');
            } else {
              this.errorMessage =
                apiError?.message || apiError?.title || 'Please check the submitted information.';
            }
          } else if (error.status === 409) {
            this.concurrencyConflict = true;
            this.errorMessage =
              'This ticket was updated by someone else. Reload the latest version before saving again.';
          } else if (error.status === 403 || error.status === 404) {
            this.errorMessage = 'You are not authorized to update this ticket.';
          } else {
            this.errorMessage = 'Unable to update ticket. Please try again.';
          }
        },
      });
  }

  reloadLatest(): void {
    const currentTicket = this.ticket();
    if (!currentTicket) return;

    this.editing.set(false);
    this.concurrencyConflict = false;
    this.loadTicket(currentTicket.id);
  }

  loadTicketActivities(ticketId: number): void {
    this.activityLoading.set(true);
    this.activityError.set('');

    this.ticketService.getTicketActivities(ticketId).subscribe({
      next: (activities) => {
        this.activities.set(activities);
        this.activityLoading.set(false);
      },
      error: (error) => {
        console.error('Error loading ticket activities:', error);

        this.activityError.set('Unable to load ticket activity history.');

        this.activityLoading.set(false);
      },
    });
  }

  private loadCommunication(ticketId: number): void {
    this.notesLoading.set(true);
    this.attachmentsLoading.set(true);
    this.communicationError.set('');

    this.ticketService.getTicketNotes(ticketId).subscribe({
      next: (notes) => {
        this.notes.set(notes);
        this.notesLoading.set(false);
      },
      error: () => {
        this.communicationError.set('Unable to load ticket notes.');
        this.notesLoading.set(false);
      },
    });

    this.ticketService.getTicketAttachments(ticketId).subscribe({
      next: (attachments) => {
        this.attachments.set(attachments);
        this.attachmentsLoading.set(false);
      },
      error: () => {
        this.communicationError.set('Unable to load ticket attachments.');
        this.attachmentsLoading.set(false);
      },
    });
  }

  addNote(): void {
    const currentTicket = this.ticket();
    if (!currentTicket || this.noteForm.invalid || this.noteSaving()) {
      this.noteForm.markAllAsTouched();
      return;
    }

    this.noteSaving.set(true);
    this.communicationError.set('');
    const { note, visibility } = this.noteForm.getRawValue();
    this.ticketService.addTicketNote(currentTicket.id, note.trim(), visibility)
      .pipe(finalize(() => this.noteSaving.set(false)))
      .subscribe({
        next: (createdNote) => {
          this.notes.update((current) => [...current, createdNote]);
          this.noteForm.controls.note.reset();
          this.loadTicketActivities(currentTicket.id);
        },
        error: (error) => {
          this.communicationError.set(
            error.error?.message ?? 'Unable to add the ticket note. Please try again.',
          );
        },
      });
  }

  onFilesSelected(event: Event): void {
    const input = event.currentTarget as HTMLInputElement;
    this.fileInput = input;
    const files = Array.from(input.files ?? []);
    if (files.length > 5) {
      this.communicationError.set('Select no more than 5 files at a time.');
      input.value = '';
      this.selectedFiles.set([]);
      return;
    }

    this.communicationError.set('');
    this.selectedFiles.set(files);
  }

  onVisibilityChange(event: Event): void {
    const checkbox = event.currentTarget as HTMLInputElement;
    this.noteForm.controls.visibility.setValue(checkbox.checked ? 'Internal' : 'Public');
  }

  uploadFiles(): void {
    const currentTicket = this.ticket();
    const files = this.selectedFiles();
    if (!currentTicket || files.length === 0 || this.uploading()) {
      return;
    }

    this.uploading.set(true);
    this.communicationError.set('');
    const visibility = this.noteForm.controls.visibility.value;
    this.ticketService.uploadTicketAttachments(currentTicket.id, files, visibility)
      .pipe(finalize(() => this.uploading.set(false)))
      .subscribe({
        next: (uploaded) => {
          this.attachments.update((current) => [...current, ...uploaded]);
          this.selectedFiles.set([]);
          if (this.fileInput) {
            this.fileInput.value = '';
          }
          this.loadTicketActivities(currentTicket.id);
        },
        error: (error) => {
          this.communicationError.set(
            error.error?.message ?? 'Unable to upload the selected files. Please try again.',
          );
        },
      });
  }

  downloadAttachment(attachment: TicketAttachment): void {
    const currentTicket = this.ticket();
    if (!currentTicket) return;

    this.ticketService.downloadTicketAttachment(currentTicket.id, attachment.id).subscribe({
      next: (content) => {
        const url = URL.createObjectURL(content);
        const link = document.createElement('a');
        link.href = url;
        link.download = attachment.fileName;
        link.click();
        window.setTimeout(() => URL.revokeObjectURL(url), 1000);
      },
      error: () => {
        this.communicationError.set('Unable to download this attachment.');
      },
    });
  }

  deleteAttachment(attachment: TicketAttachment): void {
    const currentTicket = this.ticket();
    if (!currentTicket || !this.isStaff) return;
    if (!window.confirm(`Delete ${attachment.fileName}?`)) return;

    this.ticketService.deleteTicketAttachment(currentTicket.id, attachment.id).subscribe({
      next: () => {
        this.attachments.update((current) => current.filter((item) => item.id !== attachment.id));
        this.successMessage = 'Attachment deleted.';
        this.loadTicketActivities(currentTicket.id);
      },
      error: () => {
        this.communicationError.set('Unable to delete this attachment.');
      },
    });
  }

  formatFileSize(fileSize: number): string {
    return fileSize < 1024 * 1024
      ? `${(fileSize / 1024).toFixed(0)} KB`
      : `${(fileSize / (1024 * 1024)).toFixed(1)} MB`;
  }

  onStatusChange(): void {
    this.updateResolutionValidator();
  }

  private updateResolutionValidator(): void {
    const resolutionControl = this.editForm.controls.resolutionDescription;

    const status = this.editForm.controls.status.value;

    if (status === 'Resolved') {
      resolutionControl.setValidators([Validators.required, Validators.maxLength(4000)]);
    } else {
      resolutionControl.setValidators([Validators.maxLength(4000)]);
    }

    resolutionControl.updateValueAndValidity();
  }

  goBack(): void {
    void this.router.navigate(['/tickets']);
  }
}
