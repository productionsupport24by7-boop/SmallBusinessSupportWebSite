import { Component, Input, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { finalize } from 'rxjs/operators';
import { TicketService } from '../../../core/services/ticket.service';

@Component({
  selector: 'app-ticket-ai-assistant',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './ticket-ai-assistant.html',
  styleUrl: './ticket-ai-assistant.css',
})
export class TicketAIAssistant {
  @Input({ required: true }) ticketId!: number;
  @Input({ required: true }) ticketNumber!: string;

  private readonly ticketService = inject(TicketService);
  readonly question = signal('');
  readonly answer = signal('');
  readonly toolsExecuted = signal<string[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');

  onQuestionInput(event: Event): void {
    this.question.set((event.currentTarget as HTMLTextAreaElement).value);
  }

  ask(): void {
    const question = this.question().trim();
    if (!question || this.loading()) {
      this.error.set('Enter a question about this ticket.');
      return;
    }

    this.loading.set(true);
    this.error.set('');
    this.answer.set('');
    this.toolsExecuted.set([]);

    this.ticketService
      .askTicketAgent(
        `Review ticket ${this.ticketNumber} (ID ${this.ticketId}). ` + `Question: ${question}`,
      )
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.answer.set(result.answer);
          this.toolsExecuted.set(result.toolsExecuted);
        },
        error: (error) => {
          console.error('Ticket AI request failed:', error);
          this.error.set(
            error.status === 401 || error.status === 403
              ? 'You are not authorized to ask the AI assistant about this ticket.'
              : 'The AI assistant is unavailable. Check its configuration and try again.',
          );
        },
      });
  }
}
