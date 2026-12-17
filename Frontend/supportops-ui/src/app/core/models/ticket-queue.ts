import { Ticket } from './ticket';

export interface TicketQueueRequest {
  pageNumber: number;
  pageSize: number;
  search?: string;
  status?: string;
  priority?: string;
  category?: string;
  assigned?: boolean;
  unassigned?: boolean;
  sortBy: 'createdOn' | 'updatedOn' | 'priority' | 'status' | 'ticketNumber';
  sortDirection: 'asc' | 'desc';
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export type TicketQueueResult = PagedResult<Ticket>;
