import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Ticket } from '../models/ticket';
import { CreateTicketRequest } from '../models/icreate-ticket-request';
import { IupdateTicketRequest } from '../models/iupdate-ticket-request';
import { SupportAgent } from '../models/isupport-agent';
import { TicketActivity } from '../models/iticket-activity.model';
import { TicketNote } from '../models/ticket-note';
import { TicketAttachment } from '../models/ticket-attachment';
import { TicketQueueRequest, TicketQueueResult } from '../models/ticket-queue';
import { AIAgentResponse } from '../models/ai-agent-response';
import { API_BASE_URL } from './api-base-url';

@Injectable({
  providedIn: 'root',
})
export class TicketService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  private readonly apiUrl = `${this.apiBaseUrl}/api/tickets`;
  private readonly usersApiUrl = `${this.apiBaseUrl}/api/users`;

  getMyTickets(): Observable<Ticket[]> {
    return this.http.get<Ticket[]>(`${this.apiUrl}/my`);
  }

  getQueue(request: TicketQueueRequest): Observable<TicketQueueResult> {
    let params = new HttpParams()
      .set('pageNumber', request.pageNumber)
      .set('pageSize', request.pageSize)
      .set('sortBy', request.sortBy)
      .set('sortDirection', request.sortDirection);

    if (request.search) params = params.set('search', request.search);
    if (request.status) params = params.set('status', request.status);
    if (request.priority) params = params.set('priority', request.priority);
    if (request.category) params = params.set('category', request.category);
    if (request.assigned) params = params.set('assigned', true);
    if (request.unassigned) params = params.set('unassigned', true);

    return this.http.get<TicketQueueResult>(`${this.apiUrl}/queue`, { params });
  }

  askTicketAgent(message: string): Observable<AIAgentResponse> {
    return this.http.post<AIAgentResponse>(`${this.apiBaseUrl}/api/ai/agent`, { message });
  }

  getTicket(id: number): Observable<Ticket> {
    return this.http.get<Ticket>(`${this.apiUrl}/${id}`);
  }
  createTicket(request: CreateTicketRequest): Observable<Ticket> {
    return this.http.post<Ticket>(this.apiUrl, request);
  }
  updateTicket(id: number, request: IupdateTicketRequest): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}`, request);
  }

  // Get all active Support Agents. Admin only.
  getSupportAgents(): Observable<SupportAgent[]> {
    return this.http.get<SupportAgent[]>(`${this.usersApiUrl}/support-agents`);
  }

  // Assign or reassign a ticket. Admin only.
  assignTicket(ticketId: number, agentId: number, rowVersion: string): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${ticketId}/assign`, {
      assignedToUserId: agentId,
      rowVersion,
    });
  }
  getTicketActivities(ticketId: number): Observable<TicketActivity[]> {
    return this.http.get<TicketActivity[]>(`${this.apiUrl}/${ticketId}/activities`);
  }

  getTicketNotes(ticketId: number): Observable<TicketNote[]> {
    return this.http.get<TicketNote[]>(`${this.apiUrl}/${ticketId}/notes`);
  }

  addTicketNote(
    ticketId: number,
    note: string,
    visibility: 'Public' | 'Internal',
  ): Observable<TicketNote> {
    return this.http.post<TicketNote>(`${this.apiUrl}/${ticketId}/notes`, { note, visibility });
  }

  getTicketAttachments(ticketId: number): Observable<TicketAttachment[]> {
    return this.http.get<TicketAttachment[]>(`${this.apiUrl}/${ticketId}/attachments`);
  }

  uploadTicketAttachments(
    ticketId: number,
    files: File[],
    visibility: 'Public' | 'Internal',
  ): Observable<TicketAttachment[]> {
    const formData = new FormData();
    formData.append('visibility', visibility);
    files.forEach((file) => formData.append('files', file, file.name));
    return this.http.post<TicketAttachment[]>(`${this.apiUrl}/${ticketId}/attachments`, formData);
  }

  downloadTicketAttachment(ticketId: number, attachmentId: number): Observable<Blob> {
    return this.http.get(
      `${this.apiUrl}/${ticketId}/attachments/${attachmentId}/download`,
      { responseType: 'blob' },
    );
  }

  deleteTicketAttachment(ticketId: number, attachmentId: number): Observable<void> {
    return this.http.delete<void>(
      `${this.apiUrl}/${ticketId}/attachments/${attachmentId}`,
    );
  }
}
